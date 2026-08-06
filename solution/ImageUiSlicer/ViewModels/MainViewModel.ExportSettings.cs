using ImageUiSlicer.Services;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private string _exportFolder = string.Empty;
    private string _exportNamingMode = "autoNumbered";
    private string _exportPrefix = string.Empty;

    public string ExportFolder
    {
        get => _exportFolder;
        set
        {
            if (!SetProperty(ref _exportFolder, value))
            {
                return;
            }

            _settings.DefaultExportFolder = value;
            PersistSettings();
            RaisePropertyChanged(nameof(CutOutsFolderHint));
            RefreshCommands();
        }
    }

    public string ExportNamingMode
    {
        get => _exportNamingMode;
        set
        {
            var normalized = ExportOptionsPolicy.NormalizeNamingMode(value);
            if (string.Equals(_exportNamingMode, normalized, StringComparison.Ordinal))
            {
                return;
            }

            if (HasImage)
            {
                PushUndoSnapshot();
            }

            _exportNamingMode = normalized;
            RaisePropertyChanged();
            SetExportPresetToCustom();
            SyncProjectExportSettings();
            _settings.LastExportNamingMode = normalized;
            PersistSettings();
            if (HasImage)
            {
                MarkDirty("Updated export file naming.", touchProjectTimestamp: false);
            }
        }
    }

    public string ExportPrefix
    {
        get => _exportPrefix;
        set
        {
            var normalized = ExportOptionsPolicy.NormalizeFilePrefix(value);
            if (string.Equals(_exportPrefix, normalized, StringComparison.Ordinal))
            {
                return;
            }

            if (HasImage)
            {
                PushUndoSnapshot();
            }

            _exportPrefix = normalized;
            RaisePropertyChanged();
            SetExportPresetToCustom();
            SyncProjectExportSettings();
            _settings.LastExportPrefix = normalized;
            PersistSettings();
            if (HasImage)
            {
                MarkDirty("Updated the export file prefix.", touchProjectTimestamp: false);
            }
        }
    }

    public string CutOutsFolderHint => string.IsNullOrWhiteSpace(ExportFolder)
        ? "Choose where exported PNG files should be saved."
        : $"Exports save directly to {ExportFolder}";

    public string ExportScaleChoice
    {
        get => NormalizeExportScaleChoice(Project.Defaults.TargetPixelSize);
        set => ApplyExportScaleChoice(value);
    }

    public string ExportOutlineMode
    {
        get => NormalizeOutlineMode(Project.Defaults.OutlineMode);
        set => ApplyExportOutlineMode(value);
    }

    private static string NormalizeExportScaleChoice(int targetPixelSize)
    {
        if (targetPixelSize < 0)
        {
            return "original";
        }

        var resolvedSize = targetPixelSize > 0
            ? targetPixelSize
            : ExportOptionsPolicy.DefaultTargetPixelSize;
        return $"{resolvedSize}px";
    }

    private static int ParseExportScaleChoice(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant();
        if (normalized == "original")
        {
            return -1;
        }

        if (!string.IsNullOrWhiteSpace(normalized) &&
            normalized.EndsWith("px", StringComparison.Ordinal) &&
            int.TryParse(normalized[..^2], out var pixelSize) &&
            pixelSize > 0)
        {
            return pixelSize;
        }

        return ExportOptionsPolicy.DefaultTargetPixelSize;
    }

    private static string DescribeExportScaleChoice(int targetPixelSize)
    {
        if (targetPixelSize < 0)
        {
            return "the original cut-out resolution";
        }

        var resolvedSize = targetPixelSize > 0
            ? targetPixelSize
            : ExportOptionsPolicy.DefaultTargetPixelSize;
        return $"{resolvedSize}px on the longest edge";
    }

    private static string NormalizeOutlineMode(string? value)
    {
        return ExportOptionsPolicy.NormalizeOutlineMode(value);
    }

    private void ApplyExportScaleChoice(string? value)
    {
        var targetPixelSize = ParseExportScaleChoice(value);
        if (Project.Defaults.TargetPixelSize == targetPixelSize)
        {
            RaisePropertyChanged(nameof(ExportScaleChoice));
            return;
        }

        if (HasImage)
        {
            PushUndoSnapshot();
        }

        var previousSuspendState = _suspendDirtyTracking;
        _suspendDirtyTracking = true;
        try
        {
            Project.Defaults.Scale = 1;
            Project.Defaults.TargetPixelSize = targetPixelSize;
            foreach (var cutout in Project.Cutouts)
            {
                cutout.Export.Scale = 1;
                cutout.Export.TargetPixelSize = targetPixelSize;
            }
        }
        finally
        {
            _suspendDirtyTracking = previousSuspendState;
        }

        SetExportPresetToCustom();
        PersistSettings();
        RaisePropertyChanged(nameof(ExportScaleChoice));
        RefreshAllCutoutPreviews();
        RefreshSelectedCutoutInspectorPreview();
        if (HasImage)
        {
            MarkDirty($"Set export size to {DescribeExportScaleChoice(targetPixelSize)}.", touchProjectTimestamp: false);
        }
    }

    private void ApplyExportOutlineMode(string? value)
    {
        var mode = NormalizeOutlineMode(value);
        if (string.Equals(Project.Defaults.OutlineMode, mode, StringComparison.OrdinalIgnoreCase))
        {
            RaisePropertyChanged(nameof(ExportOutlineMode));
            return;
        }

        if (HasImage)
        {
            PushUndoSnapshot();
        }

        var previousSuspendState = _suspendDirtyTracking;
        _suspendDirtyTracking = true;
        try
        {
            Project.Defaults.OutlineMode = mode;
            foreach (var cutout in Project.Cutouts)
            {
                cutout.Export.OutlineMode = mode;
            }
        }
        finally
        {
            _suspendDirtyTracking = previousSuspendState;
        }

        SetExportPresetToCustom();
        PersistSettings();
        RaisePropertyChanged(nameof(ExportOutlineMode));
        RefreshAllCutoutPreviews();
        RefreshSelectedCutoutInspectorPreview();
        if (HasImage)
        {
            var label = mode == "none" ? "none" : mode;
            MarkDirty($"Set cut-out edge line to {label}.", touchProjectTimestamp: false);
        }
    }
}
