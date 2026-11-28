using Siamak.Core.Rig;

namespace Siamak.Core.Behavior;

/// <summary>
/// A speech bubble with a key's name that pops out of the pressed key and floats up (design.md §8.5).
/// The text lives only in memory and is dropped when the bubble fades.
/// </summary>
public sealed record KeyBubble(string Label, double X, double Y, double Start, double Drift, double Tilt)
{
    public const double Lifetime = 1.15;
    public const int MaxAlive = 6;

    /// <summary>Animation state at <paramref name="time"/>: scale (before screen-size correction), offset, tilt, opacity.</summary>
    public (double Scale, double X, double Y, double Tilt, double Opacity) At(double time)
    {
        var a = Math.Clamp((time - Start) / Lifetime, 0, 1);
        var pop = a < 0.16 ? Easing.BackOut(a / 0.16) : 1;
        var rise = (1 - Math.Pow(1 - a, 3)) * 40;
        var opacity = a < 0.6 ? 1 : 1 - (a - 0.6) / 0.4;
        return (0.4 + 0.6 * pop, X + Drift * a, Y - rise, Tilt * (1 - pop * 0.7), opacity);
    }

    public bool IsPersian => Label.Any(c => c is >= '؀' and <= 'ۿ');
}
