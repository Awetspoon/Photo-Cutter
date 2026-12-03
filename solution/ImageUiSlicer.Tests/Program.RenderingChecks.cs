using System.IO;
using ImageUiSlicer.Workflows.Exporting;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using ImageUiSlicer.Presentation.Preview;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void SmallCutoutPreviewsAreNotEnlarged()
    {
        using var source = CreateSolidBitmap(20, 20, SKColors.Coral);
        var cutout = CreateCutout(
            "Small",
            new PointF(1, 1),
            new PointF(2, 1),
            new PointF(2, 2),
            new PointF(1, 2));
        cutout.Export.TargetPixelSize = -1;

        var preview = new CutoutPreviewFactory().BuildPreviewImage(source, cutout);
        Require(preview is not null, "The small cut-out preview was not created.");
        Require(preview!.PixelWidth <= 2 && preview.PixelHeight <= 2, "A tiny cut-out was enlarged into a memory-heavy thumbnail.");
    }

    private static void InspectorPreviewIncludesExportPadding()
    {
        using var source = CreateSolidBitmap(20, 20, SKColors.Coral);
        var cutout = CreateCutout(
            "Padded",
            new PointF(5, 5),
            new PointF(15, 5),
            new PointF(15, 15),
            new PointF(5, 15));
        cutout.Export.Padding = 3;
        cutout.Export.TargetPixelSize = -1;

        using var exported = new CutoutRenderService().RenderCutoutBitmap(source, cutout);
        using var preview = new CutoutRenderService().RenderInspectorPreviewBitmap(
            source,
            cutout,
            splitPreview: false,
            splitRatio: 0.5);

        Require(preview is not null, "The padded inspector preview was not rendered.");
        Require(
            preview!.Width == exported.Width && preview.Height == exported.Height,
            "The inspector crop did not include the same padding as the exported cut-out.");
    }

    private static void InspectorOutlineMatchesPngExport()
    {
        using var source = CreateSolidBitmap(1600, 900, SKColors.Coral);
        var cutout = CreateCutout(
            "Outlined triangle", new PointF(100, 100), new PointF(1500, 100), new PointF(100, 800));
        cutout.Export.Padding = 8;
        cutout.Export.TargetPixelSize = -1;
        var renderer = new CutoutRenderService();

        foreach (var mode in new[] { "white", "black" })
        {
            cutout.Export.OutlineMode = mode;
            using var export = renderer.RenderCutoutBitmap(source, cutout);
            using var after = renderer.RenderInspectorPreviewBitmap(source, cutout, false, 0.5);
            using var split = renderer.RenderInspectorPreviewBitmap(source, cutout, true, 0.05);
            Require(after is not null && split is not null, $"{mode} outline preview did not render.");
            Require(export.GetPixel(400, 7).Alpha > 0, $"{mode} outline was not rendered by export.");
            Require(export.GetPixel(400, 5).Alpha == 0, "The reference PNG padding must be transparent.");
            for (var y = 3; y < 16; y++)
            {
                var expected = export.GetPixel(400, y);
                Require(after!.GetPixel(400, y) == expected, $"{mode} outline differs from export at y={y}.");
                Require(split!.GetPixel(400, y) == expected, $"{mode} split outline differs from export at y={y}.");
            }
        }
    }

    private static void EdgeCutoutPreservesTransparentPadding()
    {
        using var source = CreateSolidBitmap(20, 20, SKColors.Coral);
        var cutout = CreateCutout(
            "Edge padded",
            new PointF(0, 0),
            new PointF(10, 0),
            new PointF(10, 10),
            new PointF(0, 10));
        cutout.Export.Padding = 3;
        cutout.Export.TargetPixelSize = -1;

        using var exported = new CutoutRenderService().RenderCutoutBitmap(source, cutout);
        using var preview = new CutoutRenderService().RenderInspectorPreviewBitmap(
            source,
            cutout,
            splitPreview: false,
            splitRatio: 0.5);

        Require(exported.Width == 16 && exported.Height == 16, "Padding touching the image edge was removed from the export canvas.");
        Require(exported.GetPixel(0, 0).Alpha == 0, "The new edge padding was not transparent.");
        Require(exported.GetPixel(6, 6).Alpha > 0, "The source pixels moved out of the padded export canvas.");
        Require(preview is not null && preview.Width == 16 && preview.Height == 16, "The inspector preview disagrees with edge export padding.");
    }

    private static void EveryBuiltInShapeCreatesValidGeometry()
    {
        foreach (var definition in ShapePresetCatalog.BuiltIns)
        {
            var geometry = ShapeGeometryFactory.Create(
                definition.Preset,
                new PointF(100, 100),
                new PointF(145, 135),
                useUniformRadius: false,
                imageWidth: 200,
                imageHeight: 200);

            Require(
                GeometryHelper.IsValidGeometry(geometry),
                $"{definition.Label} did not create valid closed geometry.");
            Require(
                GeometryHelper.IntersectsImage(geometry, 200, 200),
                $"{definition.Label} did not remain inside the source image.");
            Require(
                string.Equals(geometry.Mode, definition.GeometryMode, StringComparison.Ordinal),
                $"{definition.Label} did not retain its registered geometry mode.");
        }
    }

    private static void PngExportUsesSafeUniqueFilenames()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"photo-cutter-export-{Guid.NewGuid():N}");
        try
        {
            using var source = CreateSolidBitmap(20, 20, SKColors.Coral);
            var cutout = CreateCutout(
                "Export",
                new PointF(2, 2),
                new PointF(18, 2),
                new PointF(18, 18),
                new PointF(2, 18));
            var service = new ExportService();

            var first = service.ExportCutout(source, cutout, folder, "CON");
            var second = service.ExportCutout(source, cutout, folder, "CON");

            Require(File.Exists(first) && File.Exists(second), "The PNG files were not written.");
            Require(!string.Equals(first, second, StringComparison.OrdinalIgnoreCase), "An existing PNG was overwritten.");
            Require(Path.GetFileName(first).StartsWith("_CON", StringComparison.OrdinalIgnoreCase), "A reserved Windows filename was not repaired.");
            using var decoded = SKBitmap.Decode(first);
            Require(decoded is not null && decoded.Width == 16 && decoded.Height == 16, "The exported file was not a readable, correctly sized PNG.");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private static void BatchExportPreservesOrderAndSkipsInvalidItems()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"photo-cutter-batch-{Guid.NewGuid():N}");
        try
        {
            using var source = CreateSolidBitmap(40, 40, SKColors.Coral);
            var first = CreateCutout(
                "First",
                new PointF(1, 1),
                new PointF(10, 1),
                new PointF(10, 10),
                new PointF(1, 10));
            var invalid = CreateCutout(
                "Outside",
                new PointF(100, 100),
                new PointF(110, 100),
                new PointF(110, 110),
                new PointF(100, 110));
            var third = CreateCutout(
                "Third",
                new PointF(20, 20),
                new PointF(30, 20),
                new PointF(30, 30),
                new PointF(20, 30));
            var ordered = new[] { first, invalid, third };
            var coordinator = new ExportBatchCoordinator();

            var selectedResult = coordinator.Export(
                source,
                ordered,
                new[] { third },
                folder,
                "autoNumbered",
                string.Empty);
            Require(selectedResult.ExportedCount == 1 && selectedResult.Failures.Count == 0, "Selected export did not process exactly one valid item.");
            Require(File.Exists(Path.Combine(folder, "003.png")), "Selected export lost the cut-out's project-order number.");

            var allResult = coordinator.Export(
                source,
                ordered,
                selectedCutouts: null,
                folder,
                "autoNumbered",
                "all_");
            Require(allResult.ExportedCount == 2, "Batch export did not continue past an invalid item.");
            Require(allResult.Failures.Count == 1, "The invalid item was not reported exactly once.");
            Require(File.Exists(Path.Combine(folder, "all_001.png")), "The first ordered cut-out was not exported.");
            Require(File.Exists(Path.Combine(folder, "all_003.png")), "The third ordered cut-out lost its project-order number.");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private static void BackgroundExportSupportsProgressAndCancellation()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"photo-cutter-async-{Guid.NewGuid():N}");
        try
        {
            using var source = CreateSolidBitmap(40, 40, SKColors.Coral);
            var cutout = CreateCutout(
                "Async",
                new PointF(1, 1),
                new PointF(20, 1),
                new PointF(20, 20),
                new PointF(1, 20));
            var progressValues = new List<ImageUiSlicer.Workflows.Exporting.ExportProgress>();
            var progress = new InlineProgress<ImageUiSlicer.Workflows.Exporting.ExportProgress>(progressValues.Add);
            var coordinator = new ExportBatchCoordinator();

            var result = coordinator.ExportAsync(
                    source,
                    new[] { cutout },
                    selectedCutouts: null,
                    folder,
                    "autoNumbered",
                    string.Empty,
                    progress,
                    CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            Require(result.ExportedCount == 1, "The background export did not finish its cut-out.");
            Require(progressValues.Count == 1 && progressValues[0].Completed == 1, "Background export progress was not reported.");

            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var wasCancelled = false;
            try
            {
                coordinator.ExportAsync(
                        source,
                        new[] { cutout },
                        selectedCutouts: null,
                        folder,
                        "autoNumbered",
                        "cancelled_",
                        progress: null,
                        cancellation.Token)
                    .GetAwaiter()
                    .GetResult();
            }
            catch (OperationCanceledException)
            {
                wasCancelled = true;
            }

            Require(wasCancelled, "A cancelled background export continued running.");
            Require(!File.Exists(Path.Combine(folder, "cancelled_001.png")), "A pre-cancelled export wrote a PNG.");

            using var largeSource = CreateNoiseBitmap(2048, 2048);
            var largeCutout = CreateCutout(
                "Writing",
                new PointF(0, 0),
                new PointF(largeSource.Width, 0),
                new PointF(largeSource.Width, largeSource.Height),
                new PointF(0, largeSource.Height));
            using var writeCancellation = new CancellationTokenSource();
            using var temporaryFileSeen = new ManualResetEventSlim();
            using var watcher = new FileSystemWatcher(folder, "*.tmp")
            {
                NotifyFilter = NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            watcher.Created += (_, args) =>
            {
                if (string.IsNullOrEmpty(args.Name) ||
                    !args.Name.StartsWith(".photo-cutter-", StringComparison.Ordinal))
                {
                    return;
                }

                temporaryFileSeen.Set();
                writeCancellation.Cancel();
            };

            var writeWasCancelled = false;
            try
            {
                coordinator.ExportAsync(
                        largeSource,
                        new[] { largeCutout },
                        selectedCutouts: null,
                        folder,
                        "autoNumbered",
                        "writing_",
                        progress: null,
                        writeCancellation.Token)
                    .GetAwaiter()
                    .GetResult();
            }
            catch (OperationCanceledException)
            {
                writeWasCancelled = true;
            }

            Require(temporaryFileSeen.IsSet, "The mid-export check never reached the PNG-writing stage.");
            Require(writeWasCancelled, "Cancellation during PNG writing did not stop the export.");
            Require(!File.Exists(Path.Combine(folder, "writing_001.png")), "A cancelled in-progress PNG was published.");
            Require(
                !Directory.EnumerateFiles(folder, ".photo-cutter-*.tmp").Any(),
                "Cancellation left a temporary PNG file behind.");
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    private static SKBitmap CreateNoiseBitmap(int width, int height)
    {
        var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var pixels = new SKColor[checked(width * height)];
        uint state = 0x6D2B79F5;
        for (var index = 0; index < pixels.Length; index++)
        {
            state = (state * 1664525) + 1013904223;
            pixels[index] = new SKColor(
                (byte)(state >> 24),
                (byte)(state >> 16),
                (byte)(state >> 8),
                255);
        }

        bitmap.Pixels = pixels;
        return bitmap;
    }
}
