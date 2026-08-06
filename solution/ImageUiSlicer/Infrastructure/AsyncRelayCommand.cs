using System.Windows.Input;

namespace ImageUiSlicer.Infrastructure;

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<CancellationToken, Task> _execute;
    private readonly Func<bool>? _canExecute;
    private CancellationTokenSource? _executionCancellation;
    private bool _isRunning;

    public AsyncRelayCommand(
        Func<CancellationToken, Task> execute,
        Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool IsRunning => _isRunning;

    public bool CanExecute(object? parameter) =>
        !_isRunning && (_canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter)
    {
        try
        {
            await ExecuteAsync();
        }
        catch (OperationCanceledException)
        {
            // Cancellation is an expected user action.
        }
        catch (Exception ex)
        {
            ExecutionFailed?.Invoke(this, ex);
        }
    }

    public async Task ExecuteAsync()
    {
        if (!CanExecute(null))
        {
            return;
        }

        _executionCancellation = new CancellationTokenSource();
        SetIsRunning(true);
        try
        {
            await _execute(_executionCancellation.Token);
        }
        finally
        {
            _executionCancellation.Dispose();
            _executionCancellation = null;
            SetIsRunning(false);
        }
    }

    public void Cancel() => _executionCancellation?.Cancel();

    public event EventHandler? CanExecuteChanged;

    public event EventHandler<Exception>? ExecutionFailed;

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    private void SetIsRunning(bool value)
    {
        if (_isRunning == value)
        {
            return;
        }

        _isRunning = value;
        RaiseCanExecuteChanged();
    }
}
