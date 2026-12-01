using System.Globalization;
using System.Text;
using System.Windows.Media;
using Siamak.Core.Scene;

namespace Siamak.App.Rendering;

/// <summary>Shapes and brushes that never change, built once (design.md §2–9).</summary>
internal static class Geo
{
    public static Geometry Parse(string path) => BrandGeometry.Parse(path);

    // body details
    public static readonly Geometry HaunchLines = Parse("M 205 300 Q 214 330 208 368 M 275 300 Q 266 330 272 368");
    public static readonly Geometry ChestLines = Parse("M 228 246 q 3 8 0 14 M 240 244 q 3 9 0 16 M 252 246 q 3 8 0 14");
    public static readonly Geometry CheekLines = Parse("M 166 176 q -6 4 -10 4 M 168 186 q -6 4 -9 6 M 314 176 q 6 4 10 4 M 312 186 q 6 4 9 6");

    // collar
    public static readonly Geometry Stitch = Parse("M 186 212 Q 240 239 294 212");
    public static readonly Geometry CollarEdge = Parse("M 184 219 Q 240 246 296 219");
    public static readonly Geometry CollarTufts = BuildCollarTufts();

    // fur patterns (design.md §3), clipped to the body or head when drawn
    public static readonly Geometry StripesBody = Parse("M 168 262 Q 186 270 200 260 M 312 262 Q 294 270 280 260 M 164 298 Q 184 308 204 296 M 316 298 Q 296 308 276 296 M 170 338 Q 186 344 200 336 M 310 338 Q 294 344 280 336");
    public static readonly Geometry StripesHead = Parse("M 240 88 L 240 110 M 226 92 Q 228 102 230 110 M 254 92 Q 252 102 250 110 M 158 158 Q 168 160 178 163 M 160 171 L 177 172 M 322 158 Q 312 160 302 163 M 320 171 L 303 172");
    public static readonly Geometry CalicoBody1 = Parse("M 160 230 C 180 210 214 236 206 270 C 198 300 166 296 160 270 Z");
    public static readonly Geometry CalicoBody2 = Parse("M 290 290 C 320 280 330 340 300 372 L 272 372 C 266 336 270 298 290 290 Z");
    public static readonly Geometry CalicoHead1 = Parse("M 160 92 C 196 76 232 98 220 128 C 210 150 176 146 160 130 Z");
    public static readonly Geometry CalicoHead2 = Parse("M 274 100 C 300 96 324 116 318 140 C 300 146 280 134 274 100 Z");
    public static readonly Geometry TuxedoBody = Parse("M 240 210 C 212 214 206 262 220 304 C 228 324 252 324 260 304 C 274 262 268 214 240 210 Z");
    public static readonly Geometry TuxedoHead = Parse("M 240 152 C 224 152 200 168 200 192 C 202 214 278 214 280 192 C 280 168 256 152 240 152 Z");
    public static readonly Geometry BicolorBody = Parse("M 240 206 C 200 210 186 270 196 330 C 206 372 274 372 284 330 C 294 270 280 210 240 206 Z");
    public static readonly Geometry BicolorHead = Parse("M 240 158 C 214 160 186 176 184 198 C 190 222 290 222 296 198 C 294 176 266 160 240 158 Z");

    // ears
    public static readonly Geometry Ear = Parse(BrandGeometry.EarPath);
    public static readonly Geometry EarIn = Parse(BrandGeometry.EarInPath);
    public static readonly Geometry EarTuft = Parse("M -13 9 Q -19 -9 -25 -24 M -7 7 Q -11 -7 -17 -17 M -1 5 Q -3 -3 -8 -10");

    // eyes
    public static readonly Geometry LidShadow = Parse("M -21 -4 C -10 -16 12 -12 20 3");
    public static readonly Geometry ClosedHappy = Parse("M -18 6 Q 0 -6 18 6");
    public static readonly Geometry ClosedSleep = Parse("M -18 -1 Q 0 7 18 -1");

    // paws
    public static readonly Geometry Paw = Parse("M -15 0 C -15 -9 -8 -12 0 -12 C 8 -12 15 -9 15 0 C 15 7 8 10 0 10 C -8 10 -15 7 -15 0 Z");
    public static readonly Geometry ToesDown = Parse("M -5 2 L -5.5 8.5 M 5 2 L 5.5 8.5");
    public static readonly Geometry Knuckles = Parse("M -12 -3 Q -12 6 -6 8 M 12 -3 Q 12 6 6 8");
    public static readonly Geometry ToeShine = Parse("M -6 -13 Q -3.6 -16 -1 -13 M 1 -13 Q 3.6 -16 6 -13");

    // bell
    public static readonly Geometry BellSlit = Parse("M -6.5 12.5 Q 0 15 6.5 12.5");
    public static readonly Brush BellHole = Brand.Solid(Brand.Hex("#6A4606"));
    public static readonly Brush BellShine = Brand.Solid(System.Windows.Media.Colors.White, 0.6);

    // keyboard
    public static readonly Geometry KeyboardCase = BuildCase();
    public static readonly Brush CaseTop = Brand.Solid(Brand.Hex("#2E2A38"));
    public static readonly Brush CaseLip = Brand.Solid(Brand.Hex("#16141B"));
    public static readonly Pen CaseOutline = Brand.Line(Brand.Hex("#46405A"), 1.2);
    public static readonly Brush AmberBrush = Brand.Solid(Brand.Amber);
    public static readonly Brush EscLit = Brand.Solid(Brand.Hex("#FFE08A"));

    // mouse (buttons and wheel face forward, the paw rests on the back)
    public static readonly Geometry MouseShell = Parse("M 0 21 C 11 21 15 11 15 -1 C 15 -14 9 -22 0 -22 C -9 -22 -15 -14 -15 -1 C -15 11 -11 21 0 21 Z");
    public static readonly Geometry MouseTop = Parse("M -12.5 7 C -12.5 15 -8 18.5 0 18.5 C 8 18.5 12.5 15 12.5 7 C 12.5 -8 8 -17 0 -17 C -8 -17 -12.5 -8 -12.5 7 Z");
    public static readonly Geometry MouseSplit = Parse("M 0 18.5 L 0 4 M -12.5 4 Q 0 1 12.5 4");
    public static readonly Geometry MouseButtonCatLeft = Parse("M 0 18.5 C 8 18.5 12.5 15 12.5 7 L 12.5 4 L 0 4 Z");
    public static readonly Geometry MouseButtonCatRight = Parse("M 0 18.5 C -8 18.5 -12.5 15 -12.5 7 L -12.5 4 L 0 4 Z");
    public static readonly Brush MouseTopBrush = Brand.Solid(Brand.Hex("#3B3647"));
    public static readonly Pen MouseSplitPen = Brand.Line(Brand.Hex("#16141B"), 1.2);
    public static readonly Brush LedBrush = Brand.Solid(Brand.Turquoise, 0.8);
    public static readonly Brush TurquoiseBrush = Brand.Solid(Brand.Turquoise);

    // misc
    public static readonly Brush Shadow12 = Brand.Solid(System.Windows.Media.Colors.Black, 0.12);
    public static readonly Brush Shadow18 = Brand.Solid(System.Windows.Media.Colors.Black, 0.18);
    public static readonly Brush WhiteBrush = Brand.Solid(System.Windows.Media.Colors.White);
    public static readonly Brush BlushBrush = Brand.Solid(Brand.Blush);
    public static readonly Brush SmokeBrush = Brand.Solid(Brand.Smoke);

    // ---------------------------------------------------------------- v1.1: one body, soft fur

    /// <summary>
    /// The torso as one shape: body, a neck under the head and rounded shoulders, so the head, chest and front
    /// legs read as one animal instead of a ball on a cone.
    /// </summary>
    public static readonly Geometry Torso = Freeze(new CombinedGeometry(GeometryCombineMode.Union, BrandGeometry.Body,
        new CombinedGeometry(GeometryCombineMode.Union, new EllipseGeometry(new System.Windows.Point(240, 212), 54, 25),
            new CombinedGeometry(GeometryCombineMode.Union,
                new EllipseGeometry(new System.Windows.Point(205, 254), 27, 33),
                new EllipseGeometry(new System.Windows.Point(275, 254), 27, 33)))).GetFlattenedPathGeometry(0.4, ToleranceType.Absolute));

    /// <summary>Cheap clip for the collar: the neck, so the collar's ends tuck behind it.</summary>
    public static readonly Geometry NeckClip = Freeze(new EllipseGeometry(new System.Windows.Point(240, 224), 55, 30));

    // fur-edged outlines (built once; drawing them costs the same as a smooth shape)
    public static readonly Geometry TorsoFur = FurEdge(Torso, spacing: 13, amp: 4.2, seed: 1);
    public static readonly Geometry HeadFur = FurEdge(BrandGeometry.Head, spacing: 12, amp: 2.6, seed: 2);
    public static readonly Geometry HaunchLFur = FurEdge(BrandGeometry.HaunchL, spacing: 12, amp: 3.2, seed: 3);
    public static readonly Geometry HaunchRFur = FurEdge(BrandGeometry.HaunchR, spacing: 12, amp: 3.2, seed: 4);

    // rim light: the same fur shape, a touch larger, filled behind it (a fill is far cheaper than a stroke)
    public static readonly Geometry TorsoRim = Scaled(TorsoFur, 1.014, 1.008, 240, 330);
    public static readonly Geometry HeadRim = Scaled(HeadFur, 1.018, 1.016, 240, 160);

    private static Geometry Scaled(Geometry g, double sx, double sy, double cx, double cy)
    {
        var s = new GeometryGroup { Children = { g }, Transform = new ScaleTransform(sx, sy, cx, cy) };
        s.Freeze();
        return s;
    }

    /// <summary>
    /// Replaces a smooth outline with soft tufts: the edge is resampled every <paramref name="spacing"/> units and
    /// each piece bulges outward by about <paramref name="amp"/> units, leaning a little downward like fur.
    /// Tufts stay above ~5 units so they don't shimmer at the real size (0.54 px per unit).
    /// </summary>
    private static Geometry FurEdge(Geometry shape, double spacing, double amp, int seed)
    {
        var flat = shape.GetFlattenedPathGeometry(0.3, ToleranceType.Absolute);
        var result = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var c = result.Open())
        {
            foreach (var fig in flat.Figures)
            {
                var pts = new List<System.Windows.Point> { fig.StartPoint };
                foreach (var seg in fig.Segments)
                    switch (seg)
                    {
                        case PolyLineSegment pl: pts.AddRange(pl.Points); break;
                        case LineSegment l: pts.Add(l.Point); break;
                    }
                if (pts.Count < 3) continue;

                // resample at even spacing along the outline
                var even = new List<System.Windows.Point> { pts[0] };
                var cur = pts[0];
                var need = spacing;
                for (var i = 1; i <= pts.Count; i++)
                {
                    var next = pts[i % pts.Count];
                    var left = (next - cur).Length;
                    while (left >= need)
                    {
                        var dir = next - cur;
                        dir.Normalize();
                        cur += dir * need;
                        even.Add(cur);
                        left -= need;
                        need = spacing;
                    }
                    need -= left;
                    cur = next;
                }
                if ((even[^1] - even[0]).Length < spacing * 0.5) even.RemoveAt(even.Count - 1);
                if (even.Count < 4) continue;

                double area = 0;
                for (var i = 0; i < even.Count; i++)
                {
                    var p = even[i];
                    var q = even[(i + 1) % even.Count];
                    area += p.X * q.Y - q.X * p.Y;
                }
                var cw = area > 0;

                c.BeginFigure(even[0], true, true);
                for (var i = 0; i < even.Count; i++)
                {
                    var a = even[i];
                    var b = even[(i + 1) % even.Count];
                    var d = b - a;
                    if (d.Length < 1e-6) continue;
                    d.Normalize();
                    var n = cw ? new System.Windows.Vector(d.Y, -d.X) : new System.Windows.Vector(-d.Y, d.X);
                    var k = 0.75 + 0.5 * Hash(i, seed);                 // uneven, like real fur
                    var mid = a + (b - a) / 2;
                    var ctrl = mid + n * (amp * k) + new System.Windows.Vector(0, amp * 0.35);
                    c.QuadraticBezierTo(ctrl, b, true, true);
                }
            }
        }
        result.Freeze();
        return result;
    }

    private static double Hash(int i, int seed)
    {
        var x = Math.Sin(i * 12.9898 + seed * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static Geometry Freeze(Geometry g)
    {
        g.Freeze();
        return g;
    }

    /// <summary>Six small fur tufts falling over the collar's lower edge.</summary>
    private static Geometry BuildCollarTufts()
    {
        var sb = new StringBuilder();
        var xs = new[] { 206, 218, 228, 252, 262, 274 };
        for (var i = 0; i < xs.Length; i++)
        {
            double x = xs[i], t = (x - 184) / 112, y = (1 - t) * (1 - t) * 219 + 2 * (1 - t) * t * 246 + t * t * 219;
            var lift = (i % 2) * 2;
            sb.Append(FormattableString.Invariant(
                $"M {x - 5:0.##} {y + 3:0.##} Q {x - 1:0.##} {y - 3 - lift:0.##} {x + 1:0.##} {y - 5 - lift:0.##} Q {x + 2:0.##} {y - 1:0.##} {x + 5:0.##} {y + 3:0.##} Z "));
        }
        return Parse(sb.ToString());
    }

    /// <summary>The keyboard case: a rounded trapezoid, narrower on the cat's side.</summary>
    private static Geometry BuildCase()
    {
        const double x = KeyboardLayout.CenterX;
        var tw = KeyboardLayout.Width * KeyboardLayout.TopScale / 2 + 9;
        var bw = KeyboardLayout.Width / 2 + 10;
        var t0 = KeyboardLayout.Top - 4;
        var b0 = KeyboardLayout.Bottom + 3;
        return Parse(string.Format(CultureInfo.InvariantCulture,
            "M {0} {2} L {1} {2} Q {3} {2} {4} {5} L {6} {7} Q {6} {8} {9} {8} L {10} {8} Q {11} {8} {11} {7} L {12} {5} Q {13} {2} {0} {2} Z",
            x - tw + 6, x + tw - 6, t0, x + tw, x + tw + 1, t0 + 6, x + bw, b0 - 6, b0, x + bw - 6, x - bw + 6, x - bw, x - tw - 1, x - tw));
    }
}
