using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private bool _isShapeDrawing;
    private PointF _shapeCenterPoint;
    private PointF _shapeEdgePoint;

    private void BeginShape(Point position)
    {
        if (_viewModel?.SourceBitmap is null || !TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        _shapeCenterPoint = ClampToImage(imagePoint);
        if (_viewModel.TryPlaceSelectedSavedShapeAt(_shapeCenterPoint))
        {
            _isShapeDrawing = false;
            return;
        }

        _shapeEdgePoint = _shapeCenterPoint;
        _isShapeDrawing = true;
        _viewModel.StatusText = $"{_viewModel.SelectedShapePresetLabel} center placed. Drag outward from the center point.";
    }

    private void UpdateShape(Point position)
    {
        if (!_isShapeDrawing || !TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        _shapeEdgePoint = ClampToImage(imagePoint);
    }

    private void EndShape(Point position)
    {
        if (!_isShapeDrawing || _viewModel is null)
        {
            return;
        }

        if (TryScreenToImage(position, out var imagePoint))
        {
            _shapeEdgePoint = ClampToImage(imagePoint);
        }

        if (!TryBuildShapePreviewGeometry(out var geometry))
        {
            _isShapeDrawing = false;
            _viewModel.StatusText = "Shape selection too small.";
            return;
        }

        var bbox = GeometryHelper.ComputeBBox(geometry.Points);
        if (bbox.W < 2 || bbox.H < 2)
        {
            _isShapeDrawing = false;
            _viewModel.StatusText = "Shape selection too small.";
            return;
        }

        _isShapeDrawing = false;
        _viewModel.SetActiveSelection(geometry);
        _viewModel.StatusText = $"{_viewModel.SelectedShapePresetLabel} is ready. Check it, then choose Save Cut-out.";
    }

    private bool TryBuildShapePreviewGeometry(out PathGeometryModel geometry)
    {
        geometry = new PathGeometryModel();
        if (_viewModel?.SourceBitmap is null || !_isShapeDrawing)
        {
            return false;
        }

        geometry = BuildShapeGeometry(_shapeCenterPoint, _shapeEdgePoint);
        return GeometryHelper.IsValidGeometry(geometry);
    }

    private PathGeometryModel BuildShapeGeometry(PointF center, PointF edge)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return new PathGeometryModel();
        }

        return ShapeGeometryFactory.Create(
            _viewModel.SelectedShapePreset,
            center,
            edge,
            _currentModifiers.HasFlag(ModifierKeys.Shift),
            _viewModel.SourceBitmap.Width,
            _viewModel.SourceBitmap.Height);
    }
}
