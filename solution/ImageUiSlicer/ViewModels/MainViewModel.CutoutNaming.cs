using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private string _selectedCutoutNameDraft = string.Empty;

    public RelayCommand RenameSelectedCutoutCommand { get; private set; } = null!;

    public bool HasSingleSelectedCutout => SelectedCutouts.Count == 1;

    public string SelectedCutoutNameDraft
    {
        get => _selectedCutoutNameDraft;
        set
        {
            if (SetProperty(ref _selectedCutoutNameDraft, value))
            {
                RenameSelectedCutoutCommand?.RaiseCanExecuteChanged();
            }
        }
    }

    private void InitializeCutoutNaming()
    {
        RenameSelectedCutoutCommand = new RelayCommand(
            RenameSelectedCutout,
            CanRenameSelectedCutout);
        SyncSelectedCutoutNameDraft();
    }

    private void RefreshCutoutNamingCommands()
    {
        RenameSelectedCutoutCommand?.RaiseCanExecuteChanged();
    }

    private void SyncSelectedCutoutNameDraft()
    {
        SelectedCutoutNameDraft = HasSingleSelectedCutout
            ? PrimarySelectedCutout?.Name ?? string.Empty
            : string.Empty;
    }

    private bool CanRenameSelectedCutout()
    {
        return HasSingleSelectedCutout &&
               PrimarySelectedCutout is not null &&
               !string.IsNullOrWhiteSpace(SelectedCutoutNameDraft) &&
               !string.Equals(
                   SelectedCutoutNameDraft.Trim(),
                   PrimarySelectedCutout.Name,
                   StringComparison.Ordinal);
    }

    private void RenameSelectedCutout()
    {
        var cutout = PrimarySelectedCutout;
        if (!HasSingleSelectedCutout || cutout is null)
        {
            return;
        }

        var requestedName = SelectedCutoutNameDraft.Trim();
        if (requestedName.Length == 0)
        {
            SyncSelectedCutoutNameDraft();
            return;
        }

        var oldName = cutout.Name;
        var uniqueName = BuildUniqueCutoutName(requestedName, cutout);

        PushUndoSnapshot();
        cutout.Name = uniqueName;
        SelectedCutoutNameDraft = uniqueName;
        StatusText = string.Equals(uniqueName, requestedName, StringComparison.Ordinal)
            ? $"Renamed '{oldName}' to '{uniqueName}'."
            : $"Renamed '{oldName}' to '{uniqueName}' so every cut-out keeps a unique name.";
        RefreshCommands();
    }

    private string BuildUniqueCutoutName(string requestedName, CutoutModel? excludedCutout = null)
    {
        var baseName = requestedName.Trim();
        if (Project.Cutouts.All(cutout => ReferenceEquals(cutout, excludedCutout) ||
                                         !string.Equals(cutout.Name, baseName, StringComparison.OrdinalIgnoreCase)))
        {
            return baseName;
        }

        var index = 2;
        while (true)
        {
            var candidate = $"{baseName} {index:00}";
            if (Project.Cutouts.All(cutout => ReferenceEquals(cutout, excludedCutout) ||
                                             !string.Equals(cutout.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }

            index++;
        }
    }

    private string BuildNextCutoutName()
    {
        var index = Math.Max(1, Project.Cutouts.Count + 1);
        while (true)
        {
            var candidate = $"Cut-out {index:000}";
            if (Project.Cutouts.All(cutout =>
                    !string.Equals(cutout.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }

            index++;
        }
    }
}
