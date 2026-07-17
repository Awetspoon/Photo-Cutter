using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    public bool TryPlaceSelectedSavedShapeAt(PointF targetCenter)
    {
        var savedShape = SelectedShapeLibraryOption?.SavedShape;
        if (savedShape is null)
        {
            return false;
        }

        if (SourceBitmap is null || !GeometryHelper.IsValidGeometry(savedShape.Geometry))
        {
            StatusText = $"Saved shape '{savedShape.Name}' could not be placed.";
            return true;
        }

        var geometry = savedShape.Geometry.DeepClone();
        var bounds = GeometryHelper.ComputeBBox(geometry.Points);
        if (bounds.W > SourceBitmap.Width || bounds.H > SourceBitmap.Height)
        {
            StatusText = $"'{savedShape.Name}' is {bounds.W} × {bounds.H} px and is larger than this image. The shape was not resized.";
            return true;
        }

        PlaceGeometryAsActiveSelection(geometry, savedShape.Name, targetCenter.X, targetCenter.Y);
        return true;
    }
}
