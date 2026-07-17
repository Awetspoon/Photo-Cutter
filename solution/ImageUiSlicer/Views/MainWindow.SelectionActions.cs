using System.Windows;
using System.Windows.Controls;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void ViewModel_SelectionSyncRequested(object? sender, EventArgs e)
    {
        SyncListSelectionFromViewModel();
    }

    private void SyncListSelectionFromViewModel()
    {
        if (_syncingSelection)
        {
            return;
        }

        _syncingSelection = true;
        CutoutLibrary.SetSelectedCutouts(VM.SelectedCutouts);
        _syncingSelection = false;
    }

    private void CommitSelection_Click(object sender, RoutedEventArgs e)
    {
        CanvasHost.TryFinalizePendingPolygon();
        if (VM.CommitSelectionCommand.CanExecute(null))
        {
            VM.CommitSelectionCommand.Execute(null);
        }

        CanvasHost.FocusCanvas();
    }

    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (VM.HasActiveSelection && VM.ClearSelectionCommand.CanExecute(null))
        {
            VM.ClearSelectionCommand.Execute(null);
            VM.StatusText = "Unfinished selection discarded.";
            CanvasHost.FocusCanvas();
            return;
        }

        if (VM.SelectedCutouts.Count == 0)
        {
            return;
        }

        var message = VM.SelectedCutouts.Count == 1
            ? $"Delete cut-out '{VM.PrimarySelectedCutout?.Name}'?"
            : $"Delete {VM.SelectedCutouts.Count} selected cut-outs?";
        var result = MessageBox.Show(this, message, "Photo Cutter", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            VM.DeleteSelectedCommand.Execute(null);
        }
    }

    private void Cutouts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingSelection)
        {
            return;
        }

        VM.SetSelectedCutouts(CutoutLibrary.SelectedCutouts);
    }

    private bool HandleNudge(int dx, int dy)
    {
        var handled = VM.TryNudgeSelectionOrCutouts(dx, dy);
        if (handled)
        {
            CanvasHost.FocusCanvas();
        }

        return handled;
    }

    private void SelectAllCutouts()
    {
        if (VM.Project.Cutouts.Count == 0)
        {
            return;
        }

        _syncingSelection = true;
        CutoutLibrary.SetSelectedCutouts(VM.Project.Cutouts);

        _syncingSelection = false;
        VM.SetSelectedCutouts(VM.Project.Cutouts);
    }
}
