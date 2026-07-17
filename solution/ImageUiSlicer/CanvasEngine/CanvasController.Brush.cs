using System.Windows;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private bool _isBrushRefining;
    private bool _brushAddMode;

    private void BeginBrushRefine(Point position, bool addMode)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        if (!TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        imagePoint = ClampToImage(imagePoint);
        if (!TryPrepareBrushTarget(imagePoint))
        {
            _viewModel.StatusText = "Select a cut-out or finish a new selection first, then use Add to Edge or Remove from Edge.";
            return;
        }

        _brushAddMode = addMode;
        _isBrushRefining = _viewModel.BeginBrushRefineStroke(imagePoint, GetBrushRadiusImageSpace(), addMode);
        if (_isBrushRefining)
        {
            _viewModel.StatusText = _brushAddMode
                ? "Add to Edge is active. Paint across the edge to restore missed areas."
                : "Remove from Edge is active. Paint across the edge to trim unwanted areas.";
        }
    }

    private void ContinueBrushRefine(Point position)
    {
        if (!_isBrushRefining || _viewModel?.SourceBitmap is null)
        {
            return;
        }

        if (!TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        imagePoint = ClampToImage(imagePoint);
        _viewModel.ContinueBrushRefineStroke(imagePoint, GetBrushRadiusImageSpace(), _brushAddMode);
    }

    private void EndBrushRefine()
    {
        if (!_isBrushRefining || _viewModel is null)
        {
            return;
        }

        _viewModel.EndBrushRefineStroke(_brushAddMode);
        _isBrushRefining = false;
    }

    private float GetBrushRadiusImageSpace()
    {
        if (_viewModel is null)
        {
            return 1f;
        }

        var scale = GetUiScale();
        var diameter = Math.Clamp(_viewModel.RefineBrushSize, 6, 220);
        return Math.Max(1f, (float)(diameter / (2f * scale)));
    }

    private static bool IsBrushTool(CanvasTool tool)
    {
        return tool is CanvasTool.BrushAdd or CanvasTool.BrushErase;
    }

    private bool TryPrepareBrushTarget(PointF imagePoint)
    {
        if (_viewModel is null)
        {
            return false;
        }

        if (_viewModel.HasActiveSelection && GeometryHelper.IsValidGeometry(_viewModel.ActiveSelection.Geometry))
        {
            using var activePath = GeometryHelper.BuildPath(_viewModel.ActiveSelection.Geometry);
            if (activePath.Contains(imagePoint.X, imagePoint.Y))
            {
                return true;
            }
        }

        if (TryHitVisibleCutout(imagePoint, out var hitCutout))
        {
            if (!ReferenceEquals(_viewModel.PrimarySelectedCutout, hitCutout))
            {
                _viewModel.SelectSingleCutout(hitCutout);
            }

            return true;
        }

        return _viewModel.HasSelectedCutout || _viewModel.HasActiveSelection;
    }
}
