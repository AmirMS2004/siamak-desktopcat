using Siamak.Core.Rig;

namespace Siamak.Core.Behavior;

/// <summary>
/// The little signs of life that run even when nobody touches anything (design.md §11.1):
/// blinks (sometimes double), glances around, ear flicks.
/// </summary>
public sealed class IdleLife
{
    private const double BlinkLength = 0.17;
    private const double DoubleBlinkGap = 0.25;

    private readonly Random _rng;
    private double _nextBlink, _blinkStart = -9, _nextGlance, _nextFlick;
    private bool _double;

    public IdleLife(Random rng)
    {
        _rng = rng;
        _nextBlink = Range(1, 3);
        _nextFlick = Range(3, 7);
    }

    public (double X, double Y) Glance { get; private set; }

    /// <summary>Runs the idle timers. Returns how closed the lids are from blinking (0..1).</summary>
    public double Tick(double time, CatRig rig, bool sleeping)
    {
        if (time > _nextGlance)
        {
            Glance = (Range(-0.6, 0.6), Range(-0.35, 0.25));
            _nextGlance = time + Range(1.2, 3.5);
        }

        if (time > _nextFlick)
        {
            if (sleeping)
            {
                rig.KickEar(left: true, 120);
                _nextFlick = time + Range(6, 12);
            }
            else
            {
                rig.KickEar(left: _rng.NextDouble() < 0.5, Range(260, 420));
                _nextFlick = time + Range(3, 8);
            }
        }

        if (time > _nextBlink)
        {
            _blinkStart = time;
            _double = _rng.NextDouble() < 0.22;
            _nextBlink = time + Range(2.5, 6.5);
        }

        var since = time - _blinkStart;
        return Math.Max(OneBlink(since), _double ? OneBlink(since - DoubleBlinkGap) : 0);
    }

    private static double OneBlink(double x) => x < 0 || x > BlinkLength ? 0 : Math.Sin(Math.PI * x / BlinkLength);

    private double Range(double a, double b) => a + _rng.NextDouble() * (b - a);
}
