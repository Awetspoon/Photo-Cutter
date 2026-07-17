using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private void SaveSelectedCutoutAsShape()
    {
        if (SourceBitmap is null ||
            !TryGetReusableShapeSource(out var sourceGeometry, out var sourceBounds, out var sourceName))
        {
            return;
        }

        var normalizedGeometry = GeometryHelper.Translate(sourceGeometry.DeepClone(), -sourceBounds.X, -sourceBounds.Y);

        var baseName = string.IsNullOrWhiteSpace(sourceName) ? "Custom Shape" : sourceName.Trim();
        var uniqueName = BuildUniqueSavedShapeName(baseName);
        var savedShape = new SavedShapeModel
        {
            Name = uniqueName,
            Geometry = normalizedGeometry,
            BBox = GeometryHelper.ComputeBBox(normalizedGeometry.Points),
        };

        PushUndoSnapshot();
        Project.SavedShapes.Add(savedShape);
        SelectedSavedShape = savedShape;
        SelectSavedShapeInShapeLibrary(savedShape.Id);
        StatusText = $"Saved shape '{uniqueName}'.";
    }

    private bool TryGetReusableShapeSource(
        out PathGeometryModel geometry,
        out BBox bounds,
        out string sourceName)
    {
        if (HasActiveSelection && GeometryHelper.IsValidGeometry(ActiveSelection.Geometry))
        {
            geometry = ActiveSelection.Geometry;
            bounds = GeometryHelper.ComputeBBox(geometry.Points);
            sourceName = "Custom Shape";
            return true;
        }

        if (HasSingleSelectedCutout &&
            PrimarySelectedCutout is not null &&
            GeometryHelper.IsValidGeometry(PrimarySelectedCutout.Geometry))
        {
            geometry = PrimarySelectedCutout.Geometry;
            bounds = GeometryHelper.ComputeBBox(geometry.Points);
            sourceName = PrimarySelectedCutout.Name;
            return true;
        }

        geometry = new PathGeometryModel();
        bounds = new BBox(0, 0, 0, 0);
        sourceName = string.Empty;
        return false;
    }

    private bool CanRenameSelectedSavedShape()
    {
        return SelectedSavedShape is not null &&
               !string.IsNullOrWhiteSpace(SavedShapeNameDraft) &&
               !string.Equals(SavedShapeNameDraft.Trim(), SelectedSavedShape.Name, StringComparison.Ordinal);
    }

    private void RenameSelectedSavedShape()
    {
        if (SelectedSavedShape is null)
        {
            return;
        }

        var requestedName = SavedShapeNameDraft.Trim();
        if (requestedName.Length == 0)
        {
            SavedShapeNameDraft = SelectedSavedShape.Name;
            return;
        }

        var oldName = SelectedSavedShape.Name;
        var uniqueName = BuildUniqueSavedShapeName(requestedName, SelectedSavedShape, appendShapeSuffix: false);
        PushUndoSnapshot();
        SelectedSavedShape.Name = uniqueName;
        SavedShapeNameDraft = uniqueName;
        RaisePropertyChanged(nameof(SelectedSavedShape));
        StatusText = $"Renamed saved shape '{oldName}' to '{uniqueName}'.";
    }

    private string BuildUniqueSavedShapeName(
        string seedName,
        SavedShapeModel? excludedShape = null,
        bool appendShapeSuffix = true)
    {
        var trimmedSeed = seedName.Trim();
        var baseName = appendShapeSuffix && !trimmedSeed.EndsWith(" shape", StringComparison.OrdinalIgnoreCase)
            ? $"{trimmedSeed} Shape"
            : trimmedSeed;
        if (Project.SavedShapes.All(shape => ReferenceEquals(shape, excludedShape) ||
                                             !string.Equals(shape.Name, baseName, StringComparison.OrdinalIgnoreCase)))
        {
            return baseName;
        }

        var index = 2;
        while (true)
        {
            var candidate = $"{baseName} {index:00}";
            if (Project.SavedShapes.All(shape => ReferenceEquals(shape, excludedShape) ||
                                                 !string.Equals(shape.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }

            index++;
        }
    }

    private void DeleteSelectedSavedShape()
    {
        if (SelectedSavedShape is not null)
        {
            DeleteSavedShape(SelectedSavedShape);
        }
    }

    private void DeleteSavedShape(SavedShapeModel savedShape)
    {
        var shapeToRemove = Project.SavedShapes.FirstOrDefault(shape => shape.Id == savedShape.Id);
        if (shapeToRemove is null)
        {
            return;
        }

        var removedName = shapeToRemove.Name;
        var removedWasSelected = SelectedSavedShape?.Id == shapeToRemove.Id;
        var removedWasPlacementSelection =
            SelectedShapeLibraryOption?.SavedShape?.Id == shapeToRemove.Id;
        var index = Project.SavedShapes.IndexOf(shapeToRemove);
        if (index < 0)
        {
            return;
        }

        PushUndoSnapshot();
        Project.SavedShapes.RemoveAt(index);
        if (removedWasSelected && Project.SavedShapes.Count == 0)
        {
            SelectedSavedShape = null;
        }
        else if (removedWasSelected)
        {
            SelectedSavedShape = Project.SavedShapes[Math.Min(index, Project.SavedShapes.Count - 1)];
        }

        if (removedWasPlacementSelection && SelectedSavedShape is not null)
        {
            SelectSavedShapeInShapeLibrary(SelectedSavedShape.Id);
        }

        StatusText = $"Removed saved shape '{removedName}'.";
    }
}
