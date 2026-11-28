using System.Windows;
using Siamak.App.Input;
using Siamak.App.Menu;
using Siamak.App.Tray;
using Siamak.Core;

namespace Siamak.App;

public partial class App : Application
{
    private const string MutexName = @"Local\Siamak.DesktopCat.SingleInstance";

    private SingleInstance? _single;
    private TrayIcon? _tray;
    private CatWindow? _cat;
    private readonly AppState _state = new();
    private GlobalInputHook? _input;
    private PasswordWatcher? _passwords;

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

        _input = new GlobalInputHook();
        _passwords = new PasswordWatcher();
        _cat = new CatWindow(_state);
        _cat.Scene.Input = _input;
        _cat.Scene.Passwords = _passwords;

        var menu = new CatMenu(_cat, _state, ExitApp);
        _cat.MenuRequested += menu.ShowAtCursor;
        _cat.Show();

        _tray = new TrayIcon(_cat, _state, menu.ShowAtCursor);
    }

    private void ExitApp()
    {
        _tray?.Dispose();
        _tray = null;
        _cat?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _input?.Dispose();
        _passwords?.Dispose();
        if (_single?.IsFirst == true) Log.Info("Siamak stopped");
        _single?.Dispose();
        base.OnExit(e);
    }
}
