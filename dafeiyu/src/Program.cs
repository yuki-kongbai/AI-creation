using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Dafeiyu;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Any(x => x is "--smoke" or "--ui-test" or "--interaction-test")) Environment.SetEnvironmentVariable("DAFEIYU_TEST_MODE", "1");
        if (args.Contains("--self-test")) return SelfTest.Run();
        if (args.Contains("--art-review")) return ArtworkReview.Run(args[Array.IndexOf(args, "--art-review") + 1]);
        if (args.Contains("--export-assets")) { SpriteAtlas.Export(args[Array.IndexOf(args, "--export-assets") + 1]); return 0; }
        string mutexName = Environment.GetEnvironmentVariable("DAFEIYU_TEST_MODE") == "1" ? "Local\\Dafeiyu.DesktopPet.Tests" : "Local\\Dafeiyu.DesktopPet";
        using var single = new Mutex(true, mutexName, out bool first);
        if (!first) { MessageBox.Show("大肥鱼已经在运行啦，可以在系统托盘找到我。", "大肥鱼"); return 0; }
        try
        {
            using var store = new Store();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.Add(typeof(Button), Ui.ButtonStyle());
            var pet = new PetWindow(store);
            app.Exit += (_, _) => pet.Cleanup();
            pet.Show();
            if (args.Contains("--interaction-test"))
                app.Dispatcher.BeginInvoke(new Action(async () => { int result = await InteractionTest.Run(pet); app.Shutdown(result); }));
            if (args.Contains("--ui-test")) pet.OpenChat();
            if (args.Contains("--smoke") || args.Contains("--ui-test"))
            {
                bool uiTest = args.Contains("--ui-test"); DateTime deadline = DateTime.UtcNow.AddSeconds(90);
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(uiTest ? 250 : 2000) };
                timer.Tick += (_, _) =>
                {
                    if (uiTest && DateTime.UtcNow < deadline && !File.Exists(Path.Combine(Store.DefaultDirectory, "test-complete.signal"))) return;
                    timer.Stop(); pet.OpenChat(); pet.CapturePreview(); app.Shutdown();
                };
                timer.Start();
            }
            return app.Run();
        }
        catch (Exception e)
        {
            Directory.CreateDirectory(Store.DefaultDirectory);
            File.WriteAllText(Path.Combine(Store.DefaultDirectory, "last-error.txt"), e.ToString());
            MessageBox.Show("大肥鱼启动失败：" + e.Message, "大肥鱼"); return 1;
        }
    }
}

static class Ui
{
    public static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(32, 55, 82));
    public static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(99, 119, 142));
    public static readonly Brush Blue = new SolidColorBrush(Color.FromRgb(47, 112, 196));
    public static readonly Brush Paper = new SolidColorBrush(Color.FromRgb(242, 247, 254));
    public static readonly Brush PaleBlue = new SolidColorBrush(Color.FromRgb(228, 239, 253));
    public static readonly Brush Line = new SolidColorBrush(Color.FromRgb(202, 220, 242));
    public static Style ButtonStyle()
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(14, 8, 14, 8)));
        style.Setters.Add(new Setter(Control.FontSizeProperty, 14d));
        style.Setters.Add(new Setter(Control.FontFamilyProperty, new FontFamily("Microsoft YaHei UI")));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.White));
        style.Setters.Add(new Setter(Control.ForegroundProperty, Blue));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Line));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.CursorProperty, System.Windows.Input.Cursors.Hand));
        style.Setters.Add(new Setter(Control.TemplateProperty, System.Windows.Markup.XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
              <Border x:Name="Border" CornerRadius="6" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" Padding="{TemplateBinding Padding}">
                <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Border" Property="BorderBrush" Value="#689AD7"/></Trigger>
                <Trigger Property="IsPressed" Value="True"><Setter TargetName="Border" Property="Opacity" Value="0.8"/></Trigger>
                <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Border" Property="Opacity" Value="0.5"/></Trigger>
                <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Border" Property="BorderBrush" Value="#2F70C4"/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """)));
        return style;
    }
    public static Button Button(string text, Action action)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        button.Click += (_, _) => action(); return button;
    }
    public static TextBlock Text(string text, double size = 14, Brush? color = null) => new()
    { Text = text, FontSize = size, Foreground = color ?? Ink, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
    public static void Window(Window window)
    {
        window.FontFamily = new FontFamily("Microsoft YaHei UI"); window.FontSize = 14;
        window.Foreground = Ink; window.Background = Paper; window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }
}
