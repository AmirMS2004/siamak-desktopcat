using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Siamak.App.Interop;
using Siamak.Core;

namespace Siamak.App;

/// <summary>
/// The borderless, transparent, always-on-top window the cat lives in.
/// It never takes focus, has no taskbar button and is hidden from Alt+Tab.
/// </summary>
public partial class CatWindow : Window
{
    public CatWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => MoveToDefaultPlace();
        Scene.MouseLeftButtonDown += OnSceneMouseLeftButtonDown;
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
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.UpdateExStyle(hwnd,
            add: NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE,
            remove: NativeMethods.WS_EX_APPWINDOW);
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
        // Drag the cat anywhere; keep it on the screen afterwards.
        DragMove();
        var vs = new Area(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                          SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        (Left, Top) = Placement.ClampInto(vs, Left, Top, ActualWidth, ActualHeight);
    }

    private void OnHideClick(object sender, RoutedEventArgs e) => Hide();

    private void OnExitClick(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
}
