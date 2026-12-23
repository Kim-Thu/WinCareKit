namespace WinCareKit.App.Mvvm;

/// <summary>
/// Base class for page/feature ViewModels. Navigation lifecycle is explicit
/// so subscriptions, timers and native resources are released when leaving a
/// page instead of leaking for the lifetime of the application.
/// </summary>
public abstract class ViewModelBase : ObservableObject, IDisposable
{
    private bool _disposed;

    public bool IsDisposed => _disposed;

    public virtual void OnNavigatedTo(object? parameter)
    {
    }

    public virtual void OnNavigatedFrom()
    {
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        OnDispose();
        GC.SuppressFinalize(this);
    }

    protected virtual void OnDispose()
    {
    }
}
