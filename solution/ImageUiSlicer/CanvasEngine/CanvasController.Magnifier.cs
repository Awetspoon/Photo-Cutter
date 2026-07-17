using System.Windows;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private const float MagnifierRadius = 72f;

    private Point _hoverScreenPoint;
    private PointF _hoverImagePoint;
    private bool _hasHoverImagePoint;

    private void DrawPrecisionMagnifier(SKCanvas canvas, int viewportWidth, int viewportHeight, SKBitmap bitmap)
    {
        if (_viewModel is null || !_hasHoverImagePoint || _isPanning ||
            viewportWidth < (MagnifierRadius * 2f) + 20f || viewportHeight < (MagnifierRadius * 2f) + 20f ||
            _viewModel.ActiveTool is CanvasTool.Select)
        {
            return;
        }

        var pointerX = (float)_hoverScreenPoint.X;
        var pointerY = (float)_hoverScreenPoint.Y;
        var lensX = pointerX + MagnifierRadius + 34f;
        var lensY = pointerY - MagnifierRadius - 34f;

        if (lensX + MagnifierRadius + 8f > viewportWidth)
        {
            lensX = pointerX - MagnifierRadius - 34f;
        }

        if (lensY - MagnifierRadius - 8f < 0)
        {
            lensY = pointerY + MagnifierRadius + 34f;
        }

        lensX = Math.Clamp(lensX, MagnifierRadius + 8f, viewportWidth - MagnifierRadius - 8f);
        lensY = Math.Clamp(lensY, MagnifierRadius + 8f, viewportHeight - MagnifierRadius - 8f);

        var magnifierZoom = Math.Clamp(_viewModel.PrecisionMagnifierZoom, 5, 10);
        var sourceRadius = MagnifierRadius / magnifierZoom;
        var sourceRect = SKRect.Create(
            _hoverImagePoint.X - sourceRadius,
            _hoverImagePoint.Y - sourceRadius,
            sourceRadius * 2f,
            sourceRadius * 2f);
        var lensRect = SKRect.Create(
            lensX - MagnifierRadius,
            lensY - MagnifierRadius,
            MagnifierRadius * 2f,
            MagnifierRadius * 2f);

        using var shadow = new SKPaint
        {
            Color = new SKColor(0, 0, 0, 115),
            IsAntialias = true,
        };
        canvas.DrawCircle(lensX + 3f, lensY + 5f, MagnifierRadius + 6f, shadow);

        using var lensClip = new SKPath();
        lensClip.AddCircle(lensX, lensY, MagnifierRadius);
        canvas.Save();
        canvas.ClipPath(lensClip, SKClipOperation.Intersect, antialias: true);
        using (var lensBackground = new SKPaint { Color = new SKColor(20, 28, 32) })
        {
            canvas.DrawRect(lensRect, lensBackground);
        }
        using (var imagePaint = new SKPaint
        {
            FilterQuality = SKFilterQuality.None,
            IsAntialias = false,
        })
        {
            canvas.DrawBitmap(bitmap, sourceRect, lensRect, imagePaint);
        }

        using var grid = new SKPaint
        {
            Color = new SKColor(255, 255, 255, 55),
            StrokeWidth = 1f,
            IsAntialias = false,
        };
        var firstPixelX = MathF.Ceiling(sourceRect.Left);
        for (var sourceX = firstPixelX; sourceX < sourceRect.Right; sourceX += 1f)
        {
            var gridX = lensRect.Left + ((sourceX - sourceRect.Left) / sourceRect.Width * lensRect.Width);
            canvas.DrawLine(gridX, lensRect.Top, gridX, lensRect.Bottom, grid);
        }

        var firstPixelY = MathF.Ceiling(sourceRect.Top);
        for (var sourceY = firstPixelY; sourceY < sourceRect.Bottom; sourceY += 1f)
        {
            var gridY = lensRect.Top + ((sourceY - sourceRect.Top) / sourceRect.Height * lensRect.Height);
            canvas.DrawLine(lensRect.Left, gridY, lensRect.Right, gridY, grid);
        }
        DrawMagnifierCutLines(canvas, lensX, lensY, magnifierZoom);
        canvas.Restore();

        using var border = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = new SKColor(102, 236, 226),
            StrokeWidth = 4f,
            IsAntialias = true,
        };
        canvas.DrawCircle(lensX, lensY, MagnifierRadius, border);

        using var crosshairDark = new SKPaint
        {
            Color = new SKColor(8, 14, 18, 220),
            StrokeWidth = 3f,
            IsAntialias = true,
        };
        using var crosshairLight = new SKPaint
        {
            Color = new SKColor(255, 151, 90),
            StrokeWidth = 1.4f,
            IsAntialias = true,
        };
        canvas.DrawLine(lensX - 13f, lensY, lensX + 13f, lensY, crosshairDark);
        canvas.DrawLine(lensX, lensY - 13f, lensX, lensY + 13f, crosshairDark);
        canvas.DrawLine(lensX - 13f, lensY, lensX + 13f, lensY, crosshairLight);
        canvas.DrawLine(lensX, lensY - 13f, lensX, lensY + 13f, crosshairLight);

        using var labelBackground = new SKPaint
        {
            Color = new SKColor(8, 14, 18, 225),
            IsAntialias = true,
        };
        using var label = new SKPaint
        {
            Color = SKColors.White,
            TextSize = 13f,
            FakeBoldText = true,
            IsAntialias = true,
        };
        var labelRect = SKRect.Create(lensX - 25f, lensY + MagnifierRadius - 19f, 50f, 22f);
        canvas.DrawRoundRect(labelRect, 8f, 8f, labelBackground);
        var zoomLabel = $"{magnifierZoom}x";
        canvas.DrawText(zoomLabel, lensX - (label.MeasureText(zoomLabel) * 0.5f), labelRect.MidY + 5f, label);
    }

    private void DrawMagnifierCutLines(SKCanvas canvas, float lensX, float lensY, float magnifierZoom)
    {
        if (_viewModel is null)
        {
            return;
        }

        using var guidePath = new SKPath();
        if (_viewModel.HasActiveSelection)
        {
            using var activePath = GeometryHelper.BuildPath(_viewModel.ActiveSelection.Geometry);
            guidePath.AddPath(activePath);
        }

        if (_viewModel.ActiveTool == CanvasTool.Lasso && _freehandPoints.Count > 1)
        {
            guidePath.MoveTo(_freehandPoints[0].X, _freehandPoints[0].Y);
            for (var index = 1; index < _freehandPoints.Count; index++)
            {
                guidePath.LineTo(_freehandPoints[index].X, _freehandPoints[index].Y);
            }
        }

        if (_viewModel.ActiveTool == CanvasTool.Polygon && _polygonPoints.Count > 0)
        {
            guidePath.MoveTo(_polygonPoints[0].X, _polygonPoints[0].Y);
            for (var index = 1; index < _polygonPoints.Count; index++)
            {
                guidePath.LineTo(_polygonPoints[index].X, _polygonPoints[index].Y);
            }

            if (TryGetDisplayedPolygonHoverPoint(out var previewPoint))
            {
                guidePath.LineTo(previewPoint.X, previewPoint.Y);
            }
        }

        if (_viewModel.ActiveTool == CanvasTool.Shape && _isShapeDrawing && TryBuildShapePreviewGeometry(out var shapePreview))
        {
            using var shapePath = GeometryHelper.BuildPath(shapePreview);
            guidePath.AddPath(shapePath);
        }

        if (IsBrushTool(_viewModel.ActiveTool))
        {
            guidePath.AddCircle(_hoverImagePoint.X, _hoverImagePoint.Y, GetBrushRadiusImageSpace());
        }

        if (guidePath.IsEmpty)
        {
            return;
        }

        canvas.Save();
        canvas.Translate(lensX, lensY);
        canvas.Scale(magnifierZoom);
        canvas.Translate(-_hoverImagePoint.X, -_hoverImagePoint.Y);
        using var halo = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = ResolveCutLineContrastColor(),
            StrokeWidth = 4.5f / magnifierZoom,
            StrokeJoin = SKStrokeJoin.Round,
            StrokeCap = SKStrokeCap.Round,
            IsAntialias = true,
        };
        using var line = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = ResolveCutLineColor(),
            StrokeWidth = 2.2f / magnifierZoom,
            StrokeJoin = SKStrokeJoin.Round,
            StrokeCap = SKStrokeCap.Round,
            IsAntialias = true,
        };
        canvas.DrawPath(guidePath, halo);
        canvas.DrawPath(guidePath, line);
        canvas.Restore();
    }
}
