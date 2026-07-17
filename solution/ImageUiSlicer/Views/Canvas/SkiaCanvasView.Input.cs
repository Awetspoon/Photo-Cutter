using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.CanvasEngine;

namespace ImageUiSlicer.Views;

public partial class SkiaCanvasView
{
    private Point MapMouseToCanvasPixels(MouseEventArgs e)
    {
        var position = e.GetPosition(CanvasSurface);
        var canvasSize = CanvasSurface.CanvasSize;
        if (CanvasSurface.ActualWidth <= 0 ||
            CanvasSurface.ActualHeight <= 0 ||
            canvasSize.Width <= 0 ||
            canvasSize.Height <= 0)
        {
            return position;
        }

        var x = position.X * (canvasSize.Width / CanvasSurface.ActualWidth);
        var y = position.Y * (canvasSize.Height / CanvasSurface.ActualHeight);
        return new Point(x, y);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        FocusCanvas();
        CaptureMouse();
        _controller.OnMouseDown(MapMouseToCanvasPixels(e), Keyboard.Modifiers, e.ClickCount);
        UpdatePendingPolygonState();
        InvalidateCanvas();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var leftButtonPressed = e.LeftButton == MouseButtonState.Pressed;
        var rightButtonPressed = e.RightButton == MouseButtonState.Pressed;
        _controller.OnMouseMove(
            MapMouseToCanvasPixels(e),
            leftButtonPressed,
            rightButtonPressed,
            Keyboard.Modifiers);

        // Select mode has no passive hover visual. Avoid redrawing a large
        // source image until the user is actually dragging or panning.
        if (_viewModel?.ActiveTool is not CanvasTool.Select ||
            leftButtonPressed ||
            rightButtonPressed)
        {
            InvalidateCanvas();
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        _controller.OnMouseUp(MapMouseToCanvasPixels(e));
        ReleaseMouseCapture();
        UpdatePendingPolygonState();
        if (!IsMouseOver)
        {
            _controller.OnMouseLeave();
        }

        InvalidateCanvas();
        e.Handled = true;
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);
        FocusCanvas();
        CaptureMouse();
        _controller.OnPanStart(MapMouseToCanvasPixels(e), Keyboard.Modifiers);
        InvalidateCanvas();
        e.Handled = true;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        _controller.OnPanEnd();
        ReleaseMouseCapture();
        if (!IsMouseOver)
        {
            _controller.OnMouseLeave();
        }

        InvalidateCanvas();
        e.Handled = true;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        _controller.OnMouseWheel(MapMouseToCanvasPixels(e), e.Delta);
        InvalidateCanvas();
        e.Handled = true;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsMouseCaptured)
        {
            _controller.OnMouseLeave();
        }

        InvalidateCanvas();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _controller.OnMouseLeave();
        UpdatePendingPolygonState();
        InvalidateCanvas();
    }
}
