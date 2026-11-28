using System.Windows;
using System.Windows.Controls;

namespace Siamak.App.Menu;

/// <summary>
/// Siamak's one menu, opened by right-clicking the cat or the tray icon.
/// Built fresh each time so ticks always match the current state. Styled in Menu/MenuTheme.xaml.
/// </summary>
internal sealed class CatMenu(CatWindow cat, AppState state, Action exit, Action openSettings)
{
    private readonly MenuHost _host = new();

    public void ShowAtCursor() => _host.ShowAtCursor(Build());

    private ContextMenu Build()
    {
        var menu = new ContextMenu { FlowDirection = FlowDirection.RightToLeft };

        menu.Items.Add(Item(cat.IsVisible ? "پنهان کردن سیامک" : "نمایش سیامک", cat.ToggleVisibility, icon: cat.IsVisible ? Icons.Hide : Icons.Show));
        menu.Items.Add(Line());
        menu.Items.Add(Toggle("قفل", "کلیک‌ها از رویش رد شوند", state.Locked, "Ctrl+Alt+L", () => state.Locked = !state.Locked, Icons.Lock));
        menu.Items.Add(Toggle("حالت حریم خصوصی", "فقط دست چپ یا راست", state.PrivacyMode, "Ctrl+Alt+P", () => state.PrivacyMode = !state.PrivacyMode, Icons.Eye));

        menu.Items.Add(Toggle("پرده سبز", "برای استریم و OBS", state.GreenScreen, "", () => state.GreenScreen = !state.GreenScreen, Icons.Screen));

        var opacity = Item("شفافیت", null, icon: Icons.Opacity);
        foreach (var step in AppState.OpacitySteps)
        {
            var s = step;
            var it = Item($"{s * 100:0}٪", () => state.Opacity = s);
            it.IsCheckable = true;
            it.IsChecked = Math.Abs(s - state.Opacity) < 0.001;
            opacity.Items.Add(it);
        }
        menu.Items.Add(opacity);

        menu.Items.Add(Item("تنظیمات…", openSettings, icon: Icons.Settings));

        menu.Items.Add(Line());
        var quit = Item("خروج", exit, icon: Icons.Exit);
        quit.Tag = "danger";
        menu.Items.Add(quit);
        return menu;
    }

    // menus ignore implicit Separator styles, so the brand separator is set explicitly
    private static Separator Line() => new() { Style = (Style)Application.Current.FindResource("MenuSeparator") };

    private static MenuItem Item(string header, Action? click, string? icon = null)
    {
        var item = new MenuItem { Header = header };
        if (icon is not null)
        {
            var g = System.Windows.Media.Geometry.Parse(icon);
            g.Freeze();
            item.Icon = g;
        }
        if (click is not null) item.Click += (_, _) => click();
        return item;
    }

    private static MenuItem Toggle(string title, string hint, bool on, string shortcut, Action click, string icon)
    {
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = title });
        header.Children.Add(new TextBlock { Text = hint, FontSize = 11, Opacity = 0.6 });
        var item = Item("", click, icon);
        item.Header = header;
        item.IsCheckable = false; // the switch on the left shows the state
        item.IsChecked = on;
        item.InputGestureText = shortcut;
        item.Tag = "switch";
        return item;
    }

    /// <summary>Small line icons (path data in a 16×16 box).</summary>
    private static class Icons
    {
        public const string Hide = "M 1 8 Q 8 1 15 8 Q 8 15 1 8 Z M 2 14 L 14 2";
        public const string Show = "M 1 8 Q 8 1 15 8 Q 8 15 1 8 Z M 8 5.5 A 2.5 2.5 0 1 1 7.99 5.5";
        public const string Lock = "M 3.5 7.5 L 12.5 7.5 L 12.5 14.5 L 3.5 14.5 Z M 5.5 7.5 L 5.5 5 A 2.5 2.5 0 0 1 10.5 5 L 10.5 7.5";
        public const string Eye = "M 1 9 Q 8 15 15 9 M 3 11.5 L 1.5 13.5 M 8 12.5 L 8 15 M 13 11.5 L 14.5 13.5";
        public const string Opacity = "M 8 1.5 A 6.5 6.5 0 1 0 8 14.5 A 6.5 6.5 0 1 0 8 1.5 Z M 8 1.5 L 8 14.5";
        public const string Settings = "M 2 4 L 14 4 M 2 8 L 14 8 M 2 12 L 14 12 M 5 2.5 L 5 5.5 M 11 6.5 L 11 9.5 M 7 10.5 L 7 13.5";
        public const string Screen = "M 1.5 2.5 L 14.5 2.5 L 14.5 11.5 L 1.5 11.5 Z M 5 14.5 L 11 14.5 M 8 11.5 L 8 14.5";
        public const string Exit = "M 9 2 L 3 2 L 3 14 L 9 14 M 7 8 L 15 8 M 12 5 L 15 8 L 12 11";
    }
}
