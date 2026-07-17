using System.Linq;
using System.Windows;
using ImageUiSlicer.Views.Dialogs;
using Microsoft.Win32;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void OpenWorkspace_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Image or Workspace",
            Filter = "Photo Cutter files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.iusproj|Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|Saved workspaces|*.iusproj|All Files|*.*",
            InitialDirectory = VM.GetInitialImageFolder(),
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (string.Equals(Path.GetExtension(dialog.FileName), ".iusproj", StringComparison.OrdinalIgnoreCase))
        {
            OpenProjectPath(dialog.FileName);
            return;
        }

        try
        {
            var bitmap = VM.LoadBitmap(dialog.FileName);
            if (!ConfirmContinueWithUnsavedChanges())
            {
                bitmap.Dispose();
                return;
            }

            VM.ApplyImageProject(dialog.FileName, bitmap);
            CanvasHost.FocusCanvas();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (dropped is null)
        {
            return;
        }

        var paths = dropped.Where(File.Exists).ToList();
        if (paths.Count == 0)
        {
            return;
        }

        var projectPath = paths.FirstOrDefault(path => string.Equals(Path.GetExtension(path), ".iusproj", StringComparison.OrdinalIgnoreCase));
        var imagePaths = paths.Where(VM.IsSupportedImage).ToList();
        if (string.IsNullOrWhiteSpace(projectPath) && imagePaths.Count == 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(projectPath))
        {
            OpenProjectPath(projectPath);
            return;
        }

        var chosenImage = ChooseDroppedImage(imagePaths);
        if (string.IsNullOrWhiteSpace(chosenImage))
        {
            return;
        }

        try
        {
            var bitmap = VM.LoadBitmap(chosenImage);
            if (!ConfirmContinueWithUnsavedChanges())
            {
                bitmap.Dispose();
                return;
            }

            VM.ApplyImageProject(chosenImage, bitmap);
            if (imagePaths.Count > 1)
            {
                VM.StatusText = $"Loaded {Path.GetFileName(chosenImage)} from {imagePaths.Count} dropped images.";
            }

            CanvasHost.FocusCanvas();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? ChooseDroppedImage(IReadOnlyList<string> imagePaths)
    {
        if (imagePaths.Count == 1)
        {
            return imagePaths[0];
        }

        var chooser = new DroppedImagePickerWindow(imagePaths, VM.IsLightMode)
        {
            Owner = this,
        };
        return chooser.Choice.ResolveSelection(chooser.ShowDialog() == true);
    }

    private void OpenProjectPath(string projectPath)
    {
        try
        {
            var project = VM.LoadProjectMetadata(projectPath);
            var imagePath = project.SourceImage.Path;
            var originalWidth = project.SourceImage.PixelWidth;
            var originalHeight = project.SourceImage.PixelHeight;
            var sourceWasRelocated = false;

            if (!File.Exists(imagePath))
            {
                MessageBox.Show(this, "The workspace image could not be found. Choose its new location to continue.", "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Information);
                var locateDialog = new OpenFileDialog
                {
                    Title = "Locate Workspace Image",
                    Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All Files|*.*",
                    InitialDirectory = VM.GetInitialImageFolder(),
                };
                if (locateDialog.ShowDialog() != true)
                {
                    return;
                }

                imagePath = locateDialog.FileName;
                sourceWasRelocated = true;
            }

            var bitmap = VM.LoadBitmap(imagePath);
            var dimensionsChanged =
                (originalWidth > 0 && originalWidth != bitmap.Width) ||
                (originalHeight > 0 && originalHeight != bitmap.Height);
            if (dimensionsChanged)
            {
                var continueResult = MessageBox.Show(
                    this,
                    "This image has different dimensions from the workspace image. Existing cut-outs may no longer align correctly.\n\nOpen it anyway?",
                    "Image Size Changed",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (continueResult != MessageBoxResult.Yes)
                {
                    bitmap.Dispose();
                    return;
                }
            }

            if (!ConfirmContinueWithUnsavedChanges())
            {
                bitmap.Dispose();
                return;
            }

            project.SourceImage.Path = imagePath;
            project.SourceImage.PixelWidth = bitmap.Width;
            project.SourceImage.PixelHeight = bitmap.Height;
            VM.ApplyLoadedProject(project, bitmap, projectPath);
            if (sourceWasRelocated)
            {
                VM.MarkDirty("Workspace image location updated.");
            }

            CanvasHost.FocusCanvas();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
