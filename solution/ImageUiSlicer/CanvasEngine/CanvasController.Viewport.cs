using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private const double SelectPanThreshold = 6d;

    private float _viewportWidth;
    private float _viewportHeight;
    private bool _isPanning;
    private Point _lastPointer;
    private bool _isSelectPanCandidate;
    private Point _selectPanStart;
    private bool _isFitToView;

    public void FitToView()
    {
        if (_viewModel?.SourceBitmap is null || _viewportWidth <= 0 || _viewportHeight <= 0)
        {
            return;
        }

        var fitScale = ComputeFitScale(_viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        _isFitToView = true;
        _viewModel.SetCanvasView(fitScale, 0, 0);
    }

    public void ZoomActualPixels()
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        // Actual size is also a predictable reset: return the image to centre
        // instead of preserving an old pan offset that can make the action
        // appear to have done nothing.
        _isFitToView = false;
        _viewModel.SetCanvasView(1, 0, 0);
    }

    public void ZoomIn() => ZoomAtViewportCenter(ViewportOptions.ZoomStep);

    public void ZoomOut() => ZoomAtViewportCenter(1f / ViewportOptions.ZoomStep);

    public void OnMouseWheel(Point position, int delta)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        if (!TryScreenToImage(position, out var focusPoint))
        {
            focusPoint = new PointF(_viewModel.SourceBitmap.Width / 2f, _viewModel.SourceBitmap.Height / 2f);
        }

        var scaleFactor = delta > 0 ? ViewportOptions.ZoomStep : 1f / ViewportOptions.ZoomStep;
        var currentScale = Math.Max(ViewportOptions.MinimumScale, (float)(_viewModel.CanvasScale <= 0 ? ComputeFitScale(_viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height) : _viewModel.CanvasScale));
        var newScale = Math.Clamp(currentScale * scaleFactor, ViewportOptions.MinimumScale, ViewportOptions.MaximumScale);

        var offsetBefore = GetImageOffset(currentScale, _viewModel.PanX, _viewModel.PanY, _viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        var screenX = offsetBefore.X + (focusPoint.X * currentScale);
        var screenY = offsetBefore.Y + (focusPoint.Y * currentScale);

        var offsetAfter = GetCenteredOffset(newScale, _viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        var newPanX = screenX - offsetAfter.X - (focusPoint.X * newScale);
        var newPanY = screenY - offsetAfter.Y - (focusPoint.Y * newScale);

        _isFitToView = false;
        _viewModel.SetCanvasView(newScale, newPanX, newPanY);
    }

    public void OnPanStart(Point position, ModifierKeys modifiers)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        _currentModifiers = modifiers;
        BeginPan(position);
        _viewModel.StatusText = "Panning zoomed canvas.";
    }

    public void OnPanEnd()
    {
        _isPanning = false;
        _isSelectPanCandidate = false;
        ResetActiveSelectionMove();
    }

    private void BeginPan(Point position)
    {
        _isFitToView = false;
        _isPanning = true;
        _isSelectPanCandidate = false;
        _lastPointer = position;
    }

    private bool CanDirectPanOnSelect()
    {
        if (_viewModel?.SourceBitmap is null || _viewModel.ActiveTool != CanvasTool.Select)
        {
            return false;
        }

        var fitScale = ComputeFitScale(_viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        return GetUiScale() > fitScale + 0.01f;
    }

    private bool TryScreenToImage(Point position, out PointF point)
    {
        point = default;
        if (_viewModel?.SourceBitmap is null || _viewportWidth <= 0 || _viewportHeight <= 0)
        {
            return false;
        }

        var scale = GetUiScale();
        var offset = GetImageOffset(scale, _viewModel.PanX, _viewModel.PanY, _viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        var imageX = (float)((position.X - offset.X) / scale);
        var imageY = (float)((position.Y - offset.Y) / scale);
        if (imageX < 0 || imageY < 0 || imageX >= _viewModel.SourceBitmap.Width || imageY >= _viewModel.SourceBitmap.Height)
        {
            return false;
        }

        point = new PointF(imageX, imageY);
        return true;
    }

    private PointF ClampToImage(PointF point)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return point;
        }

        return new PointF(
            Math.Clamp(point.X, 0, _viewModel.SourceBitmap.Width),
            Math.Clamp(point.Y, 0, _viewModel.SourceBitmap.Height));
    }

    private float ComputeFitScale(int imageWidth, int imageHeight)
    {
        return ViewportScalePolicy.ComputeFitScale(
            _viewportWidth,
            _viewportHeight,
            imageWidth,
            imageHeight);
    }

    private void ZoomAtViewportCenter(float scaleFactor)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        if (!TryScreenToImage(new Point(_viewportWidth * 0.5f, _viewportHeight * 0.5f), out var focusPoint))
        {
            focusPoint = new PointF(_viewModel.SourceBitmap.Width * 0.5f, _viewModel.SourceBitmap.Height * 0.5f);
        }

        ZoomAtImagePoint(focusPoint, scaleFactor);
    }

    private void ZoomAtImagePoint(PointF focusPoint, float scaleFactor)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        var currentScale = GetUiScale();
        var newScale = Math.Clamp(currentScale * scaleFactor, ViewportOptions.MinimumScale, ViewportOptions.MaximumScale);
        var offsetBefore = GetImageOffset(currentScale, _viewModel.PanX, _viewModel.PanY, _viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        var screenX = offsetBefore.X + (focusPoint.X * currentScale);
        var screenY = offsetBefore.Y + (focusPoint.Y * currentScale);

        var offsetAfter = GetCenteredOffset(newScale, _viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
        var newPanX = screenX - offsetAfter.X - (focusPoint.X * newScale);
        var newPanY = screenY - offsetAfter.Y - (focusPoint.Y * newScale);

        _isFitToView = false;
        _viewModel.SetCanvasView(newScale, newPanX, newPanY);
    }

    private float GetUiScale()
    {
        return (float)Math.Max(_viewModel?.CanvasScale ?? 1, ViewportOptions.MinimumScale);
    }

    private SKPoint GetImageOffset(float scale, double panX, double panY, int imageWidth, int imageHeight)
    {
        var centered = GetCenteredOffset(scale, imageWidth, imageHeight);
        var x = centered.X + (float)panX;
        var y = centered.Y + (float)panY;
        if (_viewModel?.SmoothZoomPreview == false || Math.Abs(scale - 1f) < 0.0001f)
        {
            x = MathF.Round(x);
            y = MathF.Round(y);
        }

        return new SKPoint(x, y);
    }

    private SKPoint GetCenteredOffset(float scale, int imageWidth, int imageHeight)
    {
        var imageWidthPx = imageWidth * scale;
        var imageHeightPx = imageHeight * scale;
        return new SKPoint((_viewportWidth - imageWidthPx) / 2f, (_viewportHeight - imageHeightPx) / 2f);
    }
}
