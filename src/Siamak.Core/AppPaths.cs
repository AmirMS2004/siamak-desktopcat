namespace Siamak.Core;

/// <summary>Where Siamak keeps its files on the user's machine.</summary>
public static class AppPaths
{
    /// <summary>%AppData%\Siamak</summary>
    public static string DataDir { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Siamak");

    /// <summary>%AppData%\Siamak\logs</summary>
    public static string LogDir { get; } = Path.Combine(DataDir, "logs");
}
