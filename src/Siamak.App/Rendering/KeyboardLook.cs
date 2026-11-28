using Siamak.Core.Settings;

namespace Siamak.App.Rendering;

/// <summary>User colours for the mini keyboard and mouse (T6.2.4, T6.2.5).</summary>
internal sealed record KeyboardLook(string Case, string Keys, string Highlight, string Mouse, bool Letters)
{
    public static KeyboardLook Default { get; } = new("#2E2A38", "#F4EDDF", "#F5B82E", "#2E2A38", true);

    public static KeyboardLook From(AppSettings s) => new(s.KeyboardCase, s.KeyCaps, s.KeyHighlight, s.MouseBody, s.ShowKeyLetters);
}
