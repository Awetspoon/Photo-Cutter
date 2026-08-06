using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using SkiaSharp;

namespace ImageUiSlicer.Workflows.Exporting;

public sealed class ExportBatchCoordinator : IExportBatchCoordinator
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
        return ExportCoreAsync(
                sourceBitmap,
                orderedCutouts,
                selectedCutouts,
                exportFolder,
                namingMode,
                prefix,
                progress: null,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }

    public Task<ExportBatchResult> ExportAsync(
        SKBitmap sourceBitmap,
        IReadOnlyList<CutoutModel> orderedCutouts,
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        string exportFolder,
        string namingMode,
        string prefix,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        return Task.Run(
            () => ExportCoreAsync(
                sourceBitmap,
                orderedCutouts,
                selectedCutouts,
                exportFolder,
                namingMode,
                prefix,
                progress,
                cancellationToken),
            cancellationToken);
    }

    private async Task<ExportBatchResult> ExportCoreAsync(
        SKBitmap sourceBitmap,
        IReadOnlyList<CutoutModel> orderedCutouts,
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        string exportFolder,
        string namingMode,
        string prefix,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(orderedCutouts);

        var selectedOnly = selectedCutouts is not null;
        var selected = selectedOnly
            ? selectedCutouts!.ToHashSet()
            : null;
        var failures = new List<string>();
        var exported = 0;
        var total = selected?.Count ?? orderedCutouts.Count;
        var completed = 0;

        for (var index = 0; index < orderedCutouts.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cutout = orderedCutouts[index];
            if (selected is not null && !selected.Contains(cutout))
            {
                continue;
            }

            completed++;
            progress?.Report(new ExportProgress(completed, total, cutout.Name));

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
                await _exportService.ExportCutoutAsync(
                        sourceBitmap,
                        cutout,
                        exportFolder,
                        BuildFileName(cutout, index + 1, namingMode, prefix),
                        cancellationToken)
                    .ConfigureAwait(false);
                exported++;
            }
            catch (OperationCanceledException)
            {
                throw;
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
