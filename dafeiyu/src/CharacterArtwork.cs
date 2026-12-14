using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dafeiyu;

public sealed class CharacterArtwork
{
    readonly BitmapSource[] parts = new BitmapSource[9];
    readonly PoseAtlas poses;
    public BitmapSource Hat => parts[8];
    public Rect FrontHat(double sitting) => poses.HatBounds(sitting);
    public double HeadOffset(double sitting) => poses.HeadTop(sitting) - poses.HeadTop(0);
    public static Rect SideHat => new(95, 32, 143, 58);
    public CharacterArtwork(string folder)
    {
        var atlas = SpriteAtlas.Load(Path.Combine(folder, "parts-green.png"));
        Int32Rect[] regions = {
            new(35, 40, 355, 420), new(442, 25, 350, 439), new(861, 132, 371, 330),
            new(125, 548, 174, 205), new(535, 548, 160, 205), new(971, 612, 155, 132),
            new(142, 974, 152, 102), new(440, 906, 367, 257), new(837, 936, 409, 182)
        };
        for (int i = 0; i < 9; i++) parts[i] = Trim(new CroppedBitmap(atlas, regions[i]));
        poses = new PoseAtlas(Path.Combine(folder, "poses-green.png"));
    }
    public void DrawFront(DrawingContext dc, bool hat, double tilt = 0, int eyeFrame = 0, double sitting = 0)
    {
        var hatBounds = poses.HatBounds(sitting);
        dc.PushTransform(new RotateTransform(tilt, 140, 253));
        if (hat) dc.PushClip(new RectangleGeometry(new Rect(0, hatBounds.Bottom - 2, 320, 280)));
        poses.Draw(dc, sitting, eyeFrame);
        if (hat) { dc.Pop(); dc.DrawImage(parts[8], hatBounds); }
        dc.Pop();
    }
    public void DrawSide(DrawingContext dc, bool hat, double phase, int direction, double blend, double hairExtra)
    {
        dc.PushTransform(new ScaleTransform(direction, 1, 153, 0));
        double bob = -Math.Pow(Math.Sin(phase), 2) * 1.6 * blend;
        var near = Foot(phase / (2 * Math.PI), blend); var far = Foot(phase / (2 * Math.PI) + .5, blend);
        dc.PushOpacity(.78); Shoe(dc, 6, far, 163, 26, 18); dc.Pop();
        dc.PushTransform(new TranslateTransform(0, bob));
        Layer(dc, 7, new Rect(23, 176, 133, 65), Math.Sin(phase - .65) * 2.6 * blend + hairExtra * .1, new Point(150, 195));
        Layer(dc, 1, new Rect(75, 54, 126, 175), Math.Sin(phase - .42) * 1.2 * blend + hairExtra * .1, new Point(165, 78));
        dc.PushOpacity(.8); Layer(dc, 4, new Rect(173, 140, 31, 48), Math.Sin(phase) * -4 * blend, new Point(184, 141)); dc.Pop();
        Layer(dc, 2, new Rect(104, 126, 126, 113), Math.Sin(phase) * .45 * blend, new Point(171, 135));
        Layer(dc, 3, new Rect(160, 140, 34, 53), Math.Sin(phase) * 5 * blend, new Point(173, 142));
        double headAngle = Math.Sin(phase - .1) * .5 * blend;
        dc.PushTransform(new RotateTransform(headAngle, 171, 139));
        if (hat) dc.PushClip(new RectangleGeometry(new Rect(0, 88, 320, 200)));
        dc.DrawImage(parts[0], new Rect(101, 13, 130, 132));
        if (hat) { dc.Pop(); dc.DrawImage(parts[8], SideHat); }
        dc.Pop(); dc.Pop(); Shoe(dc, 5, near, 176, 28, 20); dc.Pop();
    }
    static (double X, double Y, double Angle) Foot(double cycles, double blend)
    {
        double u = cycles - Math.Floor(cycles); const double stance = 22.4;
        if (u < .5) return (stance * (.5 - 2 * u) * blend, 0, 0);
        double f = (u - .5) * 2, ease = f * f * (3 - 2 * f);
        return (stance * (ease - .5) * blend, -Math.Sin(f * Math.PI) * 5.5 * blend, Math.Sin(f * Math.PI * 2) * 4 * blend);
    }
    void Shoe(DrawingContext dc, int index, (double X, double Y, double Angle) foot, double x, double width, double height)
    { Layer(dc, index, new Rect(x + foot.X - width / 2, 253 + foot.Y - height, width, height), foot.Angle, new Point(x + foot.X, 253 + foot.Y)); }
    void Layer(DrawingContext dc, int index, Rect rect, double angle, Point pivot)
    { dc.PushTransform(new RotateTransform(angle, pivot.X, pivot.Y)); dc.DrawImage(parts[index], rect); dc.Pop(); }
    static BitmapSource Trim(BitmapSource image)
    {
        int w = image.PixelWidth, h = image.PixelHeight, stride = w * 4; var pixels = new byte[stride * h]; image.CopyPixels(pixels, stride, 0);
        int left = w, top = h, right = 0, bottom = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (pixels[y * stride + x * 4 + 3] > 120) { left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
        if (left > right || top > bottom) throw new InvalidDataException("角色素材为空。");
        var result = new CroppedBitmap(image, new Int32Rect(left, top, right - left + 1, bottom - top + 1)); result.Freeze(); return result;
    }
}
