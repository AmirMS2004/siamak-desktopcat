using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Siamak.Core.Behavior;
using Siamak.Core.Rig;
using Siamak.Core.Scene;
using Siamak.Core.Settings;
using static Siamak.Core.Rig.Easing;

namespace Siamak.App.Rendering;

/// <summary>
/// Draws the whole scene from the rig's parameters (design.md §1–9, §10.1). Port of render() in
/// assets/brand/brand-sheet.html: only geometry, transforms, clips, opacity and simple gradients.
/// </summary>
internal sealed class CatRenderer
{
    private static readonly Color Ink = Brand.Hex("#0A090D");
    private static readonly Typeface MonoBold = new(new FontFamily("JetBrains Mono, Consolas"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Typeface RoundBlack = new(new FontFamily("Nunito, Segoe UI Black, Segoe UI"), FontStyles.Normal, FontWeights.ExtraBold, FontStretches.Normal);

    private readonly Coat _coat;
    private readonly Brush _paw, _tail, _caseTop, _caseLip, _mouseBody, _mouseLip, _mouseTop, _highlight, _highlightSoft;
    private readonly Pen _caseOutline;
    private readonly KeyboardLook _look;
    private readonly Pen _armEdge;          // v1.1: limb edges
    private readonly Brush _rim;            // v1.1: soft rim light
    private readonly Brush _chinShade;
    private readonly Brush _fur, _base, _earIn, _iris, _collar, _bell, _pupil, _white95, _white55, _pad, _nose, _noseShine;
    private readonly Brush _mouthHole = Brand.Solid(Brand.Hex("#3A1C27")), _tongue = Brand.Solid(Brand.Hex("#E68C9C"));
    private readonly Pen _eyeLine, _lash, _lidShadow, _closedEye, _whisker, _mouth, _tuftLine, _haunchLine, _chestLine, _edge;
    private readonly Pen _stitch, _collarEdge, _ring, _bellSlit, _toeLine, _toeBack, _knuckle, _toeShine;
    private readonly Dictionary<string, FormattedText> _legends = [];
    private readonly Dictionary<string, (Brush Top, Brush Skirt)> _keyBrushes = [];

    public CatRenderer(Coat coat, KeyboardLook? look = null)
    {
        _coat = coat;
        _look = look ?? KeyboardLook.Default;
        var light = Brand.Hex(coat.Light);
        var @base = Brand.Hex(coat.Base);
        var shade = Brand.Hex(coat.Shade);

        _fur = Brand.Fur(light, @base, shade);
        _paw = coat.Paw is { } pawHex ? Brand.Solid(Brand.Hex(pawHex)) : _fur;
        // a thin lighter rim keeps a dark cat readable on a dark desktop; a light cat gets a soft darker edge
        // just a touch lighter than the fur: reads as soft fur on a light desktop and still separates the cat
        // from a dark one, without becoming a drawn outline
        _rim = coat.Dark ? Brand.Solid(light, 0.9) : Brand.Solid(shade, 0.3);
        _armEdge = coat.Dark ? Brand.Line(Brand.Hex(ColorMath.Lighten(coat.Light, 0.08)), 1.4, 0.45) : Brand.Line(shade, 1.2, 0.4);
        _chinShade = Brand.Solid(shade, coat.Dark ? 0.55 : 0.3);
        _tail = coat.Pattern == CoatPattern.Points && coat.Mark is { } tipHex ? Brand.Solid(Brand.Hex(tipHex)) : _fur;

        _caseTop = Brand.Solid(Brand.Hex(_look.Case));
        _caseLip = Brand.Solid(Brand.Hex(ColorMath.Darken(_look.Case, 0.5)));
        _caseOutline = Brand.Line(Brand.Hex(ColorMath.Lighten(_look.Case, 0.14)), 1.2);
        _mouseBody = Brand.Solid(Brand.Hex(_look.Mouse));
        _mouseLip = Brand.Solid(Brand.Hex(ColorMath.Darken(_look.Mouse, 0.5)));
        _mouseTop = Brand.Solid(Brand.Hex(ColorMath.Lighten(_look.Mouse, 0.08)));
        _highlight = Brand.Solid(Brand.Hex(_look.Highlight));
        _highlightSoft = Brand.Solid(Brand.Hex(ColorMath.Lighten(_look.Highlight, 0.45)));
        _base = Brand.Solid(@base);
        _earIn = Radial(Color.FromArgb((byte)(coat.Dark ? 140 : 204), 0xD9, 0x88, 0x94), Color.FromArgb(0, 0xD9, 0x88, 0x94), new Point(0.4, 0.7), 0.8);
        _iris = Radial3(Brand.Hex("#FFE08A"), Brand.Amber, Brand.Hex("#B9790C"), new Point(0.5, 0.45), 0.62, 0.55);
        _bell = Radial3(Brand.Hex("#FFE9A8"), Brand.Amber, Brand.Hex("#9C6A0B"), new Point(0.35, 0.3), 0.75, 0.5);
        var collar = new LinearGradientBrush(Brand.Hex("#2BC0B8"), Brand.TurquoiseDark, 90);
        collar.Freeze();
        _collar = collar;
        _pupil = Brand.Solid(Ink);
        _white95 = Brand.Solid(Colors.White, 0.95);
        _white55 = Brand.Solid(Colors.White, 0.55);
        _pad = Brand.Solid(light, coat.Dark ? 0.28 : 0.35);
        var lightFace = !coat.Dark || coat.Pattern is CoatPattern.Tuxedo or CoatPattern.Bicolor;
        _nose = Brand.Solid(Brand.Hex(coat.Nose ?? (lightFace ? "#D98894" : "#3E3644")));
        _noseShine = Brand.Solid(Colors.White, 0.35);

        _eyeLine = Brand.Line(Ink, 1.8);
        _lash = Brand.Line(Ink, 2.2);
        _lidShadow = Brand.Line(Brand.Hex("#B9790C"), 4, 0.35);
        _closedEye = Brand.Line(Brand.Hex(coat.Dark ? "#77708A" : "#3A3440"), 3);
        _whisker = Brand.Line(Brand.Hex(coat.Whisker ?? (coat.Dark ? "#B4AEBF" : "#8A8595")), 1.25, 0.85);
        _mouth = Brand.Line(Brand.Hex(lightFace ? "#8A6E74" : "#5A5266"), 1.9);
        _tuftLine = Brand.Line(Brand.Hex("#D9D3DF"), 1.3, coat.Dark ? 0.55 : 0.35);
        _haunchLine = Brand.Line(shade, 2, 0.5);
        _chestLine = Brand.Line(light, 1.6, 0.45);
        _edge = Brand.Line(coat.Dark ? light : shade, 1.5, 0.75);
        _stitch = new Pen(Brand.Solid(Brand.Hex("#7FE0D9"), 0.7), 1.2) { DashStyle = new DashStyle([2.5, 2.5], 0) };
        _stitch.Freeze();
        _collarEdge = Brand.Line(Brand.Hex("#0A4F4B"), 1.5, 0.7);
        _ring = Brand.Line(Brand.Honey, 1.8);
        _bellSlit = Brand.Line(Brand.Hex("#7A5208"), 1.5);
        var toe = Brand.Hex(coat.Dark ? coat.Light : "#B9AFA0");
        _toeLine = Brand.Line(toe, 1.3, 0.8);
        _toeBack = Brand.Line(Brand.Hex(coat.Dark ? "#7A7390" : "#B9AFA0"), 1.3);
        _knuckle = Brand.Line(Brand.Hex(coat.Dark ? "#7A7390" : "#B9AFA0"), 1.1, 0.6);
        _toeShine = Brand.Line(coat.Dark ? Brand.Hex("#8E87A3") : Colors.White, 1.2, 0.7);

        foreach (var k in KeyboardLayout.Keys)
        {
            var (top, skirt, ink) = KeyColours(k.Kind);
            _keyBrushes[k.Id] = (Brand.Solid(top), Brand.Solid(skirt));
            if (string.IsNullOrEmpty(k.Label) || !_look.Letters) continue;
            var size = (k.Label.Length > 1 && k.Label != "esc" ? 6 : 5.6) * k.Scale;
            _legends[k.Id] = new FormattedText(k.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, MonoBold, size, Brand.Solid(ink), 1.0)
            { TextAlignment = TextAlignment.Center };
        }
    }

    /// <param name="pixelsPerUnit">Screen pixels per scene unit, so bubbles keep a readable size.</param>
    public void Draw(DrawingContext dc, CatSimulation sim, double pixelsPerUnit)
    {
        var p = sim.Rig.Current;
        var t = sim.Time;
        var br = sim.Breath;

        // the torso leans a little towards far-reaching paws (around the hips); keyboard and mouse stay put
        var lean = new RotateTransform(sim.Lean, SceneLayout.BreathPivot.X, SceneLayout.BreathPivot.Y);
        dc.PushTransform(lean);
        DrawTail(dc, p, sim.TailPhase);
        DrawBody(dc, br);
        dc.Pop();
        DrawKeyboard(dc, sim.LitKeys);
        DrawMouse(dc, sim);

        var purr = p.Purr * 0.7 * Math.Sin(t * 2 * Math.PI * 23);
        var hx = p.Hx;
        var hy = p.Hy - 2.2 * br + purr;
        var cover = p.Cover;

        if (cover <= 0.001) DrawArms(dc, sim, p, hx, hy, high: false, lean);

        var head = new TransformGroup();
        head.Children.Add(new RotateTransform(p.Tilt, SceneLayout.HeadPivot.X, SceneLayout.HeadPivot.Y));
        head.Children.Add(new TranslateTransform(hx, hy));
        head.Children.Add(lean);
        dc.PushTransform(head);
        DrawEars(dc, p);
        DrawHeadShape(dc, p);
        DrawFace(dc, sim, p, t);
        dc.Pop();

        dc.PushTransform(lean);
        DrawBell(dc, sim.Rig.Bell);
        dc.Pop();
        if (cover > 0.001) DrawArms(dc, sim, p, hx, hy, high: true, lean);
        DrawZzz(dc, p.Zzz, t);
        DrawBubbles(dc, sim, pixelsPerUnit);
    }

    // ---------------------------------------------------------------- key bubbles (design.md §8.5)

    private static readonly Typeface PersianBold = new(new FontFamily("Vazirmatn, Tahoma, Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Brush BubbleFill = Brand.Solid(Brand.Hex("#FFFDF8"));
    private static readonly Brush BubbleShadow = Brand.Solid(Brand.Night, 0.18);
    private static readonly Pen BubbleLine = Brand.Line(Brand.Night, 1.5);
    private static readonly Brush BubbleInk = Brand.Solid(Brand.Night);
    private readonly Dictionary<KeyBubble, (FormattedText Text, Geometry Shape)> _bubbleCache = [];

    private void DrawBubbles(DrawingContext dc, CatSimulation sim, double pixelsPerUnit)
    {
        // forget bubbles that are gone
        foreach (var gone in _bubbleCache.Keys.Where(b => !sim.Bubbles.Contains(b)).ToList()) _bubbleCache.Remove(gone);

        var screenFix = Clamp(1.1 / Math.Max(pixelsPerUnit, 1e-3), 1, 3); // ~11px text however small the cat
        foreach (var b in sim.Bubbles)
        {
            if (!_bubbleCache.TryGetValue(b, out var look))
            {
                var fa = b.IsPersian;
                var text = new FormattedText(b.Label, CultureInfo.CurrentUICulture,
                    fa ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                    fa ? PersianBold : MonoBold, fa ? 11 : 10, BubbleInk, 1.0) { TextAlignment = TextAlignment.Center };
                var w = Math.Max(20, (fa ? 7.4 : 6.2) * new StringInfo(b.Label).LengthInTextElements + 13);
                look = (text, BubbleShape(w, 18, 6));
                _bubbleCache[b] = look;
            }

            var (scale, x, y, tilt, opacity) = b.At(sim.Time);
            var tr = new TransformGroup();
            tr.Children.Add(new ScaleTransform(scale * screenFix, scale * screenFix));
            tr.Children.Add(new RotateTransform(tilt));
            tr.Children.Add(new TranslateTransform(x, y));
            dc.PushTransform(tr);
            dc.PushOpacity(opacity);
            dc.PushTransform(new TranslateTransform(0, 2.2));
            dc.DrawGeometry(BubbleShadow, null, look.Shape);
            dc.Pop();
            dc.DrawGeometry(BubbleFill, BubbleLine, look.Shape);
            dc.DrawText(look.Text, new Point(0, -9 - look.Text.Height / 2 + (b.IsPersian ? 0.8 : 0.2)));
            dc.Pop();
            dc.Pop();
        }
    }

    /// <summary>Rounded box with a small tail pointing down at the key; the tail tip is the origin.</summary>
    private static Geometry BubbleShape(double w, double h, double r)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            double l = -w / 2, rr = w / 2;
            c.BeginFigure(new Point(l + r, -h), true, true);
            c.LineTo(new Point(rr - r, -h), true, true);
            c.QuadraticBezierTo(new Point(rr, -h), new Point(rr, -h + r), true, true);
            c.LineTo(new Point(rr, -r), true, true);
            c.QuadraticBezierTo(new Point(rr, 0), new Point(rr - r, 0), true, true);
            c.LineTo(new Point(4.5, 0), true, true);
            c.LineTo(new Point(0, 5.5), true, true);
            c.LineTo(new Point(-4.5, 0), true, true);
            c.LineTo(new Point(l + r, 0), true, true);
            c.QuadraticBezierTo(new Point(l, 0), new Point(l, -r), true, true);
            c.LineTo(new Point(l, -h + r), true, true);
            c.QuadraticBezierTo(new Point(l, -h), new Point(l + r, -h), true, true);
        }
        g.Freeze();
        return g;
    }

    // ---------------------------------------------------------------- body

    private void DrawTail(DrawingContext dc, CatParams p, double phase)
    {
        var (left, right, tip) = Shapes.Tail(p.TailA, phase);
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(P(left[0]), true, true);
            for (var i = 1; i < left.Length; i++) c.LineTo(P(left[i]), true, true);
            c.QuadraticBezierTo(P(tip), P(right[^1]), true, true);
            for (var i = right.Length - 2; i >= 0; i--) c.LineTo(P(right[i]), true, true);
        }
        g.Freeze();
        dc.DrawGeometry(_tail, null, g);
    }

    private void DrawBody(DrawingContext dc, double br)
    {
        var bp = SceneLayout.BreathPivot;
        // breathing lifts the chest a little; a pure move (not a scale) lets WPF reuse the drawn shapes
        dc.PushTransform(new TranslateTransform(0, -1.6 * br));

        // one soft-edged torso (body + neck + shoulders), rim light first so only its outer half shows
        dc.DrawGeometry(_rim, null, Geo.TorsoRim);
        dc.DrawGeometry(_fur, null, Geo.TorsoFur);
        DrawPattern(dc, body: true);
        dc.DrawGeometry(_fur, null, Geo.HaunchLFur);
        dc.DrawGeometry(_fur, null, Geo.HaunchRFur);
        dc.DrawGeometry(null, _haunchLine, Geo.HaunchLines);
        dc.DrawGeometry(null, _chestLine, Geo.ChestLines);

        // the collar wraps behind the neck: clipped to the torso; the chin casts a soft shade on it
        dc.PushClip(Geo.NeckClip);
        dc.DrawGeometry(_collar, null, BrandGeometry.Collar);
        dc.DrawGeometry(null, _stitch, Geo.Stitch);
        dc.DrawGeometry(null, _collarEdge, Geo.CollarEdge);
        dc.DrawGeometry(_fur, null, Geo.CollarTufts);
        dc.DrawEllipse(_chinShade, null, new Point(240, 222), 50, 9);
        dc.Pop();

        dc.Pop();
    }

    // ---------------------------------------------------------------- keyboard and mouse

    private DrawingGroup? _keyboardCache;

    private void DrawKeyboard(DrawingContext dc, HashSet<string> lit)
    {
        // The keyboard at rest never changes: draw it once into a frozen drawing, then only redraw pressed keys.
        if (_keyboardCache is null)
        {
            _keyboardCache = new DrawingGroup();
            using (var kc = _keyboardCache.Open())
            {
                kc.PushTransform(new TranslateTransform(0, 7));
                kc.DrawGeometry(_caseLip, null, Geo.KeyboardCase);
                kc.Pop();
                kc.DrawGeometry(_caseTop, _caseOutline, Geo.KeyboardCase);
                foreach (var k in KeyboardLayout.Keys)
                {
                    var (top, skirt) = _keyBrushes[k.Id];
                    kc.DrawRoundedRectangle(skirt, null, new Rect(k.Cx - k.Width / 2, k.Cy - k.Height / 2, k.Width, k.Height), 2.6, 2.6);
                    DrawKeyTop(kc, k, top);
                }
            }
            _keyboardCache.Freeze();
        }
        dc.DrawDrawing(_keyboardCache);

        foreach (var id in lit)
        {
            var k = KeyboardLayout.Find(id);
            if (k is null) continue;
            var (_, skirt) = _keyBrushes[k.Id];
            dc.DrawRoundedRectangle(skirt, null, new Rect(k.Cx - k.Width / 2, k.Cy - k.Height / 2, k.Width, k.Height), 2.6, 2.6);
            dc.PushTransform(new TranslateTransform(0, 1.6 * k.Scale));
            DrawKeyTop(dc, k, k.Kind == KeyKind.Escape ? _highlightSoft : _highlight);
            dc.Pop();
        }
    }

    private void DrawKeyTop(DrawingContext dc, KeyCap k, Brush top)
    {
        var s = k.Scale;
        dc.DrawRoundedRectangle(top, null,
            new Rect(k.Cx - k.Width / 2 + 1.5 * s, k.Cy - k.Height / 2 + 0.6, k.Width - 3 * s, k.Height - 3.4 * s), 2.2, 2.2);
        if (_legends.TryGetValue(k.Id, out var text))
        {
            // legends face the cat, so they are upside down for us
            dc.PushTransform(new RotateTransform(180, k.Cx, k.Cy - 0.6));
            dc.DrawText(text, new Point(k.Cx, k.Cy - 0.6 - text.Height / 2));
            dc.Pop();
        }
    }

    private void DrawMouse(DrawingContext dc, CatSimulation sim)
    {
        var m = SceneLayout.Mouse;
        var off = sim.MouseOffset;
        var t = new TransformGroup();
        t.Children.Add(new RotateTransform(SceneLayout.MouseRotation));
        t.Children.Add(new TranslateTransform(m.X + off.X, m.Y + off.Y));
        dc.PushTransform(t);
        dc.DrawEllipse(Geo.Shadow12, null, new Point(0, 15), 15, 7);
        dc.PushTransform(new TranslateTransform(0, 4));
        dc.DrawGeometry(_mouseLip, null, Geo.MouseShell);
        dc.Pop();
        dc.DrawGeometry(_mouseBody, null, Geo.MouseShell);
        dc.DrawGeometry(_mouseTop, null, Geo.MouseTop);
        dc.DrawEllipse(Geo.LedBrush, null, new Point(0, -10), 1.3, 1.3);
        // the cat's left button is on our right; its right button on our left
        switch (sim.MouseButtonLit)
        {
            case MouseButton.Left: dc.DrawGeometry(_highlight, null, Geo.MouseButtonCatLeft); break;
            case MouseButton.Right: dc.DrawGeometry(_highlight, null, Geo.MouseButtonCatRight); break;
        }
        dc.DrawGeometry(null, Geo.MouseSplitPen, Geo.MouseSplit);
        var wheelLit = sim.WheelLit || sim.MouseButtonLit == MouseButton.Middle;
        dc.DrawRoundedRectangle(wheelLit ? _highlight : Geo.TurquoiseBrush, null, new Rect(-2, 7.5, 4, 8), 2, 2);
        dc.Pop();
    }

    // ---------------------------------------------------------------- arms and paws

    private void DrawArms(DrawingContext dc, CatSimulation sim, CatParams p, double hx, double hy, bool high, RotateTransform lean)
    {
        // shoulders ride on the leaning torso; paws stay where they press
        Vec Lean(Vec v) { var q = lean.Transform(new Point(v.X, v.Y)); return new Vec(q.X, q.Y); }
        DrawArm(dc, sim.PawL, Lean(SceneLayout.ShoulderL), Lean(SceneLayout.EyeL), -1, 0, p, hx, hy, high);
        DrawArm(dc, sim.PawR, Lean(SceneLayout.ShoulderR), Lean(SceneLayout.EyeR), 1, 0.14, p, hx, hy, high);
    }

    private void DrawArm(DrawingContext dc, Paw paw, Vec sh, Vec eye, int side, double delay,
                         CatParams p, double hx, double hy, bool high)
    {
        var at = paw.DrawPoint;
        double px = at.X, py = at.Y, rot = 0, sc = 1, back = 0;
        double ex = (sh.X + px) / 2 + side * 5, ey = (sh.Y + py) / 2;

        if (high)
        {
            // each paw follows its own eased timeline; the right one starts a little later
            var c = Clamp((p.Cover - delay) / (1 - delay));
            var e = Ease(c);
            double tx = eye.X + hx + p.LookX * 6.5 - side * 1.5, ty = eye.Y + hy + p.LookY * 4.5 + 5;
            double mx = sh.X + side * 8, my = 272;            // up in front of the chest
            px = (1 - e) * (1 - e) * paw.X + 2 * (1 - e) * e * mx + e * e * tx;
            py = (1 - e) * (1 - e) * paw.Y + 2 * (1 - e) * e * my + e * e * ty;
            ex = Lerp(ex, sh.X + side * 30, e);               // elbows swing outwards
            ey = Lerp(ey, 226, e);
            rot = -side * 12 * e;
            sc = 1 + 0.16 * e;
            back = Clamp((c - 0.4) / 0.4);                    // back of the paw, toes up
        }

        Vec[] tube;
        if (high)
            tube = Shapes.ArmTube(sh, new Vec(ex, ey), new Vec(px, py));
        else
        {
            // v1.1 rig: sliding shoulder, bending elbow, depth instead of stretch
            var pose = ArmRig.Solve(sh, new Vec(px, py), side);
            tube = Shapes.ArmTube(pose.Shoulder, pose.Elbow, pose.Wrist, pose.ShoulderWidth, pose.ElbowWidth, pose.WristWidth);
            sc = pose.PawScale;
        }
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(P(tube[0]), true, true);
            ctx.QuadraticBezierTo(P(tube[1]), P(tube[2]), true, true);
            ctx.LineTo(P(tube[3]), true, true);
            ctx.QuadraticBezierTo(P(tube[4]), P(tube[5]), true, true);
        }
        g.Freeze();
        if (high)
            dc.DrawGeometry(_fur, _edge, g);
        else
        {
            // the leg grows out of a round shoulder, and only its outer contour is drawn: the inner side
            // melts into the chest, so it reads as a leg in front of the body, not a sleeve stuck on it
            var shoulderEnd = new Point((tube[0].X + tube[5].X) / 2, (tube[0].Y + tube[5].Y) / 2);
            var r = ((tube[0].X - tube[5].X) * (tube[0].X - tube[5].X) + (tube[0].Y - tube[5].Y) * (tube[0].Y - tube[5].Y));
            r = Math.Sqrt(r) / 2;
            dc.DrawEllipse(_fur, null, shoulderEnd, r, r);
            dc.DrawGeometry(_fur, null, g);
            var (a, b, c) = side < 0 ? (tube[0], tube[1], tube[2]) : (tube[5], tube[4], tube[3]);
            var outer = new StreamGeometry();
            using (var oc = outer.Open())
            {
                // start a little below the shoulder so the contour fades in from the chest
                var start = new Point(a.X + (b.X - a.X) * 0.35, a.Y + (b.Y - a.Y) * 0.35);
                oc.BeginFigure(start, false, false);
                oc.QuadraticBezierTo(P(b), P(c), true, true);
            }
            outer.Freeze();
            dc.DrawGeometry(null, _armEdge, outer);
        }

        var pt = new TransformGroup();
        pt.Children.Add(new ScaleTransform(sc, sc * (1 - 0.08 * paw.Press) * (1 + 0.14 * back)));
        pt.Children.Add(new RotateTransform(rot));
        pt.Children.Add(new TranslateTransform(px, py));
        if (!high) dc.DrawGeometry(Geo.Shadow18, null, Placed(new EllipseGeometry(new Point(0, 9), 14, 3.5), pt));
        // filled in scene space so the fur gradient matches the leg (not the gradient's light corner)
        dc.DrawGeometry(_paw, high ? _edge : _armEdge, Placed(Geo.Paw, pt)); // the paw keeps a soft edge on the keys
        dc.PushTransform(pt);
        if (back < 1)
        {
            dc.PushOpacity(1 - back);
            dc.DrawGeometry(null, _toeLine, Geo.ToesDown);
            dc.Pop();
        }
        if (back > 0)
        {
            dc.Pop();
            dc.PushOpacity(back);
            foreach (var (x, y) in new[] { (-10.0, -8.0), (-3.6, -11.5), (3.6, -11.5), (10.0, -8.0) })
                dc.DrawGeometry(_paw, null, Placed(new EllipseGeometry(new Point(x, y), 4.6, 5.2), pt));
            dc.PushTransform(pt);
            foreach (var (x, y) in new[] { (-10.0, -8.0), (-3.6, -11.5), (3.6, -11.5), (10.0, -8.0) })
                dc.DrawEllipse(null, _toeBack, new Point(x, y), 4.6, 5.2);
            dc.DrawGeometry(null, _knuckle, Geo.Knuckles);
            dc.DrawGeometry(null, _toeShine, Geo.ToeShine);
            dc.Pop();
        }
        dc.Pop();
    }

    // ---------------------------------------------------------------- head

    private void DrawEars(DrawingContext dc, CatParams p)
    {
        foreach (var (pivot, sg, ang, extra) in new[]
                 {
                     (SceneLayout.EarPivotL, -1, p.EarL, 0.0),
                     (SceneLayout.EarPivotR, 1, p.EarR, 2.0),
                 })
        {
            var t = new TransformGroup();
            t.Children.Add(new ScaleTransform(-sg, p.Flat));
            t.Children.Add(new RotateTransform(sg * ang + p.LookX * 7 + extra));
            t.Children.Add(new TranslateTransform(pivot.X - p.LookX * 1.5, pivot.Y));
            dc.DrawGeometry(_fur, null, Placed(Geo.Ear, t)); // scene-space fill: same shade as the head
            dc.PushTransform(t);
            // calico: one orange ear; points: dark ears
            if (_coat.Pattern == CoatPattern.Calico && sg < 0 && _coat.Mark is { } m1)
                dc.DrawGeometry(Brand.Solid(Brand.Hex(m1), 0.95), null, Geo.Ear);
            if (_coat.Pattern == CoatPattern.Points && _coat.Mark is { } tip)
                dc.DrawGeometry(Brand.Solid(Brand.Hex(tip), 0.9), null, Geo.Ear);
            dc.DrawGeometry(_earIn, null, Geo.EarIn);
            dc.DrawGeometry(null, _tuftLine, Geo.EarTuft);
            dc.Pop();
        }
    }

    private void DrawHeadShape(DrawingContext dc, CatParams p)
    {
        dc.PushTransform(new TranslateTransform(p.LookX * 2.5, p.LookY * 1.5));
        dc.DrawGeometry(_rim, null, Geo.HeadRim);
        dc.DrawGeometry(_fur, null, Geo.HeadFur);
        DrawPattern(dc, body: false);
        dc.DrawGeometry(null, _chestLine, Geo.CheekLines);
        dc.Pop();
    }

    private void DrawFace(DrawingContext dc, CatSimulation sim, CatParams p, double t)
    {
        dc.PushTransform(new TranslateTransform(p.LookX * 6.5, p.LookY * 4.5));

        dc.DrawEllipse(_pad, null, new Point(229, 188), 12, 8);
        dc.DrawEllipse(_pad, null, new Point(251, 188), 12, 8);
        if (p.Blush > 0.01)
        {
            dc.PushOpacity(p.Blush * 0.35);
            dc.DrawEllipse(Geo.BlushBrush, null, new Point(200, 180), 13, 7);
            dc.DrawEllipse(Geo.BlushBrush, null, new Point(280, 180), 13, 7);
            dc.Pop();
        }

        DrawEye(dc, SceneLayout.EyeL, mirror: false, p, sim.OpenNow);
        DrawEye(dc, SceneLayout.EyeR, mirror: true, p, sim.OpenNow);
        DrawMouth(dc, p);

        var nt = new TransformGroup();
        nt.Children.Add(new ScaleTransform(p.NoseS, 2 - p.NoseS));
        nt.Children.Add(new TranslateTransform(240, 178));
        dc.PushTransform(nt);
        dc.DrawGeometry(_nose, null, BrandGeometry.Nose);
        dc.DrawEllipse(_noseShine, null, new Point(-2.5, -4), 2.6, 1.3);
        dc.Pop();

        DrawWhiskers(dc, p, t, sim.WhiskerPhases);
        dc.Pop();
    }

    private void DrawEye(DrawingContext dc, Vec centre, bool mirror, CatParams p, double open)
    {
        var t = new TransformGroup();
        if (mirror) t.Children.Add(new ScaleTransform(-1, 1));
        t.Children.Add(new TranslateTransform(centre.X, centre.Y));
        dc.PushTransform(t);

        dc.DrawGeometry(_iris, null, BrandGeometry.Eye);
        dc.PushClip(BrandGeometry.Eye);
        dc.DrawGeometry(null, _lidShadow, Geo.LidShadow);
        var (rx, ry) = Shapes.Pupil(p.Pupil);
        var sx = mirror ? -1 : 1;
        dc.DrawEllipse(_pupil, null, new Point(p.LookX * 6.5 * sx, p.LookY * 4.2), rx, ry);
        dc.DrawEllipse(_white95, null, new Point(6, -6), 3, 3);
        dc.DrawEllipse(_white55, null, new Point(-8, 5), 1.4, 1.4);

        var yl = Shapes.LowerLidY(p.Squint);
        dc.DrawGeometry(_base, null, Build(c =>
        {
            c.BeginFigure(new Point(-26, 24), true, true);
            c.LineTo(new Point(26, 24), false, false);
            c.LineTo(new Point(26, yl + 2), false, false);
            c.QuadraticBezierTo(new Point(0, yl - 6), new Point(-26, yl + 2), false, false);
        }));
        var yu = Shapes.UpperLidY(open);
        dc.DrawGeometry(_base, null, Build(c =>
        {
            c.BeginFigure(new Point(-26, -24), true, true);
            c.LineTo(new Point(26, -24), false, false);
            c.LineTo(new Point(26, yu - 1), false, false);
            c.QuadraticBezierTo(new Point(0, yu + 7), new Point(-26, yu - 1), false, false);
        }));
        dc.DrawGeometry(null, _lash, Build(c =>
        {
            c.BeginFigure(new Point(-24, yu), false, false);
            c.QuadraticBezierTo(new Point(0, yu + 7), new Point(24, yu), true, true);
        }));
        dc.Pop();

        var outline = Clamp(open * 3);
        if (outline > 0)
        {
            dc.PushOpacity(outline);
            dc.DrawGeometry(null, _eyeLine, BrandGeometry.Eye);
            dc.Pop();
        }
        var closed = Clamp(1 - open * 4);
        if (closed > 0)
        {
            dc.PushOpacity(closed);
            dc.DrawGeometry(null, _closedEye, p.Squint > 0.5 ? Geo.ClosedHappy : Geo.ClosedSleep);
            dc.Pop();
        }
        dc.Pop();
    }

    private void DrawMouth(DrawingContext dc, CatParams p)
    {
        double m = p.Mouth, s = p.Smile, cy = 192 - 3.5 * s;
        if (m > 0.02)
        {
            dc.DrawGeometry(_mouthHole, null, Geo.Parse(FormattableString.Invariant(
                $"M {231 - m * 3:0.##} 191 Q 240 {189 + m * 3:0.##} {249 + m * 3:0.##} 191 Q {248 + m * 2:0.##} {191 + 24 * m:0.##} 240 {192 + 26 * m:0.##} Q {232 - m * 2:0.##} {191 + 24 * m:0.##} {231 - m * 3:0.##} 191 Z")));
            dc.DrawEllipse(_tongue, null, new Point(240, 191 + 19 * m), 7 * m, 5 * m);
            if (m > 0.3)
                dc.DrawGeometry(Geo.WhiteBrush, null, Geo.Parse(FormattableString.Invariant(
                    $"M {233 - m * 2:0.##} 192 l 2.4 {5 * m:0.##} l 2.2 {-5 * m:0.##} Z M {247 + m * 2:0.##} 192 l -2.4 {5 * m:0.##} l -2.2 {-5 * m:0.##} Z")));
        }
        if (p.Blep > 0.05)
            dc.DrawEllipse(_tongue, null, new Point(240, 191 + 3 * p.Blep), 3.6, 3.6 * p.Blep);

        dc.DrawGeometry(null, _mouth, Build(c =>
        {
            var joint = new Point(240, 189 + m * 2);
            c.BeginFigure(new Point(240, 184), false, false);
            c.LineTo(joint, true, true);
            c.QuadraticBezierTo(new Point(236 - m * 3, 194 + m * 3), new Point(229 - m * 2, cy), true, true);
            c.BeginFigure(joint, false, false);
            c.QuadraticBezierTo(new Point(244 + m * 3, 194 + m * 3), new Point(251 + m * 2, cy), true, true);
        }));
    }

    private static StreamGeometry Build(Action<StreamGeometryContext> draw)
    {
        var g = new StreamGeometry();
        using (var c = g.Open()) draw(c);
        g.Freeze();
        return g;
    }

    private void DrawWhiskers(DrawingContext dc, CatParams p, double t, double[] phases)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            var n = 0;
            foreach (var sg in new[] { -1, 1 })
                for (var i = 0; i < 3; i++, n++)
                {
                    double ox = 240 + sg * (15 + i * 1.2), oy = 185 + i * 4.5;
                    var ang = (-0.2 + i * 0.2) + 0.1 - p.Whisk * 0.22 + 0.04 * Math.Sin(t * 1.7 + phases[n]);
                    var len = 56 - i * 4;
                    c.BeginFigure(new Point(ox, oy), false, false);
                    c.QuadraticBezierTo(
                        new Point(ox + sg * len * 0.5 * Math.Cos(ang), oy + len * 0.5 * Math.Sin(ang) + 5 - p.Whisk * 2),
                        new Point(ox + sg * len * Math.Cos(ang), oy + len * Math.Sin(ang)), true, true);
                }
        }
        g.Freeze();
        dc.DrawGeometry(null, _whisker, g);
    }

    // ---------------------------------------------------------------- bell, z's

    private void DrawBell(DrawingContext dc, double angle)
    {
        var t = new TransformGroup();
        t.Children.Add(new RotateTransform(angle));
        t.Children.Add(new TranslateTransform(SceneLayout.BellRing.X, SceneLayout.BellRing.Y));
        dc.PushTransform(t);
        dc.DrawEllipse(null, _ring, new Point(0, 3), 3.4, 3.4);
        dc.DrawEllipse(_bell, null, new Point(0, 13), 8, 8);
        dc.DrawGeometry(null, _bellSlit, Geo.BellSlit);
        dc.DrawEllipse(Geo.BellHole, null, new Point(0, 17), 1.7, 1.7);
        dc.DrawEllipse(Geo.BellShine, null, new Point(-3, 9), 2.4, 1.4);
        dc.Pop();
    }

    private static void DrawZzz(DrawingContext dc, double zzz, double t)
    {
        if (zzz < 0.01) return;
        for (var i = 0; i < 3; i++)
        {
            var ph = (t * 0.32 + i / 3.0) % 1;
            var text = new FormattedText("z", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, RoundBlack, 12 + ph * 14, Geo.SmokeBrush, 1.0);
            dc.PushOpacity(zzz * Math.Sin(ph * Math.PI));
            dc.DrawText(text, new Point(330 + ph * 42, 128 - ph * 72 - text.Baseline));
            dc.Pop();
        }
    }

    // ---------------------------------------------------------------- fur patterns (design.md §3)

    private void DrawPattern(DrawingContext dc, bool body)
    {
        var c = _coat;
        if (c.Pattern == CoatPattern.Solid || c.Mark is null) return;
        var mark = Brand.Solid(Brand.Hex(c.Mark));
        dc.PushClip(body ? BrandGeometry.Body : BrandGeometry.Head);
        switch (c.Pattern)
        {
            case CoatPattern.Stripes:
                dc.PushOpacity(0.85);
                dc.DrawGeometry(null, Brand.Line(Brand.Hex(c.Mark), body ? 8 : 5.5), body ? Geo.StripesBody : Geo.StripesHead);
                dc.Pop();
                break;
            case CoatPattern.Calico:
                var m2 = Brand.Solid(Brand.Hex(c.Mark2 ?? ColorMath.Darken(c.Mark, 0.55)));
                dc.DrawGeometry(mark, null, body ? Geo.CalicoBody1 : Geo.CalicoHead1);
                dc.DrawGeometry(m2, null, body ? Geo.CalicoBody2 : Geo.CalicoHead2);
                break;
            case CoatPattern.Tuxedo:
                dc.DrawGeometry(mark, null, body ? Geo.TuxedoBody : Geo.TuxedoHead);
                break;
            case CoatPattern.Bicolor:
                dc.DrawGeometry(mark, null, body ? Geo.BicolorBody : Geo.BicolorHead);
                break;
            case CoatPattern.Points when !body:
                dc.PushOpacity(0.85);
                dc.DrawEllipse(mark, null, new Point(240, 182), 44, 38);
                dc.Pop();
                break;
        }
        dc.Pop();
    }

    // ---------------------------------------------------------------- helpers

    private static Point P(Vec v) => new(v.X, v.Y);

    /// <summary>The geometry moved by <paramref name="t"/>, so brushes keep sampling in scene space.</summary>
    private static Geometry Placed(Geometry g, Transform t)
    {
        var placed = new GeometryGroup { Children = { g }, Transform = t };
        placed.Freeze();
        return placed;
    }

    private (Color Top, Color Skirt, Color Ink) KeyColours(KeyKind kind) => kind switch
    {
        KeyKind.Modifier => (Brand.Hex("#9893A3"), Brand.Hex("#6E697A"), Colors.White),
        KeyKind.Enter => (Brand.Turquoise, Brand.TurquoiseDark, Colors.White),
        KeyKind.Escape => (Brand.Amber, Brand.Honey, Brand.Hex("#5A3B05")),
        _ => (Brand.Hex(_look.Keys), Brand.Hex(ColorMath.Darken(_look.Keys, 0.18)),
              Brand.Hex(ColorMath.Luminance(_look.Keys) > 0.4 ? "#5A5466" : "#F4EDDF")),
    };

    private static Brush Radial(Color inner, Color outer, Point centre, double radius)
    {
        var b = new RadialGradientBrush { Center = centre, GradientOrigin = centre, RadiusX = radius, RadiusY = radius,
            GradientStops = { new GradientStop(inner, 0), new GradientStop(outer, 1) } };
        b.Freeze();
        return b;
    }

    private static Brush Radial3(Color a, Color b, Color c, Point centre, double radius, double mid)
    {
        var g = new RadialGradientBrush { Center = centre, GradientOrigin = centre, RadiusX = radius, RadiusY = radius,
            GradientStops = { new GradientStop(a, 0), new GradientStop(b, mid), new GradientStop(c, 1) } };
        g.Freeze();
        return g;
    }
}
