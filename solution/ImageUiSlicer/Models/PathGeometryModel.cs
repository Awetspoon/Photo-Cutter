using System.Text.Json.Serialization;

namespace ImageUiSlicer.Models;

public sealed class PathGeometryModel
{
    public string Type { get; set; } = "path";

    public string Mode { get; set; } = "freehand";

    public bool Closed { get; set; } = true;

    public List<PointF> Points { get; set; } = new();

    [JsonIgnore]
    public string DisplayMode
    {
        get
        {
            var normalizedMode = (Mode ?? string.Empty).Trim().ToLowerInvariant();
            if (normalizedMode.StartsWith("shape-", StringComparison.Ordinal))
            {
                return "Shape Cut";
            }

            if (normalizedMode.StartsWith("refine-", StringComparison.Ordinal))
            {
                return "Refined Cut";
            }

            return normalizedMode switch
            {
                "freehand" => "Draw Around",
                "lasso" => "Draw Around",
                "polygon" => "Click Around",
                "shape" => "Shape Cut",
                "auto" => "Automatic",
                "ai" => "AI Detected",
                _ => "Custom Cut",
            };
        }
    }

    public PathGeometryModel DeepClone()
    {
        return new PathGeometryModel
        {
            Type = Type,
            Mode = Mode,
            Closed = Closed,
            Points = Points.Select(point => new PointF(point.X, point.Y)).ToList(),
        };
    }
}
