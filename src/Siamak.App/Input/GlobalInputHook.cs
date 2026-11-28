using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Siamak.Core.Behavior;
using Siamak.Core.Input;

namespace Siamak.App.Input;

/// <summary>One keyboard or mouse event, already turned into what Siamak needs.</summary>
internal abstract record InputEvent;
internal sealed record KeyInput(string? KeyId, string? Label, bool Down) : InputEvent;
internal sealed record ButtonInput(MouseButton Button, bool Down) : InputEvent;
internal sealed record WheelInput : InputEvent;

/// <summary>
/// System-wide low-level keyboard and mouse hooks, so the cat can follow typing in any app.
/// The hooks live on their own thread with their own message loop: a slow frame on the UI thread
/// can never delay the user's typing. The callbacks only translate and queue; they never block.
/// PRIVACY: events are kept in memory only until the next frame consumes them. Nothing is logged or stored.
/// </summary>
internal sealed class GlobalInputHook : IDisposable
{
    private readonly HookProc _keyboardProc;
    private readonly HookProc _mouseProc;
    private Thread? _thread;
    private uint _threadId;
    private Modifiers _mods;
    private long _mouse; // packed x,y of the latest pointer position
    private int _moved;

    public GlobalInputHook()
    {
        _keyboardProc = KeyboardProc;
        _mouseProc = MouseProc;
    }

    public ConcurrentQueue<InputEvent> Events { get; } = new();

    /// <summary>Latest pointer position, if it moved since the last call.</summary>
    public bool TryTakeMouseMove(out int x, out int y)
    {
        var packed = Interlocked.Read(ref _mouse);
        x = (int)(packed >> 32);
        y = (int)(packed & 0xFFFFFFFF);
        return Interlocked.Exchange(ref _moved, 0) == 1;
    }

    public void Start()
    {
        if (_thread is not null) return;
        using var ready = new ManualResetEventSlim();
        _thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "Siamak input hooks" };
        _thread.Start();
        ready.Wait(TimeSpan.FromSeconds(3));
    }

    private void Run(ManualResetEventSlim ready)
    {
        _threadId = GetCurrentThreadId();
        var module = GetModuleHandle(null);
        var keyboard = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, module, 0);
        var mouse = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
        if (keyboard == IntPtr.Zero || mouse == IntPtr.Zero)
            App.Log.Error("Could not install input hooks", new Win32Exception(Marshal.GetLastWin32Error()));
        ready.Set();

        try
        {
            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }
        finally
        {
            if (keyboard != IntPtr.Zero) UnhookWindowsHookEx(keyboard);
            if (mouse != IntPtr.Zero) UnhookWindowsHookEx(mouse);
        }
    }

    private IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var msg = (int)wParam;
                var down = msg is WM_KEYDOWN or WM_SYSKEYDOWN;
                var up = msg is WM_KEYUP or WM_SYSKEYUP;
                if (down || up)
                {
                    var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                    var vk = (int)k.vkCode;
                    var keyId = ScanCodeMap.ToKeyId((int)k.scanCode, (k.flags & LLKHF_EXTENDED) != 0);
                    string? label = null;
                    if (down)
                    {
                        label = KeyLabels.Label(vk, keyId, TypedText(k, _mods), _mods);
                        _mods |= KeyLabels.ModifierOf(vk);
                    }
                    else
                    {
                        _mods &= ~KeyLabels.ModifierOf(vk);
                    }
                    Events.Enqueue(new KeyInput(keyId, label, down));
                }
            }
            catch
            {
                // never let an exception escape into the hook chain
            }
        }
        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var m = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                switch ((int)wParam)
                {
                    case WM_MOUSEMOVE:
                        Interlocked.Exchange(ref _mouse, ((long)m.pt.X << 32) | (uint)m.pt.Y);
                        Interlocked.Exchange(ref _moved, 1);
                        break;
                    case WM_LBUTTONDOWN: Events.Enqueue(new ButtonInput(MouseButton.Left, true)); break;
                    case WM_LBUTTONUP: Events.Enqueue(new ButtonInput(MouseButton.Left, false)); break;
                    case WM_RBUTTONDOWN: Events.Enqueue(new ButtonInput(MouseButton.Right, true)); break;
                    case WM_RBUTTONUP: Events.Enqueue(new ButtonInput(MouseButton.Right, false)); break;
                    case WM_MBUTTONDOWN: Events.Enqueue(new ButtonInput(MouseButton.Middle, true)); break;
                    case WM_MBUTTONUP: Events.Enqueue(new ButtonInput(MouseButton.Middle, false)); break;
                    case WM_MOUSEWHEEL or WM_MOUSEHWHEEL: Events.Enqueue(new WheelInput()); break;
                }
            }
            catch
            {
                // never let an exception escape into the hook chain
            }
        }
        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    /// <summary>The character the foreground app's keyboard layout produces for this key (Persian too).</summary>
    private static string? TypedText(KBDLLHOOKSTRUCT k, Modifiers mods)
    {
        var state = new byte[256];
        if (mods.HasFlag(Modifiers.Shift)) state[VK_SHIFT] = 0x80;
        if ((GetKeyState(VK_CAPITAL) & 1) != 0) state[VK_CAPITAL] = 0x01;

        var fg = GetForegroundWindow();
        var layout = GetKeyboardLayout(GetWindowThreadProcessId(fg, out _));
        var sb = new StringBuilder(8);
        // flag 0x4: do not change the keyboard state (keeps dead keys working for the user)
        var n = ToUnicodeEx(k.vkCode, k.scanCode, state, sb, sb.Capacity, 0x4, layout);
        return n > 0 ? sb.ToString(0, n) : null;
    }

    /// <summary>Removes the hooks. Siamak stops listening entirely (used while the cat is hidden).</summary>
    public void Stop()
    {
        if (_thread is null) return;
        PostThreadMessage(_threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        _thread.Join(TimeSpan.FromSeconds(2));
        _thread = null;
        _mods = Modifiers.None;
        Events.Clear();
    }

    public void Dispose() => Stop();

    // ---------------------------------------------------------------- Win32

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    private const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
    private const int WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204,
        WM_RBUTTONUP = 0x205, WM_MBUTTONDOWN = 0x207, WM_MBUTTONUP = 0x208, WM_MOUSEWHEEL = 0x20A, WM_MOUSEHWHEEL = 0x20E;
    private const uint WM_QUIT = 0x12;
    private const uint LLKHF_EXTENDED = 0x01;
    private const int VK_SHIFT = 0x10, VK_CAPITAL = 0x14;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG lpMsg);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint wVirtKey, uint wScanCode, byte[] lpKeyState,
        [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff, int cchBuff, uint wFlags, IntPtr dwhkl);
}
