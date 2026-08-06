using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private const int MaxHistoryEntries = 80;
    private const long MaxHistoryGeometryPoints = 500_000;

    private readonly Stack<EditorSnapshot> _undoStack = new();
    private readonly Stack<EditorSnapshot> _redoStack = new();

    private void Undo()
    {
        if (_undoStack.Count == 0)
        {
            return;
        }

        PushHistorySnapshot(_redoStack, CaptureSnapshot());
        RestoreSnapshot(_undoStack.Pop());
        StatusText = "Undid the last change.";
    }

    private void Redo()
    {
        if (_redoStack.Count == 0)
        {
            return;
        }

        PushHistorySnapshot(_undoStack, CaptureSnapshot());
        RestoreSnapshot(_redoStack.Pop());
        StatusText = "Redid the last change.";
    }

    private void PushUndoSnapshot()
    {
        PushHistorySnapshot(_undoStack, CaptureSnapshot());
        _redoStack.Clear();
        RefreshCommands();
    }

    private EditorSnapshot CaptureSnapshot()
    {
        return new EditorSnapshot(
            Project.Cutouts.Select(cutout => cutout.DeepClone()).ToList(),
            Project.SavedShapes.Select(shape => shape.DeepClone()).ToList(),
            Project.Defaults.DeepClone(),
            ExportPreset,
            ExportNamingMode,
            ExportPrefix,
            SelectedCutouts.Select(cutout => cutout.Id).ToList(),
            SelectedSavedShape?.Id,
            SelectedShapeLibraryOption?.Key,
            HasActiveSelection ? ActiveSelection.Geometry.DeepClone() : null,
            ActiveSelection.BBox,
            HasActiveSelection,
            IsDirty);
    }

    private void RestoreSnapshot(EditorSnapshot snapshot)
    {
        var previousDirtyTrackingState = _suspendDirtyTracking;
        var previousPreviewRefreshState = _suspendPreviewRefresh;
        _suspendDirtyTracking = true;
        _suspendPreviewRefresh = true;
        try
        {
            Project.Cutouts.Clear();
            foreach (var cutout in snapshot.Cutouts.Select(item => item.DeepClone()))
            {
                Project.Cutouts.Add(cutout);
            }

            Project.SavedShapes.Clear();
            foreach (var savedShape in snapshot.SavedShapes.Select(item => item.DeepClone()))
            {
                Project.SavedShapes.Add(savedShape);
            }

            Project.Defaults = snapshot.DefaultExportOptions.DeepClone();
            _exportPreset = snapshot.ExportPreset;
            _exportNamingMode = snapshot.ExportNamingMode;
            _exportPrefix = snapshot.ExportPrefix;
            _settings.LastExportPreset = _exportPreset;
            _settings.LastExportNamingMode = _exportNamingMode;
            _settings.LastExportPrefix = _exportPrefix;
            SyncProjectExportSettings();

            SelectedSavedShape = snapshot.SelectedSavedShapeId is null
                ? Project.SavedShapes.FirstOrDefault()
                : Project.SavedShapes.FirstOrDefault(shape => shape.Id == snapshot.SelectedSavedShapeId);
            RefreshShapeLibraryOptions();
            SelectShapeLibraryOptionByKey(snapshot.SelectedShapeLibraryOptionKey);

            if (snapshot.HasActiveSelection &&
                snapshot.ActiveSelectionGeometry is not null &&
                GeometryHelper.IsValidGeometry(snapshot.ActiveSelectionGeometry))
            {
                ActiveSelection = new SelectionModel
                {
                    Geometry = snapshot.ActiveSelectionGeometry.DeepClone(),
                    BBox = snapshot.ActiveSelectionBBox,
                    HasSelection = true,
                };
                SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
            }
            else
            {
                ActiveSelection = new SelectionModel();
                var restoredSelection = Project.Cutouts
                    .Where(cutout => snapshot.SelectedCutoutIds.Contains(cutout.Id))
                    .ToList();
                SetSelectedCutouts(restoredSelection, requestSync: true);
            }
        }
        finally
        {
            _suspendPreviewRefresh = previousPreviewRefreshState;
            _suspendDirtyTracking = previousDirtyTrackingState;
        }

        PersistSettings();
        RaisePropertyChanged(nameof(ExportPreset));
        RaisePropertyChanged(nameof(ExportNamingMode));
        RaisePropertyChanged(nameof(ExportPrefix));
        RaisePropertyChanged(nameof(ExportScaleChoice));
        RaisePropertyChanged(nameof(ExportOutlineMode));
        RefreshAllCutoutPreviews();
        RefreshSelectedCutoutInspectorPreview();

        IsDirty = snapshot.WasDirty;
        UpdateComputedState();
    }

    private static void PushHistorySnapshot(Stack<EditorSnapshot> stack, EditorSnapshot snapshot)
    {
        stack.Push(snapshot);

        var retained = new List<EditorSnapshot>();
        long retainedGeometryPoints = 0;
        foreach (var entry in stack)
        {
            if (retained.Count >= MaxHistoryEntries)
            {
                break;
            }

            var entryPoints = Math.Max(0, entry.GeometryPointCount);
            if (retained.Count > 0 && retainedGeometryPoints + entryPoints > MaxHistoryGeometryPoints)
            {
                break;
            }

            retained.Add(entry);
            retainedGeometryPoints += entryPoints;
        }

        stack.Clear();
        foreach (var entry in retained.AsEnumerable().Reverse())
        {
            stack.Push(entry);
        }
    }

    private sealed record EditorSnapshot(
        IReadOnlyList<CutoutModel> Cutouts,
        IReadOnlyList<SavedShapeModel> SavedShapes,
        ExportOptionsModel DefaultExportOptions,
        string ExportPreset,
        string ExportNamingMode,
        string ExportPrefix,
        IReadOnlyList<string> SelectedCutoutIds,
        string? SelectedSavedShapeId,
        string? SelectedShapeLibraryOptionKey,
        PathGeometryModel? ActiveSelectionGeometry,
        BBox ActiveSelectionBBox,
        bool HasActiveSelection,
        bool WasDirty)
    {
        public long GeometryPointCount =>
            Cutouts.Sum(cutout => (long)cutout.Geometry.Points.Count) +
            SavedShapes.Sum(shape => (long)shape.Geometry.Points.Count) +
            (ActiveSelectionGeometry?.Points.Count ?? 0);
    }
}
