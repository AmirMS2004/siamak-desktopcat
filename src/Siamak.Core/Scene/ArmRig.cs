using Siamak.Core.Rig;

namespace Siamak.Core.Scene;

/// <summary>Where an arm's parts are for one frame.</summary>
public readonly record struct ArmPose(Vec Shoulder, Vec Elbow, Vec Wrist, double ShoulderWidth, double ElbowWidth, double WristWidth, double PawScale);

/// <summary>
/// The front-leg rig (v1.1). The old arm was a tube from a fixed point inside the chest straight to the paw,
/// so long reaches turned it into a thin stick with no elbow. Here:
///  - the shoulder slides along the chest towards the target, so the leg comes out of the body's edge;
///  - the arm has a fixed length and bends outward at the elbow when the paw is close (simple two-bone IK);
///  - reaching towards the viewer (lower on screen) is depth, so the forearm and paw get bigger instead of
///    the arm getting longer and thinner.
/// </summary>
public static class ArmRig
{
    /// <summary>Shoulder-to-paw length the arm can cover before it would have to stretch.</summary>
    public const double Length = 118;

    public static ArmPose Solve(Vec shoulderRest, Vec target, int side)
    {
        // how far beyond the resting reach this is (resting reach ≈ 90 units)
        var reach = Dist(shoulderRest, target);
        var slide = Easing.Clamp((reach - 90) / 45);

        // the shoulder rolls out to the chest's edge on the reaching side and a little forward
        var dx = target.X - shoulderRest.X;
        var dy = target.Y - shoulderRest.Y;
        var shoulder = new Vec(
            shoulderRest.X + Math.Clamp(dx * 0.3, -28, 28) * slide,
            shoulderRest.Y + Math.Clamp((dy - 80) * 0.3, 0, 20) * slide);

        // depth: the number row is nearer the viewer than the space bar
        var depth = Easing.Clamp((target.Y - 340) / 48);
        var pawScale = 1 + 0.2 * depth;

        // two-bone bend: the shorter the reach, the more the elbow bows outward
        var len = Dist(shoulder, target);
        var half = Length / 2;
        var bend = len < Length ? Math.Sqrt(half * half - len * len / 4) : 0;
        bend = Math.Min(bend, 24);
        var mid = new Vec((shoulder.X + target.X) / 2, (shoulder.Y + target.Y) / 2);
        var along = Norm(target.X - shoulder.X, target.Y - shoulder.Y);
        var outward = new Vec(-along.Y, along.X);
        if (outward.X * side < 0) outward = new Vec(-outward.X, -outward.Y); // bow away from the body's centre
        var elbow = new Vec(mid.X + outward.X * bend * 0.55, mid.Y + outward.Y * bend * 0.55);

        // a long reach never thins the leg: forearm and paw grow with depth instead
        return new ArmPose(shoulder, elbow, target,
            ShoulderWidth: 15 + 2 * slide,
            ElbowWidth: 12.5 + 1.5 * depth,
            WristWidth: 10.5 + 2.5 * depth,
            pawScale);
    }

    private static double Dist(Vec a, Vec b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private static Vec Norm(double x, double y)
    {
        var l = Math.Sqrt(x * x + y * y);
        return l < 1e-9 ? new Vec(0, 1) : new Vec(x / l, y / l);
    }
}
