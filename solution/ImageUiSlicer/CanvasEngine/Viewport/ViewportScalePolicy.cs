namespace ImageUiSlicer.CanvasEngine;

public static class ViewportScalePolicy
{
    private const float MinimumScale = 0.001f;
    private const float MaximumFitScale = 1f;
    private const float DefaultInset = 32f;

    public static float ComputeFitScale(
        float viewportWidth,
        float viewportHeight,
        int imageWidth,
        int imageHeight)
    {
        if (viewportWidth <= 0 || viewportHeight <= 0 || imageWidth <= 0 || imageHeight <= 0)
        {
            return MaximumFitScale;
        }

        var availableWidth = Math.Max(1f, viewportWidth - DefaultInset);
        var availableHeight = Math.Max(1f, viewportHeight - DefaultInset);
        var widthScale = availableWidth / imageWidth;
        var heightScale = availableHeight / imageHeight;

        // Fit may shrink a large source, but never enlarges a small one.
        return Math.Clamp(
            Math.Min(MaximumFitScale, Math.Min(widthScale, heightScale)),
            MinimumScale,
            MaximumFitScale);
    }
}
