using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Siamak.App.Rendering;

namespace Siamak.App.Menu;

/// <summary>Menu colours for Windows light or dark app mode (brand.md §5 and §9).</summary>
internal static class MenuTheme
{
    public static void Apply(ResourceDictionary res)
    {
        var dark = !AppsUseLightTheme();
        Set(res, "Menu.Bg", dark ? "#1E1C25" : "#FAF5EC");
        Set(res, "Menu.Border", dark ? "#3A3546" : "#E4DCCB");
        Set(res, "Menu.Text", dark ? "#FAF5EC" : "#17151C");
        Set(res, "Menu.Subtle", "#8A8595");
        Set(res, "Menu.Icon", dark ? "#B4AEBF" : "#55515E");
        Set(res, "Menu.Hover", dark ? "#2E2A38" : "#EFE7D8");
        Set(res, "Menu.Accent", dark ? "#1FA7A0" : "#0F6F6A");
        Set(res, "Menu.SwitchOff", dark ? "#4A4556" : "#CFC7B8");
        Set(res, "Menu.Danger", dark ? "#E58A9A" : "#B3475A");
        Set(res, "Menu.Mark", dark ? "#FAF5EC" : "#17151C");
        Set(res, "Set.Side", dark ? "#191720" : "#F3ECDF");
        Set(res, "Set.CardBg", dark ? "#26232D" : "#FFFFFF");
    }

    private static void Set(ResourceDictionary res, string key, string hex) => res[key] = Brand.Solid(Brand.Hex(hex));

    private static bool AppsUseLightTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is not int v || v == 1;
    }
}
