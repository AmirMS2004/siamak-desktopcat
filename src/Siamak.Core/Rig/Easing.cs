namespace Siamak.Core.Rig;

/// <summary>Easing and smoothing helpers used by the rig (design.md §10–11).</summary>
public static class Easing
{
    public static double Clamp(double v, double min = 0, double max = 1) => Math.Max(min, Math.Min(max, v));

    public static double Lerp(double a, double b, double t) => a + (b - a) * t;

    /// <summary>Ease-in-out quad.</summary>
    public static double Ease(double t) => t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

    /// <summary>Back ease-out: overshoots a little, then settles at 1.</summary>
    public static double BackOut(double x) => 1 + 2.70158 * Math.Pow(x - 1, 3) + 1.70158 * Math.Pow(x - 1, 2);

    /// <summary>Rise during the first <paramref name="rise"/> of p, hold, fall during the last <paramref name="fall"/>.</summary>
    public static double Trap(double p, double rise, double fall) =>
        p < rise ? Ease(p / rise) : p > 1 - fall ? Ease((1 - p) / fall) : 1;

    /// <summary>Frame-rate independent exponential approach towards a target.</summary>
    public static double Approach(double current, double target, double dt, double rate) =>
        current + (target - current) * (1 - Math.Exp(-dt * rate));
}

/// <summary>A damped spring: a little overshoot, used for ears, head tilt and the collar bell.</summary>
public struct Spring
{
    public double Value;
    public double Velocity;

    public void Step(double target, double dt, double stiffness, double damping)
    {
        Velocity += ((target - Value) * stiffness - Velocity * damping) * dt;
        Value += Velocity * dt;
    }
}
