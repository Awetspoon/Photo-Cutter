namespace ImageUiSlicer.Models;

public sealed class ProjectExportSettingsModel
{
    public string Preset { get; set; } = "custom";

    public string NamingMode { get; set; } = "autoNumbered";

    public string Prefix { get; set; } = string.Empty;
}
