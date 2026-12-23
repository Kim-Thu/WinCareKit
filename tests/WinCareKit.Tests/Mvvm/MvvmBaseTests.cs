using WinCareKit.App.Mvvm;
using Xunit;

namespace WinCareKit.Tests.Mvvm;

public sealed class MvvmBaseTests
{
    [Fact]
    public void ObservableObject_SetProperty_RaisesOnlyOnChange()
    {
        TestViewModel viewModel = new();
        List<string?> changed = [];
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        viewModel.Name = "WinCareKit";
        viewModel.Name = "WinCareKit";

        Assert.Equal(["Name"], changed);
    }

    [Fact]
    public void RelayCommand_Execute_RespectsCanExecute()
    {
        int executions = 0;
        bool allowed = false;
        RelayCommand command = new(() => executions++, () => allowed);

        command.Execute(null);
        allowed = true;
        command.Execute(null);

        Assert.Equal(1, executions);
    }

    [Fact]
    public async Task AsyncRelayCommand_ExecuteAsync_TracksRunningAndBlocksReentrancy()
    {
        TaskCompletionSource gate = new();
        int executions = 0;
        AsyncRelayCommand command = new(async _ =>
        {
            executions++;
            await gate.Task;
        });

        Task running = command.ExecuteAsync();
        Assert.True(command.IsRunning);
        Assert.False(command.CanExecute(null));
        await command.ExecuteAsync();
        gate.SetResult();
        await running;

        Assert.Equal(1, executions);
        Assert.False(command.IsRunning);
    }

    [Fact]
    public async Task AsyncRelayCommand_Cancel_CancelsOperationWithoutFailure()
    {
        AsyncRelayCommand command = new(
            token => Task.Delay(Timeout.InfiniteTimeSpan, token));

        Task running = command.ExecuteAsync();
        command.Cancel();
        await running;

        Assert.False(command.IsRunning);
        Assert.Null(command.LastException);
    }

    [Fact]
    public async Task AsyncRelayCommand_Failure_RoutesExceptionToHandler()
    {
        InvalidOperationException failure = new("boom");
        Exception? handled = null;
        AsyncRelayCommand command = new(
            _ => throw failure,
            onException: exception => handled = exception);

        await command.ExecuteAsync();

        Assert.Same(failure, handled);
        Assert.Same(failure, command.LastException);
        Assert.False(command.IsRunning);
    }

    [Fact]
    public void ViewModelBase_Dispose_RunsCleanupOnce()
    {
        TestViewModel viewModel = new();

        viewModel.Dispose();
        viewModel.Dispose();

        Assert.True(viewModel.IsDisposed);
        Assert.Equal(1, viewModel.DisposeCount);
    }

    private sealed class TestViewModel : ViewModelBase
    {
        private string _name = string.Empty;

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public int DisposeCount { get; private set; }

        protected override void OnDispose()
        {
            DisposeCount++;
        }
    }
}
