using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private bool _brushRefineStrokeActive;
    private bool _brushRefineStrokeChanged;
    private EditorSnapshot? _brushRefineUndoSnapshot;
    private CutoutModel? _brushRefineTargetCutout;
    private bool _brushRefineTargetsActiveSelection;

    public bool HasBrushTarget => HasActiveSelection || HasSingleSelectedCutout;

    public string BrushTargetLabel => HasActiveSelection
        ? "Target: Active outline"
        : HasSingleSelectedCutout && PrimarySelectedCutout is not null
            ? $"Target: {PrimarySelectedCutout.Name}"
            : SelectedCutouts.Count > 1
                ? "Target: select one cut-out"
                : "Target: none";

    public bool BeginBrushRefineStroke(PointF center, float radius, bool addMode)
    {
        if (SourceBitmap is null || radius <= 0f || !TryResolveBrushRefineTarget(out var targetCutout, out _))
        {
            return false;
        }

        _brushRefineUndoSnapshot = CaptureSnapshot();
        _brushRefineStrokeActive = true;
        _brushRefineStrokeChanged = false;
        SetBrushRefineTarget(targetCutout);

        var changed = ApplyBrushRefine(center, radius, addMode);
        _brushRefineStrokeChanged = _brushRefineStrokeChanged || changed;
        CommitBrushUndoSnapshotIfNeeded(changed);
        return true;
    }

    public bool ContinueBrushRefineStroke(PointF center, float radius, bool addMode)
    {
        if (!_brushRefineStrokeActive || SourceBitmap is null || radius <= 0f)
        {
            return false;
        }

        var changed = ApplyBrushRefine(center, radius, addMode);
        _brushRefineStrokeChanged = _brushRefineStrokeChanged || changed;
        CommitBrushUndoSnapshotIfNeeded(changed);
        return true;
    }

    public void EndBrushRefineStroke(bool addMode)
    {
        if (!_brushRefineStrokeActive)
        {
            return;
        }

        _brushRefineStrokeActive = false;
        if (!_brushRefineStrokeChanged)
        {
            _brushRefineUndoSnapshot = null;
            ClearBrushRefineTarget();
            return;
        }

        _brushRefineStrokeChanged = false;
        _brushRefineUndoSnapshot = null;
        var modeLabel = addMode ? "add" : "erase";
        var targetLabel = GetBrushRefineTargetLabel();
        ClearBrushRefineTarget();
        MarkDirty($"Refined {targetLabel} using brush ({modeLabel}).", touchProjectTimestamp: false);
        RefreshSelectedCutoutInspectorPreview();
    }

    private void CommitBrushUndoSnapshotIfNeeded(bool changed)
    {
        if (!changed || _brushRefineUndoSnapshot is null)
        {
            return;
        }

        PushHistorySnapshot(_undoStack, _brushRefineUndoSnapshot);
        _redoStack.Clear();
        _brushRefineUndoSnapshot = null;
        RefreshCommands();
    }

    private bool ApplyBrushRefine(PointF center, float radius, bool addMode)
    {
        if (SourceBitmap is null || !TryGetBrushRefineGeometry(out var cutout, out var sourceGeometry))
        {
            return false;
        }

        var geometry = BrushGeometryService.Refine(
            sourceGeometry,
            center,
            radius,
            addMode,
            SourceBitmap.Width,
            SourceBitmap.Height);
        if (geometry is null)
        {
            return false;
        }

        ApplyBrushGeometryResult(cutout, geometry);
        return true;
    }

    private bool TryResolveBrushRefineTarget(out CutoutModel? cutout, out PathGeometryModel geometry)
    {
        if (HasActiveSelection && GeometryHelper.IsValidGeometry(ActiveSelection.Geometry))
        {
            cutout = null;
            geometry = ActiveSelection.Geometry;
            return true;
        }

        cutout = HasSingleSelectedCutout ? PrimarySelectedCutout : null;
        if (cutout is not null && GeometryHelper.IsValidGeometry(cutout.Geometry))
        {
            geometry = cutout.Geometry;
            return true;
        }

        geometry = new PathGeometryModel();
        return false;
    }

    private bool TryGetBrushRefineGeometry(out CutoutModel? cutout, out PathGeometryModel geometry)
    {
        cutout = _brushRefineTargetCutout;
        if (cutout is not null && GeometryHelper.IsValidGeometry(cutout.Geometry))
        {
            geometry = cutout.Geometry;
            return true;
        }

        if (_brushRefineTargetsActiveSelection && HasActiveSelection && GeometryHelper.IsValidGeometry(ActiveSelection.Geometry))
        {
            cutout = null;
            geometry = ActiveSelection.Geometry;
            return true;
        }

        geometry = new PathGeometryModel();
        return false;
    }

    private void SetBrushRefineTarget(CutoutModel? cutout)
    {
        _brushRefineTargetCutout = cutout;
        _brushRefineTargetsActiveSelection = cutout is null && HasActiveSelection;
    }

    private void ClearBrushRefineTarget()
    {
        _brushRefineTargetCutout = null;
        _brushRefineTargetsActiveSelection = false;
    }

    private void ApplyBrushGeometryResult(CutoutModel? cutout, PathGeometryModel geometry)
    {
        var bounds = GeometryHelper.ComputeBBox(geometry.Points);
        var previousSuspendState = _suspendDirtyTracking;
        _suspendDirtyTracking = true;
        try
        {
            if (cutout is not null)
            {
                cutout.Geometry = geometry;
                cutout.BBox = bounds;
            }
            else
            {
                ActiveSelection = new SelectionModel
                {
                    Geometry = geometry,
                    BBox = bounds,
                    HasSelection = true,
                };
            }
        }
        finally
        {
            _suspendDirtyTracking = previousSuspendState;
        }

        if (cutout is not null)
        {
            UpdateCutoutPreview(cutout);
            RaisePropertyChanged(nameof(SelectedCutoutBounds));
            RaisePropertyChanged(nameof(SelectedCutoutSize));
            RaisePropertyChanged(nameof(SelectedCutoutMode));
            RefreshSelectedCutoutInspectorPreview();
            return;
        }

        RaisePropertyChanged(nameof(HasBrushTarget));
        RaisePropertyChanged(nameof(BrushTargetLabel));
        RaisePropertyChanged(nameof(ActiveSelectionMode));
        RaisePropertyChanged(nameof(ActiveSelectionPointCount));
    }

    private string GetBrushRefineTargetLabel()
    {
        return _brushRefineTargetCutout?.Name ?? (_brushRefineTargetsActiveSelection ? "active selection" : "cut-out");
    }
}
