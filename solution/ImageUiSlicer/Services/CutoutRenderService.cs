using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Services;

public sealed class CutoutRenderService
{
    // A 64 MP source may legitimately be wider than 16,384 pixels. Keep a
    // generous per-side guard while the pixel-count cap remains the real memory limit.
    private const int MaxBitmapDimension = 32768;
    private const long MaxBitmapPixels = 100_000_000;
    private const int MaxInspectorPreviewDimension = 1600;

    public SKBitmap RenderCutoutBitmap(SKBitmap sourceBitmap, CutoutModel cutout)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(cutout);
        ArgumentNullException.ThrowIfNull(cutout.Export);

        var geometry = cutout.Geometry;
        if (!GeometryHelper.IsValidGeometry(geometry))
        {
            throw new InvalidOperationException("This cut-out has no valid closed shape to export.");
        }

        var padding = Math.Max(0, cutout.Export.Padding);
        if (!GeometryHelper.TryGetImageCrop(
                geometry,
                sourceBitmap.Width,
                sourceBitmap.Height,
                padding,
                out var crop))
        {
            throw new InvalidOperationException("This cut-out does not overlap the source image.");
        }

        var scale = Math.Max(1, cutout.Export.Scale);
        var targetPixelSize = Math.Max(0, cutout.Export.TargetPixelSize);
        var left = crop.X;
        var top = crop.Y;
        var width = crop.W;
        var height = crop.H;
        var renderScale = ResolveRenderScale(width, height, scale, targetPixelSize, out var targetWidth, out var targetHeight);
        ValidateBitmapSize(targetWidth, targetHeight);
        var targetInfo = new SKImageInfo(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        var target = new SKBitmap(targetInfo);

        using var canvas = new SKCanvas(target);
        using var path = GeometryHelper.BuildPath(geometry);
        canvas.Clear(SKColors.Transparent);

        canvas.Save();
        canvas.Scale(renderScale);
        canvas.Translate(-left, -top);
        canvas.ClipPath(path, SKClipOperation.Intersect, antialias: true);
        using (var bitmapPaint = new SKPaint
        {
            FilterQuality = Math.Abs(renderScale - 1f) < 0.0001f ? SKFilterQuality.None : SKFilterQuality.High,
            IsAntialias = Math.Abs(renderScale - 1f) >= 0.0001f,
        })
        {
            canvas.DrawBitmap(sourceBitmap, 0, 0, bitmapPaint);
        }
        canvas.Restore();

        DrawOutlineIfNeeded(
            canvas,
            path,
            cutout.Export.OutlineMode,
            renderScale,
            left,
            top,
            Math.Max(1.35f / Math.Max(renderScale, 0.18f), 0.45f),
            translateForCrop: true);

        canvas.Flush();
        return target;
    }

    public SKBitmap? RenderInspectorPreviewBitmap(SKBitmap sourceBitmap, CutoutModel cutout, bool splitPreview, double splitRatio)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(cutout);

        if (!GeometryHelper.IsValidGeometry(cutout.Geometry) || !TryGetCropRect(cutout, sourceBitmap, out var cropRect))
        {
            return null;
        }

        splitRatio = Math.Clamp(splitRatio, 0.05, 0.95);

        var previewScale = Math.Min(1f, MaxInspectorPreviewDimension / (float)Math.Max(cropRect.Width, cropRect.Height));
        var previewWidth = Math.Max(1, (int)Math.Round(cropRect.Width * previewScale));
        var previewHeight = Math.Max(1, (int)Math.Round(cropRect.Height * previewScale));

        using var before = RenderSourceCrop(sourceBitmap, cropRect, previewWidth, previewHeight);
        using var after = RenderCutoutCrop(sourceBitmap, cutout, cropRect, previewWidth, previewHeight, previewScale);

        if (!splitPreview)
        {
            var preview = new SKBitmap(after.Info);
            after.CopyTo(preview);
            return preview;
        }

        var merged = new SKBitmap(before.Width, before.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(merged);
        canvas.Clear(SKColors.Transparent);
        // The right side is the transparent cut-out result. Paint the original
        // source over only the left side so "before / after" matches the label.
        canvas.DrawBitmap(after, 0, 0);

        var splitX = (float)(before.Width * splitRatio);
        using (var clip = new SKPath())
        {
            clip.AddRect(SKRect.Create(0, 0, splitX, before.Height));
            canvas.Save();
            canvas.ClipPath(clip, SKClipOperation.Intersect, antialias: true);
            canvas.DrawBitmap(before, 0, 0);
            canvas.Restore();
        }

        using var divider = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(255, 151, 90, 230),
            StrokeWidth = Math.Max(1f, before.Width / 240f),
        };
        canvas.DrawLine(splitX, 0, splitX, before.Height, divider);
        canvas.Flush();

        return merged;
    }

    private static SKBitmap RenderSourceCrop(SKBitmap sourceBitmap, SKRectI cropRect, int targetWidth, int targetHeight)
    {
        var before = new SKBitmap(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(before);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, IsAntialias = true };
        canvas.Scale(
            targetWidth / (float)Math.Max(1, cropRect.Width),
            targetHeight / (float)Math.Max(1, cropRect.Height));
        canvas.Translate(-cropRect.Left, -cropRect.Top);
        canvas.DrawBitmap(sourceBitmap, 0, 0, paint);
        canvas.Flush();
        return before;
    }

    private static SKBitmap RenderCutoutCrop(
        SKBitmap sourceBitmap,
        CutoutModel cutout,
        SKRectI cropRect,
        int targetWidth,
        int targetHeight,
        float previewScale)
    {
        var after = new SKBitmap(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(after);
        using var clipPath = GeometryHelper.BuildPath(cutout.Geometry);
        canvas.Clear(SKColors.Transparent);

        canvas.Save();
        canvas.Scale(previewScale);
        canvas.Translate(-cropRect.Left, -cropRect.Top);
        canvas.ClipPath(clipPath, SKClipOperation.Intersect, antialias: true);
        using (var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, IsAntialias = true })
        {
            canvas.DrawBitmap(sourceBitmap, 0, 0, paint);
        }
        canvas.Restore();

        DrawOutlineIfNeeded(
            canvas,
            clipPath,
            cutout.Export.OutlineMode,
            scale: previewScale,
            offsetX: cropRect.Left,
            offsetY: cropRect.Top,
            outlineStrokeWidth: Math.Max(1.15f / Math.Max(previewScale, 0.001f), cropRect.Width / 220f),
            translateForCrop: true);

        canvas.Flush();
        return after;
    }

    private static void DrawOutlineIfNeeded(
        SKCanvas canvas,
        SKPath path,
        string? outlineMode,
        float scale,
        int offsetX,
        int offsetY,
        float outlineStrokeWidth,
        bool translateForCrop)
    {
        var outlineColor = ResolveOutlineColor(outlineMode);
        if (!outlineColor.HasValue)
        {
            return;
        }

        canvas.Save();
        if (Math.Abs(scale - 1f) > 0.0001f)
        {
            canvas.Scale(scale);
        }

        if (translateForCrop)
        {
            canvas.Translate(-offsetX, -offsetY);
        }

        using var outline = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = outlineColor.Value,
            StrokeWidth = outlineStrokeWidth,
            IsAntialias = true,
            StrokeJoin = SKStrokeJoin.Round,
            StrokeCap = SKStrokeCap.Round,
        };
        canvas.DrawPath(path, outline);
        canvas.Restore();
    }

    private static float ResolveRenderScale(int width, int height, int scale, int targetPixelSize, out int targetWidth, out int targetHeight)
    {
        targetPixelSize = Math.Max(0, targetPixelSize);
        scale = Math.Max(1, scale);
        width = Math.Max(1, width);
        height = Math.Max(1, height);

        if (targetPixelSize > 0)
        {
            var longestSide = Math.Max(width, height);
            var renderScale = targetPixelSize / (float)longestSide;
            targetWidth = Math.Max(1, (int)Math.Round(width * renderScale));
            targetHeight = Math.Max(1, (int)Math.Round(height * renderScale));
            return renderScale;
        }

        targetWidth = checked(width * scale);
        targetHeight = checked(height * scale);
        return scale;
    }

    private static void ValidateBitmapSize(int width, int height)
    {
        if (width <= 0 || height <= 0 || width > MaxBitmapDimension || height > MaxBitmapDimension || (long)width * height > MaxBitmapPixels)
        {
            throw new InvalidOperationException(
                $"The requested export is {width} × {height} pixels, which is too large. Choose a smaller export size.");
        }
    }

    private static bool TryGetCropRect(CutoutModel cutout, SKBitmap sourceBitmap, out SKRectI cropRect)
    {
        cropRect = default;
        if (!GeometryHelper.TryGetImageCrop(
                cutout.Geometry,
                sourceBitmap.Width,
                sourceBitmap.Height,
                padding: Math.Max(0, cutout.Export?.Padding ?? 0),
                out var crop))
        {
            return false;
        }

        var right = (long)crop.X + crop.W;
        var bottom = (long)crop.Y + crop.H;
        if (right > int.MaxValue || bottom > int.MaxValue)
        {
            return false;
        }

        cropRect = new SKRectI(crop.X, crop.Y, (int)right, (int)bottom);
        return true;
    }

    private static SKColor? ResolveOutlineColor(string? outlineMode)
    {
        return outlineMode?.Trim().ToLowerInvariant() switch
        {
            "white" => SKColors.White,
            "black" => SKColors.Black,
            _ => null,
        };
    }
}
