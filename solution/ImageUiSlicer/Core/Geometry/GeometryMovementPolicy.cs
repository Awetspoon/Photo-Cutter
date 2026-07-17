using ImageUiSlicer.Models;

namespace ImageUiSlicer.Core.Geometry;

public static class GeometryMovementPolicy
{
    public static (float Dx, float Dy) Clamp(
        IReadOnlyList<PointF> points,
        float requestedDx,
        float requestedDy,
        int imageWidth,
        int imageHeight)
    {
        if (!TryGetBounds(points, out var minX, out var minY, out var maxX, out var maxY))
        {
            return (0f, 0f);
        }

        var dx = requestedDx;
        var dy = requestedDy;

        if (minX + dx < 0f)
        {
            dx = -minX;
        }
        else if (maxX + dx > imageWidth)
        {
            dx = imageWidth - maxX;
        }

        if (minY + dy < 0f)
        {
            dy = -minY;
        }
        else if (maxY + dy > imageHeight)
        {
            dy = imageHeight - maxY;
        }

        return (dx, dy);
    }

    public static (int Dx, int Dy) ClampInteger(
        IReadOnlyList<PointF> points,
        int requestedDx,
        int requestedDy,
        int imageWidth,
        int imageHeight)
    {
        if (!TryGetBounds(points, out var minX, out var minY, out var maxX, out var maxY))
        {
            return (0, 0);
        }

        var dx = requestedDx;
        var dy = requestedDy;

        if (minX + dx < 0f)
        {
            dx = (int)Math.Ceiling(-minX);
        }
        else if (maxX + dx > imageWidth)
        {
            dx = (int)Math.Floor(imageWidth - maxX);
        }

        if (minY + dy < 0f)
        {
            dy = (int)Math.Ceiling(-minY);
        }
        else if (maxY + dy > imageHeight)
        {
            dy = (int)Math.Floor(imageHeight - maxY);
        }

        return (dx, dy);
    }

    private static bool TryGetBounds(
        IReadOnlyList<PointF> points,
        out float minX,
        out float minY,
        out float maxX,
        out float maxY)
    {
        minX = minY = maxX = maxY = 0f;
        if (points.Count == 0)
        {
            return false;
        }

        minX = maxX = points[0].X;
        minY = maxY = points[0].Y;
        for (var index = 1; index < points.Count; index++)
        {
            var point = points[index];
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
        }

        return true;
    }
}
