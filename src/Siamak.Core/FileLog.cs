namespace Siamak.Core;

/// <summary>
/// A tiny local log file for errors and app lifecycle events.
/// PRIVACY: never pass key names, typed text or anything from the keyboard hook to this log.
/// </summary>
public sealed class FileLog
{
    private readonly object _gate = new();
    private readonly long _maxBytes;

    public FileLog(string directory, string fileName = "siamak.log", long maxBytes = 1_000_000)
    {
        FilePath = Path.Combine(directory, fileName);
        _maxBytes = maxBytes;
    }

    public string FilePath { get; }

    public void Info(string message) => Write("INFO", message);

    /// <summary>
    /// Logs an error. Only the exception's type and stack trace are written, never its message:
    /// a message can carry data (e.g. a dictionary key) and that data could come from the keyboard.
    /// </summary>
    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message}{Environment.NewLine}{Describe(exception)}");

    private static string Describe(Exception ex)
    {
        var sb = new System.Text.StringBuilder();
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e != ex) sb.AppendLine("--- inner ---");
            sb.AppendLine(e.GetType().FullName + (e is System.ComponentModel.Win32Exception w ? $" (code {w.NativeErrorCode})" : ""));
            if (e.StackTrace is { } st) sb.AppendLine(st);
        }
        return sb.ToString().TrimEnd();
    }

    private void Write(string level, string message)
    {
        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                RotateIfNeeded();
                File.AppendAllText(FilePath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never crash the app.
        }
    }

    /// <summary>Keeps one previous file (siamak.log.1) once the log passes the size limit.</summary>
    private void RotateIfNeeded()
    {
        var info = new FileInfo(FilePath);
        if (!info.Exists || info.Length < _maxBytes) return;

        var previous = FilePath + ".1";
        File.Delete(previous);
        File.Move(FilePath, previous);
    }
}
