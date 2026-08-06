using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Core.Geometry;

public static class GeometryHelper
{
    public static bool IsValidGeometry(PathGeometryModel? geometry)
    {
        if (geometry?.Points is null || geometry.Points.Count < 3 || !geometry.Closed)
        {
            return false;
        }

        if (geometry.Points.Any(point => !float.IsFinite(point.X) || !float.IsFinite(point.Y)))
        {
            return false;
        }

        // Shoelace area rejects collinear/zero-area paths that Skia cannot cut out.
        double twiceArea = 0;
        for (var index = 0; index < geometry.Points.Count; index++)
        {
            var current = geometry.Points[index];
            var next = geometry.Points[(index + 1) % geometry.Points.Count];
            twiceArea += ((double)current.X * next.Y) - ((double)next.X * current.Y);
        }

        return Math.Abs(twiceArea) >= 1.0;
    }

    public static BBox ComputeBBox(IReadOnlyList<PointF> points)
    {
        var finitePoints = points
            .Where(point => float.IsFinite(point.X) && float.IsFinite(point.Y))
            .ToList();
        if (finitePoints.Count == 0)
        {
            return new BBox(0, 0, 0, 0);
        }

        var minX = finitePoints.Min(point => point.X);
        var minY = finitePoints.Min(point => point.Y);
        var maxX = finitePoints.Max(point => point.X);
        var maxY = finitePoints.Max(point => point.Y);

        var left = SaturatingInt(Math.Floor(minX));
        var top = SaturatingInt(Math.Floor(minY));
        var right = SaturatingInt(Math.Ceiling(maxX));
        var bottom = SaturatingInt(Math.Ceiling(maxY));
        var width = Math.Clamp((long)right - left, 1L, int.MaxValue);
        var height = Math.Clamp((long)bottom - top, 1L, int.MaxValue);

        return new BBox(left, top, (int)width, (int)height);
    }

    public static bool IntersectsImage(PathGeometryModel? geometry, int imageWidth, int imageHeight)
    {
        if (!IsValidGeometry(geometry) || imageWidth <= 0 || imageHeight <= 0)
        {
            return false;
        }

        var points = geometry!.Points;
        var minX = points.Min(point => point.X);
        var minY = points.Min(point => point.Y);
        var maxX = points.Max(point => point.X);
        var maxY = points.Max(point => point.Y);

        // Image-space coordinates describe pixel edges, so the valid continuous
        // area is [0, width] x [0, height]. Touching an edge without covering
        // any area is not an exportable intersection.
        if (maxX <= 0f || maxY <= 0f || minX >= imageWidth || minY >= imageHeight)
        {
            return false;
        }

        using var geometryPath = BuildPath(geometry);
        using var imagePath = new SKPath();
        using var intersectionPath = new SKPath();
        imagePath.AddRect(new SKRect(0f, 0f, imageWidth, imageHeight));

        if (!geometryPath.Op(imagePath, SKPathOp.Intersect, intersectionPath) || intersectionPath.IsEmpty)
        {
            return false;
        }

        var bounds = intersectionPath.Bounds;
        return float.IsFinite(bounds.Width) &&
               float.IsFinite(bounds.Height) &&
               bounds.Width > 0f &&
               bounds.Height > 0f;
    }

    public static bool TryGetImageCrop(
        PathGeometryModel? geometry,
        int imageWidth,
        int imageHeight,
        int padding,
        out BBox crop)
    {
        crop = new BBox(0, 0, 0, 0);
        if (!IntersectsImage(geometry, imageWidth, imageHeight))
        {
            return false;
        }

        padding = Math.Max(0, padding);
        var points = geometry!.Points;
        var minX = points.Min(point => (double)point.X);
        var minY = points.Min(point => (double)point.Y);
        var maxX = points.Max(point => (double)point.X);
        var maxY = points.Max(point => (double)point.Y);

        // The visible geometry is bounded by the source image, but requested
        // padding belongs to the output canvas. Allowing the padded crop to
        // extend beyond the source preserves a transparent border even when a
        // cut-out touches an image edge.
        var visibleMinX = Math.Clamp(minX, 0d, imageWidth);
        var visibleMinY = Math.Clamp(minY, 0d, imageHeight);
        var visibleMaxX = Math.Clamp(maxX, 0d, imageWidth);
        var visibleMaxY = Math.Clamp(maxY, 0d, imageHeight);
        var left = SaturatingInt(Math.Floor(visibleMinX - padding));
        var top = SaturatingInt(Math.Floor(visibleMinY - padding));
        var right = SaturatingInt(Math.Ceiling(visibleMaxX + padding));
        var bottom = SaturatingInt(Math.Ceiling(visibleMaxY + padding));

        var width = (long)right - left;
        var height = (long)bottom - top;
        if (width <= 0 || height <= 0 || width > int.MaxValue || height > int.MaxValue)
        {
            return false;
        }

        crop = new BBox(left, top, (int)width, (int)height);
        return true;
    }

    public static SKPath BuildPath(PathGeometryModel geometry)
    {
        var path = new SKPath();
        if (geometry.Points.Count == 0)
        {
            return path;
        }

        path.MoveTo(geometry.Points[0].X, geometry.Points[0].Y);
        for (var index = 1; index < geometry.Points.Count; index++)
        {
            path.LineTo(geometry.Points[index].X, geometry.Points[index].Y);
        }

        if (geometry.Closed)
        {
            path.Close();
        }

        return path;
    }

    public static PathGeometryModel Translate(PathGeometryModel geometry, float dx, float dy)
    {
        return new PathGeometryModel
        {
            Type = geometry.Type,
            Mode = geometry.Mode,
            Closed = geometry.Closed,
            Points = geometry.Points.Select(point => new PointF(point.X + dx, point.Y + dy)).ToList(),
        };
    }

    private static int SaturatingInt(double value)
    {
        if (value <= int.MinValue)
        {
            return int.MinValue;
        }

        if (value >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return (int)value;
    }
}
