namespace ImageUiSlicer.CanvasEngine;

public static class ViewportOptions
{
    public const float MinimumScale = 0.001f;

    public const float MaximumScale = 32f;

    public const float ZoomStep = 1.1f;

    public const int MinimumMagnifierZoom = 5;

    public const int MaximumMagnifierZoom = 10;

    public static IReadOnlyList<int> MagnifierZoomLevels { get; } = [5, 6, 7, 8, 10];
}
