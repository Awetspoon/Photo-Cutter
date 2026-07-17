namespace ImageUiSlicer.Views.Dialogs;

public sealed class DroppedImageChoiceModel
{
    public DroppedImageChoiceModel(IEnumerable<string> imagePaths)
    {
        ArgumentNullException.ThrowIfNull(imagePaths);

        Options = imagePaths
            .Select(path => new DroppedImageOption(path))
            .ToArray();
        if (Options.Count < 2)
        {
            throw new ArgumentException(
                "The dropped-image chooser requires at least two images.",
                nameof(imagePaths));
        }

        SelectedOption = Options[0];
    }

    public IReadOnlyList<DroppedImageOption> Options { get; }

    public DroppedImageOption? SelectedOption { get; set; }

    public string? ResolveSelection(bool accepted)
    {
        return accepted ? SelectedOption?.FilePath : null;
    }
}

public sealed class DroppedImageOption
{
    public DroppedImageOption(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        FilePath = filePath;
        FileName = Path.GetFileName(filePath);
        FolderPath = Path.GetDirectoryName(filePath) ?? string.Empty;
    }

    public string FilePath { get; }

    public string FileName { get; }

    public string FolderPath { get; }
}
