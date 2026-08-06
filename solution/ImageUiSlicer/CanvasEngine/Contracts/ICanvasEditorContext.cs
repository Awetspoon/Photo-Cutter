using System.Collections.ObjectModel;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine.Contracts;

public interface ICanvasEditorState
{
    SKBitmap? SourceBitmap { get; }

    ProjectModel Project { get; }

    SelectionModel ActiveSelection { get; }

    ObservableCollection<CutoutModel> SelectedCutouts { get; }

    CutoutModel? PrimarySelectedCutout { get; }

    CanvasTool ActiveTool { get; }

    ShapeCutoutPreset SelectedShapePreset { get; }

    string SelectedShapePresetLabel { get; }

    bool HasActiveSelection { get; }

    bool HasSelectedCutout { get; }

    bool ShowCutoutsOverlay { get; }

    bool SmoothZoomPreview { get; }

    bool IsLightMode { get; }

    string CutLineColor { get; }

    int PrecisionMagnifierZoom { get; }

    FreehandResponse FreehandResponse { get; }

    FreehandSmoothing FreehandSmoothing { get; }

    int RefineBrushSize { get; }

    double CanvasScale { get; }

    double PanX { get; }

    double PanY { get; }

    string StatusText { get; set; }
}

public interface ICanvasEditorActions
{
    void SetCanvasView(double scale, double panX, double panY);

    void SetActiveSelection(PathGeometryModel geometry);

    void ClearActiveSelection();

    void SelectSingleCutout(CutoutModel? cutout);

    bool TryPlaceSelectedSavedShapeAt(PointF targetCenter);

    bool BeginActiveSelectionMove();

    bool TryMoveActiveSelectionFromOrigin(
        PathGeometryModel originGeometry,
        float requestedDx,
        float requestedDy);

    void CompleteActiveSelectionMove(bool changed);

    bool BeginBrushRefineStroke(PointF center, float radius, bool addMode);

    bool ContinueBrushRefineStroke(PointF center, float radius, bool addMode);

    void EndBrushRefineStroke(bool addMode);
}

public interface ICanvasEditorContext : ICanvasEditorState, ICanvasEditorActions
{
}
