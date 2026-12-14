using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Dafeiyu;

public sealed class HatWindow : Window
{
    readonly PetWindow pet;
    readonly Image image;
    public readonly FallingProp Physics = new();
    bool held;
    Point pressed, start, lastPointer;
    DateTime lastMove;
    double vx, vy;
    public bool Held => held;
    public HatWindow(PetWindow pet, System.Windows.Media.Imaging.BitmapSource source)
    {
        this.pet = pet; Title = "大肥鱼的盆"; Width = 210; Height = 120;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = pet.Settings.Topmost;
        image = new Image { Source = source, Width = 160, Height = 64, Stretch = Stretch.Fill, Margin = new Thickness(10), RenderTransformOrigin = new Point(.5, .7), Cursor = Cursors.Hand };
        Content = image;
        image.MouseLeftButtonDown += (_, e) => { BeginHold(PointToScreen(e.GetPosition(this))); image.CaptureMouse(); e.Handled = true; };
        image.MouseMove += (_, e) => { if (held) Follow(PointToScreen(e.GetPosition(this))); };
        image.MouseLeftButtonUp += (_, e) => { if (held) { held = false; image.ReleaseMouseCapture(); ReleaseProp(); } e.Handled = true; };
        image.LostMouseCapture += (_, _) => { if (held) { held = false; ReleaseProp(); } };
        var menu = new ContextMenu(); var item = new MenuItem { Header = "戴回头顶" }; item.Click += (_, _) => pet.WearHat(); menu.Items.Add(item); image.ContextMenu = menu;
    }
    public void BeginHold(Point pointer)
    {
        held = true; pressed = lastPointer = pointer; start = new Point(Left, Top); lastMove = DateTime.UtcNow; vx = vy = 0;
    }
    public void Fit(double width, double height) { Width = width + 20; Height = height + 20; image.Width = width; image.Height = height; }
    public void Follow(Point pointer)
    {
        if (!held) return;
        var dpi = VisualTreeHelper.GetDpi(this); var delta = pointer - pressed;
        Left = start.X + delta.X / dpi.DpiScaleX; Top = start.Y + delta.Y / dpi.DpiScaleY;
        double dt = Math.Max(.008, (DateTime.UtcNow - lastMove).TotalSeconds);
        vx = (pointer.X - lastPointer.X) / dpi.DpiScaleX / dt; vy = (pointer.Y - lastPointer.Y) / dpi.DpiScaleY / dt;
        lastPointer = pointer; lastMove = DateTime.UtcNow;
        Physics.X = Left; Physics.Y = Top; image.RenderTransform = new RotateTransform(Math.Clamp(vx * .02, -12, 12));
    }
    public void EndHold() { if (!held) return; held = false; ReleaseProp(); }
    public void CancelHold() { held = false; image.ReleaseMouseCapture(); }
    void ReleaseProp()
    {
        if (pet.CanAttachHat(this)) { pet.WearHat(); return; }
        Physics.X = Left; Physics.Y = Top; Physics.Release(vx * .4, vy * .4);
    }
    public void ReleaseAt(double x, double y)
    {
        held = false; Left = Physics.X = x; Top = Physics.Y = y; Physics.Release(0, 0);
    }
    public void Step(double dt)
    {
        if (held || !IsVisible) return;
        var area = SystemParameters.WorkArea;
        Physics.Step(dt, area.Left, Math.Max(area.Left, area.Right - Width), area.Bottom - Height);
        Left = Physics.X; Top = Physics.Y; image.RenderTransform = new RotateTransform(Physics.Angle);
    }
}
