namespace Siamak.Core.Behavior;

/// <summary>What the system is doing right now, as far as Siamak's resource use is concerned.</summary>
public readonly record struct SystemConditions(
    bool SessionLocked = false,
    bool DisplayOff = false,
    bool ExclusiveFullscreen = false,
    bool Presenting = false,
    bool OnBattery = false,
    bool BatterySaver = false);

/// <summary>
/// Decides when to stop animating entirely and how many frames per second to draw otherwise.
/// Every frame of a transparent window costs CPU, so draw only as often as the motion needs.
/// </summary>
public static class PowerPolicy
{
    /// <summary>
    /// Nobody can see the cat (locked, display off, a game in exclusive fullscreen) or it must not distract
    /// (presentation mode): stop drawing and stop listening to input until this changes.
    /// </summary>
    public static bool ShouldPause(SystemConditions c) =>
        c.SessionLocked || c.DisplayOff || c.ExclusiveFullscreen || c.Presenting;

    /// <summary>Frames per second for the current activity.</summary>
    public static double FrameRate(SystemConditions c, bool busy, bool resting)
    {
        var saving = c.OnBattery || c.BatterySaver;
        if (busy) return saving ? 20 : 30;      // typing, petting, expressions, bubbles
        if (resting) return saving ? 8 : 12;    // daydreaming or asleep
        return saving ? 10 : 15;                // calm idle life: breathing, blinking, tail
    }
}
