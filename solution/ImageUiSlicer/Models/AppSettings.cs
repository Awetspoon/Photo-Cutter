namespace ImageUiSlicer.Models;

public sealed class AppSettings
{
    public string Version { get; set; } = "0.2";

    public string DefaultExportFolder { get; set; } = string.Empty;

    public string LastExportNamingMode { get; set; } = "autoNumbered";

    public string LastExportPrefix { get; set; } = string.Empty;

    public string LastExportPreset { get; set; } = "custom";

    public string LastOpenFolder { get; set; } = string.Empty;

    public string LastImageFolder { get; set; } = string.Empty;

    public double LastLeftPaneWidth { get; set; } = 220;

    public double LastRightPaneWidth { get; set; } = 240;

    public int PaneLayoutVersion { get; set; }

    public bool LastPreviewFocusMode { get; set; }

    public int LastPrecisionMagnifierZoom { get; set; } = 5;

    public string LastCutLineColor { get; set; } = "Orange";

    public bool LastLightMode { get; set; }

    public bool LastSmoothZoomPreview { get; set; } = true;

    public string LastFreehandResponse { get; set; } = nameof(FreehandResponse.Balanced);

    public string LastFreehandSmoothing { get; set; } = nameof(FreehandSmoothing.Medium);
}
