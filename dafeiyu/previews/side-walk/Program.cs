using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Dafeiyu.WalkReview;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        string project = Path.GetFullPath(args[0]);
        var scene = new WalkScene(project);
        if (args.Length > 1 && args[1] == "--render")
        {
            string output = Path.Combine(project, "assets", "revision-preview", "side-walk", "render"); Directory.CreateDirectory(output);
            for (int i = 0; i < 160; i++)
            {
                scene.Time = i / 25d; scene.Export(Path.Combine(output, $"frame-{i:0000}.png"));
            }
            return 0;
        }
        var app = new Application(); var window = new Window { Title = "大肥鱼 · 侧面步态预览", Width = 680, Height = 730, Background = Brushes.White, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        var root = new DockPanel(); var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16) };
        var pause = new Button { Content = "暂停", Padding = new Thickness(14, 6, 14, 6) }; bool paused = false;
        pause.Click += (_, _) => { paused = !paused; pause.Content = paused ? "继续" : "暂停"; };
        controls.Children.Add(pause); controls.Children.Add(new TextBlock { Text = "   上：戴盆  下：摘盆    小步前进 → 停稳 → 转身", VerticalAlignment = VerticalAlignment.Center, FontFamily = new FontFamily("Microsoft YaHei UI"), FontSize = 13 });
        DockPanel.SetDock(controls, Dock.Top); root.Children.Add(controls); root.Children.Add(new Viewbox { Child = scene, Stretch = Stretch.Uniform }); window.Content = root;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) }; var last = DateTime.UtcNow;
        timer.Tick += (_, _) => { var now = DateTime.UtcNow; if (!paused) scene.Time = (scene.Time + Math.Min(.05, (now - last).TotalSeconds)) % 6.4; last = now; scene.InvalidateVisual(); };
        timer.Start(); return app.Run(window);
    }
}

sealed class WalkScene : FrameworkElement
{
    public double Time { get; set; }
    const int CanvasWidth = 640, CanvasHeight = 610;
    readonly BitmapSource[] parts = new BitmapSource[9];
    readonly BitmapSource frontWithoutHat;
    static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(49, 60, 79));
    public WalkScene(string project)
    {
        Width = CanvasWidth; Height = CanvasHeight;
        var atlas = ChromaKey(Path.Combine(project, "assets", "revision-preview", "side-walk", "parts-green.png"));
        // The generated parts use loose spacing, so retain explicit asset bounds
        // rather than slicing a face or hem at assumed equal row boundaries.
        Int32Rect[] regions = {
            new(35, 40, 355, 420), new(442, 25, 350, 439), new(861, 132, 371, 330),
            new(125, 548, 174, 205), new(535, 548, 160, 205), new(971, 612, 155, 132),
            new(142, 974, 152, 102), new(440, 906, 367, 257), new(837, 936, 409, 182)
        };
        for (int i = 0; i < parts.Length; i++) parts[i] = Trim(new CroppedBitmap(atlas, regions[i]));
        var turnaround = ChromaKey(Path.Combine(project, "assets", "revision-preview", "turnaround.png"), white: true);
        frontWithoutHat = Trim(new CroppedBitmap(turnaround, new Int32Rect(5, 100, 586, 660)));
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, CanvasWidth, CanvasHeight));
        Label(dc, "戴盆 · 侧面行走", new Point(20, 12), 14, Ink);
        Label(dc, "摘盆 · 侧面行走", new Point(20, 315), 14, Ink);
        double t = Time % 6.4;
        bool movingRight = t < 2.8, movingLeft = t >= 3.2 && t < 6;
        bool resting = !movingRight && !movingLeft;
        double progress = t < 3.2 ? Math.Min(t, 2.8) : Math.Max(0, 6 - t);
        double rootX = 85 + progress * 56;
        double travelledTime = Math.Min(t, 2.8) + Math.Clamp(t - 3.2, 0, 2.8);
        double phase = travelledTime / .8;
        int direction = t < 3.2 ? 1 : -1;
        Ground(dc, 296); Ground(dc, 599);
        RenderPet(dc, rootX, 42, phase, direction, true, resting);
        RenderPet(dc, rootX, 345, phase, direction, false, resting);
    }
    void RenderPet(DrawingContext dc, double rootX, double rootY, double cycles, int direction, bool hat, bool resting)
    {
        dc.PushTransform(new TranslateTransform(rootX, rootY));
        if (resting)
        {
            // Reuse exactly the same body for both states. The basin is fitted
            // independently and occludes the headband instead of floating on it.
            var front = frontWithoutHat;
            double height = 251, width = height * front.PixelWidth / front.PixelHeight;
            if (hat) dc.PushClip(new RectangleGeometry(new Rect(0, 96, 320, 200)));
            dc.DrawImage(front, new Rect(153 - width / 2, 253 - height, width, height));
            if (hat)
            {
                dc.Pop();
                dc.DrawImage(parts[8], new Rect(60, 34, 160, 64));
            }
            dc.Pop(); return;
        }
        dc.PushTransform(new ScaleTransform(direction, 1, 153, 0));
        double phase = cycles * Math.PI * 2, bob = -Math.Pow(Math.Sin(phase), 2) * 1.6;
        var near = Foot(cycles); var far = Foot(cycles + .5);
        // Plant the support foot against world motion: travel and stance distance
        // use the same speed, so the sole stays still instead of skating.
        dc.PushOpacity(.78); Shoe(dc, 6, far, 163, 253, 26, 18); dc.Pop();
        dc.PushTransform(new TranslateTransform(0, bob));
        Layer(dc, 7, new Rect(23, 176, 133, 65), Math.Sin(phase - .65) * 2.6, new Point(150, 195));
        Layer(dc, 1, new Rect(75, 54, 126, 175), Math.Sin(phase - .42) * 1.2, new Point(165, 78));
        dc.PushOpacity(.8); Layer(dc, 4, new Rect(173, 140, 31, 48), Math.Sin(phase) * -4, new Point(184, 141)); dc.Pop();
        Layer(dc, 2, new Rect(104, 126, 126, 113), Math.Sin(phase) * .45, new Point(171, 135));
        Layer(dc, 3, new Rect(160, 140, 34, 53), Math.Sin(phase) * 5, new Point(173, 142));
        double headAngle = Math.Sin(phase - .1) * .5;
        dc.PushTransform(new RotateTransform(headAngle, 171, 139));
        if (hat) dc.PushClip(new RectangleGeometry(new Rect(0, 88, 320, 200)));
        dc.DrawImage(parts[0], new Rect(101, 13, 130, 132));
        if (hat)
        {
            dc.Pop();
            // The rim overlaps the hair by two pixels, and shares its parent
            // transform, so no seam opens while the head follows the gait.
            dc.DrawImage(parts[8], new Rect(95, 32, 143, 58));
        }
        dc.Pop();
        dc.Pop();
        Shoe(dc, 5, near, 176, 253, 28, 20);
        dc.Pop(); dc.Pop();
    }
    static (double X, double Y, double Angle) Foot(double cycles)
    {
        double u = cycles - Math.Floor(cycles), stanceDistance = 56 * .8 / 2;
        if (u < .5) return (stanceDistance * (.5 - 2 * u), 0, 0);
        double f = (u - .5) * 2, eased = f * f * (3 - 2 * f);
        return (stanceDistance * (eased - .5), -Math.Sin(f * Math.PI) * 5.5, Math.Sin(f * Math.PI * 2) * 4);
    }
    void Shoe(DrawingContext dc, int index, (double X, double Y, double Angle) foot, double x, double floor, double width, double height)
    {
        var rect = new Rect(x + foot.X - width / 2, floor + foot.Y - height, width, height);
        Layer(dc, index, rect, foot.Angle, new Point(x + foot.X, floor + foot.Y));
    }
    void Layer(DrawingContext dc, int index, Rect rect, double angle, Point pivot)
    { dc.PushTransform(new RotateTransform(angle, pivot.X, pivot.Y)); dc.DrawImage(parts[index], rect); dc.Pop(); }
    static void Ground(DrawingContext dc, double y)
    {
        var brush = new SolidColorBrush(Color.FromRgb(224, 228, 234));
        dc.DrawLine(new Pen(brush, 1), new Point(24, y), new Point(616, y));
        for (int x = 40; x < 616; x += 40) dc.DrawLine(new Pen(brush, 1), new Point(x, y), new Point(x, y + 4));
    }
    static void Label(DrawingContext dc, string text, Point point, double size, Brush brush) => dc.DrawText(new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, new Typeface("Microsoft YaHei UI"), size, brush, 1), point);
    public void Export(string path)
    {
        InvalidateVisual(); Measure(new Size(CanvasWidth, CanvasHeight)); Arrange(new Rect(0, 0, CanvasWidth, CanvasHeight)); UpdateLayout();
        var bitmap = new RenderTargetBitmap(CanvasWidth, CanvasHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(this);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using var output = File.Create(path); encoder.Save(output);
    }
    static BitmapSource ChromaKey(string path, bool white = false)
    {
        var source = new FormatConvertedBitmap(new BitmapImage(new Uri(path)), PixelFormats.Bgra32, null, 0);
        int stride = source.PixelWidth * 4; var pixels = new byte[stride * source.PixelHeight]; source.CopyPixels(pixels, stride, 0);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            if (white) { if (r > 247 && b > 247 && g > 247) pixels[i + 3] = 0; continue; }
            int excess = g - Math.Max(r, b); if (excess <= 12) continue;
            pixels[i + 3] = (byte)(255 * Math.Clamp(1d - (excess - 12) / 100d, 0, 1)); pixels[i + 1] = (byte)Math.Min(g, Math.Max(r, b));
        }
        var image = BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride); image.Freeze(); return image;
    }
    static BitmapSource Trim(BitmapSource image)
    {
        int w = image.PixelWidth, h = image.PixelHeight, stride = w * 4; var pixels = new byte[stride * h]; image.CopyPixels(pixels, stride, 0);
        int left = w, top = h, right = 0, bottom = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (pixels[y * stride + x * 4 + 3] > 120) { left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
        var result = new CroppedBitmap(image, new Int32Rect(left, top, right - left + 1, bottom - top + 1)); result.Freeze(); return result;
    }
}
