using System.Windows;
using Siamak.App.Input;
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

    /// <summary>Local error log: %AppData%\Siamak\logs\siamak.log</summary>
    public static FileLog Log { get; } = new(AppPaths.LogDir);

    protected override void OnStartup(StartupEventArgs e)
    {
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
        });

        var menu = new CatMenu(_cat, _state, ExitApp, OpenSettings);
        _cat.MenuRequested += menu.ShowAtCursor;
        _cat.Show();

        _tray = new TrayIcon(_cat, _state, menu.ShowAtCursor);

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
        _cat.SetSize(s.Size);
        _cat.SetShortcuts(Hotkey.Parse(s.LockShortcut)!.Value, Hotkey.Parse(s.PrivacyShortcut)!.Value);

        _state.Locked = s.Locked;
        _state.PrivacyMode = s.PrivacyMode;
        _state.Opacity = s.Opacity;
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
        _settings?.SaveNow();
        _tray?.Dispose();
        _input?.Dispose();
        _passwords?.Dispose();
        if (_single?.IsFirst == true) Log.Info("Siamak stopped");
        _single?.Dispose();
        base.OnExit(e);
    }
}
