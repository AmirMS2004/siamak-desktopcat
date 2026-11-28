using Siamak.Core.Scene;

namespace Siamak.Core.Behavior;

/// <summary>One front paw: follows its target, lifts while travelling, squashes while pressing.</summary>
public sealed class Paw
{
    public Paw(Vec rest)
    {
        Rest = rest;
        X = TargetX = rest.X;
        Y = TargetY = rest.Y;
    }

    public Vec Rest { get; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public double TargetX { get; set; }
    public double TargetY { get; set; }
    public bool Held { get; set; }

    /// <summary>The key this paw is pressing (or last pressed).</summary>
    public string? KeyId { get; set; }

    /// <summary>Simulation time this paw last pressed a key.</summary>
    public double LastUsed { get; set; } = -99;
    public double Press { get; private set; }
    public double Lift { get; private set; }

    public void GoRest()
    {
        TargetX = Rest.X;
        TargetY = Rest.Y;
    }

    public void Update(double dt, bool pressing)
    {
        X += (TargetX - X) * (1 - Math.Exp(-dt * 20));
        Y += (TargetY - Y) * (1 - Math.Exp(-dt * 20));
        Press += ((pressing ? 1 : 0) - Press) * (1 - Math.Exp(-dt * 35));
        Lift = Math.Min(1, Math.Sqrt((TargetX - X) * (TargetX - X) + (TargetY - Y) * (TargetY - Y)) / 16);
    }

    /// <summary>Where the paw is drawn: lifted 9 units while travelling, pressed 3 units down.</summary>
    public Vec DrawPoint => new(X, Y - 9 * Lift + 3 * Press);
}
