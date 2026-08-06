using ImageUiSlicer.Infrastructure;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private CancellationTokenSource? _activeOperationCancellation;
    private bool _isBusy;
    private string _busyMessage = string.Empty;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaisePropertyChanged(nameof(IsNotBusy));
                RefreshCommands();
            }
        }
    }

    public bool IsNotBusy => !IsBusy;

    public string BusyMessage
    {
        get => _busyMessage;
        private set => SetProperty(ref _busyMessage, value);
    }

    public RelayCommand CancelOperationCommand { get; private set; } = null!;

    public bool TryBeginOperation(
        string message,
        CancellationToken cancellationToken,
        out CancellationToken operationToken)
    {
        if (IsBusy)
        {
            operationToken = cancellationToken;
            return false;
        }

        _activeOperationCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        BusyMessage = message;
        StatusText = message;
        IsBusy = true;
        CancelOperationCommand.RaiseCanExecuteChanged();
        operationToken = _activeOperationCancellation.Token;
        return true;
    }

    public void UpdateOperationStatus(string message)
    {
        if (!IsBusy)
        {
            return;
        }

        BusyMessage = message;
        StatusText = message;
    }

    public void CompleteOperation()
    {
        var cancellation = _activeOperationCancellation;
        _activeOperationCancellation = null;
        cancellation?.Dispose();
        IsBusy = false;
        BusyMessage = string.Empty;
        CancelOperationCommand.RaiseCanExecuteChanged();
    }

    public void CancelCurrentOperation()
    {
        if (!IsBusy)
        {
            return;
        }

        BusyMessage = "Cancelling…";
        StatusText = BusyMessage;
        _activeOperationCancellation?.Cancel();
        ExportAllCommand.Cancel();
        ExportSelectedCommand.Cancel();
    }
}
