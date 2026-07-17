namespace ImageUiSlicer.Services;

public static class ExportOptionsPolicy
{
    public const int DefaultTargetPixelSize = 256;

    public static int NormalizeTargetPixelSize(int targetPixelSize)
    {
        return targetPixelSize is > 0 or -1
            ? targetPixelSize
            : DefaultTargetPixelSize;
    }

    public static string NormalizeOutlineMode(string? outlineMode)
    {
        return outlineMode?.Trim().ToLowerInvariant() switch
        {
            "white" => "white",
            "black" => "black",
            _ => "none",
        };
    }
}
