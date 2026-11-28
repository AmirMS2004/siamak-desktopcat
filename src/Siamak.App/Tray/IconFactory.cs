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
    public static Drawing.Icon CreateTrayIcon(int size = 32)
    {
        var colour = TaskbarIsLight() ? Brand.Night : Colors.White;

        var head = new CombinedGeometry(GeometryCombineMode.Union, BrandGeometry.Head,
            new CombinedGeometry(GeometryCombineMode.Union, BrandGeometry.EarL(), BrandGeometry.EarR()));
        var eyes = new GeometryGroup();
        foreach (var (c, mirror) in new[] { (BrandGeometry.EyeL, false), (BrandGeometry.EyeR, true) })
        {
            var t = new TransformGroup();
            t.Children.Add(new ScaleTransform(mirror ? -1.35 : 1.35, 1.35));
            t.Children.Add(new TranslateTransform(c.X, c.Y));
            eyes.Children.Add(new GeometryGroup { Children = { BrandGeometry.Eye }, Transform = t });
        }
        var shape = new CombinedGeometry(GeometryCombineMode.Exclude, head, eyes);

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
