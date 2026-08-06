using System.Linq;
using System.Windows;
using ImageUiSlicer.Core.Images;
using ImageUiSlicer.Views.Dialogs;
using Microsoft.Win32;
using SkiaSharp;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void OpenWorkspace_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Image or Workspace",
            Filter = $"Photo Cutter files|{ImageFormatCatalog.DialogPattern};*.iusproj|Images|{ImageFormatCatalog.DialogPattern}|Saved workspaces|*.iusproj|All Files|*.*",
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

        if (!VM.IsSupportedImage(dialog.FileName))
        {
            ShowUnsupportedImageFormat(dialog.FileName);
            return;
        }

        OpenImagePath(dialog.FileName);
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (VM.IsBusy)
        {
            return;
        }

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
            ShowUnsupportedImageFormat(paths[0]);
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

        OpenImagePath(
            chosenImage,
            imagePaths.Count > 1
                ? $"Loaded {Path.GetFileName(chosenImage)} from {imagePaths.Count} dropped images."
                : null);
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

    private void OpenImagePath(string imagePath, string? successStatus = null)
    {
        SKBitmap? bitmap = null;
        try
        {
            var fingerprint = VM.ReadSourceImageFingerprint(imagePath);
            bitmap = VM.LoadBitmap(imagePath);
            if (!ConfirmContinueWithUnsavedChanges())
            {
                return;
            }

            VM.ApplyImageProject(imagePath, bitmap, fingerprint);
            bitmap = null;
            if (!string.IsNullOrWhiteSpace(successStatus))
            {
                VM.StatusText = successStatus;
            }

            CanvasHost.FocusCanvas();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
            VM.StatusText = "The image could not be opened.";
        }
        finally
        {
            bitmap?.Dispose();
        }
    }

    private void OpenProjectPath(string projectPath)
    {
        SKBitmap? bitmap = null;
        try
        {
            var loadResult = VM.LoadProjectMetadata(projectPath);
            var project = loadResult.Project;
            var imagePath = project.SourceImage.Path;
            var originalWidth = project.SourceImage.PixelWidth;
            var originalHeight = project.SourceImage.PixelHeight;
            var originalFingerprint = project.SourceImage.ContentSha256;
            var sourceWasRelocated = false;

            if (!File.Exists(imagePath))
            {
                MessageBox.Show(this, "The workspace image could not be found. Choose its new location to continue.", "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Information);
                var locateDialog = new OpenFileDialog
                {
                    Title = "Locate Workspace Image",
                    Filter = $"Images|{ImageFormatCatalog.DialogPattern}|All Files|*.*",
                    InitialDirectory = VM.GetInitialImageFolder(),
                };
                if (locateDialog.ShowDialog() != true)
                {
                    return;
                }

                if (!VM.IsSupportedImage(locateDialog.FileName))
                {
                    ShowUnsupportedImageFormat(locateDialog.FileName);
                    return;
                }

                imagePath = locateDialog.FileName;
                sourceWasRelocated = true;
            }

            var fingerprint = VM.ReadSourceImageFingerprint(imagePath);
            bitmap = VM.LoadBitmap(imagePath);
            var dimensionsChanged =
                (originalWidth > 0 && originalWidth != bitmap.Width) ||
                (originalHeight > 0 && originalHeight != bitmap.Height);
            var fingerprintChanged =
                !string.IsNullOrWhiteSpace(originalFingerprint) &&
                !string.Equals(originalFingerprint, fingerprint.ContentSha256, StringComparison.OrdinalIgnoreCase);
            if (dimensionsChanged || fingerprintChanged)
            {
                var warning = dimensionsChanged
                    ? "This image has different dimensions from the workspace image. Existing cut-outs may no longer align correctly."
                    : "This image has the same dimensions, but its contents do not match the image saved with this workspace. Existing cut-outs may be for a different picture.";
                var continueResult = MessageBox.Show(
                    this,
                    $"{warning}\n\nOpen it anyway?",
                    "Workspace Image Changed",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (continueResult != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            if (!ConfirmContinueWithUnsavedChanges())
            {
                return;
            }

            project.SourceImage.Path = imagePath;
            project.SourceImage.PixelWidth = bitmap.Width;
            project.SourceImage.PixelHeight = bitmap.Height;
            project.SourceImage.FileSizeBytes = fingerprint.FileSizeBytes;
            project.SourceImage.ContentSha256 = fingerprint.ContentSha256;
            VM.ApplyLoadedProject(project, bitmap, projectPath);
            bitmap = null;
            if (loadResult.WasRepaired || sourceWasRelocated || dimensionsChanged || fingerprintChanged || string.IsNullOrWhiteSpace(originalFingerprint))
            {
                var status = loadResult.WasRepaired
                    ? "Workspace opened with safe repairs. Save it to keep those repairs."
                    : sourceWasRelocated
                        ? "Workspace image location and identity updated."
                        : "Workspace image identity updated.";
                VM.MarkDirty(status);
            }

            if (loadResult.WasRepaired)
            {
                var shownWarnings = string.Join("\n• ", loadResult.Warnings.Take(6));
                var remaining = loadResult.Warnings.Count - Math.Min(6, loadResult.Warnings.Count);
                var remainingText = remaining > 0 ? $"\n• …and {remaining} more repair(s)." : string.Empty;
                MessageBox.Show(
                    this,
                    $"Photo Cutter made safe repairs while opening this workspace:\n\n• {shownWarnings}{remainingText}\n\nSave the workspace to keep the repaired version.",
                    "Workspace Repaired",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            CanvasHost.FocusCanvas();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(this, ex.Message, "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Error);
            VM.StatusText = "The workspace could not be opened.";
        }
        finally
        {
            bitmap?.Dispose();
        }
    }

    private void ShowUnsupportedImageFormat(string path)
    {
        var extension = Path.GetExtension(path);
        var formatLabel = string.IsNullOrWhiteSpace(extension)
            ? "That file"
            : $"The {extension.TrimStart('.').ToUpperInvariant()} format";
        MessageBox.Show(
            this,
            $"{formatLabel} is not supported yet.\n\nPhoto Cutter currently opens {ImageFormatCatalog.FriendlyList} images.",
            "Unsupported Picture Format",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
