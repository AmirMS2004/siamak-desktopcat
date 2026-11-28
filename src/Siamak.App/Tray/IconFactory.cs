using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Siamak.App.Interop;
using Siamak.App.Rendering;
using Drawing = System.Drawing;

namespace Siamak.App.Tray;

/// <summary>
/// Builds the tray icon from the brand geometry (brand.md §7.3): a one-colour head with cut-out eyes,
/// white on a dark taskbar and "night" on a light one.
/// </summary>
internal static class IconFactory
{
    /// <param name="locked">Adds a small padlock at the bottom-right.</param>
    /// <param name="privacy">Draws the eyes closed.</param>
    public static Drawing.Icon CreateTrayIcon(bool locked = false, bool privacy = false, int size = 32)
    {
        var colour = TaskbarIsLight() ? Brand.Night : Colors.White;

        Geometry shape = new CombinedGeometry(GeometryCombineMode.Union, BrandGeometry.Head,
            new CombinedGeometry(GeometryCombineMode.Union, BrandGeometry.EarL(), BrandGeometry.EarR()));

        var eyes = new GeometryGroup();
        foreach (var (c, mirror) in new[] { (BrandGeometry.EyeL, false), (BrandGeometry.EyeR, true) })
        {
            if (privacy)
            {
                // closed eyes: two thick curved lines cut out of the head
                var line = BrandGeometry.Parse(FormattableString.Invariant(
                    $"M {c.X - 20} {c.Y - 1} Q {c.X} {c.Y + 12} {c.X + 20} {c.Y - 1}"));
                eyes.Children.Add(line.GetWidenedPathGeometry(new Pen(Brushes.Black, 10) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }));
                continue;
            }
            var t = new TransformGroup();
            t.Children.Add(new ScaleTransform(mirror ? -1.35 : 1.35, 1.35));
            t.Children.Add(new TranslateTransform(c.X, c.Y));
            eyes.Children.Add(new GeometryGroup { Children = { BrandGeometry.Eye }, Transform = t });
        }
        shape = new CombinedGeometry(GeometryCombineMode.Exclude, shape, eyes);

        if (locked)
        {
            // clear a corner, then draw a padlock in it (brand.md §7.3)
            shape = new CombinedGeometry(GeometryCombineMode.Exclude, shape, new RectangleGeometry(new Rect(262, 156, 82, 82), 12, 12));
            var shackle = BrandGeometry.Parse("M 286 192 L 286 180 A 16 16 0 0 1 318 180 L 318 192")
                .GetWidenedPathGeometry(new Pen(Brushes.Black, 9));
            var body = new RectangleGeometry(new Rect(274, 190, 56, 42), 7, 7);
            shape = new CombinedGeometry(GeometryCombineMode.Union, shape, new CombinedGeometry(GeometryCombineMode.Union, shackle, body));
        }

        // icon area: scene x 140..340, y 36..236
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var s = size / 200.0;
            dc.PushTransform(new MatrixTransform(s, 0, 0, s, -140 * s, -36 * s));
            dc.DrawGeometry(Brand.Solid(colour), null, shape);
            dc.Pop();
        }

        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        png.Save(ms);
        ms.Position = 0;

        using var gdi = new Drawing.Bitmap(ms);
        var handle = gdi.GetHicon();
        try
        {
            using var temp = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    private static bool TaskbarIsLight()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int v && v == 1;
    }
}
