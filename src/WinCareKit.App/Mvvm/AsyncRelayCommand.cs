using System.Windows.Input;

namespace WinCareKit.App.Mvvm;

/// <summary>
/// Asynchronous <see cref="ICommand"/> with reentrancy guard, cancellation
/// and routed exception handling, so a failing operation never escapes
/// through <see cref="ICommand.Execute"/> as an unhandled exception.
/// </summary>
public sealed class AsyncRelayCommand : ObservableObject, ICommand
{
    private readonly Func<CancellationToken, Task> _execute;
    private readonly Func<bool>? _canExecute;
    private readonly Action<Exception>? _onException;
    private CancellationTokenSource? _cancellationSource;
    private bool _isRunning;
    private Exception? _lastException;

    public AsyncRelayCommand(
        Func<CancellationToken, Task> execute,
        Func<bool>? canExecute = null,
        Action<Exception>? onException = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
        _onException = onException;
    }

    public event EventHandler? CanExecuteChanged;

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    public Exception? LastException
    {
        get => _lastException;
        private set => SetProperty(ref _lastException, value);
    }

    public bool CanExecute(object? parameter)
    {
        return !IsRunning && (_canExecute?.Invoke() ?? true);
    }

    public async void Execute(object? parameter)
    {
        await ExecuteAsync();
    }

    public async Task ExecuteAsync()
    {
        if (!CanExecute(null))
        {
            return;
        }

        using CancellationTokenSource cancellationSource = new();
        _cancellationSource = cancellationSource;
        LastException = null;
        IsRunning = true;
        try
        {
            await _execute(cancellationSource.Token);
        }
        catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
        {
            // Cancellation requested through Cancel() is a normal outcome,
            // not a failure to report.
        }
        catch (Exception exception)
        {
            LastException = exception;
            _onException?.Invoke(exception);
        }
        finally
        {
            _cancellationSource = null;
            IsRunning = false;
        }
    }

    public void Cancel()
    {
        _cancellationSource?.Cancel();
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
