using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.Models;
using ImageUiSlicer.CanvasEngine.Freehand;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private const float PolygonSnapStepDegrees = 15f;

    private bool _isFreehandDrawing;
    private readonly List<PointF> _freehandPoints = new();
    private PointF? _freehandLivePoint;
    private readonly List<PointF> _polygonPoints = new();

    public bool HasPendingPolygon => _viewModel?.ActiveTool == CanvasTool.Polygon && _polygonPoints.Count > 0;

    public bool CanFinalizePendingPolygon => _viewModel?.ActiveTool == CanvasTool.Polygon && _polygonPoints.Count >= 3;

    private void BeginFreehand(Point position)
    {
        if (!TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        _freehandPoints.Clear();
        var startPoint = ClampToImage(imagePoint);
        _freehandPoints.Add(startPoint);
        _freehandLivePoint = startPoint;
        _isFreehandDrawing = true;
    }

    private void EndFreehand(Point position)
    {
        _isFreehandDrawing = false;
        if (TryScreenToImage(position, out var imagePoint))
        {
            imagePoint = ClampToImage(imagePoint);
            _freehandLivePoint = imagePoint;
            FreehandPathProcessor.TryAddPoint(
                _freehandPoints,
                imagePoint,
                _viewModel!.FreehandResponse,
                _viewModel.FreehandSmoothing,
                GetUiScale(),
                force: true);
        }

        if (_freehandPoints.Count < 3)
        {
            _freehandPoints.Clear();
            _freehandLivePoint = null;
            _viewModel!.StatusText = "Selection too small.";
            return;
        }

        _viewModel!.SetActiveSelection(new PathGeometryModel
        {
            Mode = "freehand",
            Closed = true,
            Points = _freehandPoints.Select(point => new PointF(point.X, point.Y)).ToList(),
        });
        _viewModel.StatusText = "Draw Around selection is ready. Check the edge, then choose Save Cut-out.";
        _freehandPoints.Clear();
        _freehandLivePoint = null;
    }

    private void CancelFreehandGesture()
    {
        _isFreehandDrawing = false;
        _freehandPoints.Clear();
        _freehandLivePoint = null;
    }

    private bool AppendFreehandGuidePath(SKPath path)
    {
        if (_freehandPoints.Count == 0)
        {
            return false;
        }

        path.MoveTo(_freehandPoints[0].X, _freehandPoints[0].Y);
        for (var index = 1; index < _freehandPoints.Count; index++)
        {
            path.LineTo(_freehandPoints[index].X, _freehandPoints[index].Y);
        }

        if (_freehandLivePoint is PointF livePoint && livePoint != _freehandPoints[^1])
        {
            path.LineTo(livePoint.X, livePoint.Y);
        }

        return _freehandPoints.Count > 1 ||
               (_freehandLivePoint is PointF pointer && pointer != _freehandPoints[0]);
    }

    private void AddPolygonPoint(Point position, int clickCount)
    {
        if (!TryScreenToImage(position, out var imagePoint))
        {
            return;
        }

        imagePoint = ClampToImage(imagePoint);
        if (_polygonPoints.Count > 0 && IsPolygonAngleSnapActive())
        {
            imagePoint = ClampToImage(SnapPolygonPoint(_polygonPoints[^1], imagePoint, PolygonSnapStepDegrees));
        }

        if (_polygonPoints.Count >= 3)
        {
            var closeDistance = Math.Max(8f / GetUiScale(), 3.5f);
            if (Distance(_polygonPoints[0], imagePoint) <= closeDistance)
            {
                _viewModel!.StatusText = "Click Around shape closed. Ready to save.";
                FinalizePolygon();
                return;
            }
        }

        if (_polygonPoints.Count == 0 || Distance(_polygonPoints[^1], imagePoint) >= Math.Max(0.75f, 1.2f / GetUiScale()))
        {
            _polygonPoints.Add(imagePoint);
            _viewModel!.StatusText = _polygonPoints.Count == 1
                ? "First point placed. Continue clicking around the edge. Click the first point again, double-click, or press Enter to finish."
                : $"Point {_polygonPoints.Count} placed. Continue around the edge, then click the first point, double-click, or press Enter to finish.";
        }

        if (clickCount > 1)
        {
            FinalizePolygon();
        }
    }

    public bool TryFinalizePendingPolygon()
    {
        if (_viewModel?.ActiveTool != CanvasTool.Polygon)
        {
            return false;
        }

        if (_polygonPoints.Count >= 3)
        {
            return FinalizePolygon();
        }

        _viewModel.StatusText = _polygonPoints.Count > 0
            ? "Add at least 3 points before saving the cut-out."
            : "Click around the edge, then finish the shape to save it.";
        return true;
    }

    public bool UndoPendingPolygonPoint()
    {
        if (_viewModel?.ActiveTool != CanvasTool.Polygon || _polygonPoints.Count == 0)
        {
            return false;
        }

        _polygonPoints.RemoveAt(_polygonPoints.Count - 1);
        _viewModel.StatusText = _polygonPoints.Count > 0
            ? $"Removed the last point. {_polygonPoints.Count} point(s) left."
            : "Click Around shape cleared.";
        return true;
    }

    public bool ClearPendingPolygon()
    {
        if (_viewModel?.ActiveTool != CanvasTool.Polygon || _polygonPoints.Count == 0)
        {
            return false;
        }

        _polygonPoints.Clear();
        _viewModel.StatusText = "Click Around shape cleared.";
        return true;
    }

    private bool FinalizePolygon()
    {
        if (_viewModel is null)
        {
            return false;
        }

        if (_polygonPoints.Count < 3)
        {
            _polygonPoints.Clear();
            _viewModel.StatusText = "Selection too small.";
            return true;
        }

        _viewModel.SetActiveSelection(new PathGeometryModel
        {
            Mode = "polygon",
            Closed = true,
            Points = _polygonPoints.Select(point => new PointF(point.X, point.Y)).ToList(),
        });
        _polygonPoints.Clear();
        _viewModel.StatusText = "Click Around selection is ready to save.";
        return true;
    }

    private bool TryGetDisplayedPolygonHoverPoint(out PointF point)
    {
        point = default;
        if (!_hasHoverImagePoint)
        {
            return false;
        }

        point = _hoverImagePoint;
        if (_polygonPoints.Count > 0 && IsPolygonAngleSnapActive())
        {
            point = ClampToImage(SnapPolygonPoint(_polygonPoints[^1], point, PolygonSnapStepDegrees));
        }

        return true;
    }

    private bool IsPolygonAngleSnapActive()
    {
        return _viewModel?.ActiveTool == CanvasTool.Polygon && _currentModifiers.HasFlag(ModifierKeys.Shift);
    }

    private static PointF SnapPolygonPoint(PointF origin, PointF point, float stepDegrees)
    {
        var dx = point.X - origin.X;
        var dy = point.Y - origin.Y;
        var distance = MathF.Sqrt((dx * dx) + (dy * dy));
        if (distance <= 0.001f)
        {
            return point;
        }

        var stepRadians = stepDegrees * (MathF.PI / 180f);
        var angle = MathF.Atan2(dy, dx);
        var snappedAngle = MathF.Round(angle / stepRadians) * stepRadians;
        return new PointF(
            origin.X + (MathF.Cos(snappedAngle) * distance),
            origin.Y + (MathF.Sin(snappedAngle) * distance));
    }
}
