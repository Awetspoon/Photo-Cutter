using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using SkiaSharp;

namespace ImageUiSlicer.Workflows.Exporting;

public sealed record ExportBatchResult(
    int ExportedCount,
    IReadOnlyList<string> Failures,
    bool SelectedOnly)
{
    public string Summary
    {
        get
        {
            var scope = SelectedOnly ? " selected" : string.Empty;
            if (Failures.Count == 0)
            {
                return $"Exported {ExportedCount}{scope} cut-out(s).";
            }

            var shownFailures = string.Join("; ", Failures.Take(3));
            var remaining = Failures.Count - Math.Min(3, Failures.Count);
            var remainingLabel = remaining > 0 ? $"; and {remaining} more" : string.Empty;
            return $"Exported {ExportedCount}{scope} cut-out(s). Skipped {Failures.Count}: {shownFailures}{remainingLabel}.";
        }
    }
}

public sealed class ExportBatchCoordinator
{
    private readonly ExportService _exportService;

    public ExportBatchCoordinator()
        : this(new ExportService())
    {
    }

    public ExportBatchCoordinator(ExportService exportService)
    {
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
    }

    public ExportBatchResult Export(
        SKBitmap sourceBitmap,
        IReadOnlyList<CutoutModel> orderedCutouts,
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        string exportFolder,
        string namingMode,
        string prefix)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(orderedCutouts);

        var selectedOnly = selectedCutouts is not null;
        var selected = selectedOnly
            ? selectedCutouts!.ToHashSet()
            : null;
        var failures = new List<string>();
        var exported = 0;

        for (var index = 0; index < orderedCutouts.Count; index++)
        {
            var cutout = orderedCutouts[index];
            if (selected is not null && !selected.Contains(cutout))
            {
                continue;
            }

            if (!GeometryHelper.IntersectsImage(
                    cutout.Geometry,
                    sourceBitmap.Width,
                    sourceBitmap.Height))
            {
                failures.Add($"{cutout.Name}: outline is invalid or outside the image");
                continue;
            }

            try
            {
                _exportService.ExportCutout(
                    sourceBitmap,
                    cutout,
                    exportFolder,
                    BuildFileName(cutout, index + 1, namingMode, prefix));
                exported++;
            }
            catch (Exception ex)
            {
                failures.Add($"{cutout.Name}: {ex.Message}");
            }
        }

        return new ExportBatchResult(exported, failures, selectedOnly);
    }

    private static string BuildFileName(
        CutoutModel cutout,
        int index,
        string namingMode,
        string prefix)
    {
        var safePrefix = SanitizeForFileName(prefix);
        if (string.Equals(namingMode, "cutoutNames", StringComparison.Ordinal))
        {
            var name = SanitizeForFileName(cutout.Name);
            return safePrefix + (string.IsNullOrWhiteSpace(name) ? "cutout" : name);
        }

        var digits = Math.Max(3, index.ToString().Length);
        return safePrefix + index.ToString().PadLeft(digits, '0');
    }

    private static string SanitizeForFileName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return ExportService.SanitizeFileStem(value.Replace(' ', '_'));
    }
}
