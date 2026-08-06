namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private void RefreshCommands()
    {
        ExportAllCommand.RaiseCanExecuteChanged();
        ExportSelectedCommand.RaiseCanExecuteChanged();
        CancelOperationCommand.RaiseCanExecuteChanged();
        CommitSelectionCommand.RaiseCanExecuteChanged();
        ClearSelectionCommand.RaiseCanExecuteChanged();
        DeleteSelectedCommand.RaiseCanExecuteChanged();
        MoveUpCommand.RaiseCanExecuteChanged();
        MoveDownCommand.RaiseCanExecuteChanged();
        UndoCommand.RaiseCanExecuteChanged();
        RedoCommand.RaiseCanExecuteChanged();
        RefreshCutoutNamingCommands();
        OnRefreshCommands();
    }

    private void UpdateComputedState()
    {
        RaisePropertyChanged(nameof(HasSelectedCutout));
        RaisePropertyChanged(nameof(HasSingleSelectedCutout));
        RaisePropertyChanged(nameof(PrimarySelectedCutout));
        RaisePropertyChanged(nameof(SelectedCutoutBounds));
        RaisePropertyChanged(nameof(SelectedCutoutSize));
        RaisePropertyChanged(nameof(SelectedCutoutMode));
        RaisePropertyChanged(nameof(HasReusableShape));
        RaisePropertyChanged(nameof(ReusableShapeSourceLabel));
        RaisePropertyChanged(nameof(HasSelectedSavedShape));
        RaisePropertyChanged(nameof(HasSavedShapes));
        RaisePropertyChanged(nameof(SavedShapesHeader));
        RaisePropertyChanged(nameof(CanCommitOrFinalizeSelection));
        RefreshSelectedCutoutInspectorPreview();
        RefreshCommands();
    }
}
