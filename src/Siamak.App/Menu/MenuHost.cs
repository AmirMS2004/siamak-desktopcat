using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Siamak.App.Interop;

namespace Siamak.App.Menu;

/// <summary>
/// Opens a menu at the mouse pointer and makes it close normally when the user clicks anywhere else.
///
/// Why this exists: the cat's window never takes focus (WS_EX_NOACTIVATE), so a menu owned by it can't
/// capture the mouse and never hears the "click outside" that should close it. Here a tiny invisible,
/// activatable window owns the menu while it is open; when it loses activation the menu closes, and
/// focus goes back to the app the user was in.
/// </summary>
internal sealed class MenuHost
{
    private readonly Window _host;
    private ContextMenu? _open;
    private IntPtr _hwnd, _previous;

    public MenuHost()
    {
        _host = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            ShowInTaskbar = false,
            Topmost = true,
            Width = 1,
            Height = 1,
            Left = -10000,
            Top = -10000,
            Title = "Siamak menu",
        };
        _host.SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(_host).Handle;
            NativeMethods.UpdateExStyle(_hwnd, add: NativeMethods.WS_EX_TOOLWINDOW, remove: NativeMethods.WS_EX_APPWINDOW);
        };
        _host.Deactivated += (_, _) => Close();
    }

    /// <summary>True while a Siamak menu is open (the cat must not jump above it).</summary>
    public static bool AnyOpen { get; private set; }

    public void ShowAtCursor(ContextMenu menu)
    {
        Close();
        _previous = GetForegroundWindow();
        GetCursorPos(out var pt);

        _host.Show();
        SetWindowPos(_hwnd, new IntPtr(-1), pt.X, pt.Y, 1, 1, SWP_NOACTIVATE); // HWND_TOPMOST, at the pointer
        _host.Activate();
        SetForegroundWindow(_hwnd);

        _open = menu;
        menu.PlacementTarget = _host;
        menu.Placement = PlacementMode.Relative;
        menu.HorizontalOffset = 0;
        menu.VerticalOffset = 0;
        menu.Closed += OnMenuClosed;
        menu.IsOpen = true;
        AnyOpen = true;
    }

    public void Close()
    {
        if (_open is { IsOpen: true } m) m.IsOpen = false;
    }

    private void OnMenuClosed(object sender, RoutedEventArgs e)
    {
        if (_open is not null) _open.Closed -= OnMenuClosed;
        _open = null;
        AnyOpen = false;
        var wasForeground = GetForegroundWindow() == _hwnd;
        _host.Hide();
        // give focus back to where the user was, unless they clicked into another app themselves
        if (wasForeground && _previous != IntPtr.Zero) SetForegroundWindow(_previous);
    }

    private const uint SWP_NOACTIVATE = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT p);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
