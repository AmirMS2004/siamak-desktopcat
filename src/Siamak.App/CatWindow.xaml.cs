using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Siamak.App.Interop;
using Siamak.Core;
using Siamak.Core.Behavior;
using Siamak.Core.Settings;

namespace Siamak.App;

/// <summary>
/// The borderless, transparent, always-on-top window the cat lives in.
/// It never takes focus, has no taskbar button and is hidden from Alt+Tab.
/// Mouse on the cat: hold on the head to pet, click the nose to boop, double-click the body to meow,
/// drag anywhere else (body, keyboard) to move the cat. When locked, every click passes through.
/// </summary>
public partial class CatWindow : Window
{
    // 0.54 DIP per scene unit at 100 % size (the scene's ViewBox is 324 × 376 units)
    public const double BaseWidth = 175, BaseHeight = 203;
    private const int HotkeyLock = 1, HotkeyPrivacy = 2, HotkeyProbe = 99;

    private readonly AppState _state;
    private IntPtr _hwnd;
    private Hotkey? _lockKey, _privacyKey;

    internal CatWindow(AppState state)
    {
        _state = state;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => PlaceOnScreen();
        Closed += (_, _) => UnregisterHotkeys();
        Scene.MouseLeftButtonDown += OnSceneMouseLeftButtonDown;
        Scene.MouseLeftButtonUp += (_, _) => StopPetting();
        Scene.LostMouseCapture += (_, _) => StopPetting();
        Scene.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            MenuRequested?.Invoke();
        };

        _state.Changed += ApplyState;
    }

    /// <summary>Raised when the user right-clicks the cat.</summary>
    public event Action? MenuRequested;

    /// <summary>Raised after the user dragged the cat somewhere else.</summary>
    public event Action<double, double>? Moved;

    /// <summary>Where to put the cat at start-up (saved position), if any.</summary>
    public (double Left, double Top)? StartPosition { get; set; }

    /// <summary>Petting, boop and meow; when off, any press on the cat drags it.</summary>
    public bool PlayEnabled { get; set; } = true;

    public void ToggleVisibility()
    {
        if (IsVisible) Hide();
        else Show();
    }

    /// <summary>Resizes the cat (T6.3.3), keeping its bottom-right corner where it is.</summary>
    public void SetSize(double scale)
    {
        double w = BaseWidth * scale, h = BaseHeight * scale;
        if (Math.Abs(w - Width) < 0.5) return;
        if (IsLoaded)
        {
            Left += Width - w;
            Top += Height - h;
        }
        Width = w;
        Height = h;
        if (IsLoaded) KeepOnScreen();
    }

    /// <summary>Registers the two global shortcuts. Returns whether each one was free.</summary>
    public (bool LockOk, bool PrivacyOk) SetShortcuts(Hotkey lockKey, Hotkey privacyKey)
    {
        _lockKey = lockKey;
        _privacyKey = privacyKey;
        if (_hwnd == IntPtr.Zero) return (true, true);
        UnregisterHotkeys();
        return (Register(HotkeyLock, lockKey), Register(HotkeyPrivacy, privacyKey));
    }

    /// <summary>Removes the shortcuts for a moment (while the settings window captures a new one).</summary>
    public void SuspendShortcuts() => UnregisterHotkeys();

    public void ResumeShortcuts()
    {
        if (_lockKey is { } l && _privacyKey is { } p) SetShortcuts(l, p);
    }

    /// <summary>True if <paramref name="key"/> is free to use (or already ours).</summary>
    public bool IsShortcutAvailable(Hotkey key)
    {
        if (key == _lockKey || key == _privacyKey) return true;
        if (_hwnd == IntPtr.Zero) return true;
        var ok = NativeMethods.RegisterHotKey(_hwnd, HotkeyProbe, (uint)key.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)key.VirtualKey);
        if (ok) NativeMethods.UnregisterHotKey(_hwnd, HotkeyProbe);
        return ok;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.UpdateExStyle(_hwnd,
            add: NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE,
            remove: NativeMethods.WS_EX_APPWINDOW);
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
        if (_lockKey is { } l && _privacyKey is { } p) SetShortcuts(l, p);
        ApplyState();
    }

    /// <summary>Lock, privacy mode and opacity, applied from the shared state.</summary>
    private void ApplyState()
    {
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.UpdateExStyle(_hwnd,
                add: _state.Locked ? NativeMethods.WS_EX_TRANSPARENT : 0,
                remove: _state.Locked ? 0 : NativeMethods.WS_EX_TRANSPARENT);
        }
        Opacity = _state.Opacity;
        // green screen: the whole window becomes solid chroma green (brand.md §5.2: #00B140)
        Background = _state.GreenScreen
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0xB1, 0x40))
            : System.Windows.Media.Brushes.Transparent;
        Scene.Simulation.PrivacyMode = _state.PrivacyMode;
        if (_state.Locked) StopPetting();
    }

    private bool Register(int id, Hotkey key)
    {
        var ok = NativeMethods.RegisterHotKey(_hwnd, id, (uint)key.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)key.VirtualKey);
        if (!ok)
            App.Log.Error($"Shortcut {key} is already used by another app", new Win32Exception(Marshal.GetLastWin32Error()));
        return ok;
    }

    private void UnregisterHotkeys()
    {
        if (_hwnd == IntPtr.Zero) return;
        NativeMethods.UnregisterHotKey(_hwnd, HotkeyLock);
        NativeMethods.UnregisterHotKey(_hwnd, HotkeyPrivacy);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != NativeMethods.WM_HOTKEY) return IntPtr.Zero;
        switch (wParam.ToInt32())
        {
            case HotkeyLock: _state.Locked = !_state.Locked; handled = true; break;
            case HotkeyPrivacy: _state.PrivacyMode = !_state.PrivacyMode; handled = true; break;
        }
        return IntPtr.Zero;
    }

    /// <summary>The saved position if it is still on a screen, otherwise bottom-right on top of the taskbar.</summary>
    private void PlaceOnScreen()
    {
        var vs = VirtualScreen();
        if (StartPosition is { } p &&
            p.Left >= vs.X - ActualWidth / 2 && p.Left <= vs.Right - ActualWidth / 2 &&
            p.Top >= vs.Y && p.Top <= vs.Bottom - ActualHeight / 2)
        {
            (Left, Top) = (p.Left, p.Top);
            KeepOnScreen();
            return;
        }
        var wa = SystemParameters.WorkArea;
        (Left, Top) = Placement.BottomRight(new Area(wa.X, wa.Y, wa.Width, wa.Height), ActualWidth, ActualHeight);
    }

    /// <summary>
    /// After a monitor is unplugged or the resolution changes, pull the cat back onto a screen (T7.2.2).
    /// </summary>
    public void OnDisplaysChanged()
    {
        if (!IsLoaded) return;
        KeepOnScreen();
        Moved?.Invoke(Left, Top);
    }

    /// <summary>
    /// Other always-on-top windows (games in borderless mode, overlays) can end up above the cat;
    /// re-assert our place on top without taking focus (T7.2.3).
    /// </summary>
    public void ReassertTopmost()
    {
        if (_hwnd == IntPtr.Zero || !IsVisible || Menu.MenuHost.AnyOpen) return;
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    private void KeepOnScreen() => (Left, Top) = Placement.ClampInto(VirtualScreen(), Left, Top, Width, Height);

    private static Area VirtualScreen() => new(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
        SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);

    private void OnSceneMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var sim = Scene.Simulation;
        var at = Scene.ToScene(e.GetPosition(Scene));
        var part = PlayEnabled ? CatHitTest.Classify(at.X, at.Y, sim.Rig.Current, sim.Lean) : CatPart.None;
        switch (part)
        {
            case CatPart.Nose:
                sim.Boop();
                e.Handled = true;
                return;
            case CatPart.Head:
                Scene.CaptureMouse();
                sim.StartPetting();
                e.Handled = true;
                return;
            case CatPart.Body when e.ClickCount == 2:
                sim.Meow();
                e.Handled = true;
                return;
        }

        // Drag the cat anywhere; keep it on the screen afterwards and remember the spot.
        DragMove();
        KeepOnScreen();
        Moved?.Invoke(Left, Top);
    }

    private void StopPetting()
    {
        if (!Scene.Simulation.Petting) return;
        Scene.Simulation.EndPetting();
        if (Scene.IsMouseCaptured) Scene.ReleaseMouseCapture();
    }
}
