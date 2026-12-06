using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;

namespace Siamak.App.Rendering;

/// <summary>
/// Design-review helper: renders the cat in fixed poses to PNG, so drawing changes can be compared
/// without moving the real mouse or typing. <c>Siamak.exe --render-poses &lt;folder&gt;</c> writes:
///  - detail.png: every pose large, on a light background
///  - desktop.png: every pose at real size (100 % and 60 %) on a dark desktop, as the user sees it
///  - motion.png: frames of the paw travelling to the mouse and to a far key
/// </summary>
internal static class PoseRenderer
{
    private const double Dt = 1 / 30.0;
    private static readonly Color Light = Color.FromRgb(0xEE, 0xEC, 0xE8);
    private static readonly Color Desktop = Color.FromRgb(0x1E, 0x1F, 0x24);

    private sealed record Pose(string Name, Action<CatSimulation> Setup, double Seconds, Coat? Coat = null);

    private static readonly Pose[] Poses =
    [
        new("rest", _ => { }, 1.5),
        new("type far left", s => s.KeyDown("[", null), 0.4),
        new("type far right", s => s.KeyDown("ESC", null), 0.4),
        new("mouse", MoveMouse, 0.1),
        new("combo", s => { s.KeyDown("CTRL", null); s.KeyDown("A", null); }, 0.4),
        new("password", s => s.Privacy = true, 1.5),
        new("petted", s => { s.Pointer = new Vec(270, 120); s.StartPetting(); }, 1.5),
        new("tuxedo typing", s => s.KeyDown("F", null), 0.4, Coat.Presets.First(c => c.Name == "کت‌وشلواری")),
    ];

    public static void RenderAll(string folder)
    {
        Directory.CreateDirectory(folder);
        var detail = new List<BitmapSource>();
        var desktop = new List<BitmapSource>();
        foreach (var pose in Poses)
        {
            var renderer = new CatRenderer(pose.Coat ?? Coat.Siamak);
            var sim = Run(pose.Setup, pose.Seconds);
            detail.Add(Render(renderer, sim, 2.4, Light));
            desktop.Add(Render(renderer, sim, 0.54, Desktop));          // 100 %: 175 × 203 DIP
            desktop.Add(Render(renderer, sim, 0.54 * 0.6, Desktop));    // 60 %
        }
        Save(Grid(detail, 4, Light), Path.Combine(folder, "detail.png"));
        Save(Grid(desktop, 8, Desktop), Path.Combine(folder, "desktop.png"));

        // motion: the paw on its way to the mouse and to ESC, every 2 frames
        var motion = new List<BitmapSource>();
        var r = new CatRenderer(Coat.Siamak);
        foreach (Action<CatSimulation> start in new Action<CatSimulation>[] { s => s.MouseMoved(0, 0), s => s.KeyDown("ESC", null) })
        {
            var sim = Run(_ => { }, 1);
            start(sim);
            for (var f = 0; f < 6; f++)
            {
                if (f > 0) { sim.MouseMoved(f * 3, 0); sim.Update(Dt); sim.MouseMoved(f * 3 + 1, 0); sim.Update(Dt); }
                motion.Add(Render(r, sim, 1.2, Light));
            }
        }
        Save(Grid(motion, 6, Light), Path.Combine(folder, "motion.png"));
    }

    /// <summary>The GitHub social preview, 1280 × 640: name and tagline on the left, Siamak typing on the right.</summary>
    public static void RenderSocial(string file)
    {
        const int W = 1280, H = 640;
        var sim = new CatSimulation(seed: 4);
        sim.Update(Dt);
        for (var t = 0.0; t < 1.2; t += Dt) sim.Update(Dt);
        sim.KeyDown("S", "س");
        for (var t = 0.0; t < 0.35; t += Dt) sim.Update(Dt);

        var dpi = 1.0;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Brand.Cream), null, new Rect(0, 0, W, H));
            // a soft night-coloured disc behind the cat keeps the black fur readable on cream
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x14, Brand.Night.R, Brand.Night.G, Brand.Night.B)), null, new Point(950, 330), 300, 300);

            const double scale = 1.62;
            var box = SceneLayout.ViewBox;
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, 950 - (box.X + box.W / 2) * scale, 8 - box.Y * scale));
            new CatRenderer(Coat.Siamak).Draw(dc, sim, scale);
            dc.Pop();

            Text(dc, "Siamak", "Segoe UI Black", FontWeights.Black, 116, Brand.Night, 80, 150, dpi);
            Text(dc, "سیامک", "Vazirmatn", FontWeights.Bold, 60, Brand.TurquoiseDark, 84, 290, dpi, rtl: true);
            Text(dc, "A desktop cat that types along with you.", "Segoe UI Semibold", FontWeights.SemiBold, 32, Brand.Night, 82, 390, dpi);
            Text(dc, "گربه‌ای روی دسکتاپ که همراه شما تایپ می‌کند.", "Vazirmatn", FontWeights.Medium, 27, Brand.Fur2, 84, 440, dpi, rtl: true);

            var x = 82.0;
            foreach (var chip in new[] { "Windows", "C# · WPF", "No network", "MIT" })
            {
                var ft = Make(chip, "Consolas", FontWeights.Bold, 21, Brand.Cream, dpi);
                var rect = new Rect(x, 524, ft.Width + 32, 42);
                dc.DrawRoundedRectangle(new SolidColorBrush(chip == "No network" ? Brand.TurquoiseDark : Brand.Night), null, rect, 21, 21);
                dc.DrawText(ft, new Point(x + 16, 524 + (42 - ft.Height) / 2));
                x += rect.Width + 12;
            }
        }
        var bmp = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        Save(bmp, file);
    }

    private static FormattedText Make(string s, string family, FontWeight weight, double size, Color color, double dpi, bool rtl = false) =>
        new(s, System.Globalization.CultureInfo.InvariantCulture, rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            new Typeface(new FontFamily(family), FontStyles.Normal, weight, FontStretches.Normal), size, new SolidColorBrush(color), dpi);

    /// <summary>Draws text whose left edge is at x and top at y (right-to-left text too).</summary>
    private static void Text(DrawingContext dc, string s, string family, FontWeight weight, double size, Color color, double x, double y, double dpi, bool rtl = false)
    {
        var ft = Make(s, family, weight, size, color, dpi, rtl);
        dc.DrawText(ft, new Point(rtl ? x + ft.WidthIncludingTrailingWhitespace : x, y));
    }

    private static void MoveMouse(CatSimulation s)
    {
        for (var i = 0; i < 40; i++) { s.MouseMoved(i * 3, 0); s.Update(Dt); }
    }

    private static CatSimulation Run(Action<CatSimulation> setup, double seconds)
    {
        var sim = new CatSimulation(seed: 4) { BubblesEnabled = false };
        sim.Update(Dt);
        setup(sim);
        for (var t = 0.0; t < seconds; t += Dt) sim.Update(Dt);
        return sim;
    }

    private static BitmapSource Render(CatRenderer renderer, CatSimulation sim, double scale, Color background)
    {
        var box = SceneLayout.ViewBox;
        int w = (int)Math.Ceiling(box.W * scale), h = (int)Math.Ceiling(box.H * scale);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(background), null, new Rect(0, 0, w, h));
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, -box.X * scale, -box.Y * scale));
            renderer.Draw(dc, sim, scale);
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    private static BitmapSource Grid(IReadOnlyList<BitmapSource> images, int cols, Color background)
    {
        int cell = images.Max(i => i.PixelWidth) + 8, rowH = images.Max(i => i.PixelHeight) + 8;
        var rows = (images.Count + cols - 1) / cols;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(background), null, new Rect(0, 0, cell * cols, rowH * rows));
            for (var i = 0; i < images.Count; i++)
                dc.DrawImage(images[i], new Rect(i % cols * cell + 4, i / cols * rowH + 4, images[i].PixelWidth, images[i].PixelHeight));
        }
        var bmp = new RenderTargetBitmap(cell * cols, rowH * rows, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        return bmp;
    }

    private static void Save(BitmapSource bmp, string path)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var f = File.Create(path);
        enc.Save(f);
    }
}
