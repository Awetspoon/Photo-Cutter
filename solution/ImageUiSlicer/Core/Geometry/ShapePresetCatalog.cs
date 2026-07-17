namespace ImageUiSlicer.Core.Geometry;

public sealed record ShapePresetDefinition(
    ShapeCutoutPreset Preset,
    string Label,
    string GeometryMode);

public static class ShapePresetCatalog
{
    private static readonly ShapePresetDefinition[] Definitions =
    [
        new(ShapeCutoutPreset.Rectangle, "Rectangle", "shape-rectangle"),
        new(ShapeCutoutPreset.RoundedRectangle, "Rounded Rectangle", "shape-rounded-rectangle"),
        new(ShapeCutoutPreset.Circle, "Circle", "shape-circle"),
        new(ShapeCutoutPreset.Ellipse, "Ellipse", "shape-ellipse"),
        new(ShapeCutoutPreset.Diamond, "Diamond", "shape-diamond"),
        new(ShapeCutoutPreset.Triangle, "Triangle", "shape-triangle"),
        new(ShapeCutoutPreset.Hexagon, "Hexagon", "shape-hexagon"),
        new(ShapeCutoutPreset.Octagon, "Octagon", "shape-octagon"),
        new(ShapeCutoutPreset.Capsule, "Capsule", "shape-capsule"),
        new(ShapeCutoutPreset.Star, "Star", "shape-star"),
    ];

    public static IReadOnlyList<ShapePresetDefinition> BuiltIns => Definitions;

    public static string GetLabel(ShapeCutoutPreset preset)
    {
        return Definitions.FirstOrDefault(definition => definition.Preset == preset)?.Label ?? "Shape";
    }

    public static string GetGeometryMode(ShapeCutoutPreset preset)
    {
        return Definitions.FirstOrDefault(definition => definition.Preset == preset)?.GeometryMode ?? "shape";
    }
}
