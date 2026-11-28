using Siamak.Core.Rig;
using static Siamak.Core.Rig.Easing;

namespace Siamak.Core.Behavior;

public enum ActionKind { Yawn, Meow, Boop, SlowBlink, Wake }

/// <summary>A short timed expression laid over the current targets (design.md §11.3).</summary>
public sealed class CatAction(ActionKind kind, double start, Action? done = null)
{
    public ActionKind Kind { get; } = kind;
    public double Start { get; } = start;
    public Action? Done { get; } = done;

    public double Duration => Kind switch
    {
        ActionKind.Yawn => 2.2,
        ActionKind.Meow => 0.7,
        ActionKind.Boop => 0.8,
        ActionKind.SlowBlink => 1.8,
        _ => 0.9,
    };

    /// <summary>Applies the action at progress p (0..1) on top of the targets.</summary>
    public void Apply(CatParams t, double p)
    {
        switch (Kind)
        {
            case ActionKind.Yawn:
            {
                var e = Trap(p, 0.3, 0.3);
                t.Mouth = e;
                t.Open = Lerp(t.Open, 0.05, e);
                t.Squint = Lerp(t.Squint, 0.7, e);
                t.EarL += 16 * e;
                t.EarR += 16 * e;
                t.Flat = Lerp(t.Flat, 0.85, e);
                t.Hy -= 5 * e;
                t.Tilt -= 4 * e;
                t.Whisk = Lerp(t.Whisk, -0.8, e);
                t.Smile = 0;
                break;
            }
            case ActionKind.Meow:
            {
                var e = Math.Sin(Math.PI * p);
                t.Mouth = 0.55 * e;
                t.EarL -= 7 * e;
                t.EarR -= 7 * e;
                t.Hy -= 4 * e;
                t.Pupil = Math.Max(t.Pupil, 0.6);
                t.Smile = 0;
                break;
            }
            case ActionKind.Boop:
            {
                var e = p < 0.12 ? Ease(p / 0.12) : Ease(1 - (p - 0.12) / 0.88);
                t.Open *= 1 - e;
                t.Squint = Math.Max(t.Squint, e);
                t.EarL += 26 * e;
                t.EarR += 26 * e;
                t.Flat = Lerp(t.Flat, 0.78, e);
                t.Hy -= 5 * e;
                t.NoseS = 1 + 0.28 * Math.Sin(p * 30) * (1 - p);
                t.Whisk = Lerp(t.Whisk, -1, e);
                t.Smile = Lerp(t.Smile, 0.6, e);
                break;
            }
            case ActionKind.SlowBlink:
            {
                var e = Trap(p, 0.35, 0.4);
                t.Open = Math.Min(t.Open, Lerp(1, 0.12, e));
                t.Squint = Math.Max(t.Squint, 0.35 * e);
                t.Smile = Lerp(t.Smile, 0.6, e);
                break;
            }
            case ActionKind.Wake:
                t.Tilt += 10 * Math.Sin(p * Math.PI * 6) * (1 - p);
                t.Open = Lerp(0.4, 1.1, Ease(p));
                t.EarL -= 6 * (1 - p);
                t.EarR -= 6 * (1 - p);
                t.Pupil = Math.Max(t.Pupil, 0.8 * (1 - p));
                break;
        }
    }
}
