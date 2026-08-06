using System.Windows.Media.Imaging;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Presentation.Preview;

public interface ICutoutPreviewFactory
{
    BitmapSource? BuildPreviewImage(SKBitmap sourceBitmap, CutoutModel cutout);

    BitmapSource? BuildInspectorPreview(
        SKBitmap sourceBitmap,
        CutoutModel cutout,
        bool splitPreview,
        double splitRatio);

    IReadOnlyList<CutoutPreviewItem> BuildItems(
        SKBitmap sourceBitmap,
        IEnumerable<CutoutModel> cutouts);
}
