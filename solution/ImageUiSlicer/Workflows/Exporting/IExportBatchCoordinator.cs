using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Workflows.Exporting;

public interface IExportBatchCoordinator
{
    ExportBatchResult Export(
        SKBitmap sourceBitmap,
        IReadOnlyList<CutoutModel> orderedCutouts,
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        string exportFolder,
        string namingMode,
        string prefix);

    Task<ExportBatchResult> ExportAsync(
        SKBitmap sourceBitmap,
        IReadOnlyList<CutoutModel> orderedCutouts,
        IReadOnlyCollection<CutoutModel>? selectedCutouts,
        string exportFolder,
        string namingMode,
        string prefix,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken);
}
