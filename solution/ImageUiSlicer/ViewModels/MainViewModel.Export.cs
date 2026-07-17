using ImageUiSlicer.Workflows.Exporting;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private readonly ExportBatchCoordinator _exportBatchCoordinator = new();

    public RelayCommand ExportAllCommand { get; }

    public RelayCommand ExportSelectedCommand { get; }

    private void ExportAll()
    {
        ExportCutouts(selectedCutouts: null);
    }

    private void ExportSelected()
    {
        ExportCutouts(SelectedCutouts);
    }

    private void ExportCutouts(IReadOnlyCollection<CutoutModel>? selectedCutouts)
    {
        if (SourceBitmap is null)
        {
            return;
        }

        var result = _exportBatchCoordinator.Export(
            SourceBitmap,
            Project.Cutouts,
            selectedCutouts,
            ExportFolder,
            ExportNamingMode,
            ExportPrefix);
        StatusText = result.Summary;
    }
}
