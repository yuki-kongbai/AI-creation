using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Dafeiyu;

public sealed class SettingsWindow : Window
{
    static string StartupKeyPath => Environment.GetEnvironmentVariable("DAFEIYU_TEST_MODE") == "1" ? @"Software\Dafeiyu\Tests\Run" : @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly PetWindow pet;
    readonly TextBox address = new(), model = new();
    readonly PasswordBox key = new();
    readonly CheckBox topmost = new() { Content = "始终置顶" }, autoStart = new() { Content = "登录 Windows 后自动启动" };
    readonly TextBlock status = Ui.Text("", 12, Ui.Muted);
    readonly TextBlock connection = Ui.Text("", 12, Ui.Muted);
    readonly TabControl tabs = new() { BorderBrush = Ui.Line, Background = System.Windows.Media.Brushes.White };
    readonly Slider size = new() { Minimum = 50, Maximum = 200, TickFrequency = 10, IsSnapToTickEnabled = false, SmallChange = 5, LargeChange = 10 };
    readonly Button test;
    CancellationTokenSource? testCancellation;
    public SettingsWindow(PetWindow pet)
    {
        this.pet = pet; Title = "大肥鱼 · 设置"; Width = 600; Height = Math.Min(740, SystemParameters.WorkArea.Height - 32); MinWidth = 500; MinHeight = Math.Min(620, Height); Ui.Window(this);
        System.Windows.Automation.AutomationProperties.SetAutomationId(address, "apiAddress");
        System.Windows.Automation.AutomationProperties.SetAutomationId(model, "modelName");
        System.Windows.Automation.AutomationProperties.SetAutomationId(key, "apiKey");
        System.Windows.Automation.AutomationProperties.SetAutomationId(connection, "connectionStatus");
        var root = new DockPanel { Margin = new Thickness(20) };
        var title = Ui.Text("设置", 22, Ui.Blue); title.Margin = new Thickness(2, 0, 0, 18); DockPanel.SetDock(title, Dock.Top); root.Children.Add(title);
        var footer = new StackPanel { Margin = new Thickness(0, 14, 0, 0) }; DockPanel.SetDock(footer, Dock.Bottom);
        footer.Children.Add(status);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var save = Ui.Button("保存设置", Save); save.Background = Ui.Blue; save.Foreground = System.Windows.Media.Brushes.White;
        buttons.Children.Add(save); buttons.Children.Add(Ui.Button("取消", Close)); footer.Children.Add(buttons); root.Children.Add(footer);
        var modelPanel = new StackPanel { Margin = new Thickness(22) };
        modelPanel.Children.Add(Ui.Text("接入你选择的模型服务", 16, Ui.Blue));
        modelPanel.Children.Add(Ui.Text("填写 API 地址、密钥和模型名称。第一次使用可先看“使用说明”。", 12, Ui.Muted));
        Field(modelPanel, "API 地址", address); address.Text = pet.Settings.BaseUrl;
        Field(modelPanel, "API 密钥", key);
        try { key.Password = pet.Settings.GetKey(); } catch (Exception) { status.Text = "原密钥无法读取，请重新填写。"; }
        Field(modelPanel, "模型名称", model); model.Text = pet.Settings.Model;
        var modelButtons = new WrapPanel();
        modelButtons.Children.Add(Ui.Button("填写 DeepSeek 示例", FillDeepSeek));
        test = Ui.Button("测试连接", () => _ = TestConnection()); modelButtons.Children.Add(test); modelPanel.Children.Add(modelButtons);
        connection.Margin = new Thickness(0, 12, 0, 10); modelPanel.Children.Add(connection);
        modelPanel.Children.Add(Ui.Text("测试会向当前填写的服务发送一条简短消息，不保存到聊天记录。密钥会在本机加密保存。", 12, Ui.Muted));
        tabs.Items.Add(Tab("模型连接", new ScrollViewer { Content = modelPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }));
        var desktop = new StackPanel { Margin = new Thickness(22) };
        desktop.Children.Add(Ui.Text("桌宠大小", 16, Ui.Blue));
        var sizeLabel = Ui.Text("100%", 14, Ui.Blue);
        size.Value = Math.Clamp(pet.Settings.PetScale * 100, 50, 200);
        sizeLabel.Text = $"{size.Value:0}%";
        System.Windows.Automation.AutomationProperties.SetAutomationId(size, "petSize");
        size.ValueChanged += (_, _) => { sizeLabel.Text = $"{size.Value:0}%"; pet.SetScale(size.Value / 100); };
        desktop.Children.Add(sizeLabel); desktop.Children.Add(size);
        desktop.Children.Add(Ui.Text("50%–200%，拖动即可预览。气泡字号保持不变。", 12, Ui.Muted));
        desktop.Children.Add(Ui.Button("恢复 100%", () => size.Value = 100));
        topmost.IsChecked = pet.Settings.Topmost;
        using (var run = Registry.CurrentUser.OpenSubKey(StartupKeyPath)) autoStart.IsChecked = run?.GetValue("Dafeiyu") != null;
        foreach (var box in new[] { topmost, autoStart }) { box.Margin = new Thickness(0, 8, 0, 16); desktop.Children.Add(box); }
        desktop.Children.Add(Ui.Text("平时安静陪伴，只显示桌宠。单击冒出台词，双击打开聊天。", 14));
        desktop.Children.Add(Ui.Text("摘盆、触摸、行为指令等详细用法见“使用说明”。", 12, Ui.Muted));
        tabs.Items.Add(Tab("桌宠设置", desktop));
        var manualTab = Tab("使用说明", ManualView.Create(FillDeepSeek)); System.Windows.Automation.AutomationProperties.SetAutomationId(manualTab, "manualTab"); tabs.Items.Add(manualTab);
        root.Children.Add(tabs); Content = root;
        Closed += (_, _) => { testCancellation?.Cancel(); pet.SetScale(pet.Settings.PetScale); };
    }
    static TabItem Tab(string title, UIElement content) => new() { Header = title, Content = content, Padding = new Thickness(14, 9, 14, 9), Foreground = Ui.Ink, FontSize = 14 };
    public void ShowManual() => tabs.SelectedIndex = 2;
    public void ShowDesktop() => tabs.SelectedIndex = 1;
    void FillDeepSeek()
    {
        address.Text = "https://api.deepseek.com"; model.Text = "deepseek-flash"; tabs.SelectedIndex = 0;
        connection.Text = "示例已填写，请粘贴你的 DeepSeek API 密钥，再测试连接。";
    }
    static void Field(StackPanel parent, string label, Control control)
    {
        parent.Children.Add(Ui.Text(label)); control.Padding = new Thickness(10, 8, 10, 8); control.Margin = new Thickness(0, 0, 0, 16); control.FontSize = 14; control.BorderBrush = Ui.Line; parent.Children.Add(control);
    }
    Settings Draft()
    {
        ChatClient.Endpoint(address.Text);
        var settings = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(pet.Settings))!;
        settings.BaseUrl = address.Text.Trim().TrimEnd('/'); settings.Model = model.Text.Trim(); settings.SetKey(key.Password.Trim());
        settings.Topmost = topmost.IsChecked == true; settings.Proactive = false; settings.AutoStart = autoStart.IsChecked == true;
        settings.PetScale = Math.Clamp(size.Value / 100, .5, 2);
        return settings;
    }
    async Task TestConnection()
    {
        if (testCancellation != null) return;
        try
        {
            var draft = Draft(); test.IsEnabled = false; connection.Text = "正在测试连接……";
            testCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            await new ChatClient().Reply(draft, new[] { new Message("user", "请只回复：连接成功。") }, _ => { }, testCancellation.Token);
            connection.Text = "连接成功，可以保存后聊天。";
        }
        catch (OperationCanceledException) { connection.Text = "测试已停止或请求超时，请检查网络和服务状态。"; }
        catch (Exception e) { connection.Text = e is System.Net.Http.HttpRequestException ? "连接失败，请检查 API 地址与网络。" : e.Message; }
        finally { test.IsEnabled = true; testCancellation?.Dispose(); testCancellation = null; }
    }
    void Save()
    {
        try
        {
            var settings = Draft(); string executable = Environment.ProcessPath ?? throw new IOException("无法确定程序位置。");
            if (!executable.EndsWith("Dafeiyu.exe", StringComparison.OrdinalIgnoreCase) && settings.AutoStart) throw new IOException("请使用安装后的程序设置开机启动。");
            using var run = Registry.CurrentUser.CreateSubKey(StartupKeyPath); var previous = run.GetValue("Dafeiyu");
            if (settings.AutoStart) run.SetValue("Dafeiyu", "\"" + executable + "\""); else run.DeleteValue("Dafeiyu", false);
            try { pet.ApplySettings(settings); }
            catch { if (previous != null) run.SetValue("Dafeiyu", previous); else run.DeleteValue("Dafeiyu", false); throw; }
            Close();
        }
        catch (Exception e) { status.Text = "未保存：" + e.Message; }
    }
}
