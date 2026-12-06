using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Siamak.App.Input;
using Siamak.App.Interop;
using Siamak.App.Menu;
using Siamak.App.Rendering;
using Siamak.App.Settings;
using Siamak.App.Tray;
using Siamak.Core;
using Siamak.Core.Behavior;
using Siamak.Core.Scene;
using Siamak.Core.Settings;

namespace Siamak.App;

public partial class App : Application
{
    private const string MutexName = @"Local\Siamak.DesktopCat.SingleInstance";

    private SingleInstance? _single;
    private TrayIcon? _tray;
    private CatWindow? _cat;
    private SettingsWindow? _settingsWindow;
    private readonly AppState _state = new();
    private SettingsService? _settings;
    private GlobalInputHook? _input;
    private PasswordWatcher? _passwords;
    private (Coat Coat, KeyboardLook Look)? _appliedLook;
    private DispatcherTimer? _topmostTimer;
    private SystemWatcher? _system;
    private bool? _autoStartApplied;

    /// <summary>Local error log: %AppData%\Siamak\logs\siamak.log</summary>
    public static FileLog Log { get; } = new(AppPaths.LogDir);

    protected override void OnStartup(StartupEventArgs e)
    {
        // build helper: "Siamak.exe --export-icon <path>" writes the app icon and exits
        // design-review helper: "Siamak.exe --render-poses <folder>" writes PNGs of fixed poses and exits
        if (e.Args is ["--render-poses", var poseFolder])
        {
            PoseRenderer.RenderAll(poseFolder);
            Shutdown();
            return;
        }
        if (e.Args is ["--render-video", var videoFolder])
        {
            VideoRenderer.Render(videoFolder);
            Shutdown();
            return;
        }
        if (e.Args is ["--render-social", var socialFile])
        {
            PoseRenderer.RenderSocial(socialFile);
            Shutdown();
            return;
        }

        if (e.Args is ["--export-icon", var iconPath])
        {
            AppIconExporter.WriteIco(iconPath);
            Shutdown();
            return;
        }

        _single = new SingleInstance(MutexName);
        if (!_single.IsFirst)
        {
            // Siamak is already sitting on the desktop.
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Unhandled UI exception", args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Error("Unhandled exception", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error("Unobserved task exception", args.Exception);
            args.SetObserved();
        };

        base.OnStartup(e);
        Log.Info("Siamak started");
        MenuTheme.Apply(Resources);

        _settings = new SettingsService(SettingsStore.DefaultPath);
        // "Start with Windows" lives in the registry (the installer can set it too): read it, and only
        // write it when the user changes the switch.
        _settings.Current.StartWithWindows = AutoStart.IsEnabled();
        _autoStartApplied = _settings.Current.StartWithWindows;
        _input = new GlobalInputHook();
        _passwords = new PasswordWatcher();
        _cat = new CatWindow(_state);
        _cat.Scene.Input = _input;
        _cat.Scene.Passwords = _passwords;
        if (_settings.Current is { Left: { } l, Top: { } t }) _cat.StartPosition = (l, t);
        _cat.Moved += (x, y) => _settings.Update(s => { s.Left = x; s.Top = y; });

        ApplySettings();
        _settings.Changed += ApplySettings;
        _state.Changed += () => _settings.Update(s =>
        {
            s.Locked = _state.Locked;
            s.PrivacyMode = _state.PrivacyMode;
            s.Opacity = _state.Opacity;
            s.GreenScreen = _state.GreenScreen;
        });

        var menu = new CatMenu(_cat, _state, ExitApp, OpenSettings);
        _cat.MenuRequested += menu.ShowAtCursor;
        _cat.Show();

        _tray = new TrayIcon(_cat, _state, menu.ShowAtCursor);

        // pause when nobody can see the cat, draw less on battery
        _system = new SystemWatcher();
        _system.Attach(new System.Windows.Interop.WindowInteropHelper(_cat).Handle);
        _cat.Scene.Conditions = _system.Current;
        _system.Changed += () => _cat.Scene.Conditions = _system.Current;

        // T7.2: monitors plugged/unplugged, resolution and theme changes, staying on top
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _topmostTimer.Tick += (_, _) => _cat?.ReassertTopmost();
        _topmostTimer.Start();

        // "Siamak.exe --settings" opens the settings window straight away
        if (e.Args.Any(a => a.StartsWith("--settings", StringComparison.OrdinalIgnoreCase)))
        {
            OpenSettings();
            var page = e.Args.First(a => a.StartsWith("--settings", StringComparison.OrdinalIgnoreCase)).Split('=').ElementAtOrDefault(1);
            if (page is not null) _settingsWindow?.ShowPage(page);
        }
    }

    /// <summary>Pushes the current settings into the cat, its window and the shared switches.</summary>
    private void ApplySettings()
    {
        if (_settings is null || _cat is null) return;
        var s = _settings.Current;

        var look = (Coat.Find(s.Coat, s.CustomCoats), KeyboardLook.From(s));
        if (_appliedLook != look)
        {
            _cat.Scene.SetLook(look.Item1, look.Item2);
            _appliedLook = look;
        }

        var sim = _cat.Scene.Simulation;
        sim.FollowMouse = s.FollowMouse;
        sim.SleepEnabled = s.Sleep;
        sim.BubblesEnabled = s.KeyBubbles;
        sim.Timings = new BehaviorTimings(s.DaydreamAfter, s.SleepAfter);
        _cat.PlayEnabled = s.Play;
        if (s.StartWithWindows != _autoStartApplied) { AutoStart.Set(s.StartWithWindows); _autoStartApplied = s.StartWithWindows; }
        _cat.SetSize(s.Size);
        _cat.SetShortcuts(Hotkey.Parse(s.LockShortcut)!.Value, Hotkey.Parse(s.PrivacyShortcut)!.Value);

        _state.Locked = s.Locked;
        _state.PrivacyMode = s.PrivacyMode;
        _state.Opacity = s.Opacity;
        _state.GreenScreen = s.GreenScreen;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => _cat?.OnDisplaysChanged());

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)) return;
        Dispatcher.BeginInvoke(() =>
        {
            MenuTheme.Apply(Resources); // menu and settings window follow Windows light/dark
            _tray?.Refresh();           // tray icon: white on a dark taskbar, dark on a light one
        });
    }

    private void OpenSettings()
    {
        if (_settings is null || _cat is null) return;
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_settings, _cat);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void ExitApp()
    {
        _settings?.SaveNow();
        _settingsWindow?.Close();
        _tray?.Dispose();
        _tray = null;
        _cat?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _topmostTimer?.Stop();
        _system?.Dispose();
        _settings?.SaveNow();
        _tray?.Dispose();
        _input?.Dispose();
        _passwords?.Dispose();
        if (_single?.IsFirst == true) Log.Info("Siamak stopped");
        _single?.Dispose();
        base.OnExit(e);
    }
}
