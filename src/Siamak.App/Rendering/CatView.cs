using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Siamak.App.Input;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;

namespace Siamak.App.Rendering;

/// <summary>
/// Runs the cat's frame loop and draws the scene scaled to fit. Only painted pixels are hit-testable,
/// so clicks on the transparent parts of the window fall through to the apps underneath.
/// While the cat is hidden the loop stops and the input hooks are removed.
/// </summary>
internal sealed class CatView : FrameworkElement
{
    private readonly Stopwatch _clock = new();
    private CatRenderer _renderer = new(Coat.Siamak);
    private TimeSpan _last;
    private bool _running;

    public CatView()
    {
        IsVisibleChanged += (_, _) => UpdateLoop();
        Loaded += (_, _) => UpdateLoop();
        Unloaded += (_, _) => Stop();
    }

    public CatSimulation Simulation { get; } = new();

    /// <summary>System-wide keyboard and mouse events.</summary>
    public GlobalInputHook? Input { get; set; }

    /// <summary>Tells whether a password field has focus.</summary>
    public PasswordWatcher? Passwords { get; set; }

    /// <summary>
    /// Frames per second. A transparent window is composed in software, so every frame costs CPU;
    /// 30 fps keeps the motion smooth. F7 lowers it further while sleeping.
    /// </summary>
    public double TargetFps { get; set; } = 30;

    /// <summary>System state (battery, locked, fullscreen game…) that decides frame rate and pausing.</summary>
    public SystemConditions Conditions
    {
        get => _conditions;
        set { _conditions = value; UpdateLoop(); }
    }

    private SystemConditions _conditions;

    /// <summary>Changes the fur and the keyboard/mouse colours.</summary>
    public void SetLook(Coat coat, KeyboardLook look)
    {
        _renderer = new CatRenderer(coat, look);
        InvalidateVisual();
    }

    private void UpdateLoop()
    {
        if (IsVisible && IsLoaded && !PowerPolicy.ShouldPause(_conditions)) Start();
        else Stop();
    }

    private void Start()
    {
        if (_running) return;
        _running = true;
        Input?.Start();
        _clock.Restart();
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
        Input?.Stop();
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var dt = (now - _last).TotalSeconds;
        if (dt < 1 / TargetFps - 0.002) return;
        _last = now;

        FeedInput();
        Simulation.Update(dt);
        // calmer frame rate while daydreaming or asleep (brand.md §8)
        TargetFps = PowerPolicy.FrameRate(_conditions, Simulation.Busy, Simulation.Sleeping || Simulation.Daydream > 0.99);
        InvalidateVisual();
    }

    private bool _pointerKnown;
    private int _pointerX, _pointerY;

    /// <summary>Converts a point on this element (DIPs) to scene units.</summary>
    public Vec ToScene(Point local)
    {
        var box = SceneLayout.ViewBox;
        var scale = Math.Min(ActualWidth / box.W, ActualHeight / box.H);
        if (scale <= 0 || double.IsNaN(scale)) scale = 1;
        return new Vec(local.X / scale + box.X, local.Y / scale + box.Y);
    }

    private void FeedInput()
    {
        Simulation.Privacy = Passwords?.IsPassword ?? false;
        if (Input is null) return;

        if (Input.TryTakeMouseMove(out var x, out var y))
        {
            Simulation.MouseMoved(x, y);
            (_pointerX, _pointerY, _pointerKnown) = (x, y, true);
        }
        // the window can move too, so recompute where the pointer is relative to the cat every frame
        if (_pointerKnown && PresentationSource.FromVisual(this) is not null)
            Simulation.Pointer = ToScene(PointFromScreen(new Point(_pointerX, _pointerY)));
        while (Input.Events.TryDequeue(out var ev))
        {
            switch (ev)
            {
                case KeyInput { Down: true } k: Simulation.KeyDown(k.KeyId, k.Label); break;
                case KeyInput k: Simulation.KeyUp(k.KeyId); break;
                case ButtonInput b: Simulation.MouseButtonChanged(b.Button, b.Down); break;
                case WheelInput: Simulation.Wheel(); break;
            }
        }
    }

    // Set SIAMAK_PROFILE=1 to log, every 10 s, how long building a frame takes on the UI thread
    // (numbers only). Comparing it with the process CPU shows how much is drawing vs. window composition.
    private static readonly bool Profiling = Environment.GetEnvironmentVariable("SIAMAK_PROFILE") == "1";
    private double _profileMs;
    private int _profileFrames;
    private readonly Stopwatch _profileClock = Stopwatch.StartNew();

    private void Profile(TimeSpan spent)
    {
        if (!Profiling) return;
        _profileMs += spent.TotalMilliseconds;
        _profileFrames++;
        if (_profileClock.Elapsed.TotalSeconds < 10) return;
        App.Log.Info(FormattableString.Invariant(
            $"profile: {_profileFrames / _profileClock.Elapsed.TotalSeconds:0.0} fps, draw {_profileMs / Math.Max(1, _profileFrames):0.00} ms/frame on the UI thread"));
        _profileMs = 0;
        _profileFrames = 0;
        _profileClock.Restart();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var box = SceneLayout.ViewBox;
        var scale = Math.Min(ActualWidth / box.W, ActualHeight / box.H);
        if (scale <= 0 || double.IsNaN(scale)) return;

        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, -box.X * scale, -box.Y * scale));
        var started = Stopwatch.GetTimestamp();
        _renderer.Draw(dc, Simulation, scale);
        Profile(Stopwatch.GetElapsedTime(started));
        dc.Pop();
    }
}
