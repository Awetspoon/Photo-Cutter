using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services;

public sealed class ProjectService
{
    private const int MaxLoadedGeometryPoints = 100_000;
    private const float MaxLoadedCoordinateMagnitude = 1_000_000f;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public ProjectModel Load(string path)
    {
        var json = File.ReadAllText(path);
        var project = JsonSerializer.Deserialize<ProjectModel>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Project file was empty.");

        project.ProjectFilePath = path;
        project.Cutouts ??= new();
        project.SavedShapes ??= new();
        project.SourceImage ??= new();
        project.Defaults ??= new();

        // JSON can contain explicit null collection entries despite the
        // non-nullable model declarations. Discard only those unusable entries;
        // all valid legacy cut-outs and saved shapes remain in their original order.
        project.Cutouts = new ObservableCollection<CutoutModel>(project.Cutouts.OfType<CutoutModel>());
        project.SavedShapes = new ObservableCollection<SavedShapeModel>(project.SavedShapes.OfType<SavedShapeModel>());
        project.SourceImage.Path ??= string.Empty;
        project.SourceImage.PixelWidth = Math.Max(0, project.SourceImage.PixelWidth);
        project.SourceImage.PixelHeight = Math.Max(0, project.SourceImage.PixelHeight);

        project.Defaults.Format = "png";
        project.Defaults.Padding = Math.Max(0, project.Defaults.Padding);
        project.Defaults.OutlineMode = ExportOptionsPolicy.NormalizeOutlineMode(project.Defaults.OutlineMode);
        project.Defaults.TargetPixelSize = ExportOptionsPolicy.NormalizeTargetPixelSize(project.Defaults.TargetPixelSize);
        project.Defaults.Scale = 1;

        var cutoutIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cutout in project.Cutouts)
        {
            cutout.Id = EnsureUniqueId(cutout.Id, cutoutIds);
            cutout.Name = string.IsNullOrWhiteSpace(cutout.Name) ? "Cutout" : cutout.Name.Trim();
            cutout.Notes = cutout.Notes?.Trim() ?? string.Empty;
            if (cutout.AutoConfidence is double confidence &&
                (!double.IsFinite(confidence) || confidence is < 0d or > 1d))
            {
                cutout.AutoConfidence = null;
            }

            cutout.Geometry = NormalizeGeometry(cutout.Geometry, "freehand");
            cutout.Export ??= new ExportOptionsModel();
            cutout.Export.Format = "png";
            cutout.Export.Padding = Math.Max(0, cutout.Export.Padding);
            cutout.Export.OutlineMode = ExportOptionsPolicy.NormalizeOutlineMode(cutout.Export.OutlineMode);
            cutout.BBox = GeometryHelper.IsValidGeometry(cutout.Geometry)
                ? GeometryHelper.ComputeBBox(cutout.Geometry.Points)
                : new BBox(0, 0, 0, 0);

            cutout.Export.TargetPixelSize = cutout.Export.TargetPixelSize is > 0 or -1
                ? cutout.Export.TargetPixelSize
                : ResolveLegacyTargetPixelSize(cutout);
            cutout.Export.Scale = 1;
        }

        var savedShapeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var shape in project.SavedShapes)
        {
            shape.Id = EnsureUniqueId(shape.Id, savedShapeIds);
            shape.Geometry = NormalizeGeometry(shape.Geometry, "shape-custom");
            shape.Name = string.IsNullOrWhiteSpace(shape.Name) ? "Custom Shape" : shape.Name.Trim();

            if (!GeometryHelper.IsValidGeometry(shape.Geometry))
            {
                shape.Geometry = new PathGeometryModel();
                shape.BBox = new BBox(0, 0, 0, 0);
                continue;
            }

            var bounds = GeometryHelper.ComputeBBox(shape.Geometry.Points);
            // Store saved shapes in normalized local space so reusing is predictable.
            shape.Geometry = GeometryHelper.Translate(shape.Geometry, -bounds.X, -bounds.Y);
            shape.BBox = GeometryHelper.ComputeBBox(shape.Geometry.Points);
        }

        if (string.IsNullOrWhiteSpace(project.ProjectName))
        {
            project.ProjectName = Path.GetFileNameWithoutExtension(path);
        }

        return project;
    }

    public void Save(ProjectModel project, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        project.ProjectFilePath = path;
        project.ModifiedUtc = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(project, SerializerOptions);
        AtomicFile.WriteAllText(path, json);
    }

    private static int ResolveLegacyTargetPixelSize(CutoutModel cutout)
    {
        var padding = Math.Max(0, cutout.Export.Padding);
        var bbox = cutout.BBox;
        var width = Math.Max(1L, (long)bbox.W + ((long)padding * 2));
        var height = Math.Max(1L, (long)bbox.H + ((long)padding * 2));
        var longestSide = Math.Max(width, height);
        var scale = Math.Max(1, cutout.Export.Scale);
        return (int)Math.Clamp(longestSide * scale, 1L, int.MaxValue);
    }

    private static PathGeometryModel NormalizeGeometry(PathGeometryModel? geometry, string fallbackMode)
    {
        geometry ??= new PathGeometryModel();
        geometry.Type = string.IsNullOrWhiteSpace(geometry.Type) ? "path" : geometry.Type.Trim();
        geometry.Mode = string.IsNullOrWhiteSpace(geometry.Mode) ? fallbackMode : geometry.Mode.Trim();
        var points = geometry.Points ?? new List<PointF>();

        // Normal edited shapes are at most a few thousand points and image
        // coordinates are at most tens of thousands. These deliberately generous
        // limits protect Skia and history snapshots from hostile/corrupt files
        // without changing any realistic high-resolution legacy geometry.
        if (points.Count > MaxLoadedGeometryPoints ||
            points.Any(point =>
                !float.IsFinite(point.X) ||
                !float.IsFinite(point.Y) ||
                MathF.Abs(point.X) > MaxLoadedCoordinateMagnitude ||
                MathF.Abs(point.Y) > MaxLoadedCoordinateMagnitude))
        {
            geometry.Points = new List<PointF>();
            return geometry;
        }

        geometry.Points = points.ToList();
        return geometry;
    }

    private static string EnsureUniqueId(string? candidate, ISet<string> usedIds)
    {
        var id = candidate?.Trim() ?? string.Empty;
        if (id.Length > 0 && usedIds.Add(id))
        {
            return id;
        }

        do
        {
            id = Guid.NewGuid().ToString("N");
        }
        while (!usedIds.Add(id));

        return id;
    }
}
