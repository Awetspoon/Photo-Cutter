using System.IO;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Services;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void FitViewNeverEnlargesSmallSourceImage()
    {
        var smallSourceScale = ViewportScalePolicy.ComputeFitScale(1200, 800, 320, 240);
        var largeSourceScale = ViewportScalePolicy.ComputeFitScale(1200, 800, 4000, 3000);

        Require(
            Math.Abs(smallSourceScale - 1f) < 0.0001f,
            "Fit view enlarged a source image above its native pixel size.");
        Require(
            largeSourceScale > 0f && largeSourceScale < 1f,
            "Fit view did not reduce a source image that exceeds the viewport.");
    }

    private static void ImageLoadingPreservesOriginalPixelDimensions()
    {
        var imagePath = Path.Combine(Path.GetTempPath(), $"photo-cutter-source-{Guid.NewGuid():N}.png");
        try
        {
            using (var source = new SKBitmap(2048, 1024, SKColorType.Bgra8888, SKAlphaType.Premul))
            {
                source.Erase(SKColors.CornflowerBlue);
                using var image = SKImage.FromBitmap(source);
                using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
                using var output = File.Create(imagePath);
                encoded.SaveTo(output);
            }

            using var loaded = new ImageService().LoadBitmap(imagePath);
            Require(
                loaded.Width == 2048 && loaded.Height == 1024,
                "The source image was resized while loading.");
            Require(
                loaded.GetPixel(2047, 1023) == SKColors.CornflowerBlue,
                "The source image's final pixel was not preserved.");
        }
        finally
        {
            if (File.Exists(imagePath))
            {
                File.Delete(imagePath);
            }
        }
    }
}
