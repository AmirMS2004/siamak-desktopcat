namespace Siamak.Core.Rig;

/// <summary>
/// Moves the current parameters towards their targets every frame: light things (eyes, lids, mouth)
/// with exponential smoothing, heavier things (ears, head tilt, bell) with springs. Nothing jumps.
/// </summary>
public sealed class CatRig
{
    private Spring _earL, _earR, _tilt, _bell;
    private double _lastHeadX;

    public CatParams Current { get; } = new();

    /// <summary>Collar bell swing in degrees (−35..35).</summary>
    public double Bell => _bell.Value;

    public void Step(CatParams t, double dt, double time)
    {
        var c = Current;
        c.LookX = Easing.Approach(c.LookX, t.LookX, dt, 9);
        c.LookY = Easing.Approach(c.LookY, t.LookY, dt, 9);
        c.Pupil = Easing.Approach(c.Pupil, t.Pupil, dt, 4);
        c.Open = Easing.Approach(c.Open, t.Open, dt, 12);
        c.Squint = Easing.Approach(c.Squint, t.Squint, dt, 8);
        c.Flat = Easing.Approach(c.Flat, t.Flat, dt, 6);
        c.Hx = Easing.Approach(c.Hx, t.Hx, dt, 7);
        c.Hy = Easing.Approach(c.Hy, t.Hy, dt, 6);
        c.Mouth = Easing.Approach(c.Mouth, t.Mouth, dt, 16);
        c.Smile = Easing.Approach(c.Smile, t.Smile, dt, 4);
        c.Blep = Easing.Approach(c.Blep, t.Blep, dt, 5);
        c.Whisk = Easing.Approach(c.Whisk, t.Whisk, dt, 5);
        c.Purr = Easing.Approach(c.Purr, t.Purr, dt, 4);
        c.Blush = Easing.Approach(c.Blush, t.Blush, dt, 3);
        c.TailA = Easing.Approach(c.TailA, t.TailA, dt, 2);
        c.TailSpeed = Easing.Approach(c.TailSpeed, t.TailSpeed, dt, 2);
        c.Zzz = Easing.Approach(c.Zzz, t.Zzz, dt, 1.2);
        c.NoseS = Easing.Approach(c.NoseS, t.NoseS, dt, 30);

        _earL.Value = c.EarL; _earL.Step(t.EarL, dt, 170, 13); c.EarL = _earL.Value;
        _earR.Value = c.EarR; _earR.Step(t.EarR, dt, 170, 13); c.EarR = _earR.Value;
        _tilt.Value = c.Tilt; _tilt.Step(t.Tilt, dt, 70, 11); c.Tilt = _tilt.Value;

        // the paws-over-eyes timeline moves at a fixed speed; the renderer eases each paw
        c.Cover += Easing.Clamp(t.Cover - c.Cover, -dt * 1.5, dt * 1.5);

        // bell: driven by sideways head motion and purring
        var head = c.Hx + c.Tilt * 0.4;
        var headVelocity = (head - _lastHeadX) / Math.Max(dt, 1e-3);
        _lastHeadX = head;
        _bell.Velocity += (-90 * _bell.Value - 3.2 * _bell.Velocity - headVelocity * 2.2
                           + c.Purr * Math.Sin(time * 44) * 40) * dt;
        _bell.Value = Easing.Clamp(_bell.Value + _bell.Velocity * dt, -35, 35);
    }

    /// <summary>A quick ear flick: kicks the ear spring's velocity.</summary>
    public void KickEar(bool left, double amount)
    {
        if (left) _earL.Velocity += amount;
        else _earR.Velocity += amount;
    }
}
