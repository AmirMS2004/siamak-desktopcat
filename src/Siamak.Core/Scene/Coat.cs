namespace Siamak.Core.Scene;

/// <summary>A fur colour set (design.md §3). Colours are hex strings so Core stays UI-free.</summary>
public sealed record Coat(
    string Name,
    string Base,
    string Light,
    string Shade,
    bool Dark,
    string? Whisker = null,
    string? Nose = null)
{
    /// <summary>The default and official coat: «سیامک».</summary>
    public static Coat Siamak { get; } = new("سیامک", "#1E1C25", "#3E394B", "#0D0C11", Dark: true);
}
