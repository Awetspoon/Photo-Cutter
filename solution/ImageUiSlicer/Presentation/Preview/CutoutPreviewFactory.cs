using System.IO;
using System.Windows.Media.Imaging;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using SkiaSharp;

namespace ImageUiSlicer.Presentation.Preview;

public sealed class CutoutPreviewFactory : ICutoutPreviewFactory
{
    private const int ThumbnailLongestEdge = 128;

    private readonly CutoutRenderService _cutoutRenderService = new();

    public BitmapSource? BuildPreviewImage(SKBitmap sourceBitmap, CutoutModel cutout)
    {
        if (!GeometryHelper.IntersectsImage(cutout.Geometry, sourceBitmap.Width, sourceBitmap.Height))
        {
            return null;
        }

        try
        {
            var previewCutout = cutout.DeepClone();
            previewCutout.Export.Scale = 1;
            previewCutout.Export.Padding = ExportOptionsPolicy.NormalizePadding(previewCutout.Export.Padding);
            if (!GeometryHelper.TryGetImageCrop(
                    previewCutout.Geometry,
                    sourceBitmap.Width,
                    sourceBitmap.Height,
                    previewCutout.Export.Padding,
                    out var crop))
            {
                return null;
            }

            previewCutout.Export.TargetPixelSize = Math.Min(
                ThumbnailLongestEdge,
                Math.Max(crop.W, crop.H));
            using var rendered = _cutoutRenderService.RenderCutoutBitmap(sourceBitmap, previewCutout);
            return ToBitmapSource(rendered);
        }
        catch (Exception ex) when (IsRecoverablePreviewFailure(ex))
        {
            return null;
        }
    }

    public BitmapSource? BuildInspectorPreview(SKBitmap sourceBitmap, CutoutModel cutout, bool splitPreview, double splitRatio)
    {
        try
        {
            using var preview = _cutoutRenderService.RenderInspectorPreviewBitmap(sourceBitmap, cutout, splitPreview, splitRatio);
            if (preview is null)
            {
                return null;
            }

            return ToBitmapSource(preview);
        }
        catch (Exception ex) when (IsRecoverablePreviewFailure(ex))
        {
            return null;
        }
    }

    public IReadOnlyList<CutoutPreviewItem> BuildItems(SKBitmap sourceBitmap, IEnumerable<CutoutModel> cutouts)
    {
        var items = new List<CutoutPreviewItem>();
        foreach (var cutout in cutouts)
        {
            var preview = cutout.PreviewImage ?? BuildPreviewImage(sourceBitmap, cutout);
            if (preview is null)
            {
                continue;
            }

            items.Add(new CutoutPreviewItem
            {
                Name = string.IsNullOrWhiteSpace(cutout.Name) ? "Cutout" : cutout.Name,
                SizeLabel = cutout.SizeLabel,
                Mode = cutout.Geometry.DisplayMode,
                ConfidenceLabel = cutout.ConfidenceLabel,
                HasAutoConfidence = cutout.HasAutoConfidence,
                PreviewImage = preview,
            });
        }

        return items;
    }

    private static BitmapSource ToBitmapSource(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream(data.ToArray());

        var preview = new BitmapImage();
        preview.BeginInit();
        preview.CacheOption = BitmapCacheOption.OnLoad;
        preview.StreamSource = stream;
        preview.EndInit();
        preview.Freeze();
        return preview;
    }

    private static bool IsRecoverablePreviewFailure(Exception exception)
    {
        return exception is InvalidOperationException or ArgumentException or OverflowException;
    }
}
