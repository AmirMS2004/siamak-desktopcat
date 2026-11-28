using Siamak.Core.Rig;
using Siamak.Core.Scene;

namespace Siamak.Core.Behavior;

public enum MouseButton { Left, Right, Middle }

/// <summary>
/// Everything that moves, advanced once per frame: idle life (F2) plus reactions to the user's keyboard
/// and mouse (F3). Input arrives through <see cref="KeyDown"/>, <see cref="KeyUp"/>, <see cref="MouseMoved"/>,
/// <see cref="MouseButtonChanged"/> and <see cref="Wheel"/>.
/// PRIVACY: only which key is down is kept, and only until it is released; nothing is recorded.
/// </summary>
public sealed class CatSimulation
{
    private const double TypingLook = 1.3;      // seconds the cat keeps looking at the keyboard
    private const double PawRestDelay = 1.3;    // seconds after a key before the paw goes back to rest
    private const double MinLit = 0.08;         // a key stays lit at least this long, even for very fast taps
    private const double MouseRecent = 1.5;     // the paw goes to the mouse if it moved this recently…
    private const double TypingBlocksMouse = 1.4; // …and that paw hasn't typed this recently

    private readonly IdleLife _idle;
    private readonly Random _rng;
    private readonly HashSet<string> _held = [];
    private readonly Dictionary<string, double> _litSince = [];
    private readonly List<KeyBubble> _bubbles = [];

    private double _lastKey = -99, _lastMove = -99, _lastWheel = -99, _lastKeyX = 240;
    private double _mouseX, _mouseY, _prevMouseX, _prevMouseY;
    private bool _mouseKnown, _mouseDown;
    private MouseButton _mouseButton;
    private double _vx, _vy;

    public CatSimulation(int? seed = null)
    {
        _rng = seed is null ? new Random() : new Random(seed.Value);
        _idle = new IdleLife(_rng);
        WhiskerPhases = Enumerable.Range(0, 6).Select(_ => _rng.NextDouble() * 6).ToArray();
    }

    public CatRig Rig { get; } = new();

    /// <summary>The viewer's left paw (the cat's right paw: the mouse hand).</summary>
    public Paw PawL { get; } = new(SceneLayout.RestL);

    /// <summary>The viewer's right paw (the cat's left paw).</summary>
    public Paw PawR { get; } = new(SceneLayout.RestR);

    /// <summary>Keys currently lit on the mini keyboard.</summary>
    public HashSet<string> LitKeys { get; } = [];

    public IReadOnlyList<KeyBubble> Bubbles => _bubbles;

    public double Time { get; private set; }
    public bool Sleeping { get; set; }

    /// <summary>A password field has focus or privacy mode is on: paws over the eyes, nothing shown.</summary>
    public bool Privacy { get; set; }

    public bool BubblesEnabled { get; set; } = true;

    /// <summary>True while the cat's paw is on the mini mouse.</summary>
    public bool MouseMode { get; private set; }

    /// <summary>Small offset of the mini mouse following the real pointer's speed.</summary>
    public Vec MouseOffset { get; private set; }

    /// <summary>The mini mouse's lit button while clicking, if any.</summary>
    public MouseButton? MouseButtonLit { get; private set; }

    public bool WheelLit => Time - _lastWheel < 0.25;

    public double OpenNow { get; private set; } = 1;
    public double Breath { get; private set; }
    public double TailPhase { get; private set; }
    public double[] WhiskerPhases { get; }

    // ------------------------------------------------------------------ input

    public void KeyDown(string? keyId, string? label)
    {
        _lastKey = Time;
        if (Privacy || keyId is null || KeyboardLayout.Find(keyId) is not { } key) return;
        if (!_held.Add(keyId)) return; // auto-repeat

        LitKeys.Add(keyId);
        _litSince[keyId] = Time;

        // The paw on that half of the keyboard presses it. If that paw is holding another key
        // (e.g. Ctrl), the other paw takes this one, so combos use both paws.
        var paw = key.Cx < KeyboardLayout.CenterX ? PawL : PawR;
        var other = paw == PawL ? PawR : PawL;
        if (paw.Held && !other.Held) paw = other;

        paw.TargetX = key.Cx;
        paw.TargetY = key.Cy + 3;
        paw.Held = true;
        paw.KeyId = keyId;
        paw.LastUsed = Time;
        _lastKeyX = key.Cx;

        if (BubblesEnabled && !string.IsNullOrEmpty(label))
        {
            if (_bubbles.Count >= KeyBubble.MaxAlive) _bubbles.RemoveAt(0);
            _bubbles.Add(new KeyBubble(label, Math.Clamp(key.Cx, 96, 410), key.Cy - 7, Time,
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
        if (down) _lastMove = Time;
    }

    public void Wheel()
    {
        _lastWheel = Time;
        _lastMove = Time;
    }

    // ------------------------------------------------------------------ frame

    public void Update(double dt)
    {
        dt = Math.Min(dt, 0.05);
        Time += dt;

        UpdatePointerSpeed(dt);
        if (Privacy) ClearKeyboard();
        ExpireLitKeys();
        _bubbles.RemoveAll(b => Time - b.Start >= KeyBubble.Lifetime);

        var t = Targets();
        Rig.Step(t, dt, Time);
        var blink = _idle.Tick(Time, Rig, Sleeping);

        var p = Rig.Current;
        OpenNow = Easing.Clamp(p.Open * (1 - blink), 0, 1.1);
        TailPhase += dt * p.TailSpeed;
        Breath = Math.Sin(Time * 2 * Math.PI / (Sleeping ? 4.8 : 3.4));

        UpdatePaws(dt);
    }

    private CatParams Targets()
    {
        var t = new CatParams();
        (t.LookX, t.LookY) = _idle.Glance;

        if (!Privacy && Time - _lastKey < TypingLook)
        {
            t.LookX = (_lastKeyX - 240) / 150;
            t.LookY = 0.9;
            t.Pupil = 0.42;
            t.EarL = t.EarR = -4;
            t.Whisk = 0.3;
            t.Smile = 0.25;
        }

        if (Privacy)
        {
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
        return t;
    }

    private void UpdatePointerSpeed(double dt)
    {
        if (_mouseKnown)
        {
            _vx = Easing.Lerp(_vx, (_mouseX - _prevMouseX) / dt, 0.3);
            _vy = Easing.Lerp(_vy, (_mouseY - _prevMouseY) / dt, 0.3);
            _prevMouseX = _mouseX;
            _prevMouseY = _mouseY;
        }
        _vx *= Math.Exp(-dt * 6);
        _vy *= Math.Exp(-dt * 6);
    }

    private void UpdatePaws(double dt)
    {
        // One paw on the mouse, the other free to type (T3.4.4): the mouse paw leaves only when it types.
        MouseMode = !Privacy && Time - _lastMove < MouseRecent && Time - PawL.LastUsed > TypingBlocksMouse;
        MouseOffset = MouseMode ? new Vec(Math.Clamp(_vx * 0.004, -4, 4), Math.Clamp(_vy * 0.004, -3, 3)) : new Vec(0, 0);
        MouseButtonLit = MouseMode && _mouseDown ? _mouseButton : null;

        foreach (var paw in new[] { PawL, PawR })
        {
            if (!paw.Held && Time - paw.LastUsed > PawRestDelay) paw.GoRest();
        }
        if (MouseMode && !PawL.Held)
        {
            PawL.TargetX = SceneLayout.MousePalm.X + MouseOffset.X;
            PawL.TargetY = SceneLayout.MousePalm.Y + MouseOffset.Y;
        }

        PawL.Update(dt, PawL.Held || (MouseMode && _mouseDown));
        PawR.Update(dt, PawR.Held);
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
