using ImageUiSlicer.Infrastructure;

namespace ImageUiSlicer.Models;

public sealed class SourceImageModel : ObservableObject
{
    private string _path = string.Empty;
    private int _pixelWidth;
    private int _pixelHeight;
    private long _fileSizeBytes;
    private string _contentSha256 = string.Empty;

    public string Path
    {
        get => _path;
        set => SetProperty(ref _path, value);
    }

    public int PixelWidth
    {
        get => _pixelWidth;
        set => SetProperty(ref _pixelWidth, value);
    }

    public int PixelHeight
    {
        get => _pixelHeight;
        set => SetProperty(ref _pixelHeight, value);
    }

    public long FileSizeBytes
    {
        get => _fileSizeBytes;
        set => SetProperty(ref _fileSizeBytes, value);
    }

    public string ContentSha256
    {
        get => _contentSha256;
        set => SetProperty(ref _contentSha256, value);
    }
}
