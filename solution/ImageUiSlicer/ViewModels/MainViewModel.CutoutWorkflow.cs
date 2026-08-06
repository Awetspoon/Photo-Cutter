using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    public void SetSelectedCutouts(IEnumerable<CutoutModel> cutouts, bool requestSync = false)
    {
        var requestedCutouts = cutouts.Distinct().ToList();
        if (requestedCutouts.Count > 0 && HasActiveSelection)
        {
            PushUndoSnapshot();
            ActiveSelection = new SelectionModel();
        }

        SelectedCutouts.Clear();
        foreach (var cutout in requestedCutouts)
        {
            SelectedCutouts.Add(cutout);
        }

        RaisePropertyChanged(nameof(PrimarySelectedCutout));
        RaisePropertyChanged(nameof(HasSelectedCutout));
        RaisePropertyChanged(nameof(HasSingleSelectedCutout));
        RaisePropertyChanged(nameof(SelectedCutoutBounds));
        RaisePropertyChanged(nameof(SelectedCutoutSize));
        RaisePropertyChanged(nameof(SelectedCutoutMode));
        RaisePropertyChanged(nameof(HasBrushTarget));
        RaisePropertyChanged(nameof(BrushTargetLabel));
        RaisePropertyChanged(nameof(HasReusableShape));
        RaisePropertyChanged(nameof(ReusableShapeSourceLabel));
        RaisePropertyChanged(nameof(HasSelectedSavedShape));
        RaisePropertyChanged(nameof(ExportScaleChoice));
        RaisePropertyChanged(nameof(ExportOutlineMode));
        SyncSelectedCutoutNameDraft();
        RefreshSelectedCutoutInspectorPreview();
        RefreshCommands();

        if (requestSync)
        {
            SelectionSyncRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SelectSingleCutout(CutoutModel? cutout)
    {
        if (cutout is null)
        {
            SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
            return;
        }

        SetSelectedCutouts(new[] { cutout }, requestSync: true);
    }

    public void SetActiveSelection(PathGeometryModel geometry)
    {
        SetActiveSelection(geometry, recordHistory: true);
    }

    private void SetActiveSelection(PathGeometryModel geometry, bool recordHistory)
    {
        if (!GeometryHelper.IsValidGeometry(geometry))
        {
            ClearActiveSelection(recordHistory);
            return;
        }

        var isSameActiveGeometry = HasActiveSelection &&
                                   string.Equals(ActiveSelection.Geometry.Type, geometry.Type, StringComparison.Ordinal) &&
                                   string.Equals(ActiveSelection.Geometry.Mode, geometry.Mode, StringComparison.Ordinal) &&
                                   ActiveSelection.Geometry.Closed == geometry.Closed &&
                                   GeometryPointsMatch(ActiveSelection.Geometry, geometry);
        if (isSameActiveGeometry && SelectedCutouts.Count == 0)
        {
            return;
        }

        if (recordHistory)
        {
            PushUndoSnapshot();
        }

        if (SelectedCutouts.Count > 0)
        {
            SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
        }

        ActiveSelection = new SelectionModel
        {
            Geometry = geometry,
            BBox = GeometryHelper.ComputeBBox(geometry.Points),
            HasSelection = true,
        };

        RefreshCommands();
    }

    public void ClearActiveSelection()
    {
        ClearActiveSelection(recordHistory: true);
    }

    private void ClearActiveSelection(bool recordHistory)
    {
        if (!HasActiveSelection)
        {
            return;
        }

        if (recordHistory)
        {
            PushUndoSnapshot();
        }

        ActiveSelection = new SelectionModel();
        RefreshCommands();
    }

    public bool TryNudgeSelectedCutouts(int dx, int dy)
    {
        if (!HasImage || SelectedCutouts.Count == 0 || SourceBitmap is null)
        {
            return false;
        }

        var points = SelectedCutouts.SelectMany(cutout => cutout.Geometry.Points).ToList();
        var clamped = GeometryMovementPolicy.ClampInteger(
            points,
            dx,
            dy,
            SourceBitmap.Width,
            SourceBitmap.Height);
        if (clamped.Dx == 0 && clamped.Dy == 0)
        {
            return false;
        }

        PushUndoSnapshot();
        var previousSuspendState = _suspendDirtyTracking;
        _suspendDirtyTracking = true;
        try
        {
            foreach (var cutout in SelectedCutouts)
            {
                cutout.Geometry = GeometryHelper.Translate(cutout.Geometry, clamped.Dx, clamped.Dy);
                cutout.BBox = GeometryHelper.ComputeBBox(cutout.Geometry.Points);
            }
        }
        finally
        {
            _suspendDirtyTracking = previousSuspendState;
        }

        foreach (var cutout in SelectedCutouts)
        {
            UpdateCutoutPreview(cutout, notifyGallery: false);
        }

        RequestGalleryRefresh();
        RefreshSelectedCutoutInspectorPreview();
        MarkDirty($"Nudged {SelectedCutouts.Count} cut-out(s).", touchProjectTimestamp: false);
        return true;
    }

    private void CommitSelection()
    {
        if (!HasActiveSelection)
        {
            return;
        }

        if (!WorkspacePolicy.CanAddCutout(Project.Cutouts.Count))
        {
            StatusText = $"This workspace already has {WorkspacePolicy.MaxCutouts:N0} cut-outs. Delete one before saving another.";
            RefreshCommands();
            return;
        }

        if (!GeometryHelper.IsValidGeometry(ActiveSelection.Geometry))
        {
            ClearActiveSelection(recordHistory: false);
            StatusText = "That outline is incomplete. Draw a closed outline with at least three points.";
            return;
        }

        if (SourceBitmap is null || !GeometryHelper.IntersectsImage(
                ActiveSelection.Geometry,
                SourceBitmap.Width,
                SourceBitmap.Height))
        {
            StatusText = "That outline is outside the image. Move it over the image before saving.";
            return;
        }

        var committedGeometry = ActiveSelection.Geometry.DeepClone();
        PushUndoSnapshot();
        var cutout = new CutoutModel
        {
            Name = BuildNextCutoutName(),
            Geometry = committedGeometry,
            BBox = GeometryHelper.ComputeBBox(committedGeometry.Points),
            Export = Project.Defaults.DeepClone(),
        };

        Project.Cutouts.Add(cutout);
        ClearActiveSelection(recordHistory: false);
        SetSelectedCutouts(new[] { cutout }, requestSync: true);
        MarkDirty($"Created {cutout.Name}.");
    }

    private void DeleteSelectedCutouts()
    {
        if (SelectedCutouts.Count == 0)
        {
            return;
        }

        PushUndoSnapshot();
        var selected = SelectedCutouts.ToList();
        foreach (var cutout in selected)
        {
            Project.Cutouts.Remove(cutout);
        }

        SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
        MarkDirty($"Deleted {selected.Count} cut-out(s).");
    }

    private void MoveUp()
    {
        var indexes = SelectedCutouts
            .Select(cutout => Project.Cutouts.IndexOf(cutout))
            .Where(index => index >= 0)
            .OrderBy(index => index)
            .ToList();

        if (indexes.Count == 0 || indexes[0] == 0)
        {
            return;
        }

        PushUndoSnapshot();
        foreach (var index in indexes)
        {
            Project.Cutouts.Move(index, index - 1);
        }

        HandleProjectOrderChanged();
    }

    private bool CanMoveUp()
    {
        var indexes = SelectedCutouts.Select(cutout => Project.Cutouts.IndexOf(cutout)).Where(index => index >= 0).ToList();
        return indexes.Count > 0 && indexes.Min() > 0;
    }

    private void MoveDown()
    {
        var indexes = SelectedCutouts
            .Select(cutout => Project.Cutouts.IndexOf(cutout))
            .Where(index => index >= 0)
            .OrderByDescending(index => index)
            .ToList();

        if (indexes.Count == 0 || indexes[0] == Project.Cutouts.Count - 1)
        {
            return;
        }

        PushUndoSnapshot();
        foreach (var index in indexes)
        {
            Project.Cutouts.Move(index, index + 1);
        }

        HandleProjectOrderChanged();
    }

    private bool CanMoveDown()
    {
        var indexes = SelectedCutouts.Select(cutout => Project.Cutouts.IndexOf(cutout)).Where(index => index >= 0).ToList();
        return indexes.Count > 0 && indexes.Max() < Project.Cutouts.Count - 1;
    }

}
