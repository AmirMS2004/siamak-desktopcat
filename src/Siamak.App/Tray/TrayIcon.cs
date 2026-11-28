using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Siamak.App.Tray;

/// <summary>
/// The icon next to the clock, talking to the shell directly (Shell_NotifyIcon) instead of through
/// WinForms, which keeps WinForms out of the app entirely.
/// Left-click shows/hides the cat, right-click opens Siamak's menu. The icon shows the state:
/// a padlock when locked, closed eyes in privacy mode. It comes back by itself if Explorer restarts.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const int CallbackMessage = 0x8001; // WM_APP + 1
    private const int WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205;
    private const int NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2;
    private const int NIF_MESSAGE = 0x1, NIF_ICON = 0x2, NIF_TIP = 0x4;

    private static readonly int TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

    private readonly AppState _state;
    private readonly CatWindow _cat;
    private readonly Action _showMenu;
    private readonly HwndSource _window;
    private IntPtr _icon;
    private string _tip = "سیامک";
    private bool _disposed;

    public TrayIcon(CatWindow cat, AppState state, Action showMenu)
    {
        _cat = cat;
        _state = state;
        _showMenu = showMenu;

        // a message-only window receives the clicks
        _window = new HwndSource(new HwndSourceParameters("Siamak tray") { Width = 0, Height = 0, WindowStyle = 0, ParentWindow = new IntPtr(-3) });
        _window.AddHook(WndProc);

        UpdateIcon(add: true);
        state.Changed += OnStateChanged;
    }

    /// <summary>Redraws the icon, e.g. after the taskbar switched between light and dark.</summary>
    public void Refresh() => UpdateIcon(add: false);

    private void OnStateChanged() => UpdateIcon(add: false);

    private void UpdateIcon(bool add)
    {
        if (_disposed) return;
        var old = _icon;
        _icon = IconFactory.CreateTrayIcon(_state.Locked, _state.PrivacyMode);

        _tip = "سیامک";
        if (_state.Locked) _tip += " — قفل";
        if (_state.PrivacyMode) _tip += " — حریم خصوصی";

        var data = Data();
        if (!Shell_NotifyIcon(add ? NIM_ADD : NIM_MODIFY, ref data) && !add)
            Shell_NotifyIcon(NIM_ADD, ref data); // the shell may have lost it
        if (old != IntPtr.Zero) DestroyIcon(old);
    }

    private NOTIFYICONDATA Data() => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
        hWnd = _window.Handle,
        uID = 1,
        uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
        uCallbackMessage = CallbackMessage,
        hIcon = _icon,
        szTip = _tip,
    };

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == CallbackMessage)
        {
            switch (lParam.ToInt32() & 0xFFFF)
            {
                case WM_LBUTTONUP: _cat.ToggleVisibility(); handled = true; break;
                case WM_RBUTTONUP: _showMenu(); handled = true; break;
            }
        }
        else if (msg == TaskbarCreated)
        {
            UpdateIcon(add: true); // Explorer restarted: put the icon back
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _state.Changed -= OnStateChanged;
        var data = Data();
        Shell_NotifyIcon(NIM_DELETE, ref data);
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
        _window.RemoveHook(WndProc);
        _window.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState;
        public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIcon(int message, ref NOTIFYICONDATA data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string name);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
