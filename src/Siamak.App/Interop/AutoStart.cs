using Microsoft.Win32;

namespace Siamak.App.Interop;

/// <summary>"Start with Windows" for the current user only (HKCU\…\Run), no admin rights needed (T8.1.4).</summary>
internal static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Siamak";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(Name) is string;
    }

    public static void Set(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            if (enabled)
            {
                var exe = Environment.ProcessPath;
                if (exe is not null && key.GetValue(Name) as string != Quote(exe)) key.SetValue(Name, Quote(exe));
            }
            else if (key.GetValue(Name) is not null)
            {
                key.DeleteValue(Name, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            App.Log.Error("Could not change start-with-Windows", ex);
        }
    }

    private static string Quote(string path) => $"\"{path}\"";
}
