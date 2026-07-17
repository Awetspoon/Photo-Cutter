using System.Windows.Media.Imaging;

namespace ImageUiSlicer.Presentation.Preview;

public sealed class CutoutPreviewItem
{
    public string Name { get; init; } = string.Empty;

    public string SizeLabel { get; init; } = string.Empty;

    public string Mode { get; init; } = string.Empty;

    public string ConfidenceLabel { get; init; } = string.Empty;

    public bool HasAutoConfidence { get; init; }

    public BitmapSource? PreviewImage { get; init; }
}
