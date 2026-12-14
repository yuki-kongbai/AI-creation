using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Dafeiyu;

public sealed class PetWindow : Window
{
    const double HeaderHeight = 76;
    readonly Store store;
    public Settings Settings { get; private set; }
    public PetMotion Motion { get; } = new();
    public PetRigView Rig { get; }
    internal HatWindow? DetachedHat => hat;
    readonly TextBlock bubbleText = Ui.Text("", 13);
    readonly Border bubble;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    readonly DispatcherTimer singleClick = new() { Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime() + 40) };
    readonly System.Windows.Forms.NotifyIcon tray;
    readonly Random random = new();
    ChatWindow? chat;
    SettingsWindow? settingsWindow;
    HatWindow? hat;
    DateTime bubbleUntil = DateTime.MinValue, lastTick = DateTime.UtcNow;
    int lastLine = -1;
    internal bool BubbleVisible => bubble.Visibility == Visibility.Visible;
    internal bool ChatVisible => chat?.IsVisible == true;
    internal string BubbleText => bubbleText.Text;
    public double DisplayScale { get; private set; } = 1;
    DateTime nextStroke;
    PetPart pressedPart;
    bool moved, bodyHeld, falling, disposed;
    Point pressed, lastPointer, windowStart;
    double fallVelocity, dragTilt;
    public bool Busy { get; set; }
    public PetWindow(Store store)
    {
        this.store = store; Settings = store.LoadSettings();
        Title = "大肥鱼"; Width = 280; Height = HeaderHeight + PetRigView.RigHeight;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true;
        ShowInTaskbar = false; ShowActivated = false; Topmost = Settings.Topmost; Ui.Window(this); Background = Brushes.Transparent;
        Rig = new PetRigView(Motion);
        SetScale(Settings.PetScale);
        var root = new Grid(); root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(HeaderHeight) }); root.RowDefinitions.Add(new RowDefinition());
        bubbleText.Margin = new Thickness(0);
        bubble = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(180, 209, 240)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(8, 0, 8, 6), VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Hidden, Child = bubbleText };
        root.Children.Add(bubble); root.Children.Add(Rig); Grid.SetRow(Rig, 1);
        Content = root;
        singleClick.Tick += (_, _) => { singleClick.Stop(); SayClickLine(); };
        Rig.MouseLeftButtonDown += Press; Rig.MouseMove += Move; Rig.MouseLeftButtonUp += Release;
        Rig.LostMouseCapture += (_, _) => { if (pressedPart != PetPart.None) FinishGesture(); };
        var menu = new ContextMenu(); AddMenu(menu, "和大肥鱼聊天", OpenChat);
        foreach (var (title, command) in new[] { ("过来", PetInstruction.ComeHere), ("坐下", PetInstruction.Sit), ("站起来", PetInstruction.Stand), ("别动", PetInstruction.Stay), ("自由活动", PetInstruction.Roam), ("戴好盆", PetInstruction.WearHat) })
            AddMenu(menu, title, () => Execute(command));
        menu.Items.Add(new Separator()); AddMenu(menu, "设置", OpenSettings); AddMenu(menu, "使用说明", OpenManual); AddMenu(menu, "隐藏", HidePet); AddMenu(menu, "退出", Exit); Rig.ContextMenu = menu;
        tray = new System.Windows.Forms.NotifyIcon { Text = "大肥鱼", Icon = new System.Drawing.Icon(Path.Combine(AppContext.BaseDirectory, "assets", "pet.ico")), Visible = true };
        var trayMenu = new System.Windows.Forms.ContextMenuStrip();
        trayMenu.Items.Add("显示 / 隐藏", null, (_, _) => Dispatcher.Invoke(() => { if (IsVisible) HidePet(); else ShowPet(); }));
        trayMenu.Items.Add("聊天", null, (_, _) => Dispatcher.Invoke(OpenChat));
        trayMenu.Items.Add("戴好盆", null, (_, _) => Dispatcher.Invoke(WearHat));
        trayMenu.Items.Add("设置", null, (_, _) => Dispatcher.Invoke(OpenSettings)); trayMenu.Items.Add("退出", null, (_, _) => Dispatcher.Invoke(Exit));
        trayMenu.Items.Insert(3, new System.Windows.Forms.ToolStripMenuItem("使用说明", null, (_, _) => Dispatcher.Invoke(OpenManual)));
        tray.ContextMenuStrip = trayMenu; tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowPet);
        Loaded += (_, _) => { Place(); lastTick = DateTime.UtcNow; timer.Tick += Tick; timer.Start(); };
    }
    static void AddMenu(ContextMenu menu, string title, Action callback)
    { var item = new MenuItem { Header = title }; item.Click += (_, _) => callback(); menu.Items.Add(item); }
    void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = double.IsFinite(Settings.X) && Settings.X >= area.Left ? Settings.X : area.Right - Width - 60;
        Top = area.Bottom - Height; Clamp();
    }
    void Clamp()
    {
        var area = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }
    public static Point CursorPosition()
    { GetCursorPos(out var point); return new Point(point.X, point.Y); }
    public Point ToDesktopDip(Point screen)
    {
        Point relative = PointFromScreen(screen); return new Point(Left + relative.X, Top + relative.Y);
    }
    void Press(object sender, MouseButtonEventArgs e)
    {
        singleClick.Stop();
        if (e.ClickCount == 2) { FinishGesture(); OpenChat(); e.Handled = true; return; }
        pressedPart = Rig.PartAt(e.GetPosition(Rig)); if (pressedPart == PetPart.None) return;
        pressed = lastPointer = CursorPosition(); windowStart = new Point(Left, Top); moved = false;
        Rig.CaptureMouse(); e.Handled = true;
    }
    void Move(object sender, MouseEventArgs e)
    {
        if (pressedPart == PetPart.None) return;
        Point now = CursorPosition(); var delta = now - pressed; var dpi = VisualTreeHelper.GetDpi(this);
        if (delta.Length > 5) moved = true;
        if (pressedPart == PetPart.Hat && moved)
        {
            if (Rig.HatAttached) { DetachHat(); hat!.BeginHold(pressed); }
            hat!.Follow(now);
        }
        else if (pressedPart == PetPart.Head && !Rig.HatAttached)
        {
            if ((now - lastPointer).Length > 2)
            {
                Rig.Petting = true; Rig.Pleased();
                if (DateTime.UtcNow >= nextStroke) { Motion.Touch(.12); nextStroke = DateTime.UtcNow.AddMilliseconds(130); }
            }
        }
        else if (pressedPart == PetPart.Body && moved)
        {
            bodyHeld = Rig.Held = true; falling = false; fallVelocity = 0;
            Left = windowStart.X + delta.X / dpi.DpiScaleX; Top = windowStart.Y + delta.Y / dpi.DpiScaleY;
            Clamp(); dragTilt = Math.Clamp((now.X - lastPointer.X) * .6, -10, 10);
        }
        lastPointer = now;
    }
    void Release(object sender, MouseButtonEventArgs e)
    { if (pressedPart == PetPart.None) return; FinishGesture(); e.Handled = true; }
    void FinishGesture()
    {
        var part = pressedPart; pressedPart = PetPart.None;
        Rig.ReleaseMouseCapture();
        if (part == PetPart.Hat && !Rig.HatAttached) hat?.EndHold();
        else if (bodyHeld)
        {
            bodyHeld = Rig.Held = false; falling = true; fallVelocity = 0; dragTilt = 0;
        }
        else if (part != PetPart.None)
        {
            Motion.Touch(part == PetPart.Body ? .8 : .55);
            if (part == PetPart.Head || part == PetPart.Cheek) Rig.Pleased();
            if (!moved) singleClick.Start();
        }
        Rig.Petting = false;
    }
    public void DetachHat()
    {
        if (!Rig.HatAttached) return;
        Rig.HatAttached = false;
        hat ??= new HatWindow(this, Rig.HatImage);
        hat.Topmost = Settings.Topmost;
        var bounds = Rig.HatBounds;
        hat.Fit(bounds.Width * DisplayScale, bounds.Height * DisplayScale);
        var origin = Rig.TranslatePoint(bounds.TopLeft, this);
        hat.ReleaseAt(Left + origin.X - 10, Top + origin.Y - 10); hat.Show(); Rig.Pleased(); Rig.InvalidateVisual();
    }
    public bool CanAttachHat(HatWindow candidate)
    {
        var bounds = Rig.HatBounds;
        var anchor = Rig.TranslatePoint(new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2), this);
        var center = new Point(candidate.Left + candidate.Width / 2, candidate.Top + candidate.Height / 2);
        return (center - new Point(Left + anchor.X, Top + anchor.Y)).Length < 72;
    }
    public void WearHat()
    {
        Rig.HatAttached = true; hat?.CancelHold(); hat?.Hide();
        Motion.Pot.Impulse(20); Motion.Touch(.2); Rig.Pleased(); Rig.InvalidateVisual();
    }
    public bool TryExecuteCommand(string text, out string reply)
    {
        reply = ""; if (!PetCommands.TryParse(text, out var command)) return false;
        reply = Execute(command); return true;
    }
    public string Execute(PetInstruction command)
    {
        var target = ToDesktopDip(CursorPosition());
        Motion.Command(command, target.X - Width / 2);
        if (command == PetInstruction.WearHat) WearHat();
        string reply = command switch
        {
            PetInstruction.ComeHere => "来啦，小短腿正在往你那边走。",
            PetInstruction.Sit => "坐好啦，陪你歇一会儿。",
            PetInstruction.Stand => "站起来啦，锅也稳稳的……嗯，先看看锅在不在。",
            PetInstruction.Stay => "收到，乖乖待在这里。",
            PetInstruction.Roam => "那我去溜达两小步，嘿嘿。",
            _ => "盆戴好啦。"
        };
        Say(reply); return reply;
    }
    void Tick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow; double dt = Math.Clamp((now - lastTick).TotalSeconds, 0, .05); lastTick = now;
        bubble.Visibility = now < bubbleUntil ? Visibility.Visible : Visibility.Hidden;
        if (!IsVisible) return;
        var area = SystemParameters.WorkArea;
        bool uiPause = chat?.IsVisible == true || settingsWindow?.IsVisible == true || Busy || pressedPart != PetPart.None || singleClick.IsEnabled || now < bubbleUntil;
        Left = Motion.Step(dt, Left, area.Left, Math.Max(area.Left, area.Right - Width), uiPause, bodyHeld, falling, dragTilt, Rig.Petting, pressedPart != PetPart.None || singleClick.IsEnabled);
        if (falling)
        {
            fallVelocity += 950 * dt; Top += fallVelocity * dt;
            if (Top >= area.Bottom - Height) { Top = area.Bottom - Height; falling = false; fallVelocity = 0; Motion.Land(); }
        }
        else if (!bodyHeld && Top > area.Bottom - Height) Top = area.Bottom - Height;
        Rig.Speaking = Busy; Rig.Step(dt); hat?.Step(dt);
    }
    public void Say(string text) { bubbleText.Text = text; bubbleUntil = DateTime.UtcNow.AddSeconds(5); bubble.Visibility = Visibility.Visible; }
    void SayClickLine()
    {
        int index;
        do { index = random.Next(ClickLines.All.Length); } while (index == lastLine && ClickLines.All.Length > 1);
        lastLine = index; Say(ClickLines.All[index]);
    }
    public void OpenChat()
    {
        singleClick.Stop(); bubbleUntil = DateTime.MinValue; bubble.Visibility = Visibility.Hidden;
        ShowPet();
        if (chat == null) { chat = new ChatWindow(this, store); chat.Closed += (_, _) => chat = null; }
        chat.Topmost = Settings.Topmost; chat.Show(); chat.Activate();
    }
    public void OpenSettings()
    {
        if (settingsWindow == null) { settingsWindow = new SettingsWindow(this); settingsWindow.Closed += (_, _) => settingsWindow = null; }
        settingsWindow.Topmost = Settings.Topmost; settingsWindow.Show(); settingsWindow.Activate();
    }
    public void OpenManual() { OpenSettings(); settingsWindow!.ShowManual(); }
    public void ApplySettings(Settings settings)
    {
        store.SaveSettings(settings); Settings = settings; Topmost = settings.Topmost;
        SetScale(settings.PetScale);
        if (chat != null) chat.Topmost = settings.Topmost;
        if (settingsWindow != null) settingsWindow.Topmost = settings.Topmost;
        if (hat != null) hat.Topmost = settings.Topmost;
        if (!settings.Proactive) bubbleUntil = DateTime.MinValue;
    }
    public void SetScale(double scale)
    {
        DisplayScale = double.IsFinite(scale) ? Math.Clamp(scale, .5, 2) : 1;
        double bottom = double.IsFinite(Top) ? Top + Height : double.NaN;
        Rig.LayoutTransform = new ScaleTransform(DisplayScale, DisplayScale);
        Width = Math.Max(180, 280 * DisplayScale); Height = HeaderHeight + PetRigView.RigHeight * DisplayScale;
        if (double.IsFinite(bottom)) { Top = bottom - Height; Clamp(); }
        if (hat != null && !Rig.HatAttached)
        {
            double hatBottom = hat.Top + hat.Height; var rect = Rig.HatBounds;
            hat.Fit(rect.Width * DisplayScale, rect.Height * DisplayScale); hat.ReleaseAt(hat.Left, hatBottom - hat.Height);
        }
    }
    void ShowPet() { Clamp(); Show(); if (!Rig.HatAttached) hat?.Show(); }
    void HidePet() { FinishGesture(); singleClick.Stop(); bubbleUntil = DateTime.MinValue; Hide(); hat?.Hide(); chat?.Hide(); }
    void SavePosition() { Settings.X = Left; Settings.Y = Top; store.SaveSettings(Settings); }
    void Exit() { Cleanup(); Application.Current.Shutdown(); }
    public void Cleanup()
    {
        if (disposed) return; disposed = true;
        timer.Stop(); singleClick.Stop(); chat?.Stop(); hat?.Close(); tray.Visible = false; var icon = tray.Icon; tray.Dispose(); icon?.Dispose(); SavePosition();
    }
    protected override void OnClosing(CancelEventArgs e) { Cleanup(); base.OnClosing(e); }
    public void CapturePreview()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "screenshots"); Directory.CreateDirectory(dir);
        Capture(this, Path.Combine(dir, "pet.png")); if (chat != null) Capture(chat, Path.Combine(dir, "chat.png"));
        OpenSettings(); settingsWindow!.UpdateLayout(); Capture(settingsWindow, Path.Combine(dir, "settings.png"));
        settingsWindow.ShowManual(); settingsWindow.UpdateLayout(); Capture(settingsWindow, Path.Combine(dir, "manual.png"));
        settingsWindow.ShowDesktop(); settingsWindow.UpdateLayout(); Capture(settingsWindow, Path.Combine(dir, "desktop-settings.png"));
        bool attached = Rig.HatAttached;
        Rig.HatAttached = false; Rig.InvalidateVisual(); Rig.Export(Path.Combine(dir, "no-hat.png"));
        Rig.HatAttached = attached; Rig.InvalidateVisual(); Rig.Export(Path.Combine(dir, "rig.png"));
    }
    internal static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap)); using var stream = File.Create(path); png.Save(stream);
    }
    [StructLayout(LayoutKind.Sequential)] struct ScreenPoint { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out ScreenPoint point);
    [DllImport("user32.dll")] static extern uint GetDoubleClickTime();
}
