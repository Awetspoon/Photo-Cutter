using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private EditorSnapshot? _activeSelectionMoveUndoSnapshot;

    public RelayCommand DuplicateSelectedCutoutCommand { get; private set; } = null!;

    public bool TryNudgeSelectionOrCutouts(int dx, int dy)
    {
        if (HasActiveSelection)
        {
            return TryNudgeActiveSelection(dx, dy);
        }

        return TryNudgeSelectedCutouts(dx, dy);
    }

    public bool BeginActiveSelectionMove()
    {
        if (!HasActiveSelection || SourceBitmap is null)
        {
            return false;
        }

        _activeSelectionMoveUndoSnapshot = CaptureSnapshot();
        return true;
    }

    public bool TryMoveActiveSelectionFromOrigin(PathGeometryModel originGeometry, float requestedDx, float requestedDy)
    {
        if (SourceBitmap is null || !GeometryHelper.IsValidGeometry(originGeometry))
        {
            return false;
        }

        var clamped = GeometryMovementPolicy.Clamp(
            originGeometry.Points,
            requestedDx,
            requestedDy,
            SourceBitmap.Width,
            SourceBitmap.Height);
        var geometry = GeometryHelper.Translate(originGeometry, clamped.Dx, clamped.Dy);
        var bbox = GeometryHelper.ComputeBBox(geometry.Points);

        ActiveSelection = new SelectionModel
        {
            Geometry = geometry,
            BBox = bbox,
            HasSelection = true,
        };

        return Math.Abs(clamped.Dx) > 0.01f || Math.Abs(clamped.Dy) > 0.01f;
    }

    public void CompleteActiveSelectionMove(bool changed)
    {
        var snapshot = _activeSelectionMoveUndoSnapshot;
        _activeSelectionMoveUndoSnapshot = null;
        if (!changed || snapshot?.ActiveSelectionGeometry is null || GeometryPointsMatch(snapshot.ActiveSelectionGeometry, ActiveSelection.Geometry))
        {
            return;
        }

        PushHistorySnapshot(_undoStack, snapshot);
        _redoStack.Clear();
        RefreshCommands();
        MarkDirty("Moved active selection.", touchProjectTimestamp: false);
    }

    private static bool GeometryPointsMatch(PathGeometryModel left, PathGeometryModel right)
    {
        if (left.Points.Count != right.Points.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Points.Count; index++)
        {
            if (Math.Abs(left.Points[index].X - right.Points[index].X) > 0.01f ||
                Math.Abs(left.Points[index].Y - right.Points[index].Y) > 0.01f)
            {
                return false;
            }
        }

        return true;
    }

    private bool TryNudgeActiveSelection(int dx, int dy)
    {
        if (!HasActiveSelection || SourceBitmap is null)
        {
            return false;
        }

        var clamped = GeometryMovementPolicy.Clamp(
            ActiveSelection.Geometry.Points,
            dx,
            dy,
            SourceBitmap.Width,
            SourceBitmap.Height);
        if (Math.Abs(clamped.Dx) < 0.01f && Math.Abs(clamped.Dy) < 0.01f)
        {
            return false;
        }

        PushUndoSnapshot();
        TryMoveActiveSelectionFromOrigin(ActiveSelection.Geometry.DeepClone(), clamped.Dx, clamped.Dy);
        MarkDirty("Moved active selection.", touchProjectTimestamp: false);
        return true;
    }

    private void DuplicateSelectedCutout()
    {
        if (!HasSingleSelectedCutout || PrimarySelectedCutout is null || SourceBitmap is null)
        {
            return;
        }

        var source = PrimarySelectedCutout;
        var sourceGeometry = source.Geometry.DeepClone();
        var pasteOffsetX = Math.Max(16, Math.Min(40, source.BBox.W / 5));
        var pasteOffsetY = Math.Max(12, Math.Min(30, source.BBox.H / 8));
        var clamped = GeometryMovementPolicy.Clamp(
            sourceGeometry.Points,
            pasteOffsetX,
            pasteOffsetY,
            SourceBitmap.Width,
            SourceBitmap.Height);
        var pastedGeometry = GeometryHelper.Translate(sourceGeometry, clamped.Dx, clamped.Dy);

        PushUndoSnapshot();
        SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
        SetActiveSelection(pastedGeometry, recordHistory: false);
        IsSelectTool = true;
        StatusText = $"Placed a copy of {source.Name}. Move it into place, then choose Save Cut-out.";
    }

    private void PlaceGeometryAsActiveSelection(
        PathGeometryModel geometry,
        string sourceName,
        float targetCenterX,
        float targetCenterY)
    {
        if (SourceBitmap is null || !GeometryHelper.IsValidGeometry(geometry))
        {
            return;
        }

        var geometryBounds = GeometryHelper.ComputeBBox(geometry.Points);
        var sourceCenterX = geometryBounds.X + (geometryBounds.W * 0.5f);
        var sourceCenterY = geometryBounds.Y + (geometryBounds.H * 0.5f);
        var requestedDx = targetCenterX - sourceCenterX;
        var requestedDy = targetCenterY - sourceCenterY;
        var clamped = GeometryMovementPolicy.Clamp(
            geometry.Points,
            requestedDx,
            requestedDy,
            SourceBitmap.Width,
            SourceBitmap.Height);
        var placedGeometry = GeometryHelper.Translate(geometry, clamped.Dx, clamped.Dy);

        PushUndoSnapshot();
        SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
        SetActiveSelection(placedGeometry, recordHistory: false);
        IsSelectTool = true;
        var placedBounds = GeometryHelper.ComputeBBox(placedGeometry.Points);
        StatusText = $"Placed exact-size copy of '{sourceName}' ({placedBounds.W} × {placedBounds.H} px). Move it, then save it as a new cut-out.";
    }

}
