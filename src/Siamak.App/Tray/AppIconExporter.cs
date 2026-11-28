using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Siamak.App.Rendering;

namespace Siamak.App.Tray;

/// <summary>
/// Draws the app icon from the brand geometry (brand.md §7.2) and writes a multi-size .ico.
/// Used once at build time: <c>Siamak.exe --export-icon assets\brand\siamak.ico</c>.
/// </summary>
internal static class AppIconExporter
{
    public static readonly int[] Sizes = [16, 24, 32, 48, 64, 128, 256];

    public static void WriteIco(string path)
    {
        // PNG for 256 px, classic 32-bit DIB for the small sizes (older readers only understand those)
        var pngs = Sizes.Select(s => (Size: s, Png: s >= 256 ? Png(Render(s)) : Dib(Render(s)))).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var w = new BinaryWriter(File.Create(path));
        w.Write((short)0);            // reserved
        w.Write((short)1);            // type: icon
        w.Write((short)pngs.Count);
        var offset = 6 + 16 * pngs.Count;
        foreach (var (size, png) in pngs)
        {
            w.Write((byte)(size >= 256 ? 0 : size));
            w.Write((byte)(size >= 256 ? 0 : size));
            w.Write((byte)0);         // palette
            w.Write((byte)0);         // reserved
            w.Write((short)1);        // planes
            w.Write((short)32);       // bits per pixel
            w.Write(png.Length);
            w.Write(offset);
            offset += png.Length;
        }
        foreach (var (_, png) in pngs) w.Write(png);
    }

    /// <summary>Rounded square in dark turquoise with Siamak's head; small sizes drop the collar and pupils.</summary>
    public static BitmapSource Render(int size)
    {
        var small = size <= 24;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var k = size / 256.0;
            dc.PushTransform(new ScaleTransform(k, k));
            var radius = small ? 48 : 56;
            dc.DrawRoundedRectangle(Brand.Solid(Brand.TurquoiseDark), null, new Rect(0, 0, 256, 256), radius, radius);

            // the mark: scene box (138,36,204,214) → (26,26,204,214); small: (140,42,200,186) → (14,18,228,220)
            var (sx, sy, sw, sh, dx, dy, dw, dh) = small
                ? (140.0, 42.0, 200.0, 186.0, 14.0, 18.0, 228.0, 220.0)
                : (138.0, 36.0, 204.0, 214.0, 26.0, 26.0, 204.0, 214.0);
            var s = Math.Min(dw / sw, dh / sh);
            dc.PushTransform(new MatrixTransform(s, 0, 0, s, dx - sx * s, dy - sy * s));
            DrawMark(dc, small);
            dc.Pop();
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    private static void DrawMark(DrawingContext dc, bool small)
    {
        var night = Brand.Solid(Brand.Night);
        if (!small) dc.DrawGeometry(Brand.Solid(Brand.Turquoise), null, BrandGeometry.Collar);
        dc.DrawGeometry(night, null, BrandGeometry.EarL());
        dc.DrawGeometry(night, null, BrandGeometry.EarR());
        dc.DrawGeometry(night, null, BrandGeometry.Head);
        foreach (var (c, mirror) in new[] { (BrandGeometry.EyeL, false), (BrandGeometry.EyeR, true) })
        {
            var t = new TransformGroup();
            var k = small ? 1.3 : 1;
            t.Children.Add(new ScaleTransform(mirror ? -k : k, k));
            t.Children.Add(new TranslateTransform(c.X, c.Y));
            dc.PushTransform(t);
            dc.DrawGeometry(Brand.Solid(Brand.Amber), null, BrandGeometry.Eye);
            if (!small) dc.DrawEllipse(night, null, new Point(0, 0), 3.6, 11.5);
            dc.Pop();
        }
    }

    /// <summary>BITMAPINFOHEADER + bottom-up BGRA pixels (straight alpha) + an empty AND mask.</summary>
    public static byte[] Dib(BitmapSource bmp)
    {
        int w = bmp.PixelWidth, h = bmp.PixelHeight, stride = w * 4;
        var px = new byte[stride * h];
        bmp.CopyPixels(px, stride, 0);
        using var ms = new MemoryStream();
        using var o = new BinaryWriter(ms);
        o.Write(40); o.Write(w); o.Write(h * 2); o.Write((short)1); o.Write((short)32);
        o.Write(0); o.Write(stride * h); o.Write(0); o.Write(0); o.Write(0); o.Write(0);
        for (var y = h - 1; y >= 0; y--)
            for (var x = 0; x < w; x++)
            {
                var i = y * stride + x * 4;
                var a = px[i + 3];
                // RenderTargetBitmap is premultiplied; icons want straight alpha
                byte Un(byte c) => a == 0 ? (byte)0 : (byte)Math.Min(255, c * 255 / a);
                o.Write(Un(px[i])); o.Write(Un(px[i + 1])); o.Write(Un(px[i + 2])); o.Write(a);
            }
        var maskRow = ((w + 31) / 32) * 4;
        o.Write(new byte[maskRow * h]);
        o.Flush();
        return ms.ToArray();
    }

    private static byte[] Png(BitmapSource bmp)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }
}
