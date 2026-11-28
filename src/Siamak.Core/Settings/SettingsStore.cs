using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Siamak.Core.Settings;

/// <summary>Reads and writes settings.json safely.</summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keep Persian names readable in the file
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath { get; } = Path.Combine(AppPaths.DataDir, "settings.json");

    /// <summary>
    /// Loads settings; a missing file gives defaults. A damaged file is kept as settings.json.bad
    /// (so nothing is silently lost) and defaults are used.
    /// </summary>
    public static AppSettings Load(string path)
    {
        if (!File.Exists(path)) return new AppSettings();
        try
        {
            return (Deserialize(File.ReadAllText(path)) ?? throw new JsonException("empty")).Normalize();
        }
        catch (Exception ex) when (ex is JsonException or IOException or NotSupportedException or InvalidOperationException)
        {
            try { File.Copy(path, path + ".bad", overwrite: true); } catch (IOException) { }
            return new AppSettings();
        }
    }

    /// <summary>Writes to a temporary file first, then swaps it in, so a crash never leaves half a file.</summary>
    public static void Save(string path, AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, Serialize(settings));
        File.Move(temp, path, overwrite: true);
    }

    public static string Serialize(AppSettings s) => JsonSerializer.Serialize(s, Options);

    public static AppSettings? Deserialize(string json) => JsonSerializer.Deserialize<AppSettings>(json, Options);
}
