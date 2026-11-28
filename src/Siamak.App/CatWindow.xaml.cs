using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Siamak.App.Interop;
using Siamak.Core;
using Siamak.Core.Behavior;

namespace Siamak.App;

/// <summary>
/// The borderless, transparent, always-on-top window the cat lives in.
/// It never takes focus, has no taskbar button and is hidden from Alt+Tab.
/// Mouse on the cat: hold on the head to pet, click the nose to boop, double-click the body to meow,
/// drag anywhere else (body, keyboard) to move the cat. When locked, every click passes through.
/// </summary>
public partial class CatWindow : Window
{
    private const int HotkeyLock = 1, HotkeyPrivacy = 2;
    private const uint VK_L = 0x4C, VK_P = 0x50;

    private readonly AppState _state;
    private IntPtr _hwnd;

    internal CatWindow(AppState state)
    {
        _state = state;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => MoveToDefaultPlace();
        Closed += (_, _) => UnregisterHotkeys();
        Scene.MouseLeftButtonDown += OnSceneMouseLeftButtonDown;
        Scene.MouseLeftButtonUp += (_, _) => StopPetting();
        Scene.LostMouseCapture += (_, _) => StopPetting();

        foreach (var step in AppState.OpacitySteps)
        {
            var item = new MenuItem { Header = $"{step * 100:0}٪", IsCheckable = true, Tag = step };
            item.Click += (_, _) => _state.Opacity = step;
            OpacityMenu.Items.Add(item);
        }

        _state.Changed += ApplyState;
    }

    /// <summary>Raised when the user picks "Exit" on the cat's own menu.</summary>
    public event Action? ExitRequested;

    public void ToggleVisibility()
    {
        if (IsVisible) Hide();
        else Show();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.UpdateExStyle(_hwnd,
            add: NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE,
            remove: NativeMethods.WS_EX_APPWINDOW);
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
        RegisterHotkey(HotkeyLock, VK_L, "Ctrl+Alt+L");
        RegisterHotkey(HotkeyPrivacy, VK_P, "Ctrl+Alt+P");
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
        Scene.Simulation.PrivacyMode = _state.PrivacyMode;
        if (_state.Locked) StopPetting();
    }

    private void RegisterHotkey(int id, uint vk, string name)
    {
        var mods = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
        if (!NativeMethods.RegisterHotKey(_hwnd, id, mods, vk))
            App.Log.Error($"Shortcut {name} is already used by another app",
                new Win32Exception(Marshal.GetLastWin32Error()));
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

    /// <summary>Bottom-right of the primary screen, sitting on top of the taskbar.</summary>
    private void MoveToDefaultPlace()
    {
        var wa = SystemParameters.WorkArea;
        var (x, y) = Placement.BottomRight(new Area(wa.X, wa.Y, wa.Width, wa.Height), ActualWidth, ActualHeight);
        Left = x;
        Top = y;
    }

    private void OnSceneMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var sim = Scene.Simulation;
        var at = Scene.ToScene(e.GetPosition(Scene));
        switch (CatHitTest.Classify(at.X, at.Y, sim.Rig.Current))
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

        // Drag the cat anywhere; keep it on the screen afterwards.
        DragMove();
        var vs = new Area(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                          SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        (Left, Top) = Placement.ClampInto(vs, Left, Top, ActualWidth, ActualHeight);
    }

    private void StopPetting()
    {
        if (!Scene.Simulation.Petting) return;
        Scene.Simulation.EndPetting();
        if (Scene.IsMouseCaptured) Scene.ReleaseMouseCapture();
    }

    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        LockItem.IsChecked = _state.Locked;
        PrivacyItem.IsChecked = _state.PrivacyMode;
        foreach (MenuItem item in OpacityMenu.Items)
            item.IsChecked = Math.Abs((double)item.Tag - _state.Opacity) < 0.001;
    }

    private void OnLockClick(object sender, RoutedEventArgs e) => _state.Locked = LockItem.IsChecked;

    private void OnPrivacyClick(object sender, RoutedEventArgs e) => _state.PrivacyMode = PrivacyItem.IsChecked;

    private void OnHideClick(object sender, RoutedEventArgs e) => Hide();

    private void OnExitClick(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
}
