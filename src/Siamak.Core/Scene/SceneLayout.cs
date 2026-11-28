namespace Siamak.Core.Scene;

public readonly record struct Vec(double X, double Y);

/// <summary>Fixed points of the scene in scene units (design.md §1–2, §9).</summary>
public static class SceneLayout
{
    /// <summary>
    /// Scene area shown by the window: x, y, width, height. Cut tight around the mouse, tail, ears and
    /// keyboard: a transparent window costs CPU per pixel per frame.
    /// </summary>
    public static readonly (double X, double Y, double W, double H) ViewBox = (88, 30, 324, 376);

    public static readonly Vec EyeL = new(211, 150);
    public static readonly Vec EyeR = new(269, 150);
    public static readonly Vec EarPivotL = new(198, 104);
    public static readonly Vec EarPivotR = new(282, 104);
    public static readonly Vec ShoulderL = new(215, 252);
    public static readonly Vec ShoulderR = new(265, 252);
    public static readonly Vec RestL = new(222, 342);
    public static readonly Vec RestR = new(282, 342);
    public static readonly Vec HeadPivot = new(240, 214);
    public static readonly Vec BellRing = new(240, 229);
    public static readonly Vec BreathPivot = new(240, 372);

    public static readonly Vec Mouse = new(112, 356);
    public const double MouseRotation = 14;

    /// <summary>Where the paw rests on the back of the mouse.</summary>
    public static readonly Vec MousePalm = new(
        Mouse.X + 7 * Math.Sin(MouseRotation * Math.PI / 180),
        Mouse.Y - 7 * Math.Cos(MouseRotation * Math.PI / 180));
}
