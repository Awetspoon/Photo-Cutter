namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    public string SourceImageLabel => HasImage
        ? $"{Project.SourceImage.PixelWidth:N0} × {Project.SourceImage.PixelHeight:N0} px"
        : "No source image loaded";

    public string SourceImagePathLabel
    {
        get
        {
            if (!HasImage)
            {
                return "Drop a PNG, JPG, BMP, GIF, or WEBP to begin.";
            }

            var fileName = Path.GetFileName(Project.SourceImage.Path);
            return string.IsNullOrWhiteSpace(fileName) ? "Loaded image" : fileName;
        }
    }

    public string SourceImageFullPathLabel => HasImage && !string.IsNullOrWhiteSpace(Project.SourceImage.Path)
        ? Project.SourceImage.Path
        : SourceImagePathLabel;

    public string ActiveSelectionMode => HasActiveSelection ? ActiveSelection.Geometry.DisplayMode : "None";

    public int ActiveSelectionPointCount => HasActiveSelection ? ActiveSelection.Geometry.Points.Count : 0;

    public string SelectedCutoutBounds => PrimarySelectedCutout?.BoundsLabel ?? "No cut-out selected";

    public string SelectedCutoutSize => PrimarySelectedCutout?.SizeLabel ?? "";

    public string SelectedCutoutMode => PrimarySelectedCutout?.Geometry.DisplayMode ?? "";

    public bool ShowCutoutsOverlay
    {
        get => Project.ShowCutoutsOverlay;
        set
        {
            if (Project.ShowCutoutsOverlay == value)
            {
                return;
            }

            Project.ShowCutoutsOverlay = value;
            RaisePropertyChanged();
            MarkDirty("Overlay visibility updated.");
        }
    }
}
