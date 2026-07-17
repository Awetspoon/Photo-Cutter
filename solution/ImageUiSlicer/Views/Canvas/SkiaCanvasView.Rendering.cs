using SkiaSharp.Views.Desktop;

namespace ImageUiSlicer.Views;

public partial class SkiaCanvasView
{
    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        _controller.Render(e.Surface.Canvas, e.Info.Width, e.Info.Height);
    }

    private void InvalidateCanvas() => CanvasSurface.InvalidateVisual();

    private void UpdatePendingPolygonState()
    {
        CanFinalizePendingPolygon = _controller.CanFinalizePendingPolygon;
    }
}
