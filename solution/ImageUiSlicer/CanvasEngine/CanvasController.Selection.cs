using System.Windows;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private const double ActiveSelectionDragThreshold = 4d;

    private bool _isActiveSelectionMoveCandidate;
    private bool _isMovingActiveSelection;
    private bool _activeSelectionMoveChanged;
    private Point _activeSelectionMoveStartScreen;
    private PointF _activeSelectionMoveStartImagePoint;
    private PathGeometryModel? _activeSelectionMoveOriginGeometry;

    private bool TryBeginActiveSelectionMove(Point position)
    {
        if (_viewModel?.SourceBitmap is null || !_viewModel.HasActiveSelection || !TryScreenToImage(position, out var imagePoint))
        {
            return false;
        }

        using var path = GeometryHelper.BuildPath(_viewModel.ActiveSelection.Geometry);
        if (!path.Contains(imagePoint.X, imagePoint.Y))
        {
            return false;
        }

        _isActiveSelectionMoveCandidate = true;
        _isMovingActiveSelection = false;
        _activeSelectionMoveChanged = false;
        _activeSelectionMoveStartScreen = position;
        _activeSelectionMoveStartImagePoint = ClampToImage(imagePoint);
        _activeSelectionMoveOriginGeometry = _viewModel.ActiveSelection.Geometry.DeepClone();
        return true;
    }

    private void ResetActiveSelectionMove()
    {
        _isActiveSelectionMoveCandidate = false;
        _isMovingActiveSelection = false;
        _activeSelectionMoveChanged = false;
        _activeSelectionMoveOriginGeometry = null;
    }

    private bool TryHitVisibleCutout(PointF imagePoint, out CutoutModel? hitCutout)
    {
        hitCutout = null;
        if (_viewModel is null)
        {
            return false;
        }

        for (var index = _viewModel.Project.Cutouts.Count - 1; index >= 0; index--)
        {
            var cutout = _viewModel.Project.Cutouts[index];
            if (!cutout.IsVisible || !GeometryHelper.IsValidGeometry(cutout.Geometry))
            {
                continue;
            }

            using var path = GeometryHelper.BuildPath(cutout.Geometry);
            if (path.Contains(imagePoint.X, imagePoint.Y))
            {
                hitCutout = cutout;
                return true;
            }
        }

        return false;
    }

    private void SelectAt(Point position)
    {
        if (_viewModel?.SourceBitmap is null || !TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        if (TryHitVisibleCutout(imagePoint, out var hitCutout) && hitCutout is not null)
        {
            _viewModel.SelectSingleCutout(hitCutout);
            _viewModel.StatusText = $"Selected {hitCutout.Name}.";
            return;
        }

        _viewModel.SelectSingleCutout(null);
    }
}
