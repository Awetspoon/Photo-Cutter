using System.ComponentModel;
using System.Windows;
using Microsoft.Win32;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void SaveProject_Click(object sender, RoutedEventArgs e)
    {
        SaveProjectInteractive(forceSaveAs: false);
    }

    private void SaveProjectAs_Click(object sender, RoutedEventArgs e)
    {
        SaveProjectInteractive(forceSaveAs: true);
    }

    private void PickExportFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Choose where Photo Cutter should save exported PNG files",
            InitialDirectory = string.IsNullOrWhiteSpace(VM.ExportFolder) ? VM.GetInitialProjectFolder() : VM.ExportFolder,
            Multiselect = false,
        };

        if (dialog.ShowDialog(this) == true)
        {
            VM.ExportFolder = dialog.FolderName;
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (VM.IsBusy)
        {
            VM.CancelCurrentOperation();
            e.Cancel = true;
            return;
        }

        if (!ConfirmContinueWithUnsavedChanges())
        {
            e.Cancel = true;
            return;
        }

        _galleryWindow?.CloseForShutdown();
        PersistVisiblePaneWidths();
    }

    private bool SaveProjectInteractive(bool forceSaveAs)
    {
        try
        {
            var projectPath = VM.Project.ProjectFilePath;
            if (forceSaveAs || string.IsNullOrWhiteSpace(projectPath))
            {
                var dialog = new SaveFileDialog
                {
                    Title = "Save Workspace",
                    Filter = "Photo Cutter workspaces|*.iusproj|All Files|*.*",
                    DefaultExt = ".iusproj",
                    AddExtension = true,
                    FileName = $"{VM.Project.ProjectName}.iusproj",
                    InitialDirectory = VM.GetInitialProjectFolder(),
                };

                if (dialog.ShowDialog() != true)
                {
                    return false;
                }

                projectPath = dialog.FileName;
            }

            if (!PrepareUnfinishedCutoutForWorkspaceSave(out var unfinishedCutoutExcluded))
            {
                return false;
            }

            VM.SaveProject(projectPath);
            if (unfinishedCutoutExcluded)
            {
                VM.MarkDirty(
                    "Workspace saved. The unfinished outline is still open and was not included.",
                    touchProjectTimestamp: false);
            }

            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private bool PrepareUnfinishedCutoutForWorkspaceSave(out bool unfinishedCutoutExcluded)
    {
        unfinishedCutoutExcluded = false;
        if (!VM.HasActiveSelection && !CanvasHost.HasPendingPolygon)
        {
            return true;
        }

        var result = MessageBox.Show(
            this,
            "An unfinished outline cannot be stored in the workspace yet.\n\nYes = Save it as a cut-out first\nNo = Save the workspace without it\nCancel = Stay here",
            "Finish This Cut-out?",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Cancel)
        {
            return false;
        }

        if (result == MessageBoxResult.No)
        {
            unfinishedCutoutExcluded = true;
            return true;
        }

        CanvasHost.TryFinalizePendingPolygon();
        if (!VM.CommitSelectionCommand.CanExecute(null))
        {
            MessageBox.Show(
                this,
                "Finish the outline before saving it, or choose No to save the workspace without it.",
                "Finish This Cut-out?",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return false;
        }

        VM.CommitSelectionCommand.Execute(null);
        return true;
    }

    private bool ConfirmContinueWithUnsavedChanges()
    {
        if (VM.HasActiveSelection || CanvasHost.HasPendingPolygon)
        {
            var draftResult = MessageBox.Show(
                this,
                "You have an unfinished cut-out. Save it before continuing?\n\nYes = Save Cut-out, No = Discard, Cancel = Stay here.",
                "Unfinished Cut-out",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Warning);

            if (draftResult == MessageBoxResult.Cancel)
            {
                return false;
            }

            if (draftResult == MessageBoxResult.Yes)
            {
                CanvasHost.TryFinalizePendingPolygon();
                if (!VM.CommitSelectionCommand.CanExecute(null))
                {
                    MessageBox.Show(this, "Finish the outline before saving it, or choose No to discard it.", "Unfinished Cut-out", MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
                }

                VM.CommitSelectionCommand.Execute(null);
            }
            else
            {
                CanvasHost.ClearPendingPolygon();
                VM.ClearActiveSelection();
            }
        }

        if (!VM.IsDirty)
        {
            return true;
        }

        var result = MessageBox.Show(
            this,
            "Save changes before continuing?\n\nYes = Save, No = Discard, Cancel = Stay here.",
            "Photo Cutter",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => SaveProjectInteractive(forceSaveAs: false),
            MessageBoxResult.No => true,
            _ => false,
        };
    }
}
