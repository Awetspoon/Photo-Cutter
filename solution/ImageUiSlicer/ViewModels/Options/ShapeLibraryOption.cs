using System.Windows.Input;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed class ShapeLibraryOption
{
    private ShapeLibraryOption(
        ShapeCutoutPreset? preset,
        string builtInLabel,
        SavedShapeModel? savedShape,
        ICommand? deleteCommand)
    {
        Preset = preset;
        BuiltInLabel = builtInLabel;
        SavedShape = savedShape;
        DeleteCommand = deleteCommand;
    }

    public ShapeCutoutPreset? Preset { get; }

    public SavedShapeModel? SavedShape { get; }

    public ICommand? DeleteCommand { get; }

    public string BuiltInLabel { get; }

    public bool IsCustom => SavedShape is not null;

    public string Label => SavedShape?.Name ?? BuiltInLabel;

    public string GroupName => IsCustom ? "My Saved Shapes" : "Built-in Shapes";

    public string SizeLabel => IsCustom
        ? $"{SavedShape!.BBox.W} × {SavedShape.BBox.H} px"
        : string.Empty;

    public string ToolTipText => IsCustom
        ? $"Saved exact-size shape: {SizeLabel}. Click once on the image to place it. Right-click here to delete it."
        : $"Built-in {Label} shape. Click a center point and drag outward to choose its size.";

    public string Key => IsCustom
        ? $"saved:{SavedShape!.Id}"
        : $"built-in:{Preset}";

    public static ShapeLibraryOption BuiltIn(ShapeCutoutPreset preset, string label)
    {
        return new ShapeLibraryOption(preset, label, null, null);
    }

    public static ShapeLibraryOption Custom(SavedShapeModel savedShape, ICommand deleteCommand)
    {
        ArgumentNullException.ThrowIfNull(savedShape);
        ArgumentNullException.ThrowIfNull(deleteCommand);
        return new ShapeLibraryOption(null, string.Empty, savedShape, deleteCommand);
    }

    public override string ToString() => Label;
}
