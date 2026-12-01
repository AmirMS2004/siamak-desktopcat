using Siamak.Core.Rig;

namespace Siamak.Core.Behavior;

public enum CatPart { None, Nose, Head, Body }

/// <summary>Which part of the cat a point (scene units) is on: nose → boop, head → pet, body → meow / drag.</summary>
public static class CatHitTest
{
    /// <param name="lean">Torso lean in degrees around the hips (240, 372); the point is turned back by it.</param>
    public static CatPart Classify(double x, double y, CatParams p, double lean = 0)
    {
        if (lean != 0)
        {
            var a = -lean * Math.PI / 180;
            double dx = x - 240, dy = y - 372;
            (x, y) = (240 + dx * Math.Cos(a) - dy * Math.Sin(a), 372 + dx * Math.Sin(a) + dy * Math.Cos(a));
        }

        double nx = x - 240 - p.Hx - p.LookX * 6.5, ny = y - 178 - p.Hy - p.LookY * 4.5;
        if (nx * nx + ny * ny < 11 * 11) return CatPart.Nose;

        double hx = x - 240 - p.Hx, hy = y - 152 - p.Hy;
        if (hx * hx / (84.0 * 84) + hy * hy / (72.0 * 72) < 1) return CatPart.Head;

        if (x is > 170 and < 312 && y is > 196 and < 330) return CatPart.Body;
        return CatPart.None;
    }
}
