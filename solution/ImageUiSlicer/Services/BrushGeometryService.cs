using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using SkiaSharp;

namespace ImageUiSlicer.Services;

public static class BrushGeometryService
{
    public static PathGeometryModel? Refine(
        PathGeometryModel sourceGeometry,
        PointF center,
        float radius,
        bool addMode,
        int imageWidth,
        int imageHeight)
    {
        if (!GeometryHelper.IsValidGeometry(sourceGeometry) ||
            !float.IsFinite(center.X) ||
            !float.IsFinite(center.Y) ||
            !float.IsFinite(radius) ||
            radius <= 0f ||
            imageWidth <= 0 ||
            imageHeight <= 0)
        {
            return null;
        }

        using var basePath = GeometryHelper.BuildPath(sourceGeometry);
        using var brushPath = new SKPath();
        brushPath.AddCircle(center.X, center.Y, radius);

        // Edge refinement only supports a single outer contour. Requiring the
        // brush to straddle the current edge prevents disconnected additions,
        // interior holes, and harmless clicks from resampling the whole shape.
        using var overlapPath = new SKPath();
        using var outsidePath = new SKPath();
        if (!basePath.Op(brushPath, SKPathOp.Intersect, overlapPath) ||
            overlapPath.IsEmpty ||
            !brushPath.Op(basePath, SKPathOp.Difference, outsidePath) ||
            outsidePath.IsEmpty)
        {
            return null;
        }

        using var resultPath = new SKPath();

        var pathOp = addMode ? SKPathOp.Union : SKPathOp.Difference;
        if (!basePath.Op(brushPath, pathOp, resultPath) || resultPath.IsEmpty)
        {
            return null;
        }

        var pointMinDistance = Math.Clamp(radius * 0.08f, 0.75f, 4f);
        var refinedPoints = ExtractLargestContourPoints(resultPath, pointMinDistance);
        if (refinedPoints.Count < 3)
        {
            return null;
        }

        var clampedPoints = refinedPoints
            .Select(point => new PointF(
                Math.Clamp(point.X, 0, imageWidth),
                Math.Clamp(point.Y, 0, imageHeight)))
            .ToList();

        if (clampedPoints.Count < 3)
        {
            return null;
        }

        var refinedGeometry = new PathGeometryModel
        {
            Type = "path",
            Mode = addMode ? "refine-add" : "refine-erase",
            Closed = true,
            Points = clampedPoints,
        };

        return GeometryHelper.IsValidGeometry(refinedGeometry) &&
               GeometryHelper.IntersectsImage(refinedGeometry, imageWidth, imageHeight)
            ? refinedGeometry
            : null;
    }

    private static List<PointF> ExtractLargestContourPoints(SKPath path, float minDistance)
    {
        var bestContour = new List<PointF>();
        var bestArea = 0f;

        using var measure = new SKPathMeasure(path, true);
        do
        {
            var length = measure.Length;
            if (length < 3f)
            {
                continue;
            }

            var sampleCount = Math.Clamp((int)Math.Ceiling(length / Math.Max(0.5f, minDistance)), 24, 2048);
            var points = new List<PointF>(sampleCount);
            for (var sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                var distance = (sampleIndex / (float)sampleCount) * length;
                if (measure.GetPosition(distance, out var position))
                {
                    points.Add(new PointF(position.X, position.Y));
                }
            }

            points = SimplifyPointsByDistance(points, minDistance);
            if (points.Count < 3)
            {
                continue;
            }

            var area = MathF.Abs(ComputePolygonArea(points));
            if (area > bestArea)
            {
                bestArea = area;
                bestContour = points;
            }
        }
        while (measure.NextContour());

        return bestContour;
    }

    private static List<PointF> SimplifyPointsByDistance(IReadOnlyList<PointF> points, float minDistance)
    {
        if (points.Count <= 3)
        {
            return points.ToList();
        }

        var minDistanceSq = minDistance * minDistance;
        var simplified = new List<PointF>(points.Count);
        foreach (var point in points)
        {
            if (simplified.Count == 0 || DistanceSquared(simplified[^1], point) >= minDistanceSq)
            {
                simplified.Add(point);
            }
        }

        if (simplified.Count >= 3 && DistanceSquared(simplified[0], simplified[^1]) < minDistanceSq)
        {
            simplified.RemoveAt(simplified.Count - 1);
        }

        return simplified;
    }

    private static float DistanceSquared(PointF a, PointF b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return (dx * dx) + (dy * dy);
    }

    private static float ComputePolygonArea(IReadOnlyList<PointF> points)
    {
        if (points.Count < 3)
        {
            return 0f;
        }

        var area = 0f;
        for (var index = 0; index < points.Count; index++)
        {
            var next = (index + 1) % points.Count;
            area += (points[index].X * points[next].Y) - (points[next].X * points[index].Y);
        }

        return area / 2f;
    }
}
