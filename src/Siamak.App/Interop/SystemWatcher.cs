using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Siamak.Core.Behavior;

namespace Siamak.App.Interop;

/// <summary>
/// Watches the things that decide how hard Siamak should work: screen locked, display off,
/// a game in exclusive fullscreen or presentation mode, and running on battery / battery saver.
/// </summary>
internal sealed class SystemWatcher : IDisposable
{
    private static readonly Guid ConsoleDisplayState = new("6FE69556-704A-47A0-8F24-C28D936FDA47");
    private const int WM_POWERBROADCAST = 0x0218, PBT_POWERSETTINGCHANGE = 0x8013;

    private readonly DispatcherTimer _poll;
    private IntPtr _powerNotify;
    private HwndSource? _source;
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private bool _locked, _displayOff;

    public SystemWatcher()
    {
        SystemEvents.SessionSwitch += OnSessionSwitch;
        _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _poll.Tick += (_, _) => Refresh();
        _poll.Start();
        Refresh();
    }

    public SystemConditions Current { get; private set; }

    /// <summary>Raised on the UI thread when the conditions change.</summary>
    public event Action? Changed;

    /// <summary>Display on/off notifications need a window handle.</summary>
    public void Attach(IntPtr hwnd)
    {
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
        var guid = ConsoleDisplayState;
        _powerNotify = RegisterPowerSettingNotification(hwnd, ref guid, 0);
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        // raised on a system thread: hop to the UI thread
        _ui.BeginInvoke(() =>
        {
            if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
                _locked = true;
            else if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)
                _locked = false;
            Refresh();
        });
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_POWERBROADCAST && wParam.ToInt32() == PBT_POWERSETTINGCHANGE && lParam != IntPtr.Zero)
        {
            var setting = Marshal.PtrToStructure<POWERBROADCAST_SETTING>(lParam);
            if (setting.PowerSetting == ConsoleDisplayState)
            {
                _displayOff = setting.Data == 0; // 0 off, 1 on, 2 dimmed
                Refresh();
            }
        }
        return IntPtr.Zero;
    }

    private void Refresh()
    {
        var fullscreen = false;
        var presenting = false;
        if (SHQueryUserNotificationState(out var state) == 0)
        {
            fullscreen = state == QUNS_RUNNING_D3D_FULL_SCREEN;
            presenting = state == QUNS_PRESENTATION_MODE;
        }

        bool battery = false, saver = false;
        if (GetSystemPowerStatus(out var power))
        {
            battery = power.ACLineStatus == 0;
            saver = power.SystemStatusFlag == 1;
        }

        var next = new SystemConditions(_locked, _displayOff, fullscreen, presenting, battery, saver);
        if (next == Current) return;
        Current = next;
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _poll.Stop();
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        _source?.RemoveHook(WndProc);
        if (_powerNotify != IntPtr.Zero) UnregisterPowerSettingNotification(_powerNotify);
    }

    // ---------------------------------------------------------------- Win32

    private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3, QUNS_PRESENTATION_MODE = 4;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct POWERBROADCAST_SETTING { public Guid PowerSetting; public uint DataLength; public int Data; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS status);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr RegisterPowerSettingNotification(IntPtr hRecipient, ref Guid powerSettingGuid, int flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterPowerSettingNotification(IntPtr handle);
}
