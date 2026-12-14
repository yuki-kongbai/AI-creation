using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dafeiyu;

public enum PetPart { None, Hat, Head, Cheek, Body }

public sealed class PetRigView : FrameworkElement
{
    public const double RigWidth = 260, RigHeight = 270;
    readonly CharacterArtwork art;
    public PetMotion Motion { get; }
    public bool HatAttached { get; set; } = true;
    public bool Petting { get; set; }
    public bool Held { get; set; }
    public bool Speaking { get; set; }
    public double Time { get; private set; }
    double pleasedUntil;
    internal int? ReviewEyeFrame { get; set; }
    bool Side => !Held && !Petting && Motion.Mode != PetMode.Sitting && Motion.Sit.Value < .2 && Motion.WalkBlend > .2;
    public BitmapSource HatImage => art.Hat;
    public Rect HatBounds
    {
        get { var rect = Side ? CharacterArtwork.SideHat : art.FrontHat(Math.Clamp(Motion.Sit.Value, 0, 1)); rect.Offset(-23, 0); return rect; }
    }
    public PetRigView(PetMotion motion)
    {
        Motion = motion; Width = RigWidth; Height = RigHeight; Cursor = Cursors.Hand;
        AutomationProperties.SetAutomationId(this, "petRig");
        art = new CharacterArtwork(Path.Combine(AppContext.BaseDirectory, "assets", "art"));
    }
    public PetPart PartAt(Point point)
    {
        double headOffset = art.HeadOffset(Math.Clamp(Motion.Sit.Value, 0, 1));
        if (HatAttached && HatBounds.Contains(point)) return PetPart.Hat;
        if (new Rect(40, 3 + headOffset, 170, 105).Contains(point)) return PetPart.Head;
        if (new Rect(55, 108 + headOffset, 145, 43).Contains(point)) return PetPart.Cheek;
        if (new Rect(50, 151 + headOffset * .5, 170, 110 - headOffset * .5).Contains(point)) return PetPart.Body;
        return PetPart.None;
    }
    protected override HitTestResult? HitTestCore(PointHitTestParameters parameters) => PartAt(parameters.HitPoint) == PetPart.None ? null : new PointHitTestResult(this, parameters.HitPoint);
    protected override AutomationPeer OnCreateAutomationPeer() => new RigPeer(this);
    sealed class RigPeer(PetRigView view) : FrameworkElementAutomationPeer(view)
    {
        protected override string GetClassNameCore() => "PetRig";
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;
        protected override string GetNameCore() => "大肥鱼，" + (view.HatAttached ? "戴着盆，" : "没有戴盆，") + (view.Petting ? "正在摸头" : view.Held ? "被提起" : view.Motion.Mode switch { PetMode.Sitting => "坐下", PetMode.Stay => "站着不动", PetMode.Coming => "正在过来", _ => "自由活动" });
    }
    public void Step(double dt) { Time += dt; InvalidateVisual(); }
    public void Pleased() { pleasedUntil = Time + 1.2; InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double sit = Math.Clamp(Motion.Sit.Value, 0, 1);
        double squash = Math.Clamp(Motion.Squash.Value, -.07, .06);
        double breath = Math.Sin(Time * 2) * .004;
        dc.PushTransform(new ScaleTransform(1 - squash * .5, 1 + squash + breath, 130, 253));
        dc.PushTransform(new TranslateTransform(-23, 0));
        if (Side) art.DrawSide(dc, HatAttached, Motion.Phase, Motion.Direction, Math.Clamp(Motion.WalkBlend, 0, 1), Motion.Hair.Value);
        else
        {
            double tilt = Held ? Math.Clamp(Motion.Head.Value * .25 + Math.Sin(Time * 6), -4, 4) : Motion.Head.Value * .08;
            double blink = Time % 5.1;
            int eyeFrame = ReviewEyeFrame ?? (Petting || Time < pleasedUntil ? 2 : blink < .04 ? 1 : blink < .11 ? 2 : blink < .16 ? 1 : 0);
            art.DrawFront(dc, HatAttached, tilt, eyeFrame, sit);
        }
        dc.Pop(); dc.Pop();
    }
    public void Export(string path)
    {
        if (PresentationSource.FromVisual(this) == null)
        { Measure(new Size(RigWidth, RigHeight)); Arrange(new Rect(0, 0, RigWidth, RigHeight)); }
        UpdateLayout();
        var content = new DrawingVisual();
        using (var dc = content.RenderOpen()) dc.DrawDrawing(VisualTreeHelper.GetDrawing(this));
        var bitmap = new RenderTargetBitmap((int)RigWidth, (int)RigHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(content);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap)); using var file = File.Create(path); png.Save(file);
    }
}
