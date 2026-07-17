using System.IO;
using ImageUiSlicer.Views.Dialogs;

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
}
