namespace ImageUiSlicer.Services;

public static class ExportOptionsPolicy
{
    public const int DefaultTargetPixelSize = 256;
    public const int MaxPadding = 4096;
    public const int MaxFilePrefixLength = 120;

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

    public static int NormalizePadding(int padding)
    {
        return Math.Clamp(padding, 0, MaxPadding);
    }

    public static string NormalizeNamingMode(string? namingMode)
    {
        return string.Equals(namingMode?.Trim(), "cutoutNames", StringComparison.OrdinalIgnoreCase)
            ? "cutoutNames"
            : "autoNumbered";
    }

    public static string NormalizeFilePrefix(string? prefix)
    {
        var normalized = prefix ?? string.Empty;
        return normalized.Length <= MaxFilePrefixLength
            ? normalized
            : normalized[..MaxFilePrefixLength];
    }
}
