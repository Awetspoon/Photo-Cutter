using ImageUiSlicer.Workflows.Exporting;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private readonly IExportBatchCoordinator _exportBatchCoordinator;

    public AsyncRelayCommand ExportAllCommand { get; }

    public AsyncRelayCommand ExportSelectedCommand { get; }

    private async Task ExportCutoutsAsync(
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        CancellationToken cancellationToken)
    {
        if (SourceBitmap is null)
        {
            return;
        }

        if (!TryBeginOperation("Preparing PNG export…", cancellationToken, out var operationToken))
        {
            return;
        }

        var orderedCutouts = Project.Cutouts.Select(cutout => cutout.DeepClone()).ToList();
        var selectedIds = selectedCutouts?.Select(cutout => cutout.Id).ToHashSet(StringComparer.Ordinal);
        var selectedClones = selectedIds is null
            ? null
            : orderedCutouts.Where(cutout => selectedIds.Contains(cutout.Id)).ToList();
        var sourceBitmap = SourceBitmap;
        var progress = new Progress<ExportProgress>(value => UpdateOperationStatus(value.Message));

        try
        {
            var result = await _exportBatchCoordinator.ExportAsync(
                sourceBitmap,
                orderedCutouts,
                selectedClones,
                ExportFolder,
                ExportNamingMode,
                ExportPrefix,
                progress,
                operationToken);
            StatusText = result.Summary;
        }
        catch (OperationCanceledException)
        {
            StatusText = "Export cancelled. Any PNG files already completed were kept.";
        }
        catch (Exception ex)
        {
            StatusText = $"Export failed: {ex.Message}";
        }
        finally
        {
            CompleteOperation();
        }
    }
}
