namespace Siamak.Core.Rig;

/// <summary>
/// The continuous parameters of Siamak's rig (design.md §10). Every pose and expression is a set of
/// targets for these numbers; the renderer draws only from them.
/// </summary>
public sealed class CatParams
{
    public double LookX, LookY;        // -1..1  where the cat looks
    public double Pupil = 0.35;        // 0 slit .. 1 round
    public double Open = 1;            // upper lid: 0 closed .. 1 open (up to 1.1 wide)
    public double Squint;              // lower lid rises: 0..1
    public double EarL, EarR;          // degrees: negative = forward, positive = back
    public double Flat = 1;            // ear height: 0.75 flattened .. 1
    public double Tilt;                // head tilt, degrees
    public double Hx, Hy;              // head offset
    public double Mouth;               // 0 closed .. 1 wide open
    public double Smile = 0.15;
    public double Blep;                // tongue tip out
    public double Whisk;               // -1 back (relaxed) .. 1 forward (curious)
    public double Purr;                // 0..1
    public double Blush;               // 0..1
    public double TailA = 0.02;        // tail wave amplitude
    public double TailSpeed = 1.1;     // tail wave speed
    public double Cover;               // 0..1 paws over the eyes
    public double Zzz;                 // 0..1 sleeping z's
    public double NoseS = 1;           // nose squash for "boop"

    public CatParams Copy() => (CatParams)MemberwiseClone();
}
