using System.IO;
using System.Reflection;
using System.Windows;
using ImageUiSlicer.Views.Dialogs;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void MultipleDroppedImagesRequireConfirmedChoice()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), "first-folder", "sample.png");
        var secondPath = Path.Combine(Path.GetTempPath(), "second-folder", "sample.png");
        var choice = new DroppedImageChoiceModel([firstPath, secondPath]);

        Require(choice.Options.Count == 2, "The chooser did not retain every dropped image.");
        Require(
            choice.Options.All(option => option.FileName == "sample.png"),
            "The chooser does not display image filenames.");
        Require(
            choice.Options.Select(option => option.FolderPath).Distinct().Count() == 2,
            "Images with the same filename cannot be distinguished by folder.");
        Require(
            choice.ResolveSelection(accepted: false) is null,
            "Cancelling the chooser unexpectedly selected an image.");

        choice.SelectedOption = choice.Options[1];
        Require(
            choice.ResolveSelection(accepted: true) == secondPath,
            "The chooser ignored the user's selected image.");
    }

    private static void BusyEditorRejectsDroppedFiles()
    {
        var currentImagePath = Path.Combine(Path.GetTempPath(), $"photo-cutter-current-{Guid.NewGuid():N}.png");
        var droppedImagePath = Path.Combine(Path.GetTempPath(), $"photo-cutter-dropped-{Guid.NewGuid():N}.png");
        try
        {
            WriteSolidPng(currentImagePath, 24, 24, SKColors.Coral);
            WriteSolidPng(droppedImagePath, 32, 20, SKColors.CornflowerBlue);

            var viewModel = CreateViewModel();
            using var currentBitmap = new ImageUiSlicer.Services.ImageService().LoadBitmap(currentImagePath);
            viewModel.ApplyImageProject(currentImagePath, currentBitmap.Copy());
            var window = new ImageUiSlicer.Views.MainWindow(viewModel)
            {
                ShowActivated = false,
                ShowInTaskbar = false,
                Opacity = 0,
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                Require(window.AllowDrop, "A ready editor did not accept file drops.");
                Require(
                    viewModel.TryBeginOperation("Working…", CancellationToken.None, out _),
                    "The drop guard test could not enter the busy state.");
                Require(!window.AllowDrop, "The main window still advertised file-drop support while busy.");

                var data = new DataObject();
                data.SetData(DataFormats.FileDrop, new[] { droppedImagePath });
                var constructor = typeof(DragEventArgs).GetConstructor(
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    binder: null,
                    [
                        typeof(IDataObject),
                        typeof(DragDropKeyStates),
                        typeof(DragDropEffects),
                        typeof(DependencyObject),
                        typeof(Point),
                    ],
                    modifiers: null) ?? throw new InvalidOperationException("The WPF drop-event constructor was not found.");
                var dropArgs = (DragEventArgs)constructor.Invoke(
                [
                    data,
                    DragDropKeyStates.None,
                    DragDropEffects.Copy,
                    window,
                    new Point(0, 0),
                ]);
                dropArgs.RoutedEvent = DragDrop.DropEvent;

                window.RaiseEvent(dropArgs);

                Require(dropArgs.Handled, "The rejected busy-state drop was allowed to continue routing.");
                Require(
                    string.Equals(viewModel.Project.SourceImage.Path, currentImagePath, StringComparison.Ordinal),
                    "A dropped file replaced the active image during a long-running operation.");

                viewModel.CompleteOperation();
                Require(window.AllowDrop, "File-drop support did not return after the operation completed.");
            }
            finally
            {
                if (viewModel.IsBusy)
                {
                    viewModel.CompleteOperation();
                }

                window.Close();
            }
        }
        finally
        {
            File.Delete(currentImagePath);
            File.Delete(droppedImagePath);
        }
    }
}
