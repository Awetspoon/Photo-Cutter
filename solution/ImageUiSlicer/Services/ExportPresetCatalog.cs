using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services;

public sealed record ExportPresetDefinition(
    string Key,
    string Label,
    int TargetPixelSize,
    int Padding,
    string FilePrefix,
    string NamingMode,
    bool AppliesDefaults)
{
    public ExportOptionsModel CreateOptions()
    {
        return new ExportOptionsModel
        {
            Scale = 1,
            TargetPixelSize = TargetPixelSize,
            Padding = Padding,
            OutlineMode = "none",
        };
    }
}

public static class ExportPresetCatalog
{
    private static readonly ExportPresetDefinition[] Definitions =
    [
        new("custom", "Custom", -1, 0, string.Empty, "cutoutNames", false),
        new("icons", "Icons", ExportOptionsPolicy.DefaultTargetPixelSize, 8, "icon_", "cutoutNames", true),
        new("sprites", "Sprites", 128, 2, "spr_", "autoNumbered", true),
        new("uiAssets", "UI Assets", ExportOptionsPolicy.DefaultTargetPixelSize, 12, "ui_", "cutoutNames", true),
    ];

    public static IReadOnlyList<ExportPresetDefinition> All => Definitions;

    public static ExportPresetDefinition Get(string? key)
    {
        var normalizedKey = key?.Trim();
        return Definitions.FirstOrDefault(definition =>
                   string.Equals(definition.Key, normalizedKey, StringComparison.Ordinal))
               ?? Definitions[0];
    }
}
