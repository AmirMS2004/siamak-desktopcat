using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;

namespace Siamak.App.Rendering;

/// <summary>
/// Runs the cat's frame loop and draws the scene scaled to fit. Only painted pixels are hit-testable,
/// so clicks on the transparent parts of the window fall through to the apps underneath.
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

    public void SetCoat(Coat coat)
    {
        _renderer = new CatRenderer(coat);
        InvalidateVisual();
    }

    private void UpdateLoop()
    {
        if (IsVisible && IsLoaded) Start();
        else Stop();
    }

    private void Start()
    {
        if (_running) return;
        _running = true;
        _clock.Restart();
        _last = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    /// <summary>
    /// Frames per second. A transparent window is composed in software, so every frame costs CPU;
    /// 30 fps keeps the idle motion smooth. F7 lowers it further while sleeping.
    /// </summary>
    public double TargetFps { get; set; } = 30;

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var dt = (now - _last).TotalSeconds;
        if (dt < 1 / TargetFps - 0.002) return;
        _last = now;
        Simulation.Update(dt);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var box = SceneLayout.ViewBox;
        var scale = Math.Min(ActualWidth / box.W, ActualHeight / box.H);
        if (scale <= 0 || double.IsNaN(scale)) return;

        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, -box.X * scale, -box.Y * scale));
        _renderer.Draw(dc, Simulation);
        dc.Pop();
    }
}
