using Siamak.Core.Scene;
using Siamak.Core.Settings;

namespace Siamak.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "siamak-settings-" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var s = SettingsStore.Load(FilePath);
        Assert.Equal(1, s.Size);
        Assert.Equal("سیامک", s.Coat);
        Assert.Equal("Ctrl+Alt+L", s.LockShortcut);
    }

    [Fact]
    public void Saves_and_loads_everything_including_persian_names()
    {
        var s = new AppSettings { Left = 120, Top = 300, Size = 1.3, Coat = "پشمک", ShowKeyLetters = false, SleepAfter = 300 };
        s.CustomCoats.Add(new CustomCoat { Name = "پشمک", Pattern = CoatPattern.Calico, Base = "#F1EDE4", Mark = "#E08A3C" });
        SettingsStore.Save(FilePath, s);

        Assert.Contains("پشمک", File.ReadAllText(FilePath));
        var back = SettingsStore.Load(FilePath);
        Assert.Equal(120, back.Left);
        Assert.Equal(1.3, back.Size);
        Assert.Equal("پشمک", back.Coat);
        Assert.False(back.ShowKeyLetters);
        Assert.Equal(CoatPattern.Calico, back.CustomCoats.Single().Pattern);
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void A_damaged_file_gives_defaults_and_is_kept_aside()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, "{ this is not json");

        var s = SettingsStore.Load(FilePath);

        Assert.Equal(new AppSettings().Size, s.Size);
        Assert.True(File.Exists(FilePath + ".bad"));
    }

    [Fact]
    public void Out_of_range_and_malformed_values_are_repaired()
    {
        var s = new AppSettings
        {
            Size = 9, Opacity = 0, KeyCaps = "red", Coat = "nobody", DaydreamAfter = 100, SleepAfter = 50,
            LockShortcut = "L", PrivacyShortcut = "Ctrl+Alt+L", Left = double.NaN,
        };
        s.CustomCoats.Add(new CustomCoat { Name = "  ", Base = "#000000", Mark = "#FFFFFF" });
        s.Normalize();

        Assert.Equal(AppSettings.MaxSize, s.Size);
        Assert.Equal(AppSettings.MinOpacity, s.Opacity);
        Assert.Equal("#F4EDDF", s.KeyCaps);
        Assert.Equal("سیامک", s.Coat);
        Assert.True(s.SleepAfter > s.DaydreamAfter);
        Assert.Equal("Ctrl+Alt+L", s.LockShortcut);
        Assert.Equal("Ctrl+Alt+P", s.PrivacyShortcut); // a duplicate of the lock shortcut is not allowed
        Assert.Null(s.Left);
        Assert.Empty(s.CustomCoats);
    }
}

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+L", "Ctrl+Alt+L")]
    [InlineData("alt + shift + f5", "Alt+Shift+F5")]
    [InlineData("Win+Ctrl+7", "Ctrl+Win+7")]
    public void Parses_and_prints(string text, string expected) =>
        Assert.Equal(expected, Hotkey.Parse(text)!.Value.ToString());

    [Theory]
    [InlineData("L")]            // no modifier
    [InlineData("Shift+L")]      // Shift alone would steal normal typing
    [InlineData("Ctrl+Alt")]     // no key
    [InlineData("Ctrl+L+K")]     // two keys
    [InlineData("Ctrl+Tab")]     // unsupported key
    public void Rejects_unusable_shortcuts(string text) => Assert.Null(Hotkey.Parse(text));

    [Fact]
    public void Modifier_flags_match_register_hotkey() =>
        Assert.Equal(0x1 | 0x2, (int)Hotkey.Parse("Ctrl+Alt+P")!.Value.Modifiers);
}

public class CoatTests
{
    [Fact]
    public void Colour_math_lightens_darkens_and_measures()
    {
        Assert.Equal("#FFFFFF", ColorMath.Lighten("#000000", 1));
        Assert.Equal("#000000", ColorMath.Darken("#FFFFFF", 1));
        Assert.Equal("#808080", ColorMath.Lighten("#000000", 0.5019));
        Assert.True(ColorMath.Luminance("#FFFFFF") > 0.99);
        Assert.True(ColorMath.Luminance("#17151C") < 0.02);
        Assert.False(ColorMath.IsHex("#12345"));
        Assert.True(ColorMath.IsHex("#AbCdEf"));
    }

    [Fact]
    public void A_custom_coat_gets_light_and_shade_and_white_paws_for_tuxedo()
    {
        var c = Coat.FromCustom(new CustomCoat { Name = "x", Pattern = CoatPattern.Tuxedo, Base = "#202020", Mark = "#F3F0E9" });
        Assert.True(c.Dark);
        Assert.True(ColorMath.Luminance(c.Light) > ColorMath.Luminance(c.Base));
        Assert.True(ColorMath.Luminance(c.Shade) < ColorMath.Luminance(c.Base));
        Assert.Equal("#F3F0E9", c.Paw);
        Assert.True(c.Custom);
    }

    [Fact]
    public void Find_returns_presets_custom_coats_or_the_default()
    {
        var custom = new[] { new CustomCoat { Name = "پشمک", Base = "#F1EDE4", Mark = "#E08A3C" } };
        Assert.Equal("نارنجی", Coat.Find("نارنجی", custom).Name);
        Assert.Equal("پشمک", Coat.Find("پشمک", custom).Name);
        Assert.Equal("سیامک", Coat.Find("missing", custom).Name);
    }

    [Fact]
    public void Presets_have_unique_names_and_valid_colours()
    {
        Assert.Equal(Coat.Presets.Count, Coat.Presets.Select(p => p.Name).Distinct().Count());
        foreach (var p in Coat.Presets)
        {
            Assert.True(ColorMath.IsHex(p.Base) && ColorMath.IsHex(p.Light) && ColorMath.IsHex(p.Shade), p.Name);
            if (p.Pattern != CoatPattern.Solid) Assert.True(ColorMath.IsHex(p.Mark), p.Name);
        }
    }
}
