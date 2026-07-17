using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private void DrawInProgressSelection(SKCanvas canvas)
    {
        if (_viewModel is null)
        {
            return;
        }

        var uiScale = GetUiScale();

        if (_viewModel.ActiveTool == CanvasTool.Lasso && _freehandPoints.Count > 1)
        {
            using var stroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = GetOverlayStrokeWidth(uiScale),
                Color = ResolveCutLineColor(),
            };
            using var path = new SKPath();
            path.MoveTo(_freehandPoints[0].X, _freehandPoints[0].Y);
            for (var index = 1; index < _freehandPoints.Count; index++)
            {
                path.LineTo(_freehandPoints[index].X, _freehandPoints[index].Y);
            }

            canvas.DrawPath(path, stroke);
        }

        if (_viewModel.ActiveTool == CanvasTool.Polygon && _polygonPoints.Count > 0)
        {
            using var stroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = GetOverlayStrokeWidth(uiScale),
                Color = ResolveCutLineColor(),
            };
            using var nodeFill = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
                Color = ResolveCutLineColor(),
            };
            using var nodeStroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = Math.Max(0.8f / uiScale, 0.18f),
                Color = new SKColor(255, 245, 230),
            };
            using var anchorStroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = Math.Max(1.1f / uiScale, 0.24f),
                Color = new SKColor(86, 224, 255, 230),
            };
            using var path = new SKPath();
            path.MoveTo(_polygonPoints[0].X, _polygonPoints[0].Y);
            for (var index = 1; index < _polygonPoints.Count; index++)
            {
                path.LineTo(_polygonPoints[index].X, _polygonPoints[index].Y);
            }

            PointF? previewPoint = null;
            if (TryGetDisplayedPolygonHoverPoint(out var hoveredPolygonPoint))
            {
                previewPoint = hoveredPolygonPoint;
                path.LineTo(hoveredPolygonPoint.X, hoveredPolygonPoint.Y);
            }

            canvas.DrawPath(path, stroke);

            var nodeRadius = GetOverlayNodeRadius(uiScale);
            for (var index = 0; index < _polygonPoints.Count; index++)
            {
                var point = _polygonPoints[index];
                var radius = index == 0 ? nodeRadius * 1.18f : nodeRadius;
                canvas.DrawCircle(point.X, point.Y, radius, nodeFill);
                canvas.DrawCircle(point.X, point.Y, radius, index == 0 ? anchorStroke : nodeStroke);
            }

            DrawPolygonSegmentAngleLabels(canvas, previewPoint, uiScale);
        }

        if (_viewModel.ActiveTool == CanvasTool.Shape && _isShapeDrawing && TryBuildShapePreviewGeometry(out var shapePreview))
        {
            using var fill = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
                Color = new SKColor(86, 224, 255, 48),
            };
            using var stroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = GetOverlayStrokeWidth(uiScale),
                Color = ResolveCutLineColor(),
            };
            using var centerFill = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
                Color = new SKColor(255, 151, 90),
            };
            using var centerStroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = Math.Max(1f / uiScale, 0.22f),
                Color = new SKColor(255, 245, 230),
            };
            using var path = GeometryHelper.BuildPath(shapePreview);

            canvas.DrawPath(path, fill);
            canvas.DrawPath(path, stroke);
            var centerRadius = GetOverlayNodeRadius(uiScale) * 0.92f;
            canvas.DrawCircle(_shapeCenterPoint.X, _shapeCenterPoint.Y, centerRadius, centerFill);
            canvas.DrawCircle(_shapeCenterPoint.X, _shapeCenterPoint.Y, centerRadius, centerStroke);
        }

        if (IsBrushTool(_viewModel.ActiveTool) && _hasHoverImagePoint)
        {
            var radius = GetBrushRadiusImageSpace();
            var isAdd = _viewModel.ActiveTool == CanvasTool.BrushAdd;
            var strokeWidth = Math.Max(1.2f / uiScale, 0.22f);

            using var fill = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
                Color = isAdd ? new SKColor(63, 218, 201, 55) : new SKColor(255, 151, 90, 55),
            };
            using var stroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                IsAntialias = true,
                StrokeWidth = strokeWidth,
                Color = isAdd ? new SKColor(102, 236, 226) : new SKColor(255, 195, 164),
            };

            canvas.DrawCircle(_hoverImagePoint.X, _hoverImagePoint.Y, radius, fill);
            canvas.DrawCircle(_hoverImagePoint.X, _hoverImagePoint.Y, radius, stroke);
        }
    }

    private static float GetOverlayStrokeWidth(float uiScale)
    {
        return Math.Clamp(2.2f / uiScale, 0.65f, 2.5f);
    }

    private static float GetOverlayNodeRadius(float uiScale)
    {
        return Math.Clamp(4.6f / uiScale, 1.5f, 4.8f);
    }

    private SKColor ResolveCutLineColor()
    {
        return _viewModel?.CutLineColor switch
        {
            "Cyan" => new SKColor(0, 190, 214),
            "White" => SKColors.White,
            "Black" => SKColors.Black,
            "Lime" => new SKColor(111, 214, 72),
            "Magenta" => new SKColor(224, 66, 178),
            _ => new SKColor(255, 151, 90),
        };
    }

    private SKColor ResolveCutLineContrastColor()
    {
        return _viewModel?.CutLineColor is "Black" ? SKColors.White : new SKColor(6, 12, 16, 225);
    }
}
