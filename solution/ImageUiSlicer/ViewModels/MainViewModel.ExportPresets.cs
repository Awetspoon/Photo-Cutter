using ImageUiSlicer.Models;
using ImageUiSlicer.Services;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private string _exportPreset = "custom";

    public IReadOnlyList<ExportPresetDefinition> ExportPresets => ExportPresetCatalog.All;

    public string ExportPreset
    {
        get => _exportPreset;
        set
        {
            var normalized = NormalizeExportPreset(value);
            var definition = ExportPresetCatalog.Get(normalized);
            var changed = !string.Equals(_exportPreset, normalized, StringComparison.Ordinal);
            var needsReapply = definition.AppliesDefaults &&
                               !ExportConfigurationMatches(definition, includeExistingCutouts: true);
            if (!changed && !needsReapply)
            {
                return;
            }

            if (HasImage)
            {
                PushUndoSnapshot();
            }

            if (changed)
            {
                _exportPreset = normalized;
                RaisePropertyChanged();
            }

            _settings.LastExportPreset = normalized;
            ApplyExportPreset(normalized, markDirty: false, applyToExistingCutouts: true);
            SyncProjectExportSettings();
            PersistSettings();
            if (HasImage)
            {
                MarkDirty(
                    definition.AppliesDefaults
                        ? $"Applied export preset: {definition.Label}."
                        : "Switched to custom export settings.",
                    touchProjectTimestamp: false);
            }
        }
    }

    private static string NormalizeExportPreset(string preset)
    {
        return ExportPresetCatalog.Get(preset).Key;
    }

    private void ApplyExportPreset(string preset, bool markDirty, bool applyToExistingCutouts)
    {
        var definition = ExportPresetCatalog.Get(preset);
        if (!definition.AppliesDefaults)
        {
            return;
        }

        var normalized = definition.Key;
        var defaults = definition.CreateOptions();

        var previousSuspendState = _suspendDirtyTracking;
        _suspendDirtyTracking = true;
        try
        {
            _exportNamingMode = definition.NamingMode;
            RaisePropertyChanged(nameof(ExportNamingMode));
            _settings.LastExportNamingMode = definition.NamingMode;

            _exportPrefix = definition.FilePrefix;
            RaisePropertyChanged(nameof(ExportPrefix));
            _settings.LastExportPrefix = definition.FilePrefix;
            SyncProjectExportSettings();

            Project.Defaults.Scale = defaults.Scale;
            Project.Defaults.TargetPixelSize = defaults.TargetPixelSize;
            Project.Defaults.Padding = defaults.Padding;
            Project.Defaults.OutlineMode = defaults.OutlineMode;

            if (applyToExistingCutouts)
            {
                foreach (var cutout in Project.Cutouts)
                {
                    cutout.Export.Scale = defaults.Scale;
                    cutout.Export.TargetPixelSize = defaults.TargetPixelSize;
                    cutout.Export.Padding = defaults.Padding;
                    cutout.Export.OutlineMode = defaults.OutlineMode;
                }
            }
        }
        finally
        {
            _suspendDirtyTracking = previousSuspendState;
        }

        PersistSettings();
        RaisePropertyChanged(nameof(ExportScaleChoice));
        RaisePropertyChanged(nameof(ExportOutlineMode));
        RefreshAllCutoutPreviews();
        RefreshSelectedCutoutInspectorPreview();

        if (markDirty)
        {
            MarkDirty($"Applied export preset: {normalized}.", touchProjectTimestamp: false);
        }
    }

    private void SetExportPresetToCustom()
    {
        if (string.Equals(_exportPreset, "custom", StringComparison.Ordinal))
        {
            return;
        }

        _exportPreset = "custom";
        _settings.LastExportPreset = _exportPreset;
        SyncProjectExportSettings();
        RaisePropertyChanged(nameof(ExportPreset));
    }

    private void ApplyProjectExportSettings()
    {
        Project.ExportSettings ??= new ProjectExportSettingsModel();
        _exportPreset = NormalizeExportPreset(Project.ExportSettings.Preset);
        _exportNamingMode = ExportOptionsPolicy.NormalizeNamingMode(Project.ExportSettings.NamingMode);
        _exportPrefix = ExportOptionsPolicy.NormalizeFilePrefix(Project.ExportSettings.Prefix);
        SyncProjectExportSettings();

        _settings.LastExportPreset = _exportPreset;
        _settings.LastExportNamingMode = _exportNamingMode;
        _settings.LastExportPrefix = _exportPrefix;

        RaisePropertyChanged(nameof(ExportPreset));
        RaisePropertyChanged(nameof(ExportNamingMode));
        RaisePropertyChanged(nameof(ExportPrefix));
    }

    private void SyncProjectExportSettings()
    {
        Project.ExportSettings ??= new ProjectExportSettingsModel();
        Project.ExportSettings.Preset = _exportPreset;
        Project.ExportSettings.NamingMode = _exportNamingMode;
        Project.ExportSettings.Prefix = _exportPrefix;
    }

    private void ReconcileExportPresetWithProjectDefaults()
    {
        var definition = ExportPresetCatalog.Get(_exportPreset);
        if (!definition.AppliesDefaults ||
            ExportConfigurationMatches(definition, includeExistingCutouts: false))
        {
            return;
        }

        SetExportPresetToCustom();
        PersistSettings();
    }

    private bool ExportConfigurationMatches(
        ExportPresetDefinition definition,
        bool includeExistingCutouts)
    {
        if (!definition.AppliesDefaults)
        {
            return true;
        }

        var expected = definition.CreateOptions();
        if (!ExportOptionsMatch(Project.Defaults, expected) ||
            !string.Equals(ExportNamingMode, definition.NamingMode, StringComparison.Ordinal) ||
            !string.Equals(ExportPrefix, definition.FilePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        return !includeExistingCutouts ||
               Project.Cutouts.All(cutout => ExportOptionsMatch(cutout.Export, expected));
    }

    private static bool ExportOptionsMatch(ExportOptionsModel actual, ExportOptionsModel expected)
    {
        return actual.Scale == expected.Scale &&
               actual.TargetPixelSize == expected.TargetPixelSize &&
               actual.Padding == expected.Padding &&
               string.Equals(actual.OutlineMode, expected.OutlineMode, StringComparison.OrdinalIgnoreCase);
    }
}
