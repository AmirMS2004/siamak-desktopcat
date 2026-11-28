using System.Windows.Threading;
using Siamak.Core.Settings;

namespace Siamak.App.Settings;

/// <summary>
/// Holds the user's settings, tells everyone when they change and saves them shortly after
/// (debounced, so dragging a slider doesn't write the file 60 times a second).
/// </summary>
internal sealed class SettingsService
{
    private readonly string _path;
    private readonly DispatcherTimer _saveTimer;

    public SettingsService(string path)
    {
        _path = path;
        Current = SettingsStore.Load(path);
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _saveTimer.Tick += (_, _) => SaveNow();
    }

    public AppSettings Current { get; private set; }

    /// <summary>Raised on the UI thread after any change.</summary>
    public event Action? Changed;

    public void Update(Action<AppSettings> change)
    {
        change(Current);
        Current.Normalize();
        Changed?.Invoke();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>Back to defaults, keeping where the cat sits.</summary>
    public void Reset() => Update(s =>
    {
        var fresh = new AppSettings { Left = s.Left, Top = s.Top, CustomCoats = s.CustomCoats };
        foreach (var p in typeof(AppSettings).GetProperties().Where(p => p.CanWrite))
            p.SetValue(s, p.GetValue(fresh));
    });

    public void SaveNow()
    {
        _saveTimer.Stop();
        try
        {
            SettingsStore.Save(_path, Current);
        }
        catch (Exception ex)
        {
            App.Log.Error("Could not save settings", ex);
        }
    }
}
