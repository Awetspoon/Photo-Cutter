using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine.Freehand;

public static class FreehandPathProcessor
{
    public static bool TryAddPoint(
        IList<PointF> points,
        PointF point,
        FreehandResponse response,
        FreehandSmoothing smoothing,
        float viewScale = 1f,
        bool precisionOverride = false,
        bool force = false)
    {
        if (points.Count == 0)
        {
            points.Add(point);
            return true;
        }

        var effectiveResponse = precisionOverride ? FreehandResponse.Precise : response;
        var minimumSpacing = effectiveResponse switch
        {
            FreehandResponse.Precise => 0.35f,
            FreehandResponse.Direct => 0.15f,
            _ => 1.5f,
        };

        // Response is a screen-space preference. Converting the requested
        // spacing back into source-image pixels keeps the pen equally
        // responsive at Fit, 1x, 5x, 10x, and every scale in between.
        var safeViewScale = float.IsFinite(viewScale) && viewScale > 0.001f
            ? viewScale
            : 1f;
        var minimumImageSpacing = minimumSpacing / safeViewScale;

        var distanceFromLastPoint = Distance(points[^1], point);
        if (distanceFromLastPoint < 0.001f || (!force && distanceFromLastPoint < minimumImageSpacing))
        {
            return false;
        }

        var effectiveSmoothing = precisionOverride ? FreehandSmoothing.High : smoothing;
        var smoothingStrength = effectiveSmoothing switch
        {
            FreehandSmoothing.High => 0.45f,
            FreehandSmoothing.Medium => 0.25f,
            _ => 0f,
        };

        // Smooth the previous interior point while keeping the newest point exactly
        // beneath the pointer. This steadies the outline without cursor-to-line lag.
        if (smoothingStrength > 0f && points.Count >= 2)
        {
            var previous = points[^1];
            var midpoint = new PointF(
                (points[^2].X + point.X) * 0.5f,
                (points[^2].Y + point.Y) * 0.5f);
            points[^1] = new PointF(
                previous.X + ((midpoint.X - previous.X) * smoothingStrength),
                previous.Y + ((midpoint.Y - previous.Y) * smoothingStrength));
        }

        points.Add(point);
        return true;
    }

    private static float Distance(PointF first, PointF second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }
}
