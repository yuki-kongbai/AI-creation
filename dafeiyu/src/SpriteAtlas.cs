using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Dafeiyu;

// Apply the sprite atlas's green-screen key at load time. Keeping this in the
// renderer allows later sprite revisions without a separate image toolchain.
static class SpriteAtlas
{
    public static void Export(string folder)
    {
        Directory.CreateDirectory(folder);
        var motion = new PetMotion(); motion.Command(PetInstruction.Stay);
        var rig = new PetRigView(motion) { ReviewEyeFrame = 0 }; rig.Export(Path.Combine(folder, "pet-preview.png"));
        var sprite = new BitmapImage(new Uri(Path.GetFullPath(Path.Combine(folder, "pet-preview.png"))));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen()) drawing.DrawImage(sprite, new Rect(5, 0, 246, 256));
        var bitmap = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32); bitmap.Render(visual);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var png = new MemoryStream(); encoder.Save(png); var bytes = png.ToArray();
        using var icon = new BinaryWriter(File.Create(Path.Combine(folder, "pet.ico")));
        icon.Write((ushort)0); icon.Write((ushort)1); icon.Write((ushort)1);
        icon.Write((byte)0); icon.Write((byte)0); icon.Write((byte)0); icon.Write((byte)0);
        icon.Write((ushort)1); icon.Write((ushort)32); icon.Write(bytes.Length); icon.Write(22); icon.Write(bytes);
    }
    public static BitmapSource Load(string path, bool white = false)
    {
        var decoded = new BitmapImage(); decoded.BeginInit(); decoded.CacheOption = BitmapCacheOption.OnLoad; decoded.UriSource = new Uri(path); decoded.EndInit(); decoded.Freeze();
        var source = new FormatConvertedBitmap(decoded, PixelFormats.Bgra32, null, 0);
        int stride = source.PixelWidth * 4; byte[] pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        if (white) RemoveWhiteBackground(pixels, source.PixelWidth, source.PixelHeight);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            if (white) continue;
            int excess = g - Math.Max(r, b);
            if (excess <= 12) continue;
            // Character palette contains blue, silver and white, so strong
            // green dominance belongs to the key, including antialiased edges.
            double alpha = Math.Clamp(1d - (excess - 12) / 100d, 0d, 1d);
            pixels[i + 3] = (byte)(255 * alpha);
            pixels[i + 1] = (byte)Math.Min(g, Math.Max(r, b));
        }
        var result = BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze(); return result;
    }
    static void RemoveWhiteBackground(byte[] pixels, int width, int height)
    {
        // Flood only edge-connected background; white fabric and eye highlights
        // enclosed by the character outline must remain opaque on the desktop.
        var visited = new bool[width * height]; var queue = new int[width * height]; int read = 0, write = 0;
        void Add(int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;
            int cell = y * width + x; if (visited[cell]) return; visited[cell] = true;
            int p = cell * 4; if (pixels[p] < 242 || pixels[p + 1] < 242 || pixels[p + 2] < 242) return;
            queue[write++] = cell; pixels[p + 3] = 0;
        }
        for (int x = 0; x < width; x++) { Add(x, 0); Add(x, height - 1); }
        for (int y = 0; y < height; y++) { Add(0, y); Add(width - 1, y); }
        while (read < write)
        {
            int cell = queue[read++], x = cell % width, y = cell / width;
            Add(x - 1, y); Add(x + 1, y); Add(x, y - 1); Add(x, y + 1);
        }
    }
}
