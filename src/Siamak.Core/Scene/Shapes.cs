using Siamak.Core.Rig;

namespace Siamak.Core.Scene;

/// <summary>The procedurally built shapes of the rig (design.md §2.4, §5, §7).</summary>
public static class Shapes
{
    public const int TailSegments = 24;
    private const double TailSegmentLength = 8.4;

    /// <summary>
    /// The tail: a 24-segment spine whose two edges form one closed shape. It narrows from base to tip,
    /// curls into a question mark, and a wave runs along it that grows towards the tip.
    /// </summary>
    public static (Vec[] Left, Vec[] Right, Vec Tip) Tail(double tailA, double phase)
    {
        double x = 290, y = 352, a = -0.18;
        var left = new Vec[TailSegments + 1];
        var right = new Vec[TailSegments + 1];
        for (var i = 0; i <= TailSegments; i++)
        {
            var w = (11.5 - 5.8 * i / TailSegments) * (1 + 0.07 * Math.Sin(i * 2.3)); // slightly tufted, not a tube
            double nx = -Math.Sin(a), ny = Math.Cos(a);
            left[i] = new Vec(x + nx * w, y + ny * w);
            right[i] = new Vec(x - nx * w, y - ny * w);
            a += -0.04 - 0.0085 * i
                 + tailA * Math.Sin(phase * 2.2 - i * 0.3) * (0.3 + (double)i / TailSegments) * 2.2;
            x += Math.Cos(a) * TailSegmentLength;
            y += Math.Sin(a) * TailSegmentLength;
        }
        return (left, right, new Vec(x + Math.Cos(a) * 5, y + Math.Sin(a) * 5));
    }

    /// <summary>
    /// An arm as a tube from shoulder, bending at the elbow (control point), to the wrist.
    /// Returns the six points of: M s+ Q e+ p+ L p- Q e- s- Z.
    /// </summary>
    public static Vec[] ArmTube(Vec shoulder, Vec elbow, Vec wrist, double ws = 13, double wm = 12.5, double wp = 10)
    {
        var (n0x, n0y) = Normal(shoulder, elbow);
        var (n1x, n1y) = Normal(elbow, wrist);
        double mx = n0x + n1x, my = n0y + n1y, ml = Math.Sqrt(mx * mx + my * my);
        if (ml < 1e-9) { mx = n0x; my = n0y; ml = 1; }
        mx /= ml; my /= ml;
        return
        [
            new(shoulder.X + n0x * ws, shoulder.Y + n0y * ws),
            new(elbow.X + mx * wm, elbow.Y + my * wm),
            new(wrist.X + n1x * wp, wrist.Y + n1y * wp),
            new(wrist.X - n1x * wp, wrist.Y - n1y * wp),
            new(elbow.X - mx * wm, elbow.Y - my * wm),
            new(shoulder.X - n0x * ws, shoulder.Y - n0y * ws),
        ];
    }

    /// <summary>Y of the upper lid's edge in eye space (−17 open .. 14 closed).</summary>
    public static double UpperLidY(double open) => -17 + 31 * (1 - Easing.Clamp(open));

    /// <summary>Y of the lower lid's edge in eye space (17 down .. −2 squinting).</summary>
    public static double LowerLidY(double squint) => 17 - 19 * squint;

    /// <summary>Pupil radii: a slit at 0, round at 1.</summary>
    public static (double Rx, double Ry) Pupil(double pupil) => (2.4 + 8 * pupil, 11.5 + 1.5 * pupil);

    private static (double X, double Y) Normal(Vec a, Vec b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, l = Math.Sqrt(dx * dx + dy * dy);
        if (l < 1e-9) return (1, 0);
        return (-dy / l, dx / l);
    }
}
