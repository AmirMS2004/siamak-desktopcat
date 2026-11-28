using System.Windows;
using System.Windows.Media;

namespace Siamak.App.Rendering;

/// <summary>
/// F1 placeholder: draws Siamak still, in his default pose, from the brand geometry.
/// Phase F2 replaces this with the animated rig described in design.md.
/// </summary>
internal static class StaticCatPainter
{
    /// <summary>Scene area the window shows (design.md §1, the no-keyboard view).</summary>
    public static readonly Rect ViewBox = new(118, 24, 290, 356);

    private static readonly Brush FurBrush = Brand.Fur(Brand.FurLight, Brand.FurBase, Brand.FurShade);
    private static readonly Brush BaseBrush = Brand.Solid(Brand.FurBase);
    private static readonly Brush EarInBrush = MakeEarInBrush();
    private static readonly Brush IrisBrush = MakeIrisBrush();
    private static readonly Brush CollarBrush = MakeCollarBrush();
    private static readonly Brush BellBrush = MakeBellBrush();
    private static readonly Brush PupilBrush = Brand.Solid(Brand.Hex("#0A090D"));
    private static readonly Pen EyeLine = Brand.Line(Brand.Hex("#0A090D"), 1.8);
    private static readonly Pen Whisker = Brand.Line(Brand.Hex("#B4AEBF"), 1.25, 0.85);
    private static readonly Pen Mouth = Brand.Line(Brand.Hex("#5A5266"), 1.9);
    private static readonly Pen Stitch = MakeStitchPen();

    public static void Draw(DrawingContext dc)
    {
        // body
        dc.DrawGeometry(FurBrush, null, BrandGeometry.Body);
        dc.DrawGeometry(FurBrush, null, BrandGeometry.HaunchL);
        dc.DrawGeometry(FurBrush, null, BrandGeometry.HaunchR);

        // collar wraps behind the neck: clipped to the body
        dc.PushClip(BrandGeometry.Body);
        dc.DrawGeometry(CollarBrush, null, BrandGeometry.Collar);
        dc.DrawGeometry(null, Stitch, BrandGeometry.Parse("M 186 212 Q 240 239 294 212"));
        dc.Pop();

        // ears behind the head
        foreach (var (ear, inner) in new[]
                 {
                     (BrandGeometry.EarL(), BrandGeometry.EarL(BrandGeometry.EarInPath)),
                     (BrandGeometry.EarR(), BrandGeometry.EarR(BrandGeometry.EarInPath)),
                 })
        {
            dc.DrawGeometry(FurBrush, null, ear);
            dc.DrawGeometry(EarInBrush, null, inner);
        }

        dc.DrawGeometry(FurBrush, null, BrandGeometry.Head);

        // muzzle pads
        var pad = Brand.Solid(Brand.FurLight, 0.28);
        dc.DrawEllipse(pad, null, new Point(229, 188), 12, 8);
        dc.DrawEllipse(pad, null, new Point(251, 188), 12, 8);

        DrawEye(dc, BrandGeometry.EyeL, mirror: false);
        DrawEye(dc, BrandGeometry.EyeR, mirror: true);

        // nose and mouth
        dc.PushTransform(new TranslateTransform(240, 178));
        dc.DrawGeometry(Brand.Solid(Brand.Hex("#3E3644")), null, BrandGeometry.Nose);
        dc.DrawEllipse(Brand.Solid(Colors.White, 0.35), null, new Point(-2.5, -4), 2.6, 1.3);
        dc.Pop();
        dc.DrawGeometry(null, Mouth, BrandGeometry.Parse("M 240 184 L 240 189 Q 236 194 229 191.5 M 240 189 Q 244 194 251 191.5"));

        DrawWhiskers(dc);
        DrawBell(dc);
    }

    private static void DrawEye(DrawingContext dc, Point centre, bool mirror)
    {
        var t = new TransformGroup();
        if (mirror) t.Children.Add(new ScaleTransform(-1, 1));
        t.Children.Add(new TranslateTransform(centre.X, centre.Y));
        dc.PushTransform(t);

        dc.DrawGeometry(IrisBrush, null, BrandGeometry.Eye);
        dc.PushClip(BrandGeometry.Eye);
        dc.DrawEllipse(PupilBrush, null, new Point(0, 0), 2.4 + 8 * 0.35, 11.5 + 1.5 * 0.35);
        dc.DrawEllipse(Brand.Solid(Colors.White, 0.95), null, new Point(6, -6), 3, 3);
        dc.DrawEllipse(Brand.Solid(Colors.White, 0.55), null, new Point(-8, 5), 1.4, 1.4);
        // upper lid resting just above the eye
        dc.DrawGeometry(BaseBrush, null, BrandGeometry.Parse("M -26 -24 L 26 -24 L 26 -18 Q 0 -10 -26 -18 Z"));
        dc.Pop();
        dc.DrawGeometry(null, EyeLine, BrandGeometry.Eye);

        dc.Pop();
    }

    private static void DrawWhiskers(DrawingContext dc)
    {
        foreach (var sg in new[] { -1, 1 })
            for (var i = 0; i < 3; i++)
            {
                double ox = 240 + sg * (15 + i * 1.2), oy = 185 + i * 4.5;
                double ang = -0.2 + i * 0.2 + 0.1, len = 56 - i * 4;
                var g = new StreamGeometry();
                using (var c = g.Open())
                {
                    c.BeginFigure(new Point(ox, oy), false, false);
                    c.QuadraticBezierTo(
                        new Point(ox + sg * len * 0.5 * Math.Cos(ang), oy + len * 0.5 * Math.Sin(ang) + 5),
                        new Point(ox + sg * len * Math.Cos(ang), oy + len * Math.Sin(ang)), true, true);
                }
                g.Freeze();
                dc.DrawGeometry(null, Whisker, g);
            }
    }

    private static void DrawBell(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(240, 229));
        dc.DrawEllipse(null, Brand.Line(Brand.Honey, 1.8), new Point(0, 3), 3.4, 3.4);
        dc.DrawEllipse(BellBrush, null, new Point(0, 13), 8, 8);
        dc.DrawGeometry(null, Brand.Line(Brand.Hex("#7A5208"), 1.5), BrandGeometry.Parse("M -6.5 12.5 Q 0 15 6.5 12.5"));
        dc.DrawEllipse(Brand.Solid(Brand.Hex("#6A4606")), null, new Point(0, 17), 1.7, 1.7);
        dc.DrawEllipse(Brand.Solid(Colors.White, 0.6), null, new Point(-3, 9), 2.4, 1.4);
        dc.Pop();
    }

    private static Brush MakeEarInBrush()
    {
        var b = new RadialGradientBrush
        {
            Center = new Point(0.4, 0.7), GradientOrigin = new Point(0.4, 0.7), RadiusX = 0.8, RadiusY = 0.8,
            GradientStops = { new GradientStop(Color.FromArgb(140, Brand.Blush.R, Brand.Blush.G, Brand.Blush.B), 0), new GradientStop(Color.FromArgb(0, Brand.Blush.R, Brand.Blush.G, Brand.Blush.B), 1) },
        };
        b.Freeze();
        return b;
    }

    private static Brush MakeIrisBrush()
    {
        var b = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.45), GradientOrigin = new Point(0.5, 0.45), RadiusX = 0.62, RadiusY = 0.62,
            GradientStops = { new GradientStop(Brand.Hex("#FFE08A"), 0), new GradientStop(Brand.Amber, 0.55), new GradientStop(Brand.Hex("#B9790C"), 1) },
        };
        b.Freeze();
        return b;
    }

    private static Brush MakeCollarBrush()
    {
        var b = new LinearGradientBrush(Brand.Hex("#2BC0B8"), Brand.TurquoiseDark, 90);
        b.Freeze();
        return b;
    }

    private static Brush MakeBellBrush()
    {
        var b = new RadialGradientBrush
        {
            Center = new Point(0.35, 0.3), GradientOrigin = new Point(0.35, 0.3), RadiusX = 0.75, RadiusY = 0.75,
            GradientStops = { new GradientStop(Brand.Hex("#FFE9A8"), 0), new GradientStop(Brand.Amber, 0.5), new GradientStop(Brand.Hex("#9C6A0B"), 1) },
        };
        b.Freeze();
        return b;
    }

    private static Pen MakeStitchPen()
    {
        var p = new Pen(Brand.Solid(Brand.Hex("#7FE0D9"), 0.7), 1.2) { DashStyle = new DashStyle(new double[] { 2.5, 2.5 }, 0) };
        p.Freeze();
        return p;
    }
}
