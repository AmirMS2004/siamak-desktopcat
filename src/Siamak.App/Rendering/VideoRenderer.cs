using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;

namespace Siamak.App.Rendering;

/// <summary>
/// Renders a short scripted demo as numbered PNG frames (1080 × 1080, 30 fps) for social posts:
/// <c>Siamak.exe --render-video &lt;folder&gt;</c>. Encode with ffmpeg afterwards (docs/release.md).
/// The cat runs on the real simulation; only the input is scripted.
/// </summary>
internal static class VideoRenderer
{
    private const int Size = 1080, Fps = 30;
    private const double Dt = 1.0 / Fps, Length = 16;

    private sealed record Caption(double From, double To, string En, string Fa);

    private static readonly Caption[] Captions =
    [
        new(0.8, 4.9, "Types along with you", "همراه شما تایپ می‌کند"),
        new(5.2, 8.6, "Uses the mouse with you", "با شما موس را تکان می‌دهد"),
        new(8.9, 11.6, "Covers its eyes for passwords", "رمز عبور را نگاه نمی‌کند"),
        new(11.9, 14.2, "Loves being petted", "نوازش را دوست دارد"),
        new(14.4, 16.5, "Siamak · open source · Windows", "سیامک، گربهٔ دسکتاپ شما"),
    ];

    public static void Render(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder, "frame_*.png")) File.Delete(old);

        var sim = new CatSimulation(seed: 7);
        var renderer = new CatRenderer(Coat.Siamak);
        var events = Script();
        var next = 0;
        Vec? cursor = null;

        // settle into the rest pose before the first frame
        for (var t = 0.0; t < 1; t += Dt) sim.Update(Dt);

        var frames = (int)(Length * Fps);
        for (var f = 0; f < frames; f++)
        {
            var t = f * Dt;
            while (next < events.Count && events[next].At <= t) events[next++].Do(sim, ref cursor);
            sim.Update(Dt);
            Save(Frame(renderer, sim, t, cursor), Path.Combine(folder, $"frame_{f:D4}.png"));
        }
    }

    private delegate void Step(CatSimulation s, ref Vec? cursor);
    private sealed record Event(double At, Step Do);

    private static List<Event> Script()
    {
        var e = new List<Event>();
        void At(double t, Step a) => e.Add(new Event(t, a));

        // 1. typing "Hello" then "سلام"
        var t = 1.1;
        foreach (var (id, label) in new[] { ("H", "H"), ("E", "E"), ("L", "L"), ("L", "L"), ("O", "O"), ("SPACE", ""),
                                            ("S", "س"), ("G", "ل"), ("H", "ا"), ("L", "م") })
        {
            var (k, l) = (id, label);
            At(t, (CatSimulation s, ref Vec? _) => s.KeyDown(k, l));
            At(t + 0.11, (CatSimulation s, ref Vec? _) => s.KeyUp(k));
            t += id == "SPACE" ? 0.42 : 0.27;
        }

        // 2. the mouse: the pointer circles on our left, two clicks and a scroll
        for (var m = 5.3; m < 8.6; m += Dt)
        {
            var a = (m - 5.3) * 2.2;
            var (x, y) = (95 + 55 * Math.Cos(a), 150 + 40 * Math.Sin(a));
            At(m, (CatSimulation s, ref Vec? c) => { c = new Vec(x, y); s.Pointer = c; s.MouseMoved(x * 4, y * 4); });
        }
        foreach (var click in new[] { 6.4, 6.75 })
        {
            At(click, (CatSimulation s, ref Vec? _) => s.MouseButtonChanged(MouseButton.Left, true));
            At(click + 0.12, (CatSimulation s, ref Vec? _) => s.MouseButtonChanged(MouseButton.Left, false));
        }
        for (var w = 7.4; w < 8.0; w += 0.1) At(w, (CatSimulation s, ref Vec? _) => s.Wheel());
        At(8.7, (CatSimulation s, ref Vec? c) => { c = null; s.Pointer = null; });

        // 3. a password field: paws over the eyes while keys go by unseen
        At(9.0, (CatSimulation s, ref Vec? _) => s.Privacy = true);
        for (var p = 9.6; p < 11.0; p += 0.2)
        {
            At(p, (CatSimulation s, ref Vec? _) => s.KeyDown("K", "K"));
            At(p + 0.08, (CatSimulation s, ref Vec? _) => s.KeyUp("K"));
        }
        At(11.4, (CatSimulation s, ref Vec? _) => s.Privacy = false);

        // 4. petting: the pointer strokes the head
        for (var m = 12.0; m < 14.1; m += Dt)
        {
            var x = 255 + 22 * Math.Sin((m - 12) * 5);
            At(m, (CatSimulation s, ref Vec? c) => { c = new Vec(x, 105); s.Pointer = c; }); // no MouseMoved: the paws stay on the keyboard
        }
        At(12.0, (CatSimulation s, ref Vec? _) => s.StartPetting());
        At(14.1, (CatSimulation s, ref Vec? c) => { s.EndPetting(); c = null; });

        e.Sort((a, b) => a.At.CompareTo(b.At));
        return e;
    }

    private static BitmapSource Frame(CatRenderer renderer, CatSimulation sim, double t, Vec? cursor)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Brand.Cream), null, new Rect(0, 0, Size, Size));
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x14, Brand.Night.R, Brand.Night.G, Brand.Night.B)), null,
                new Point(Size / 2.0, 430), 380, 380);

            const double scale = 2.2;
            var box = SceneLayout.ViewBox;
            var transform = new MatrixTransform(scale, 0, 0, scale, Size / 2.0 - (box.X + box.W / 2) * scale, 20 - box.Y * scale);
            dc.PushTransform(transform);
            renderer.Draw(dc, sim, scale);
            dc.Pop();

            if (cursor is { } c) DrawCursor(dc, transform.Transform(new Point(c.X, c.Y)));

            foreach (var cap in Captions)
            {
                var alpha = Math.Clamp(Math.Min(t - cap.From, cap.To - t) / 0.25, 0, 1);
                if (alpha <= 0) continue;
                dc.PushOpacity(alpha);
                Centered(dc, cap.En, "Segoe UI Semibold", FontWeights.SemiBold, 50, Brand.Night, 900, false);
                Centered(dc, cap.Fa, "Vazirmatn", FontWeights.Medium, 40, Brand.TurquoiseDark, 975, true);
                dc.Pop();
            }
        }
        var bmp = new RenderTargetBitmap(Size, Size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        bmp.Freeze();
        return bmp;
    }

    private static readonly Geometry Arrow = Geometry.Parse("M0,0 L0,30 L8,23 L13.5,35 L18.5,33 L13,21.5 L23,21.5 Z");

    private static void DrawCursor(DrawingContext dc, Point p)
    {
        dc.PushTransform(new TranslateTransform(p.X, p.Y));
        dc.PushTransform(new ScaleTransform(1.4, 1.4));
        dc.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.6) { LineJoin = PenLineJoin.Round }, Arrow);
        dc.Pop();
        dc.Pop();
    }

    private static void Centered(DrawingContext dc, string s, string family, FontWeight weight, double size, Color color, double y, bool rtl)
    {
        var ft = new FormattedText(s, CultureInfo.InvariantCulture, rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            new Typeface(new FontFamily(family), FontStyles.Normal, weight, FontStretches.Normal), size, new SolidColorBrush(color), 1.0)
        { TextAlignment = TextAlignment.Center };
        dc.DrawText(ft, new Point(Size / 2.0, y));
    }

    private static void Save(BitmapSource bmp, string path)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var f = File.Create(path);
        enc.Save(f);
    }
}
