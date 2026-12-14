using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dafeiyu;

static class ArtworkReview
{
    public static int Run(string output)
    {
        Directory.CreateDirectory(output);
        var motion = new PetMotion(); motion.Command(PetInstruction.Stay);
        var rig = new PetRigView(motion);
        foreach (bool hat in new[] { false, true })
        {
            rig.HatAttached = hat;
            foreach (var (name, sit) in new[] { ("standing", 0d), ("crouch", .25), ("deep-crouch", .45), ("lowering", .65), ("seated", 1d) })
                for (int eye = 0; eye < 3; eye++)
                {
                    motion.Sit.Value = sit; rig.ReviewEyeFrame = eye; rig.InvalidateVisual();
                    rig.Export(Path.Combine(output, $"{(hat ? "hat" : "bare")}-{name}-eyes-{eye}.png"));
                    Save(Render(rig, 2), Path.Combine(output, $"{(hat ? "hat" : "bare")}-{name}-eyes-{eye}-200pct.png"));
                }
        }
        var standing = Load(Path.Combine(output, "bare-standing-eyes-0.png"));
        var bad = new DrawingVisual();
        using (var dc = bad.RenderOpen())
        {
            // Negative control reproduces the reported old sit implementation.
            dc.PushTransform(new ScaleTransform(1.04, .88, 130, 253));
            dc.DrawImage(standing, new Rect(0, 0, 260, 270)); dc.Pop();
        }
        var compressed = new RenderTargetBitmap(260, 270, 96, 96, PixelFormats.Pbgra32); compressed.Render(bad);
        Save(compressed, Path.Combine(output, "known-bad-compressed-standing.png"));
        string frames = Path.Combine(output, "frames"); Directory.CreateDirectory(frames);
        for (int i = 0; i < 160; i++)
        {
            double t = i / 25d;
            double sit = t < 1 ? 0 : t < 1.6 ? Ease((t - 1) / .6) : t < 3.6 ? 1 : t < 4.2 ? 1 - Ease((t - 3.6) / .6) : 0;
            double blinkPhase = t % 2;
            int eye = blinkPhase < .1 ? 1 : blinkPhase < .3 ? 2 : blinkPhase < .4 ? 1 : 0;
            motion.Sit.Value = sit; rig.ReviewEyeFrame = eye;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 600, 330));
                for (int column = 0; column < 2; column++)
                {
                    rig.HatAttached = column == 0; rig.InvalidateVisual();
                    var bitmap = Render(rig);
                    dc.DrawImage(bitmap, new Rect(20 + column * 300, 38, 260, 270));
                    dc.DrawText(new FormattedText(column == 0 ? "戴盆" : "摘盆", System.Globalization.CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, new Typeface("Microsoft YaHei UI"), 14, Brushes.SteelBlue, 1), new Point(20 + column * 300, 12));
                    dc.DrawLine(new Pen(Brushes.LightGray, 1), new Point(20 + column * 300, 292), new Point(280 + column * 300, 292));
                }
            }
            var frame = new RenderTargetBitmap(600, 330, 96, 96, PixelFormats.Pbgra32); frame.Render(visual); Save(frame, Path.Combine(frames, $"frame-{i:0000}.png"));
        }
        return 0;
    }
    static double Ease(double value) => value * value * (3 - 2 * value);
    static BitmapSource Render(PetRigView rig, int scale = 1)
    {
        rig.Measure(new Size(260, 270)); rig.Arrange(new Rect(0, 0, 260, 270)); rig.UpdateLayout();
        var content = new DrawingVisual(); using (var dc = content.RenderOpen()) dc.DrawDrawing(VisualTreeHelper.GetDrawing(rig));
        var image = new RenderTargetBitmap(260 * scale, 270 * scale, 96 * scale, 96 * scale, PixelFormats.Pbgra32); image.Render(content); return image;
    }
    static void Save(BitmapSource image, string path)
    { var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(image)); using var file = File.Create(path); png.Save(file); }
    static BitmapSource Load(string path)
    { var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.UriSource = new Uri(Path.GetFullPath(path)); image.EndInit(); return image; }
}
