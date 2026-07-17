using System.Windows.Input;
using ImageUiSlicer.CanvasEngine.Contracts;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private ICanvasEditorContext? _viewModel;

    public void Attach(ICanvasEditorContext? viewModel)
    {
        _viewModel = viewModel;
        _freehandPoints.Clear();
        _polygonPoints.Clear();
        _isShapeDrawing = false;
        _hasHoverImagePoint = false;
        _isBrushRefining = false;
        _currentModifiers = ModifierKeys.None;
        _isPanning = false;
        _isSelectPanCandidate = false;
        ResetActiveSelectionMove();
    }

    private static float Distance(PointF a, PointF b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }
}
