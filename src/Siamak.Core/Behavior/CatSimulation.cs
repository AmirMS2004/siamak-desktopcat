using Siamak.Core.Rig;
using Siamak.Core.Scene;

namespace Siamak.Core.Behavior;

/// <summary>
/// Everything that moves, advanced once per frame. F2 runs only the idle life;
/// reactions to the keyboard and mouse are layered on in F3/F4 by setting targets.
/// </summary>
public sealed class CatSimulation
{
    private readonly IdleLife _idle;

    public CatSimulation(int? seed = null)
    {
        var rng = seed is null ? new Random() : new Random(seed.Value);
        _idle = new IdleLife(rng);
        WhiskerPhases = Enumerable.Range(0, 6).Select(_ => rng.NextDouble() * 6).ToArray();
    }

    public CatRig Rig { get; } = new();
    public Paw PawL { get; } = new(SceneLayout.RestL);
    public Paw PawR { get; } = new(SceneLayout.RestR);

    /// <summary>Keys currently lit on the mini keyboard.</summary>
    public HashSet<string> LitKeys { get; } = [];

    public double Time { get; private set; }
    public bool Sleeping { get; set; }

    /// <summary>Upper lid after blinking is applied.</summary>
    public double OpenNow { get; private set; } = 1;
    public double Breath { get; private set; }
    public double TailPhase { get; private set; }
    public double[] WhiskerPhases { get; }

    /// <summary>Targets for this frame; start from the resting pose.</summary>
    public CatParams Targets { get; private set; } = new();

    public void Update(double dt)
    {
        dt = Math.Min(dt, 0.05);
        Time += dt;

        var t = new CatParams();
        (t.LookX, t.LookY) = _idle.Glance;
        Targets = t;

        Rig.Step(t, dt, Time);
        var blink = _idle.Tick(Time, Rig, Sleeping);

        var p = Rig.Current;
        OpenNow = Easing.Clamp(p.Open * (1 - blink), 0, 1.1);
        TailPhase += dt * p.TailSpeed;
        Breath = Math.Sin(Time * 2 * Math.PI / (Sleeping ? 4.8 : 3.4));

        PawL.Update(dt, PawL.Held);
        PawR.Update(dt, PawR.Held);
    }
}
