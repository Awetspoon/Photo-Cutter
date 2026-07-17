using SkiaSharp;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.CanvasEngine;

public sealed partial class CanvasController
{
    private const float MinPolygonLabelScreenLength = 42f;

    private void DrawPolygonSegmentAngleLabels(SKCanvas canvas, PointF? previewPoint, float uiScale)
    {
        using var committedBackground = new SKPaint
        {
            Color = new SKColor(8, 14, 18, 190),
            IsAntialias = true,
        };
        using var previewBackground = new SKPaint
        {
            Color = IsPolygonAngleSnapActive() ? new SKColor(33, 65, 72, 205) : new SKColor(40, 32, 24, 190),
            IsAntialias = true,
        };
        using var committedText = new SKPaint
        {
            Color = new SKColor(242, 247, 249),
            IsAntialias = true,
            FakeBoldText = true,
        };
        using var previewText = new SKPaint
        {
            Color = IsPolygonAngleSnapActive() ? new SKColor(145, 238, 229) : new SKColor(255, 220, 176),
            IsAntialias = true,
            FakeBoldText = true,
        };

        for (var index = 1; index < _polygonPoints.Count; index++)
        {
            DrawSegmentAngleLabel(canvas, _polygonPoints[index - 1], _polygonPoints[index], uiScale, committedBackground, committedText);
        }

        if (previewPoint is not null && _polygonPoints.Count > 0)
        {
            DrawSegmentAngleLabel(canvas, _polygonPoints[^1], previewPoint.Value, uiScale, previewBackground, previewText);
        }
    }

    private static void DrawSegmentAngleLabel(SKCanvas canvas, PointF start, PointF end, float uiScale, SKPaint backgroundPaint, SKPaint textPaint)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var segmentLength = MathF.Sqrt((dx * dx) + (dy * dy));
        if ((segmentLength * uiScale) < MinPolygonLabelScreenLength)
        {
            return;
        }

        var textSize = Math.Clamp(11f / uiScale, 4f, 14f);
        textPaint.TextSize = textSize;

        var label = $"{NormalizeSegmentAngleDegrees(MathF.Atan2(dy, dx) * 180f / MathF.PI):0} deg";
        var textWidth = textPaint.MeasureText(label);
        var paddingX = Math.Max(4f / uiScale, 1.1f);
        var paddingY = Math.Max(3f / uiScale, 0.9f);
        var midX = (start.X + end.X) * 0.5f;
        var midY = (start.Y + end.Y) * 0.5f;
        var normalX = -dy / segmentLength;
        var normalY = dx / segmentLength;
        var offset = Math.Max(11f / uiScale, 2.2f);
        var labelCenterX = midX + (normalX * offset);
        var labelCenterY = midY + (normalY * offset);
        var rect = SKRect.Create(
            labelCenterX - ((textWidth * 0.5f) + paddingX),
            labelCenterY - (textSize + paddingY),
            textWidth + (paddingX * 2f),
            textSize + (paddingY * 2f));

        canvas.DrawRoundRect(rect, Math.Max(5f / uiScale, 1.2f), Math.Max(5f / uiScale, 1.2f), backgroundPaint);
        canvas.DrawText(label, rect.Left + paddingX, rect.Bottom - paddingY, textPaint);
    }

    private static float NormalizeSegmentAngleDegrees(float angle)
    {
        var normalized = angle % 180f;
        if (normalized < 0f)
        {
            normalized += 180f;
        }

        return normalized;
    }
}
