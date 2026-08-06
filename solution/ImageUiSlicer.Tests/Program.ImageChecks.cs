using System.IO;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Core.Images;
using ImageUiSlicer.Services;
using ImageUiSlicer.Views;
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

    private static void ViewportControlsShareOneZoomStep()
    {
        using var source = CreateSolidBitmap(100, 100, SKColors.Coral);
        using var renderTarget = new SKBitmap(300, 300, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(renderTarget);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("zoom-step.png", source.Copy());
        viewModel.SetCanvasView(1, 0, 0);
        var controller = new CanvasController();
        controller.Attach(viewModel);
        controller.Render(canvas, 300, 300);

        controller.ZoomIn();
        Require(Math.Abs(viewModel.CanvasScale - ViewportOptions.ZoomStep) < 0.0001, "The toolbar did not use the shared zoom step.");

        viewModel.SetCanvasView(1, 0, 0);
        controller.OnMouseWheel(new System.Windows.Point(150, 150), 120);
        Require(Math.Abs(viewModel.CanvasScale - ViewportOptions.ZoomStep) < 0.0001, "The mouse wheel did not use the shared zoom step.");

        viewModel.SetCanvasView(1, 0, 0);
        controller.HandleKey(System.Windows.Input.Key.Add);
        Require(Math.Abs(viewModel.CanvasScale - ViewportOptions.ZoomStep) < 0.0001, "The keyboard did not use the shared zoom step.");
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

    private static void SourceFingerprintsDistinguishSameSizeImages()
    {
        var firstPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-first-{Guid.NewGuid():N}.png");
        var secondPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-second-{Guid.NewGuid():N}.png");
        try
        {
            WriteSolidPng(firstPath, 16, 16, SKColors.Coral);
            WriteSolidPng(secondPath, 16, 16, SKColors.CornflowerBlue);

            var service = new ImageService();
            var first = service.ReadFingerprint(firstPath);
            var second = service.ReadFingerprint(secondPath);

            Require(first.ContentSha256.Length == 64, "The source fingerprint was not a complete SHA-256 value.");
            Require(
                !string.Equals(first.ContentSha256, second.ContentSha256, StringComparison.OrdinalIgnoreCase),
                "Different same-size images received the same source fingerprint.");
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
        }
    }

    private static void SupportedPictureFormatsComeFromOneCatalog()
    {
        foreach (var extension in new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" })
        {
            Require(ImageFormatCatalog.SupportsFile("picture" + extension), $"{extension} disappeared from the supported picture formats.");
            Require(ImageFormatCatalog.DialogPattern.Contains("*" + extension, StringComparison.OrdinalIgnoreCase), $"{extension} is accepted by the decoder but missing from the file picker.");
        }

        Require(!ImageFormatCatalog.SupportsFile("picture.heic"), "HEIC was advertised even though the decoder does not guarantee it.");
    }

    private static void BackgroundLoadedImageTransfersToEditor()
    {
        var imagePath = Path.Combine(Path.GetTempPath(), $"photo-cutter-thread-{Guid.NewGuid():N}.png");
        SKBitmap? loadedBitmap = null;
        try
        {
            WriteSolidPng(imagePath, 32, 24, SKColors.CornflowerBlue);
            var service = new ImageService();
            var loaded = Task.Run(() =>
                {
                    var fingerprint = service.ReadFingerprint(imagePath);
                    var bitmap = service.LoadBitmap(imagePath);
                    return (fingerprint, bitmap);
                })
                .GetAwaiter()
                .GetResult();
            loadedBitmap = loaded.bitmap;

            var viewModel = CreateViewModel();
            var window = new MainWindow(viewModel)
            {
                ShowActivated = false,
                ShowInTaskbar = false,
                Opacity = 0,
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                viewModel.ApplyImageProject(imagePath, loadedBitmap, loaded.fingerprint);
                loadedBitmap = null;
                window.UpdateLayout();

                Require(viewModel.HasImage, "The background-loaded bitmap was not accepted by the editor.");
                Require(viewModel.SourceBitmap?.Width == 32 && viewModel.SourceBitmap.Height == 24, "The transferred bitmap dimensions changed.");
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            loadedBitmap?.Dispose();
            if (File.Exists(imagePath))
            {
                File.Delete(imagePath);
            }
        }
    }

    private static void WriteSolidPng(string path, int width, int height, SKColor color)
    {
        using var bitmap = CreateSolidBitmap(width, height, color);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        using var output = File.Create(path);
        encoded.SaveTo(output);
    }
}
