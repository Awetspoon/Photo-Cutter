using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.CanvasEngine.Freehand;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private ModifierKeys _currentModifiers;

    public void OnMouseDown(Point position, ModifierKeys modifiers, int clickCount)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        _currentModifiers = modifiers;
        _lastPointer = position;
        _hoverScreenPoint = position;

        if (Keyboard.IsKeyDown(Key.Space))
        {
            BeginPan(position);
            return;
        }

        switch (_viewModel.ActiveTool)
        {
            case CanvasTool.Select:
                if (TryBeginActiveSelectionMove(position))
                {
                    return;
                }

                if (CanDirectPanOnSelect())
                {
                    _isSelectPanCandidate = true;
                    _selectPanStart = position;
                    return;
                }

                SelectAt(position);
                break;
            case CanvasTool.Lasso:
                BeginFreehand(position);
                break;
            case CanvasTool.Polygon:
                AddPolygonPoint(position, clickCount);
                break;
            case CanvasTool.Shape:
                BeginShape(position);
                break;
            case CanvasTool.BrushAdd:
                BeginBrushRefine(position, addMode: true);
                break;
            case CanvasTool.BrushErase:
                BeginBrushRefine(position, addMode: false);
                break;
        }
    }

    public void OnMouseMove(Point position, bool leftButtonPressed, bool panButtonPressed, ModifierKeys modifiers)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        _currentModifiers = modifiers;
        _hoverScreenPoint = position;
        _hasHoverImagePoint = TryScreenToImage(position, out _hoverImagePoint);
        if (_hasHoverImagePoint)
        {
            _hoverImagePoint = ClampToImage(_hoverImagePoint);
        }

        if (_isSelectPanCandidate && leftButtonPressed && CanDirectPanOnSelect())
        {
            var dx = position.X - _selectPanStart.X;
            var dy = position.Y - _selectPanStart.Y;
            if (!_isPanning && ((dx * dx) + (dy * dy) >= SelectPanThreshold * SelectPanThreshold))
            {
                BeginPan(position);
                _viewModel.StatusText = "Panning zoomed canvas.";
            }
        }

        if ((_isActiveSelectionMoveCandidate || _isMovingActiveSelection) && leftButtonPressed)
        {
            if (!TryScreenToImage(position, out var movePoint) || _activeSelectionMoveOriginGeometry is null)
            {
                return;
            }

            movePoint = ClampToImage(movePoint);
            var screenDx = position.X - _activeSelectionMoveStartScreen.X;
            var screenDy = position.Y - _activeSelectionMoveStartScreen.Y;
            if (!_isMovingActiveSelection && ((screenDx * screenDx) + (screenDy * screenDy) >= ActiveSelectionDragThreshold * ActiveSelectionDragThreshold))
            {
                if (_viewModel.BeginActiveSelectionMove())
                {
                    _isMovingActiveSelection = true;
                    _viewModel.StatusText = "Moving active selection.";
                }
                else
                {
                    ResetActiveSelectionMove();
                    return;
                }
            }

            if (_isMovingActiveSelection)
            {
                var moved = _viewModel.TryMoveActiveSelectionFromOrigin(
                    _activeSelectionMoveOriginGeometry,
                    movePoint.X - _activeSelectionMoveStartImagePoint.X,
                    movePoint.Y - _activeSelectionMoveStartImagePoint.Y);
                _activeSelectionMoveChanged = _activeSelectionMoveChanged || moved;
                return;
            }
        }

        if (_isPanning && (leftButtonPressed || panButtonPressed))
        {
            var deltaX = position.X - _lastPointer.X;
            var deltaY = position.Y - _lastPointer.Y;
            _viewModel.SetCanvasView(_viewModel.CanvasScale, _viewModel.PanX + deltaX, _viewModel.PanY + deltaY);
            _lastPointer = position;
            return;
        }

        if (_isPanning && !leftButtonPressed && !panButtonPressed)
        {
            _isPanning = false;
            _isSelectPanCandidate = false;
            ResetActiveSelectionMove();
        }

        if (_viewModel is not null && _viewModel.ActiveTool == CanvasTool.Shape && _isShapeDrawing)
        {
            if (leftButtonPressed)
            {
                UpdateShape(position);
            }
            else
            {
                EndShape(position);
            }

            return;
        }

        if (_viewModel is not null && IsBrushTool(_viewModel.ActiveTool))
        {
            if (_isBrushRefining && leftButtonPressed)
            {
                ContinueBrushRefine(position);
                return;
            }

            if (_isBrushRefining && !leftButtonPressed)
            {
                EndBrushRefine();
                return;
            }
        }

        if (_viewModel is not null && _viewModel.ActiveTool == CanvasTool.Lasso && _isFreehandDrawing && leftButtonPressed)
        {
            if (!TryScreenToImage(position, out var imagePoint))
            {
                return;
            }

            imagePoint = ClampToImage(imagePoint);
            _freehandLivePoint = imagePoint;
            FreehandPathProcessor.TryAddPoint(
                _freehandPoints,
                imagePoint,
                _viewModel.FreehandResponse,
                _viewModel.FreehandSmoothing,
                GetUiScale(),
                precisionOverride: modifiers.HasFlag(ModifierKeys.Shift));
        }
    }

    public void OnMouseUp(Point position)
    {
        if (_viewModel?.SourceBitmap is null)
        {
            return;
        }

        if (_isActiveSelectionMoveCandidate || _isMovingActiveSelection)
        {
            var moved = _activeSelectionMoveChanged;
            if (_isMovingActiveSelection && _viewModel is not null)
            {
                _viewModel.CompleteActiveSelectionMove(moved);
            }

            ResetActiveSelectionMove();
            if (moved)
            {
                return;
            }
        }

        if (_isSelectPanCandidate)
        {
            var shouldSelect = !_isPanning;
            _isSelectPanCandidate = false;
            if (_isPanning)
            {
                _isPanning = false;
                return;
            }

            if (shouldSelect)
            {
                SelectAt(position);
                return;
            }
        }

        if (_isPanning)
        {
            _isPanning = false;
            return;
        }

        if (_viewModel is not null && _viewModel.ActiveTool == CanvasTool.Shape && _isShapeDrawing)
        {
            EndShape(position);
            return;
        }

        if (_viewModel is not null && IsBrushTool(_viewModel.ActiveTool))
        {
            EndBrushRefine();
            return;
        }

        if (_viewModel is not null && _viewModel.ActiveTool == CanvasTool.Lasso && _isFreehandDrawing)
        {
            EndFreehand(position);
        }
    }

    public void OnMouseLeave()
    {
        var drawingWasCancelled = _isFreehandDrawing || _isShapeDrawing;
        _hasHoverImagePoint = false;
        _isPanning = false;
        _isSelectPanCandidate = false;
        if (_isMovingActiveSelection && _viewModel is not null)
        {
            _viewModel.CompleteActiveSelectionMove(_activeSelectionMoveChanged);
        }

        ResetActiveSelectionMove();
        EndBrushRefine();
        CancelFreehandGesture();
        _isShapeDrawing = false;
        if (drawingWasCancelled && _viewModel is not null)
        {
            _viewModel.StatusText = "Drawing cancelled because pointer control was interrupted.";
        }
    }
}
