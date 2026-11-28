namespace Siamak.Core;

/// <summary>
/// Makes sure only one Siamak runs per user session.
/// Create it on the UI thread at startup and dispose it on the same thread at exit.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private bool _disposed;

    public SingleInstance(string name)
    {
        _mutex = new Mutex(initiallyOwned: true, name, out var createdNew);
        IsFirst = createdNew;
    }

    /// <summary>True for the first running copy; false if Siamak was already running.</summary>
    public bool IsFirst { get; }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (IsFirst) _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
