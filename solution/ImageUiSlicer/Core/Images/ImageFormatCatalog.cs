namespace ImageUiSlicer.Core.Images;

public static class ImageFormatCatalog
{
    private static readonly HashSet<string> SupportedExtensions =
    [
        ".png",
        ".jpg",
        ".jpeg",
        ".bmp",
        ".gif",
        ".webp",
    ];

    public const string DialogPattern = "*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp";

    public const string FriendlyList = "PNG, JPG/JPEG, BMP, GIF and WEBP";

    public static bool SupportsFile(string? path)
    {
        return !string.IsNullOrWhiteSpace(path) &&
               SupportedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());
    }
}
