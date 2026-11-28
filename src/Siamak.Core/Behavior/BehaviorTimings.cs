namespace Siamak.Core.Behavior;

/// <summary>When the cat starts daydreaming and falls asleep without any input (T4.2.5: user-adjustable in F6).</summary>
public sealed record BehaviorTimings(double DaydreamAfter = 20, double SleepAfter = 60)
{
    public static BehaviorTimings Default { get; } = new();
}
