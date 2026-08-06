using SkiaSharp;

namespace ImageUiSlicer.Services;

public readonly record struct SourceImageFingerprint(long FileSizeBytes, string ContentSha256);

public sealed class ImageService : Contracts.IImageService
{
    public bool IsSupportedImage(string path) =>
        Core.Images.ImageFormatCatalog.SupportsFile(path);

    public SKBitmap LoadBitmap(string path)
    {
        using var stream = File.OpenRead(path);
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0)
        {
            throw new InvalidOperationException($"Unable to read image information from '{path}'.");
        }

        const int maximumDimension = 32_768;
        const long maximumDecodedPixels = 64_000_000;
        var pixelCount = (long)codec.Info.Width * codec.Info.Height;
        if (codec.Info.Width > maximumDimension ||
            codec.Info.Height > maximumDimension ||
            pixelCount > maximumDecodedPixels)
        {
            throw new InvalidOperationException(
                $"This image is {codec.Info.Width} × {codec.Info.Height} pixels ({pixelCount / 1_000_000d:0.#} MP). " +
                "Photo Cutter supports images up to 64 MP and 32,768 pixels on either side to avoid exhausting the computer's memory.");
        }

        var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
        {
            throw new InvalidOperationException($"Unable to decode image '{path}'.");
        }

        return ApplyEncodedOrientation(bitmap, codec.EncodedOrigin);
    }

    public SourceImageFingerprint ReadFingerprint(string path)
    {
        using var stream = File.OpenRead(path);
        var fileSizeBytes = stream.Length;
        var hash = System.Security.Cryptography.SHA256.HashData(stream);
        return new SourceImageFingerprint(fileSizeBytes, Convert.ToHexString(hash).ToLowerInvariant());
    }

    private static SKBitmap ApplyEncodedOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return source;
        }

        var swapDimensions = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var outputWidth = swapDimensions ? source.Height : source.Width;
        var outputHeight = swapDimensions ? source.Width : source.Height;
        var oriented = new SKBitmap(outputWidth, outputHeight, source.ColorType, source.AlphaType, source.ColorSpace);
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => Matrix(-1, 0, source.Width, 0, 1, 0),
            SKEncodedOrigin.BottomRight => Matrix(-1, 0, source.Width, 0, -1, source.Height),
            SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, source.Height),
            SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => Matrix(0, -1, source.Height, 1, 0, 0),
            SKEncodedOrigin.RightBottom => Matrix(0, -1, source.Height, -1, 0, source.Width),
            SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, source.Width),
            _ => SKMatrix.CreateIdentity(),
        };

        using var canvas = new SKCanvas(oriented);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(matrix);
        canvas.DrawBitmap(source, 0, 0, paint);
        canvas.Flush();
        source.Dispose();
        return oriented;
    }

    private static SKMatrix Matrix(float scaleX, float skewX, float transX, float skewY, float scaleY, float transY)
    {
        return new SKMatrix
        {
            ScaleX = scaleX,
            SkewX = skewX,
            TransX = transX,
            SkewY = skewY,
            ScaleY = scaleY,
            TransY = transY,
            Persp2 = 1,
        };
    }
}
