using System.Windows.Input;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    public void NotifyToolChanged()
    {
        if (_viewModel?.ActiveTool != CanvasTool.Polygon)
        {
            _polygonPoints.Clear();
        }

        if (_viewModel?.ActiveTool != CanvasTool.Lasso)
        {
            CancelFreehandGesture();
        }

        if (_viewModel?.ActiveTool != CanvasTool.Shape)
        {
            _isShapeDrawing = false;
        }

        if (_viewModel is not null && !IsBrushTool(_viewModel.ActiveTool))
        {
            EndBrushRefine();
        }
    }

    public bool HandleKey(Key key)
    {
        if (_viewModel is null)
        {
            return false;
        }

        if (key == Key.Escape)
        {
            if (_isBrushRefining)
            {
                EndBrushRefine();
                return true;
            }

            if (_isShapeDrawing)
            {
                _isShapeDrawing = false;
                _viewModel.StatusText = "Shape preview cleared.";
                return true;
            }

            if (_isFreehandDrawing)
            {
                CancelFreehandGesture();
                _viewModel.StatusText = "Draw Around line cleared.";
                return true;
            }

            if (_polygonPoints.Count > 0)
            {
                return UndoPendingPolygonPoint();
            }

            if (_viewModel.HasActiveSelection)
            {
                _viewModel.ClearActiveSelection();
                _viewModel.StatusText = "Selection cleared.";
                return true;
            }
        }

        if (_viewModel.ActiveTool == CanvasTool.Polygon && key == Key.Back && _polygonPoints.Count > 0)
        {
            _polygonPoints.RemoveAt(_polygonPoints.Count - 1);
            _viewModel.StatusText = "Removed the last Click Around point.";
            return true;
        }

        if (_viewModel.ActiveTool == CanvasTool.Polygon && key == Key.Enter)
        {
            return FinalizePolygon();
        }

        if (key == Key.Add || key == Key.OemPlus)
        {
            ZoomAtViewportCenter(ViewportOptions.ZoomStep);
            _viewModel.StatusText = "Zoom changed for tracing only. Export resolution stays original.";
            return true;
        }

        if (key == Key.Subtract || key == Key.OemMinus)
        {
            ZoomAtViewportCenter(1f / ViewportOptions.ZoomStep);
            _viewModel.StatusText = "Zoom changed for tracing only. Export resolution stays original.";
            return true;
        }

        return false;
    }
}
