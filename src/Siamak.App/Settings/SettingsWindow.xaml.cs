using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using Siamak.App.Rendering;
using Siamak.Core.Scene;
using Siamak.Core.Settings;

namespace Siamak.App.Settings;

/// <summary>
/// The settings window (T6.3): looks, behaviour, privacy and shortcuts, with a live preview of the cat.
/// Every change is applied right away (to the preview and the real cat) and saved automatically.
/// </summary>
public partial class SettingsWindow : Window
{
    // palettes (brand colours first)
    private static readonly string[] FurColours = ["#1E1C25", "#3B3842", "#5E5A66", "#8A8595", "#F1EDE4", "#EBD3A8", "#E08A3C", "#B08463", "#6B4A3A", "#2B2420", "#C9A27E", "#5E6A78"];
    private static readonly string[] MarkColours = ["#F3F0E9", "#17151C", "#B05E18", "#76563C", "#E08A3C", "#6A4428", "#5A4134", "#8A8595"];
    private static readonly string[] CaseColours = ["#2E2A38", "#17151C", "#F4EDDF", "#0F6F6A", "#1FA7A0", "#D98894", "#8A8595", "#3B6E8F"];
    private static readonly string[] KeyColours = ["#F4EDDF", "#FFFFFF", "#2E2A38", "#BFE8E5", "#F7D6DC", "#F5E2B0", "#C9C3D3"];
    private static readonly string[] HighlightColours = ["#F5B82E", "#1FA7A0", "#D98894", "#7FB3FF", "#9BE36B", "#FFFFFF"];

    private static readonly (CoatPattern Pattern, string Name)[] Patterns =
    [
        (CoatPattern.Solid, "یک‌رنگ"), (CoatPattern.Bicolor, "دورنگ"), (CoatPattern.Tuxedo, "کت‌وشلواری"),
        (CoatPattern.Stripes, "راه‌راه"), (CoatPattern.Calico, "خال‌خالی"), (CoatPattern.Points, "نوک تیره"),
    ];

    private readonly SettingsService _settings;
    private readonly CatWindow _cat;
    private readonly CustomCoat _draft = new() { Name = "", Pattern = CoatPattern.Solid, Base = "#5E5A66", Mark = "#F3F0E9" };
    private bool _loading;
    private bool _previewingDraft;

    internal SettingsWindow(SettingsService settings, CatWindow cat)
    {
        _settings = settings;
        _cat = cat;
        InitializeComponent();

        foreach (var (pattern, name) in Patterns)
        {
            var chip = new RadioButton { Content = name, Style = (Style)FindResource("Set.Chip"), GroupName = "pattern", Tag = pattern };
            chip.Checked += (_, _) => { _draft.Pattern = pattern; PreviewDraft(); };
            PatternChips.Children.Add(chip);
        }

        _settings.Changed += Load;
        Closed += (_, _) => _settings.Changed -= Load;
        Load();
    }

    // ------------------------------------------------------------------ settings → controls

    private void Load()
    {
        _loading = true;
        var s = _settings.Current;

        BuildCoatList(s);
        Swatches(BaseSwatches, FurColours, _draft.Base, c => { _draft.Base = c; PreviewDraft(); });
        Swatches(MarkSwatches, MarkColours, _draft.Mark, c => { _draft.Mark = c; PreviewDraft(); });
        BaseHex.Text = _draft.Base;
        MarkHex.Text = _draft.Mark;
        foreach (RadioButton chip in PatternChips.Children) chip.IsChecked = (CoatPattern)chip.Tag == _draft.Pattern;
        SaveCoatButton.IsEnabled = !string.IsNullOrWhiteSpace(CoatName.Text);

        Swatches(CaseSwatches, CaseColours, s.KeyboardCase, c => _settings.Update(x => x.KeyboardCase = c));
        Swatches(KeysSwatches, KeyColours, s.KeyCaps, c => _settings.Update(x => x.KeyCaps = c));
        Swatches(HighlightSwatches, HighlightColours, s.KeyHighlight, c => _settings.Update(x => x.KeyHighlight = c));
        Swatches(MouseSwatches, CaseColours, s.MouseBody, c => _settings.Update(x => x.MouseBody = c));
        ShowLetters.IsChecked = s.ShowKeyLetters;

        SizeSlider.Value = s.Size;
        OpacitySlider.Value = s.Opacity;
        FollowMouse.IsChecked = s.FollowMouse;
        Play.IsChecked = s.Play;
        Bubbles.IsChecked = s.KeyBubbles;
        Sleep.IsChecked = s.Sleep;
        StartWithWindows.IsChecked = s.StartWithWindows;
        DaydreamSlider.Value = s.DaydreamAfter;
        SleepSlider.Value = s.SleepAfter;
        DaydreamSlider.IsEnabled = SleepSlider.IsEnabled = s.Sleep;
        PrivacyMode.IsChecked = s.PrivacyMode;
        Locked.IsChecked = s.Locked;
        GreenScreen.IsChecked = s.GreenScreen;
        LockBox.Text = s.LockShortcut;
        PrivacyBox.Text = s.PrivacyShortcut;
        UpdateValueLabels();

        if (!_previewingDraft) Preview.SetLook(Coat.Find(s.Coat, s.CustomCoats), KeyboardLook.From(s));
        _loading = false;
    }

    private void UpdateValueLabels()
    {
        SizeValue.Text = Percent(SizeSlider.Value);
        OpacityValue.Text = Percent(OpacitySlider.Value);
        DaydreamValue.Text = Seconds(DaydreamSlider.Value);
        SleepValue.Text = Seconds(SleepSlider.Value);
    }

    private static string Percent(double v) => $"{Math.Round(v * 100).ToString(CultureInfo.InvariantCulture)}٪";

    private static string Seconds(double v) =>
        v < 90 ? $"{Math.Round(v)} ثانیه" : $"{Math.Round(v / 60.0, 1).ToString(CultureInfo.InvariantCulture)} دقیقه";

    // ------------------------------------------------------------------ coats

    private void BuildCoatList(AppSettings s)
    {
        CoatList.Children.Clear();
        foreach (var coat in Coat.Presets) CoatList.Children.Add(CoatTile(coat, s.Coat == coat.Name, null));
        foreach (var custom in s.CustomCoats)
        {
            var c = custom;
            CoatList.Children.Add(CoatTile(Coat.FromCustom(c), s.Coat == c.Name, () =>
                _settings.Update(x => x.CustomCoats.RemoveAll(k => k.Name == c.Name))));
        }
    }

    /// <summary>A tile with a little head silhouette in the coat's colours and its name.</summary>
    private FrameworkElement CoatTile(Coat coat, bool selected, Action? delete)
    {
        var head = new Path
        {
            Data = Geometry.Parse("M 9 1 L 7 7 Q 4 9 4 13 Q 4 19 11 19 Q 18 19 18 13 Q 18 9 15 7 L 13 1 L 11 5 Z"),
            Fill = Brand.Solid(Brand.Hex(coat.Base)),
            Stroke = Brand.Solid(Brand.Hex(ColorMath.Darken(coat.Base, 0.25))),
            StrokeThickness = 0.6,
            Stretch = Stretch.Uniform,
            Width = 34, Height = 32,
        };
        var face = new Grid { Width = 40, Height = 34, HorizontalAlignment = HorizontalAlignment.Center };
        face.Children.Add(head);
        if (coat.Mark is { } mark && coat.Pattern != CoatPattern.Solid)
            face.Children.Add(new Ellipse { Width = 14, Height = 9, Fill = Brand.Solid(Brand.Hex(mark)), Margin = new Thickness(0, 14, 0, 0) });
        foreach (var dx in new[] { -5.0, 5.0 })
            face.Children.Add(new Ellipse { Width = 3.6, Height = 3.6, Fill = Brand.Solid(Brand.Amber), Margin = new Thickness(dx * 2, 2, 0, 0) });

        var label = new TextBlock
        {
            Text = coat.Name, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = (Brush)FindResource("Menu.Text"), Margin = new Thickness(0, 4, 0, 0),
        };
        var stack = new StackPanel();
        stack.Children.Add(face);
        stack.Children.Add(label);

        var tile = new Border
        {
            Width = 84, Height = 78, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(10), Cursor = Cursors.Hand,
            Background = (Brush)FindResource("Set.CardBg"), Padding = new Thickness(4, 8, 4, 4),
            BorderThickness = new Thickness(selected ? 2 : 1),
            BorderBrush = (Brush)FindResource(selected ? "Menu.Accent" : "Menu.Border"),
            Child = stack, ToolTip = coat.Name,
        };
        tile.MouseLeftButtonUp += (_, _) =>
        {
            _previewingDraft = false;
            _settings.Update(x => x.Coat = coat.Name);
        };

        if (delete is null) return tile;
        var remove = new Button
        {
            Style = (Style)FindResource("Set.IconButton"), Width = 22, Height = 22, ToolTip = "حذف",
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -4, 4, 0),
            Content = new Path { Data = Geometry.Parse("M 0 0 L 7 7 M 7 0 L 0 7"), Stroke = (Brush)FindResource("Menu.Subtle"), StrokeThickness = 1.4 },
        };
        remove.Click += (_, e) => { e.Handled = true; delete(); };
        var holder = new Grid();
        holder.Children.Add(tile);
        holder.Children.Add(remove);
        return holder;
    }

    private void PreviewDraft()
    {
        if (_loading) return;
        _previewingDraft = true;
        BaseHex.Text = _draft.Base;
        MarkHex.Text = _draft.Mark;
        Swatches(BaseSwatches, FurColours, _draft.Base, c => { _draft.Base = c; PreviewDraft(); });
        Swatches(MarkSwatches, MarkColours, _draft.Mark, c => { _draft.Mark = c; PreviewDraft(); });
        Preview.SetLook(Coat.FromCustom(_draft), KeyboardLook.From(_settings.Current));
    }

    private void OnSaveCoatClick(object sender, RoutedEventArgs e)
    {
        var name = CoatName.Text.Trim();
        if (name.Length == 0) return;
        if (Coat.Presets.Any(p => p.Name == name)) name += " ۲";
        var saved = new CustomCoat { Name = name, Pattern = _draft.Pattern, Base = _draft.Base, Mark = _draft.Mark };
        _previewingDraft = false;
        CoatName.Text = "";
        _settings.Update(x =>
        {
            x.CustomCoats.RemoveAll(c => c.Name == name);
            x.CustomCoats.Add(saved);
            x.Coat = name;
        });
    }

    private void OnCoatNameChanged(object sender, TextChangedEventArgs e) =>
        SaveCoatButton.IsEnabled = !string.IsNullOrWhiteSpace(CoatName.Text);

    private void OnHexKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) OnHexCommit(sender, e);
    }

    private void OnHexCommit(object sender, RoutedEventArgs e)
    {
        var box = (TextBox)sender;
        var text = box.Text.Trim();
        if (!text.StartsWith('#')) text = "#" + text;
        if (!ColorMath.IsHex(text))
        {
            box.Text = box == BaseHex ? _draft.Base : _draft.Mark;
            return;
        }
        if (box == BaseHex) _draft.Base = text.ToUpperInvariant();
        else _draft.Mark = text.ToUpperInvariant();
        PreviewDraft();
    }

    // ------------------------------------------------------------------ swatches

    private void Swatches(WrapPanel panel, IEnumerable<string> colours, string current, Action<string> pick)
    {
        panel.Children.Clear();
        foreach (var hex in colours)
        {
            var selected = string.Equals(hex, current, StringComparison.OrdinalIgnoreCase);
            var dot = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand,
                Background = Brand.Solid(Brand.Hex(hex)), ToolTip = hex,
                BorderThickness = new Thickness(selected ? 3 : 1),
                BorderBrush = (Brush)FindResource(selected ? "Menu.Accent" : "Menu.Border"),
            };
            var h = hex;
            dot.MouseLeftButtonUp += (_, _) => pick(h);
            panel.Children.Add(dot);
        }
    }

    // ------------------------------------------------------------------ switches and sliders

    private void OnSwitchClick(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var on = ((CheckBox)sender).IsChecked == true;
        _settings.Update(s =>
        {
            if (sender == ShowLetters) s.ShowKeyLetters = on;
            else if (sender == FollowMouse) s.FollowMouse = on;
            else if (sender == Play) s.Play = on;
            else if (sender == Bubbles) s.KeyBubbles = on;
            else if (sender == Sleep) s.Sleep = on;
            else if (sender == StartWithWindows) s.StartWithWindows = on;
            else if (sender == PrivacyMode) s.PrivacyMode = on;
            else if (sender == Locked) s.Locked = on;
            else if (sender == GreenScreen) s.GreenScreen = on;
        });
    }

    private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsInitialized || SizeValue is null) return;
        UpdateValueLabels();
        if (_loading) return;
        var v = e.NewValue;
        _settings.Update(s =>
        {
            if (sender == SizeSlider) s.Size = Math.Round(v, 2);
            else if (sender == OpacitySlider) s.Opacity = Math.Round(v, 2);
            else if (sender == DaydreamSlider) s.DaydreamAfter = Math.Round(v);
            else if (sender == SleepSlider) s.SleepAfter = Math.Round(Math.Max(v, s.DaydreamAfter + 5));
        });
    }

    // ------------------------------------------------------------------ shortcuts (T6.3.4)

    private void OnShortcutFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // our own shortcuts would fire instead of reaching the box, so pause them while capturing
        _cat.SuspendShortcuts();
        ((TextBox)sender).Text = "کلیدها را بزنید…";
    }

    private void OnShortcutBlur(object sender, KeyboardFocusChangedEventArgs e)
    {
        _cat.ResumeShortcuts();
        Load();
    }

    private void OnShortcutKey(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;
        if (key == Key.Escape) { Keyboard.ClearFocus(); FocusManager.SetFocusedElement(this, this); return; }

        var box = (TextBox)sender;
        var status = box == LockBox ? LockStatus : PrivacyStatus;
        var mods = (HotkeyModifiers)(int)Keyboard.Modifiers;
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) mods |= HotkeyModifiers.Win;
        var name = Hotkey.KeyName(KeyInterop.VirtualKeyFromKey(key));
        var hk = name == "?" ? null : Hotkey.Parse(new Hotkey(mods, KeyInterop.VirtualKeyFromKey(key)).ToString());

        if (hk is not { } valid)
        {
            status.Text = "میان‌بر باید Ctrl یا Alt یا Win و یک حرف، عدد یا F1 تا F12 داشته باشد.";
            return;
        }
        var other = box == LockBox ? _settings.Current.PrivacyShortcut : _settings.Current.LockShortcut;
        if (valid.ToString() == other)
        {
            status.Text = "این میان‌بر برای کار دیگر سیامک انتخاب شده است.";
            return;
        }
        if (!_cat.IsShortcutAvailable(valid))
        {
            status.Text = $"{valid} را برنامهٔ دیگری گرفته است؛ میان‌بر دیگری انتخاب کنید.";
            return;
        }

        status.Text = "";
        box.Text = valid.ToString();
        _settings.Update(s =>
        {
            if (box == LockBox) s.LockShortcut = valid.ToString();
            else s.PrivacyShortcut = valid.ToString();
        });
        Keyboard.ClearFocus();
        FocusManager.SetFocusedElement(this, this);
    }

    // ------------------------------------------------------------------ window

    private void OnNav(object sender, RoutedEventArgs e)
    {
        if (PageLooks is null) return;
        PageLooks.Visibility = sender == NavLooks ? Visibility.Visible : Visibility.Collapsed;
        PageBehavior.Visibility = sender == NavBehavior ? Visibility.Visible : Visibility.Collapsed;
        PagePrivacy.Visibility = sender == NavPrivacy ? Visibility.Visible : Visibility.Collapsed;
        PageShortcuts.Visibility = sender == NavShortcuts ? Visibility.Visible : Visibility.Collapsed;
        PageTitle.Text = (string)((RadioButton)sender).Content;
    }

    /// <summary>Opens a page by name: looks, behavior, privacy, shortcuts.</summary>
    public void ShowPage(string page)
    {
        var nav = page.ToLowerInvariant() switch
        {
            "behavior" => NavBehavior,
            "privacy" => NavPrivacy,
            "shortcuts" => NavShortcuts,
            _ => NavLooks,
        };
        nav.IsChecked = true;
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        _previewingDraft = false;
        _settings.Reset();
    }

    private void OnDragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is not TextBox) DragMove();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
