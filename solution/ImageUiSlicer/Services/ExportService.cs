using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Services;

public sealed class ExportService
{
    private readonly CutoutRenderService _cutoutRenderService = new();

    public string ExportCutout(SKBitmap sourceBitmap, CutoutModel cutout, string baseFolder, string fileNoExt)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(cutout);

        if (string.IsNullOrWhiteSpace(baseFolder))
        {
            throw new ArgumentException("Choose an export folder first.", nameof(baseFolder));
        }

        // Render and encode before touching the destination. Invalid or
        // off-image geometry therefore cannot leave an empty output file.
        using var rendered = _cutoutRenderService.RenderCutoutBitmap(sourceBitmap, cutout);
        using var image = SKImage.FromBitmap(rendered);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        if (data is null)
        {
            throw new InvalidOperationException("The cut-out could not be encoded as a PNG.");
        }

        var fullBaseFolder = Path.GetFullPath(baseFolder);
        Directory.CreateDirectory(fullBaseFolder);

        var temporaryPath = Path.Combine(fullBaseFolder, $".photo-cutter-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       bufferSize: 81920,
                       FileOptions.WriteThrough))
            {
                data.SaveTo(stream);
                stream.Flush(flushToDisk: true);
            }

            // Move the complete temporary file into place. If another process
            // takes the same friendly name between checks, choose the next name.
            for (var attempt = 0; attempt < 100; attempt++)
            {
                var outputPath = GetUniqueOutputPath(fullBaseFolder, fileNoExt);
                try
                {
                    File.Move(temporaryPath, outputPath);
                    return outputPath;
                }
                catch (IOException) when (File.Exists(outputPath))
                {
                    // A competing export won the name; retry without rewriting.
                }
            }

            throw new IOException("Unable to reserve a unique export filename.");
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static string GetUniqueOutputPath(string baseFolder, string fileNoExt)
    {
        var sanitized = SanitizeFileStem(fileNoExt);
        var candidate = Path.Combine(baseFolder, sanitized + ".png");
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        for (var index = 1; index < 10000; index++)
        {
            candidate = Path.Combine(baseFolder, $"{sanitized}_{index:00}.png");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException("Unable to find a unique export filename.");
    }

    public static string SanitizeFileStem(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "cutout";
        }

        var invalidCharacters = Path.GetInvalidFileNameChars().ToHashSet();
        var sanitized = new string(value.Trim()
            .Select(character => invalidCharacters.Contains(character) || char.IsControl(character) ? '_' : character)
            .ToArray());

        sanitized = sanitized.Trim(' ', '.');
        while (sanitized.Contains("__", StringComparison.Ordinal))
        {
            sanitized = sanitized.Replace("__", "_", StringComparison.Ordinal);
        }

        // Windows reserves these stems even when an extension is present.
        var reservedStem = sanitized.Split('.')[0];
        var isReserved = reservedStem.Equals("CON", StringComparison.OrdinalIgnoreCase) ||
                         reservedStem.Equals("PRN", StringComparison.OrdinalIgnoreCase) ||
                         reservedStem.Equals("AUX", StringComparison.OrdinalIgnoreCase) ||
                         reservedStem.Equals("NUL", StringComparison.OrdinalIgnoreCase) ||
                         (reservedStem.Length == 4 &&
                          (reservedStem.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || reservedStem.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) &&
                          reservedStem[3] is >= '1' and <= '9');

        if (isReserved)
        {
            sanitized = "_" + sanitized;
        }

        return string.IsNullOrWhiteSpace(sanitized) ? "cutout" : sanitized[..Math.Min(sanitized.Length, 120)];
    }
}
