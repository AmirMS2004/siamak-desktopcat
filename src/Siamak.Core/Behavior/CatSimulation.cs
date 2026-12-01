using Siamak.Core.Rig;
using Siamak.Core.Scene;
using static Siamak.Core.Rig.Easing;

namespace Siamak.Core.Behavior;

public enum MouseButton { Left, Right, Middle }

/// <summary>
/// Everything that moves, advanced once per frame: idle life (F2), reactions to the user's keyboard
/// and mouse (F3) and the cat's behaviour and expressions (F4, design.md §11).
/// PRIVACY: only which key is down is kept, and only until it is released; nothing is recorded.
/// </summary>
public sealed class CatSimulation
{
    private const double TypingLook = 1.3;        // seconds the cat keeps looking at the keyboard
    private const double PawRestDelay = 1.3;      // seconds after a key before the paw goes back to rest
    private const double MinLit = 0.08;           // a key stays lit at least this long, even for very fast taps
    private const double MouseRecent = 1.5;       // the paw goes to the mouse if it moved this recently…
    private const double TypingBlocksMouse = 1.4; // …and that paw hasn't typed this recently
    private const double PointerRecent = 3;       // eyes follow the pointer if it moved this recently

    private readonly IdleLife _idle;
    private readonly Random _rng;
    private readonly HashSet<string> _held = [];
    private readonly Dictionary<string, double> _litSince = [];
    private readonly List<KeyBubble> _bubbles = [];

    private double _lastKey = -99, _lastMove = -99, _lastClick = -99, _lastWheel = -99, _lastKeyX = 240;
    private double _mouseX, _mouseY, _prevMouseX, _prevMouseY, _vx, _vy;
    private bool _mouseKnown, _mouseDown;
    private MouseButton _mouseButton;

    // behaviour state (design.md §11.2)
    private double _hunt, _curious, _curSide = 1, _nearSince = -1, _nextSlow, _pet, _daydream, _blepUntil = -1;
    private double _slowAfterPetAt = -1;
    private CatAction? _action;

    public CatSimulation(int? seed = null, BehaviorTimings? timings = null)
    {
        _rng = seed is null ? new Random() : new Random(seed.Value);
        _idle = new IdleLife(_rng);
        Timings = timings ?? BehaviorTimings.Default;
        WhiskerPhases = Enumerable.Range(0, 6).Select(_ => _rng.NextDouble() * 6).ToArray();
    }

    public BehaviorTimings Timings { get; set; }

    public CatRig Rig { get; } = new();

    /// <summary>The viewer's left paw (the cat's right paw: the mouse hand).</summary>
    public Paw PawL { get; } = new(SceneLayout.RestL);

    /// <summary>The viewer's right paw (the cat's left paw).</summary>
    public Paw PawR { get; } = new(SceneLayout.RestR);

    public HashSet<string> LitKeys { get; } = [];
    public IReadOnlyList<KeyBubble> Bubbles => _bubbles;

    public double Time { get; private set; }
    public bool Sleeping { get; private set; }

    /// <summary>Daydreaming amount 0..1 (no input for a while).</summary>
    public double Daydream => _daydream;

    /// <summary>A password field has focus or privacy mode is on: paws over the eyes, nothing shown.</summary>
    public bool Privacy { get; set; }

    public bool BubblesEnabled { get; set; } = true;

    /// <summary>Eyes and head follow the pointer (settings: «چشم‌ها دنبال موس»).</summary>
    public bool FollowMouse { get; set; } = true;

    /// <summary>Daydream and fall asleep when nothing happens (settings: «خیال‌بافی و خواب»).</summary>
    public bool SleepEnabled { get; set; } = true;

    /// <summary>
    /// Privacy mode (Ctrl+Alt+P): the cat only knows "left hand" or "right hand". No key lights up and no
    /// key name is shown. For sharing the screen or streaming.
    /// </summary>
    public bool PrivacyMode
    {
        get => _privacyMode;
        set
        {
            _privacyMode = value;
            if (!value) return;
            LitKeys.Clear();
            _bubbles.Clear();
        }
    }

    private bool _privacyMode;

    /// <summary>The user is holding the mouse on the cat's head.</summary>
    public bool Petting { get; private set; }

    public bool MouseMode { get; private set; }
    public Vec MouseOffset { get; private set; }
    public MouseButton? MouseButtonLit { get; private set; }
    public bool WheelLit => Time - _lastWheel < 0.25;

    /// <summary>The pointer in scene units, if known.</summary>
    public Vec? Pointer { get; set; }

    public double OpenNow { get; private set; } = 1;

    /// <summary>
    /// Torso lean in degrees (positive = towards our right), around the hips: the whole cat follows its paws
    /// a little when they reach far, so the legs don't have to stretch.
    /// </summary>
    public double Lean { get; private set; }
    public double Breath { get; private set; }
    public double TailPhase { get; private set; }
    public double[] WhiskerPhases { get; }
    public ActionKind? CurrentAction => _action?.Kind;

    /// <summary>Seconds since the last key, click or pointer move.</summary>
    public double SinceInput => Time - Math.Max(_lastMove, Math.Max(_lastKey, _lastClick));

    /// <summary>
    /// Something is moving fast right now (input in the last 2 s, petting, an expression, key bubbles or the
    /// paws travelling to the eyes), so the view should draw at its full frame rate.
    /// </summary>
    public bool Busy => SinceInput < 2 || Petting || _action is not null || _bubbles.Count > 0
                        || Rig.Current.Cover is > 0.001 and < 0.999 || PawL.Lift > 0.05 || PawR.Lift > 0.05;

    // ------------------------------------------------------------------ input

    public void KeyDown(string? keyId, string? label)
    {
        _lastKey = Time;
        Wake();
        if (Privacy || keyId is null || KeyboardLayout.Find(keyId) is not { } key) return;
        if (!_held.Add(keyId)) return; // auto-repeat

        if (!PrivacyMode) LitKeys.Add(keyId);
        _litSince[keyId] = Time;

        // The paw on that half presses it; if that paw is holding another key (e.g. Ctrl),
        // the other paw takes this one, so combos use both paws.
        var paw = key.Cx < KeyboardLayout.CenterX ? PawL : PawR;
        var other = paw == PawL ? PawR : PawL;
        if (paw.Held && !other.Held) paw = other;

        // Privacy mode: only which hand is known. The paw taps its home key; nothing lights up, no bubble.
        var target = PrivacyMode ? KeyboardLayout.Find(paw == PawL ? "J" : "F")! : key;

        paw.TargetX = target.Cx;
        paw.TargetY = target.Cy + 3;
        paw.Held = true;
        paw.KeyId = keyId;
        paw.LastUsed = Time;
        _lastKeyX = target.Cx;

        if (PrivacyMode) return;

        if (BubblesEnabled && !string.IsNullOrEmpty(label))
        {
            if (_bubbles.Count >= KeyBubble.MaxAlive) _bubbles.RemoveAt(0);
            _bubbles.Add(new KeyBubble(label, Math.Clamp(key.Cx, 120, 380), key.Cy - 7, Time,
                Drift: _rng.NextDouble() * 14 - 7, Tilt: _rng.NextDouble() * 12 - 6));
        }
    }

    public void KeyUp(string? keyId)
    {
        if (keyId is null) return;
        _held.Remove(keyId);
        foreach (var paw in new[] { PawL, PawR })
            if (paw.KeyId == keyId) paw.Held = false;
    }

    /// <summary>The real pointer moved (screen pixels).</summary>
    public void MouseMoved(double x, double y)
    {
        _lastMove = Time;
        _mouseX = x;
        _mouseY = y;
        if (!_mouseKnown) { _prevMouseX = x; _prevMouseY = y; _mouseKnown = true; }
    }

    public void MouseButtonChanged(MouseButton button, bool down)
    {
        _mouseDown = down;
        _mouseButton = button;
        if (!down) return;
        _lastMove = _lastClick = Time;
        Wake();
    }

    public void Wheel()
    {
        _lastWheel = _lastMove = Time;
        Wake();
    }

    /// <summary>The user pressed on the cat's head (and may drag along it).</summary>
    public void StartPetting() { Petting = true; Wake(); }

    public void EndPetting()
    {
        if (!Petting) return;
        Petting = false;
        _slowAfterPetAt = Time + 0.5;
    }

    public void Boop() { Wake(); Start(ActionKind.Boop); }

    public void Meow() { Wake(); Start(ActionKind.Meow); }

    public void FallAsleep() => Start(ActionKind.Yawn, () => Sleeping = true);

    private void Wake()
    {
        if (!Sleeping) return;
        Sleeping = false;
        Start(ActionKind.Wake);
    }

    private void Start(ActionKind kind, Action? done = null) => _action = new CatAction(kind, Time, done);

    // ------------------------------------------------------------------ frame

    public void Update(double dt)
    {
        dt = Math.Min(dt, 0.05);
        Time += dt;

        UpdatePointerSpeed(dt);
        if (Sleeping && Time - _lastMove < 0.1 && Math.Sqrt(_vx * _vx + _vy * _vy) > 200) Wake();
        if (Privacy) ClearKeyboard();
        ExpireLitKeys();
        _bubbles.RemoveAll(b => Time - b.Start >= KeyBubble.Lifetime);
        if (_slowAfterPetAt > 0 && Time >= _slowAfterPetAt) { _slowAfterPetAt = -1; Start(ActionKind.SlowBlink); }

        var t = Targets(dt);
        Rig.Step(t, dt, Time);
        var blink = _idle.Tick(Time, Rig, Sleeping);

        var p = Rig.Current;
        OpenNow = Clamp(p.Open * (1 - blink), 0, 1.1);
        TailPhase += dt * p.TailSpeed;
        Breath = Math.Sin(Time * 2 * Math.PI / (Sleeping ? 4.8 : 3.4));

        UpdatePaws(dt);
    }

    private CatParams Targets(double dt)
    {
        var t = new CatParams();
        var recent = FollowMouse && Time - _lastMove < PointerRecent;
        var typing = !Privacy && Time - _lastKey < TypingLook;
        // idle time counts from start-up at the earliest, so the cat doesn't yawn the moment it appears
        var idle = Time - Math.Max(0, Math.Max(_lastMove, Math.Max(_lastKey, _lastClick)));

        double dx = 0, dy = 0, dist = double.MaxValue;
        if (Pointer is { } ptr)
        {
            dx = ptr.X - 240;
            dy = ptr.Y - 150;
            dist = Math.Sqrt(dx * dx + dy * dy);
        }

        // idle → daydream → yawn → sleep
        if (!SleepEnabled && Sleeping) Wake();
        if (SleepEnabled && !Sleeping && _action is null && !Privacy && idle > Timings.SleepAfter) FallAsleep();
        var dd = SleepEnabled && !Sleeping && idle > Timings.DaydreamAfter ? Math.Min(1, (idle - Timings.DaydreamAfter) / 1.5) : 0;
        _daydream = dd;

        // hunting: fast pointer
        var speed = Math.Sqrt(_vx * _vx + _vy * _vy);
        var hunt = recent ? Clamp((speed - 700) / 1400) : 0;
        _hunt += (hunt - _hunt) * (1 - Math.Exp(-dt * (hunt > _hunt ? 8 : 1.2)));

        // curious: pointer resting close by
        var resting = recent && Time - _lastMove > 0.8 && dist < 230 && !typing && !Petting;
        _curious += ((resting ? 1 : 0) - _curious) * (1 - Math.Exp(-dt * 3));
        if (dx != 0) _curSide = dx > 0 ? 1 : -1;
        if (resting)
        {
            if (_nearSince < 0) _nearSince = Time;
            if (Time - _nearSince > 3.5 && Time > _nextSlow && _action is null)
            {
                Start(ActionKind.SlowBlink);
                _nextSlow = Time + 6 + _rng.NextDouble() * 4;
            }
        }
        else _nearSince = -1;

        _pet += ((Petting ? 1 : 0) - _pet) * (1 - Math.Exp(-dt * (Petting ? 5 : 1.6)));
        var petDx = Clamp(dx / 7, -12, 12);

        // where to look
        if (recent && Pointer is not null) { t.LookX = dx / (Math.Abs(dx) + 150); t.LookY = dy / (Math.Abs(dy) + 150); }
        else (t.LookX, t.LookY) = _idle.Glance;

        if (typing)
        {
            t.LookX = (_lastKeyX - 240) / 150;
            t.LookY = 0.9;
            t.Pupil = 0.42;
            t.EarL = t.EarR = -4;
            t.Whisk = 0.3;
            t.Smile = 0.25;
        }

        // hunting
        t.Pupil = Lerp(t.Pupil, 1, _hunt);
        t.EarL = Lerp(t.EarL, -9, _hunt);
        t.EarR = Lerp(t.EarR, -9, _hunt);
        t.Whisk = Lerp(t.Whisk, 0.9, _hunt);
        t.TailA = Lerp(t.TailA, 0.05, _hunt);
        t.TailSpeed = Lerp(t.TailSpeed, 5, _hunt);
        t.Open = Lerp(1, 1.08, _hunt);

        if (recent && dist < 130) t.Pupil = Math.Max(t.Pupil, 0.7);

        if (_curious > 0.01)
        {
            var k = _curious;
            t.Tilt = Lerp(t.Tilt, 11 * _curSide, k);
            t.EarL = Lerp(t.EarL, _curSide > 0 ? -10 : 6, k);
            t.EarR = Lerp(t.EarR, _curSide > 0 ? 6 : -10, k);
            t.Pupil = Lerp(t.Pupil, 0.6, k);
            t.Whisk = Lerp(t.Whisk, 0.5, k);
        }

        if (dd > 0)
        {
            t.LookX = Lerp(t.LookX, 0, dd);
            t.LookY = Lerp(t.LookY, -0.08, dd);
            t.Pupil = Lerp(t.Pupil, 0.55, dd);
            t.EarL = Lerp(t.EarL, 7, dd);
            t.EarR = Lerp(t.EarR, 5, dd);
            t.Open = Lerp(t.Open, 0.82, dd);
            t.Smile = Lerp(t.Smile, 0.3, dd);
            if (Time > _blepUntil && _rng.NextDouble() < dt * 0.05) _blepUntil = Time + 2.5;
            t.Blep = Time < _blepUntil ? 1 : 0;
        }

        if (_pet > 0.01)
        {
            var k = _pet;
            t.Open = Lerp(t.Open, 0.13, k);
            t.Squint = Lerp(t.Squint, 0.95, k);
            t.EarL = Lerp(t.EarL, 24, k);
            t.EarR = Lerp(t.EarR, 24, k);
            t.Flat = Lerp(1, 0.8, k);
            t.Tilt = Lerp(t.Tilt, petDx, k);
            t.Hx = petDx * 0.35 * k;
            t.Smile = Lerp(t.Smile, 1, k);
            t.Purr = k;
            t.Blush = k;
            t.TailA = Lerp(t.TailA, 0.035, k);
            t.TailSpeed = Lerp(t.TailSpeed, 0.7, k);
            t.LookX *= 1 - k;
            t.LookY *= 1 - k;
            t.Whisk = Lerp(t.Whisk, -0.6, k);
        }

        if (Sleeping)
        {
            t.Open = 0; t.Squint = 0.25; t.Hy = 11; t.Tilt = 8; t.EarL = t.EarR = 18; t.Flat = 0.85;
            t.TailA = 0.01; t.TailSpeed = 0.4; t.Pupil = 0.3; t.Zzz = 1; t.Smile = 0.15;
            t.LookX = 0; t.LookY = 0.3; t.Whisk = -0.7;
        }

        if (Privacy)
        {
            if (_action is { Kind: not ActionKind.SlowBlink }) _action = null;
            Sleeping = false;
            t.Zzz = 0;
            t.Cover = 1;
            t.EarL = t.EarR = 14;
            t.Flat = 0.86;
            t.Hy = 4;
            t.Tilt = -3;
            t.Smile = 0.3;
            t.LookX = t.LookY = 0;
            t.Whisk = -0.5;
        }
        // eyes shut before the paws arrive and open only after they have cleared
        if (Privacy || Rig.Current.Cover > 0.3)
        {
            t.Open = 0;
            t.Squint = 0.25;
        }

        if (_action is { } a)
        {
            var progress = (Time - a.Start) / a.Duration;
            if (progress >= 1)
            {
                _action = null;
                a.Done?.Invoke();
            }
            else a.Apply(t, progress);
        }
        return t;
    }

    private void UpdatePointerSpeed(double dt)
    {
        if (_mouseKnown)
        {
            _vx = Lerp(_vx, (_mouseX - _prevMouseX) / dt, 0.3);
            _vy = Lerp(_vy, (_mouseY - _prevMouseY) / dt, 0.3);
            _prevMouseX = _mouseX;
            _prevMouseY = _mouseY;
        }
        _vx *= Math.Exp(-dt * 6);
        _vy *= Math.Exp(-dt * 6);
    }

    private void UpdatePaws(double dt)
    {
        // One paw on the mouse, the other free to type: the mouse paw leaves only when it types.
        MouseMode = !Privacy && !Petting && Time - _lastMove < MouseRecent && Time - PawL.LastUsed > TypingBlocksMouse;
        MouseOffset = MouseMode ? new Vec(Math.Clamp(_vx * 0.004, -4, 4), Math.Clamp(_vy * 0.004, -3, 3)) : new Vec(0, 0);
        MouseButtonLit = MouseMode && _mouseDown ? _mouseButton : null;

        foreach (var paw in new[] { PawL, PawR })
            if (!paw.Held && Time - paw.LastUsed > PawRestDelay) paw.GoRest();
        if (MouseMode && !PawL.Held)
        {
            PawL.TargetX = SceneLayout.MousePalm.X + MouseOffset.X;
            PawL.TargetY = SceneLayout.MousePalm.Y + MouseOffset.Y;
        }

        PawL.Update(dt, PawL.Held || (MouseMode && _mouseDown));
        PawR.Update(dt, PawR.Held);

        var reach = PawL.X - PawL.Rest.X + (PawR.X - PawR.Rest.X);
        var lean = Rig.Current.Cover > 0.05 ? 0 : Math.Clamp(reach * 0.035, -4, 4);
        Lean = Easing.Approach(Lean, lean, dt, 6);
    }

    private void ExpireLitKeys()
    {
        foreach (var id in LitKeys.ToList())
        {
            var age = Time - _litSince.GetValueOrDefault(id);
            // A key-up can get lost (e.g. Win+L locks the screen mid-press): never keep a key down forever.
            if (_held.Contains(id) && age > 6) KeyUp(id);
            if (!_held.Contains(id) && age >= MinLit) LitKeys.Remove(id);
        }
    }

    private void ClearKeyboard()
    {
        _held.Clear();
        LitKeys.Clear();
        _bubbles.Clear();
        PawL.Held = PawR.Held = false;
    }
}
