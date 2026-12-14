using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dafeiyu;

// One complete drawn frame per state. Shared scale keeps head/body proportions
// unchanged while the knees fold and the skirt settles on the ground.
public sealed class PoseAtlas
{
    readonly BitmapSource[] frames = new BitmapSource[9];
    readonly Int32Rect[] bounds = new Int32Rect[9];
    readonly double unit, originX;
    public PoseAtlas(string path)
    {
        var sheet = SpriteAtlas.Load(path);
        for (int i = 0; i < 9; i++)
        {
            int x = i % 3 * sheet.PixelWidth / 3, y = i / 3 * sheet.PixelHeight / 3;
            int w = (i % 3 + 1) * sheet.PixelWidth / 3 - x, h = (i / 3 + 1) * sheet.PixelHeight / 3 - y;
            var cell = new CroppedBitmap(sheet, new Int32Rect(x + 6, y + 6, w - 12, h - 12));
            bounds[i] = FindBounds(cell);
            frames[i] = new CroppedBitmap(cell, bounds[i]); frames[i].Freeze();
        }
        unit = 251d / bounds[0].Height;
        originX = 140 - (sheet.PixelWidth / 3d - 12) * .5 * unit;
    }
    public static int Index(double sitting, int eyeFrame)
    {
        if (sitting >= .8) return 6 + Math.Clamp(eyeFrame, 0, 2);
        if (sitting >= .6) return 5;
        if (sitting >= .4) return 4;
        if (sitting >= .2) return 3;
        return Math.Clamp(eyeFrame, 0, 2);
    }
    static int OpenPose(double sitting) => sitting >= .8 ? 6 : sitting >= .6 ? 5 : sitting >= .4 ? 4 : sitting >= .2 ? 3 : 0;
    public double HeadTop(double sitting) => 253 - bounds[OpenPose(sitting)].Height * unit;
    public Rect HatBounds(double sitting) => new(60, HeadTop(sitting) + 32, 160, 64);
    public void Draw(DrawingContext dc, double sitting, int eyeFrame)
    {
        int i = Index(sitting, eyeFrame); var b = bounds[i];
        dc.DrawImage(frames[i], new Rect(originX + b.X * unit, 253 - b.Height * unit, b.Width * unit, b.Height * unit));
    }
    static Int32Rect FindBounds(BitmapSource source)
    {
        int w = source.PixelWidth, h = source.PixelHeight; var pixels = new byte[w * h * 4]; source.CopyPixels(pixels, w * 4, 0);
        int left = w, right = 0, top = h, bottom = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (pixels[(y * w + x) * 4 + 3] > 120)
        { left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
        if (left >= right || top >= bottom) throw new System.IO.InvalidDataException("动作素材缺少完整帧。");
        return new Int32Rect(left, top, right - left + 1, bottom - top + 1);
    }
}
