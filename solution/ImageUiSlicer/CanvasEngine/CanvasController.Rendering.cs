using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    public void Render(SKCanvas canvas, int width, int height)
    {
        var viewportChanged = Math.Abs(_viewportWidth - width) > 0.5f || Math.Abs(_viewportHeight - height) > 0.5f;
        _viewportWidth = width;
        _viewportHeight = height;

        canvas.Clear(_viewModel?.IsLightMode == true ? new SKColor(224, 232, 237) : new SKColor(12, 18, 24));
        DrawBackdrop(canvas, width, height);

        if (_viewModel is null || _viewModel.SourceBitmap is null)
        {
            DrawEmptyState(canvas, width, height);
            return;
        }

        if (_viewModel.CanvasScale <= 0)
        {
            FitToView();
        }
        else if (_isFitToView && viewportChanged)
        {
            var fitScale = ComputeFitScale(_viewModel.SourceBitmap.Width, _viewModel.SourceBitmap.Height);
            _viewModel.SetCanvasView(fitScale, 0, 0);
        }

        var bitmap = _viewModel.SourceBitmap;
        var scale = GetUiScale();
        var offset = GetImageOffset(scale, _viewModel.PanX, _viewModel.PanY, bitmap.Width, bitmap.Height);

        using var imageShadow = new SKPaint { Color = new SKColor(0, 0, 0, 70), IsAntialias = true };
        canvas.DrawRoundRect(SKRect.Create(offset.X - 6, offset.Y - 6, (bitmap.Width * scale) + 12, (bitmap.Height * scale) + 12), 18, 18, imageShadow);

        using var bitmapPaint = new SKPaint
        {
            FilterQuality = _viewModel.SmoothZoomPreview && Math.Abs(scale - 1f) > 0.0001f ? SKFilterQuality.High : SKFilterQuality.None,
            IsAntialias = _viewModel.SmoothZoomPreview && Math.Abs(scale - 1f) > 0.0001f,
        };

        canvas.Save();
        canvas.Translate(offset.X, offset.Y);
        canvas.Scale(scale);
        canvas.DrawBitmap(bitmap, 0, 0, bitmapPaint);
        canvas.Restore();

        canvas.Save();
        canvas.Translate(offset.X, offset.Y);
        canvas.Scale(scale);
        DrawCommittedCutouts(canvas);
        DrawActiveSelection(canvas);
        DrawInProgressSelection(canvas);
        canvas.Restore();

        DrawPrecisionMagnifier(canvas, width, height, bitmap);
    }

    private void DrawBackdrop(SKCanvas canvas, int width, int height)
    {
        var lightMode = _viewModel?.IsLightMode == true;
        using var gradient = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0),
                new SKPoint(width, height),
                new[]
                {
                    lightMode ? new SKColor(239, 245, 248) : new SKColor(18, 30, 36),
                    lightMode ? new SKColor(216, 227, 233) : new SKColor(12, 18, 24),
                },
                null,
                SKShaderTileMode.Clamp),
        };
        canvas.DrawRect(SKRect.Create(width, height), gradient);
    }

    private void DrawEmptyState(SKCanvas canvas, int width, int height)
    {
        var lightMode = _viewModel?.IsLightMode == true;
        using var heading = new SKPaint
        {
            Color = lightMode ? new SKColor(23, 36, 43) : new SKColor(238, 244, 246),
            IsAntialias = true,
            TextSize = 34,
            FakeBoldText = true,
        };
        using var body = new SKPaint
        {
            Color = lightMode ? new SKColor(75, 99, 111) : new SKColor(166, 185, 193),
            IsAntialias = true,
            TextSize = 18,
        };

        canvas.DrawText("PHOTO CUTTER", 48, Math.Max(72, (height / 2f) - 20), heading);
        canvas.DrawText("Drop an image, or open one from the header to start creating clean PNG cut-outs.", 48, Math.Max(104, height / 2f + 20), body);
    }

    private void DrawCommittedCutouts(SKCanvas canvas)
    {
        if (_viewModel is null || !_viewModel.ShowCutoutsOverlay)
        {
            return;
        }

        using var outline = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = GetOverlayStrokeWidth(GetUiScale()),
            IsAntialias = true,
            Color = new SKColor(63, 218, 201, 190),
        };
        using var selectedOutline = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(GetOverlayStrokeWidth(GetUiScale()) + (0.55f / GetUiScale()), 0.95f / GetUiScale()),
            IsAntialias = true,
            Color = new SKColor(255, 151, 90),
        };

        foreach (var cutout in _viewModel.Project.Cutouts)
        {
            if (!cutout.IsVisible || !GeometryHelper.IsValidGeometry(cutout.Geometry))
            {
                continue;
            }

            using var path = GeometryHelper.BuildPath(cutout.Geometry);
            var paint = _viewModel.SelectedCutouts.Contains(cutout) ? selectedOutline : outline;
            canvas.DrawPath(path, paint);
        }
    }

    private void DrawActiveSelection(SKCanvas canvas)
    {
        if (_viewModel is null || !_viewModel.HasActiveSelection)
        {
            return;
        }

        using var fill = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            IsAntialias = true,
            Color = new SKColor(60, 205, 255, 55),
        };
        using var stroke = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            IsAntialias = true,
            StrokeWidth = GetOverlayStrokeWidth(GetUiScale()),
            Color = ResolveCutLineColor(),
        };

        using var path = GeometryHelper.BuildPath(_viewModel.ActiveSelection.Geometry);
        canvas.DrawPath(path, fill);
        canvas.DrawPath(path, stroke);
    }

}
