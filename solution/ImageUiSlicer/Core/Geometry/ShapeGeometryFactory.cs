using ImageUiSlicer.Models;

namespace ImageUiSlicer.Core.Geometry;

public static class ShapeGeometryFactory
{
    private const float MinimumRadius = 2f;
    private const float MinimumPointSpacing = 0.75f;

    public static PathGeometryModel Create(
        ShapeCutoutPreset preset,
        PointF center,
        PointF edge,
        bool useUniformRadius,
        int imageWidth,
        int imageHeight)
    {
        var radiusX = MathF.Abs(edge.X - center.X);
        var radiusY = MathF.Abs(edge.Y - center.Y);
        if (useUniformRadius)
        {
            var uniformRadius = MathF.Max(radiusX, radiusY);
            radiusX = uniformRadius;
            radiusY = uniformRadius;
        }

        if (MathF.Max(radiusX, radiusY) < MinimumRadius || imageWidth <= 0 || imageHeight <= 0)
        {
            return new PathGeometryModel();
        }

        return new PathGeometryModel
        {
            Type = "path",
            Mode = ShapePresetCatalog.GetGeometryMode(preset),
            Closed = true,
            Points = BuildPoints(preset, center, radiusX, radiusY, imageWidth, imageHeight),
        };
    }

    private static List<PointF> BuildPoints(
        ShapeCutoutPreset preset,
        PointF center,
        float radiusX,
        float radiusY,
        int imageWidth,
        int imageHeight)
    {
        return preset switch
        {
            ShapeCutoutPreset.Rectangle => NormalizePoints(
            [
                new(center.X - radiusX, center.Y - radiusY),
                new(center.X + radiusX, center.Y - radiusY),
                new(center.X + radiusX, center.Y + radiusY),
                new(center.X - radiusX, center.Y + radiusY),
            ], imageWidth, imageHeight),
            ShapeCutoutPreset.RoundedRectangle => BuildRoundedRectanglePoints(
                center,
                radiusX,
                radiusY,
                MathF.Max(4f, MathF.Min(radiusX, radiusY) * 0.38f),
                imageWidth,
                imageHeight),
            ShapeCutoutPreset.Circle => BuildEllipsePoints(
                center,
                MathF.Max(radiusX, radiusY),
                MathF.Max(radiusX, radiusY),
                ResolveEllipseSegments(MathF.Max(radiusX, radiusY), MathF.Max(radiusX, radiusY)),
                imageWidth,
                imageHeight),
            ShapeCutoutPreset.Ellipse => BuildEllipsePoints(
                center,
                radiusX,
                radiusY,
                ResolveEllipseSegments(radiusX, radiusY),
                imageWidth,
                imageHeight),
            ShapeCutoutPreset.Diamond => NormalizePoints(
            [
                new(center.X, center.Y - radiusY),
                new(center.X + radiusX, center.Y),
                new(center.X, center.Y + radiusY),
                new(center.X - radiusX, center.Y),
            ], imageWidth, imageHeight),
            ShapeCutoutPreset.Triangle => NormalizePoints(
            [
                new(center.X, center.Y - radiusY),
                new(center.X + radiusX, center.Y + radiusY),
                new(center.X - radiusX, center.Y + radiusY),
            ], imageWidth, imageHeight),
            ShapeCutoutPreset.Hexagon => BuildRegularPolygonPoints(center, radiusX, radiusY, 6, -90f, imageWidth, imageHeight),
            ShapeCutoutPreset.Octagon => BuildRegularPolygonPoints(center, radiusX, radiusY, 8, -90f, imageWidth, imageHeight),
            ShapeCutoutPreset.Capsule => BuildRoundedRectanglePoints(
                center,
                radiusX,
                radiusY,
                MathF.Min(radiusX, radiusY),
                imageWidth,
                imageHeight),
            ShapeCutoutPreset.Star => BuildStarPoints(center, radiusX, radiusY, imageWidth, imageHeight),
            _ => BuildEllipsePoints(center, radiusX, radiusY, 32, imageWidth, imageHeight),
        };
    }

    private static List<PointF> BuildEllipsePoints(
        PointF center,
        float radiusX,
        float radiusY,
        int segments,
        int imageWidth,
        int imageHeight)
    {
        var points = new List<PointF>(segments);
        for (var index = 0; index < segments; index++)
        {
            var angle = (index / (float)segments) * MathF.PI * 2f;
            points.Add(new PointF(
                center.X + (MathF.Cos(angle) * radiusX),
                center.Y + (MathF.Sin(angle) * radiusY)));
        }

        return NormalizePoints(points, imageWidth, imageHeight);
    }

    private static List<PointF> BuildRoundedRectanglePoints(
        PointF center,
        float radiusX,
        float radiusY,
        float cornerRadius,
        int imageWidth,
        int imageHeight)
    {
        var left = center.X - radiusX;
        var right = center.X + radiusX;
        var top = center.Y - radiusY;
        var bottom = center.Y + radiusY;
        var corner = MathF.Min(cornerRadius, MathF.Min(radiusX, radiusY));
        if (corner <= 1f)
        {
            return NormalizePoints(
            [
                new(left, top),
                new(right, top),
                new(right, bottom),
                new(left, bottom),
            ], imageWidth, imageHeight);
        }

        var points = new List<PointF>();
        var cornerSegments = ResolveCornerSegments(corner);
        AddArcPoints(points, right - corner, top + corner, corner, corner, -90f, 0f, cornerSegments);
        AddArcPoints(points, right - corner, bottom - corner, corner, corner, 0f, 90f, cornerSegments);
        AddArcPoints(points, left + corner, bottom - corner, corner, corner, 90f, 180f, cornerSegments);
        AddArcPoints(points, left + corner, top + corner, corner, corner, 180f, 270f, cornerSegments);
        return NormalizePoints(points, imageWidth, imageHeight);
    }

    private static int ResolveEllipseSegments(float radiusX, float radiusY)
    {
        // Keep small shapes compact while giving large/high-resolution shapes
        // enough points to remain visually smooth at their original resolution.
        var approximateCircumference = MathF.PI *
            (3f * (radiusX + radiusY) -
             MathF.Sqrt(MathF.Max(0f, ((3f * radiusX) + radiusY) * (radiusX + (3f * radiusY)))));
        return Math.Clamp((int)MathF.Ceiling(approximateCircumference / 6f), 44, 512);
    }

    private static int ResolveCornerSegments(float cornerRadius)
    {
        var quarterArcLength = MathF.PI * cornerRadius * 0.5f;
        return Math.Clamp((int)MathF.Ceiling(quarterArcLength / 5f), 5, 64);
    }

    private static void AddArcPoints(
        ICollection<PointF> points,
        float centerX,
        float centerY,
        float radiusX,
        float radiusY,
        float startDegrees,
        float endDegrees,
        int segments)
    {
        for (var index = 0; index <= segments; index++)
        {
            var progress = index / (float)segments;
            var angle = (startDegrees + ((endDegrees - startDegrees) * progress)) * (MathF.PI / 180f);
            points.Add(new PointF(
                centerX + (MathF.Cos(angle) * radiusX),
                centerY + (MathF.Sin(angle) * radiusY)));
        }
    }

    private static List<PointF> BuildRegularPolygonPoints(
        PointF center,
        float radiusX,
        float radiusY,
        int sides,
        float startAngleDegrees,
        int imageWidth,
        int imageHeight)
    {
        var points = new List<PointF>(sides);
        for (var index = 0; index < sides; index++)
        {
            var angle = (startAngleDegrees + ((360f / sides) * index)) * (MathF.PI / 180f);
            points.Add(new PointF(
                center.X + (MathF.Cos(angle) * radiusX),
                center.Y + (MathF.Sin(angle) * radiusY)));
        }

        return NormalizePoints(points, imageWidth, imageHeight);
    }

    private static List<PointF> BuildStarPoints(
        PointF center,
        float radiusX,
        float radiusY,
        int imageWidth,
        int imageHeight)
    {
        var outerRadiusX = MathF.Max(radiusX, MinimumRadius);
        var outerRadiusY = MathF.Max(radiusY, MinimumRadius);
        var innerRadiusX = outerRadiusX * 0.46f;
        var innerRadiusY = outerRadiusY * 0.46f;
        var points = new List<PointF>(10);
        for (var index = 0; index < 10; index++)
        {
            var angle = (-90f + (36f * index)) * (MathF.PI / 180f);
            var useInnerRadius = index % 2 == 1;
            points.Add(new PointF(
                center.X + (MathF.Cos(angle) * (useInnerRadius ? innerRadiusX : outerRadiusX)),
                center.Y + (MathF.Sin(angle) * (useInnerRadius ? innerRadiusY : outerRadiusY))));
        }

        return NormalizePoints(points, imageWidth, imageHeight);
    }

    private static List<PointF> NormalizePoints(
        IEnumerable<PointF> points,
        int imageWidth,
        int imageHeight)
    {
        var normalized = new List<PointF>();
        foreach (var point in points)
        {
            var clamped = new PointF(
                Math.Clamp(point.X, 0, imageWidth),
                Math.Clamp(point.Y, 0, imageHeight));
            if (normalized.Count == 0 || Distance(normalized[^1], clamped) >= MinimumPointSpacing)
            {
                normalized.Add(clamped);
            }
        }

        if (normalized.Count > 1 && Distance(normalized[0], normalized[^1]) < MinimumPointSpacing)
        {
            normalized.RemoveAt(normalized.Count - 1);
        }

        return normalized;
    }

    private static float Distance(PointF a, PointF b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }
}
