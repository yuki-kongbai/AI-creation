using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Dafeiyu;

public sealed class ChatWindow : Window
{
    readonly PetWindow pet;
    readonly Store store;
    readonly List<Message> history;
    readonly StackPanel messages = new() { Margin = new Thickness(18, 8, 18, 8) };
    readonly ScrollViewer scroll;
    readonly TextBox input = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 56, MaxHeight = 120, Padding = new Thickness(10), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 14 };
    readonly Button send;
    readonly Button clear;
    readonly TextBlock status = Ui.Text("", 12, Ui.Muted);
    CancellationTokenSource? cancellation;
    bool sending;
    public ChatWindow(PetWindow pet, Store store)
    {
        this.pet = pet; this.store = store; history = store.ReadAll();
        System.Windows.Automation.AutomationProperties.SetAutomationId(input, "chatInput");
        Title = "和大肥鱼聊天"; Width = 560; Height = 720; MinWidth = 460; MinHeight = 560; Ui.Window(this);
        var root = new Grid(); root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); root.RowDefinitions.Add(new RowDefinition()); root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new DockPanel { Margin = new Thickness(22, 20, 14, 18) };
        var settings = Ui.Button("设置", pet.OpenSettings); settings.Padding = new Thickness(12, 6, 12, 6); DockPanel.SetDock(settings, Dock.Right); header.Children.Add(settings);
        var hide = Ui.Button("收起", Hide); hide.Padding = new Thickness(12, 6, 12, 6); DockPanel.SetDock(hide, Dock.Right); header.Children.Add(hide);
        var heading = new StackPanel(); heading.Children.Add(Ui.Text("大肥鱼", 22, Ui.Blue)); heading.Children.Add(Ui.Text("把今天的小事讲给我听。", 12, Ui.Muted)); header.Children.Add(heading); root.Children.Add(header);
        scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = messages, Padding = new Thickness(0, 4, 0, 4) }; Grid.SetRow(scroll, 1); root.Children.Add(scroll);
        if (history.Count == 0) AddBubble("assistant", "我在这里，想聊什么都可以。");
        else foreach (var message in history) AddBubble(message.Role, message.Content);
        var footer = new StackPanel { Margin = new Thickness(20, 10, 20, 18) }; Grid.SetRow(footer, 2);
        var commands = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (string label in new[] { "过来", "坐下", "站起来", "别动", "自由活动", "戴好盆" })
        {
            var button = Ui.Button(label, () => RunCommand(label)); button.FontSize = 12; button.Padding = new Thickness(9, 5, 9, 5); button.Margin = new Thickness(0, 0, 6, 5); button.Background = Ui.PaleBlue; button.BorderThickness = new Thickness(0); commands.Children.Add(button);
        }
        footer.Children.Add(commands);
        footer.Children.Add(status);
        input.BorderThickness = new Thickness(0); input.Background = Brushes.White; input.Padding = new Thickness(12, 10, 12, 10); input.MinHeight = 78; input.MaxHeight = 150;
        var inputGrid = new Grid(); inputGrid.Children.Add(input);
        var placeholder = Ui.Text("和大肥鱼说点什么……", 14, Ui.Muted); placeholder.Margin = new Thickness(12, 10, 12, 10); placeholder.IsHitTestVisible = false; inputGrid.Children.Add(placeholder);
        input.TextChanged += (_, _) => placeholder.Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        footer.Children.Add(new Border { Background = Brushes.White, BorderBrush = Ui.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(2), Child = inputGrid });
        var controls = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        send = Ui.Button("发送", () => _ = Send()); send.Background = Ui.Blue; send.Foreground = Brushes.White; send.BorderThickness = new Thickness(0); send.MinWidth = 82; send.Margin = new Thickness(0); DockPanel.SetDock(send, Dock.Right); controls.Children.Add(send);
        clear = Ui.Button("清空记录", Clear); clear.FontSize = 12; clear.BorderThickness = new Thickness(0); clear.Background = Brushes.Transparent; clear.Padding = new Thickness(0, 4, 12, 4); DockPanel.SetDock(clear, Dock.Left); controls.Children.Add(clear);
        controls.Children.Add(new TextBlock { Text = "Enter 发送 · Shift + Enter 换行", FontSize = 12, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center });
        footer.Children.Add(controls); root.Children.Add(footer); Content = root;
        input.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) { e.Handled = true; _ = Send(); } };
        Loaded += (_, _) => { input.Focus(); scroll.ScrollToEnd(); };
        Closing += (_, e) => { e.Cancel = true; Hide(); };
    }
    TextBlock AddBubble(string role, string text)
    {
        bool mine = role == "user";
        var block = Ui.Text(text); block.Margin = new Thickness(0); block.Foreground = mine ? Brushes.White : Ui.Ink;
        var container = new StackPanel { Margin = new Thickness(mine ? 62 : 0, 0, mine ? 0 : 62, 18) };
        container.Children.Add(Ui.Text(mine ? "你" : "大肥鱼", 12, Ui.Muted));
        container.Children.Add(new Border { Background = mine ? Ui.Blue : Brushes.White, BorderBrush = mine ? Ui.Blue : Ui.Line, BorderThickness = new Thickness(1), Padding = new Thickness(14, 12, 14, 12), CornerRadius = new CornerRadius(10), Child = block });
        messages.Children.Add(container); scroll?.ScrollToEnd(); return block;
    }
    async Task Send()
    {
        if (sending) { cancellation?.Cancel(); return; }
        string text = input.Text.Trim(); if (text.Length == 0) return;
        if (RunCommand(text)) { input.Clear(); return; }
        if (string.IsNullOrWhiteSpace(pet.Settings.Model)) { status.Text = "先在设置中填写 API 地址和模型名称。"; pet.OpenSettings(); return; }
        TextBlock? reply = null;
        string partial = "";
        try
        {
            ChatClient.Endpoint(pet.Settings.BaseUrl);
            var message = new Message("user", text); store.Add(message); history.Add(message);
            AddBubble("user", text); input.Clear(); reply = AddBubble("assistant", "让我想一想……");
            sending = true; pet.Busy = true; send.Content = "停止"; clear.IsEnabled = false; status.Text = "大肥鱼正在想……";
            cancellation = new CancellationTokenSource();
            string answer = await new ChatClient().Reply(pet.Settings, history, content => { partial = content; reply.Text = content; scroll.ScrollToEnd(); }, cancellation.Token);
            store.Add(new("assistant", answer)); history.Add(new("assistant", answer)); partial = "";
            status.Text = "";
        }
        catch (OperationCanceledException)
        {
            if (reply != null) reply.Text = partial.Length > 0 ? partial + "\n（回复已停止）" : "（回复已停止）";
            SavePartial(partial); status.Text = "已停止，可以继续发送。";
        }
        catch (Exception e)
        {
            if (reply != null) reply.Text = partial.Length > 0 ? partial + "\n（连接中断）" : "没连上模型，检查设置后再试试吧。";
            SavePartial(partial); status.Text = e is System.Net.Http.HttpRequestException ? "连接失败，请检查网络和 API 地址。" : e.Message;
        }
        finally { sending = false; pet.Busy = false; send.Content = "发送"; clear.IsEnabled = true; cancellation?.Dispose(); cancellation = null; }
    }
    bool RunCommand(string text)
    {
        if (sending) { status.Text = "先停止当前回复，再执行指令。"; return false; }
        if (!PetCommands.TryParse(text, out _)) return false;
        try
        {
            pet.TryExecuteCommand(text, out string reply);
            var user = new Message("user", text); var response = new Message("assistant", reply);
            store.Add(user); store.Add(response); history.Add(user); history.Add(response);
            AddBubble("user", text); AddBubble("assistant", reply); scroll.ScrollToEnd(); status.Text = "指令已执行";
        }
        catch (Exception e) { status.Text = "指令记录未保存：" + e.Message; }
        return true;
    }
    void SavePartial(string text)
    {
        if (text.Length == 0) return;
        try { var message = new Message("assistant", text + "\n（回复未完成）"); store.Add(message); history.Add(message); }
        catch (Exception) { status.Text = "本次回复没有保存成功，请检查本机磁盘空间。"; }
    }
    void Clear()
    {
        if (sending || MessageBox.Show(this, "清空这台电脑上的全部聊天记录？", "清空记录", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { store.Clear(); history.Clear(); messages.Children.Clear(); AddBubble("assistant", "重新开始聊吧，我在呢。 "); }
        catch (Exception e) { status.Text = e.Message; }
    }
    public void Stop() => cancellation?.Cancel();
}
