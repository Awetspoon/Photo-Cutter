using System.IO;
using ImageUiSlicer.Workflows.Exporting;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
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
}
