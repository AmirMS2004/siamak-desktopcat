using System.Windows.Automation;

namespace Siamak.App.Input;

/// <summary>
/// Knows whether the focused control in any app is a password field (UI Automation "IsPassword").
/// Event-driven (focus changes), so it costs nothing while the user stays in the same field.
/// </summary>
internal sealed class PasswordWatcher : IDisposable
{
    private readonly AutomationFocusChangedEventHandler _handler;
    private volatile bool _isPassword;
    private bool _subscribed;

    public PasswordWatcher()
    {
        _handler = OnFocusChanged;
        // Subscribing can take a moment; do it off the UI thread.
        Task.Run(() =>
        {
            try
            {
                Automation.AddAutomationFocusChangedEventHandler(_handler);
                _subscribed = true;
                Check(AutomationElement.FocusedElement);
            }
            catch (Exception ex)
            {
                App.Log.Error("Password watcher could not start", ex);
            }
        });
    }

    public bool IsPassword => _isPassword;

    private void OnFocusChanged(object sender, AutomationFocusChangedEventArgs e) => Check(sender as AutomationElement);

    private void Check(AutomationElement? element)
    {
        try
        {
            _isPassword = element is not null && element.Current.IsPassword;
        }
        catch
        {
            _isPassword = false; // the element went away
        }
    }

    public void Dispose()
    {
        try
        {
            if (_subscribed) Automation.RemoveAutomationFocusChangedEventHandler(_handler);
        }
        catch
        {
            // shutting down
        }
    }
}
