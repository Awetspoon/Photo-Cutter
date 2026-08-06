using SkiaSharp;

namespace ImageUiSlicer.Services.Contracts;

public interface IImageService
{
    bool IsSupportedImage(string path);

    SKBitmap LoadBitmap(string path);

    SourceImageFingerprint ReadFingerprint(string path);
}
