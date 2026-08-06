using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services;

public sealed class ProjectService : Contracts.IProjectService
{
    private const long MaxWorkspaceFileBytes = 64L * 1024 * 1024;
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
        return LoadWithReport(path).Project;
    }

    public ProjectLoadResult LoadWithReport(string path)
    {
        var fileInfo = new FileInfo(path);
        if (fileInfo.Length > MaxWorkspaceFileBytes)
        {
            throw new InvalidDataException("This workspace is larger than 64 MB and cannot be opened safely.");
        }

        var json = File.ReadAllText(path);
        var project = JsonSerializer.Deserialize<ProjectModel>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Project file was empty.");
        var warnings = new List<string>();

        project.ProjectFilePath = path;
        project.Cutouts ??= new();
        project.SavedShapes ??= new();
        project.SourceImage ??= new();
        project.Defaults ??= new();
        project.ExportSettings ??= new();

        // JSON can contain explicit null collection entries despite the
        // non-nullable model declarations. Discard only those unusable entries;
        // all valid legacy cut-outs and saved shapes remain in their original order.
        ValidateAggregateLimits(project, "opened");

        var originalCutoutCount = project.Cutouts.Count;
        var originalSavedShapeCount = project.SavedShapes.Count;
        project.Cutouts = new ObservableCollection<CutoutModel>(project.Cutouts.OfType<CutoutModel>());
        project.SavedShapes = new ObservableCollection<SavedShapeModel>(project.SavedShapes.OfType<SavedShapeModel>());
        if (project.Cutouts.Count != originalCutoutCount)
        {
            warnings.Add("Removed unusable empty entries from the cut-out list.");
        }

        if (project.SavedShapes.Count != originalSavedShapeCount)
        {
            warnings.Add("Removed unusable empty entries from the saved-shape list.");
        }
        project.SourceImage.Path ??= string.Empty;
        project.SourceImage.PixelWidth = Math.Max(0, project.SourceImage.PixelWidth);
        project.SourceImage.PixelHeight = Math.Max(0, project.SourceImage.PixelHeight);
        project.SourceImage.FileSizeBytes = Math.Max(0, project.SourceImage.FileSizeBytes);
        var originalFingerprint = project.SourceImage.ContentSha256;
        project.SourceImage.ContentSha256 = NormalizeSha256(originalFingerprint);
        if (!string.IsNullOrWhiteSpace(originalFingerprint) && string.IsNullOrWhiteSpace(project.SourceImage.ContentSha256))
        {
            warnings.Add("Removed an invalid source-image fingerprint.");
        }

        var originalPreset = project.ExportSettings.Preset;
        project.ExportSettings.Preset = ExportPresetCatalog.Get(originalPreset).Key;
        if (!string.IsNullOrWhiteSpace(originalPreset) &&
            !string.Equals(originalPreset, project.ExportSettings.Preset, StringComparison.Ordinal))
        {
            warnings.Add("Replaced an unknown export preset with Custom.");
        }

        var originalNamingMode = project.ExportSettings.NamingMode;
        project.ExportSettings.NamingMode = ExportOptionsPolicy.NormalizeNamingMode(originalNamingMode);
        if (!string.Equals(originalNamingMode, project.ExportSettings.NamingMode, StringComparison.Ordinal))
        {
            warnings.Add("Replaced an unknown export naming mode with Auto Numbered.");
        }

        var originalPrefix = project.ExportSettings.Prefix ?? string.Empty;
        project.ExportSettings.Prefix = ExportOptionsPolicy.NormalizeFilePrefix(originalPrefix);
        if (!string.Equals(originalPrefix, project.ExportSettings.Prefix, StringComparison.Ordinal))
        {
            warnings.Add($"Shortened the export prefix to {ExportOptionsPolicy.MaxFilePrefixLength} characters.");
        }

        project.Defaults.Format = "png";
        var originalDefaultPadding = project.Defaults.Padding;
        project.Defaults.Padding = ExportOptionsPolicy.NormalizePadding(project.Defaults.Padding);
        if (project.Defaults.Padding != originalDefaultPadding)
        {
            warnings.Add($"Limited the default export padding to {ExportOptionsPolicy.MaxPadding:N0} pixels.");
        }
        project.Defaults.OutlineMode = ExportOptionsPolicy.NormalizeOutlineMode(project.Defaults.OutlineMode);
        project.Defaults.TargetPixelSize = ExportOptionsPolicy.NormalizeTargetPixelSize(project.Defaults.TargetPixelSize);
        project.Defaults.Scale = 1;

        var cutoutIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cutout in project.Cutouts)
        {
            cutout.Id = EnsureUniqueId(cutout.Id, cutoutIds, out var cutoutIdReplaced);
            if (cutoutIdReplaced)
            {
                warnings.Add($"Assigned a safe unique ID to cut-out '{cutout.Name}'.");
            }
            cutout.Name = string.IsNullOrWhiteSpace(cutout.Name) ? "Cutout" : cutout.Name.Trim();
            cutout.Notes = cutout.Notes?.Trim() ?? string.Empty;
            if (cutout.AutoConfidence is double confidence &&
                (!double.IsFinite(confidence) || confidence is < 0d or > 1d))
            {
                cutout.AutoConfidence = null;
            }

            cutout.Geometry = NormalizeGeometry(cutout.Geometry, "freehand", out var cutoutGeometryDiscarded);
            if (cutoutGeometryDiscarded)
            {
                warnings.Add($"Removed unsafe geometry from cut-out '{cutout.Name}'.");
            }
            cutout.Export ??= new ExportOptionsModel();
            cutout.Export.Format = "png";
            var originalPadding = cutout.Export.Padding;
            cutout.Export.Padding = ExportOptionsPolicy.NormalizePadding(cutout.Export.Padding);
            if (cutout.Export.Padding != originalPadding)
            {
                warnings.Add($"Limited export padding for cut-out '{cutout.Name}' to {ExportOptionsPolicy.MaxPadding:N0} pixels.");
            }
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
            shape.Id = EnsureUniqueId(shape.Id, savedShapeIds, out var shapeIdReplaced);
            if (shapeIdReplaced)
            {
                warnings.Add($"Assigned a safe unique ID to saved shape '{shape.Name}'.");
            }

            shape.Geometry = NormalizeGeometry(shape.Geometry, "shape-custom", out var shapeGeometryDiscarded);
            if (shapeGeometryDiscarded)
            {
                warnings.Add($"Removed unsafe geometry from saved shape '{shape.Name}'.");
            }
            shape.Name = string.IsNullOrWhiteSpace(shape.Name) ? "Custom Shape" : shape.Name.Trim();

            if (!GeometryHelper.IsValidGeometry(shape.Geometry))
            {
                if (!shapeGeometryDiscarded)
                {
                    warnings.Add($"Removed invalid geometry from saved shape '{shape.Name}'.");
                }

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

        return new ProjectLoadResult(project, warnings);
    }

    public void Save(ProjectModel project, string path)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // Validate before changing live project state. A rejected save must not
        // leave the editor pointing at a path that was never written.
        ValidateAggregateLimits(project, "saved");

        var previousPath = project.ProjectFilePath;
        var previousModifiedUtc = project.ModifiedUtc;
        project.ProjectFilePath = path;
        project.ModifiedUtc = DateTime.UtcNow;
        try
        {
            var json = JsonSerializer.Serialize(project, SerializerOptions);
            AtomicFile.WriteAllText(path, json);
        }
        catch
        {
            project.ProjectFilePath = previousPath;
            project.ModifiedUtc = previousModifiedUtc;
            throw;
        }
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

    private static PathGeometryModel NormalizeGeometry(
        PathGeometryModel? geometry,
        string fallbackMode,
        out bool geometryDiscarded)
    {
        geometryDiscarded = false;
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
            geometryDiscarded = true;
            return geometry;
        }

        geometry.Points = points.ToList();
        return geometry;
    }

    private static string EnsureUniqueId(string? candidate, ISet<string> usedIds, out bool replaced)
    {
        var id = candidate?.Trim() ?? string.Empty;
        if (id.Length > 0 && usedIds.Add(id))
        {
            replaced = false;
            return id;
        }

        replaced = true;

        do
        {
            id = Guid.NewGuid().ToString("N");
        }
        while (!usedIds.Add(id));

        return id;
    }

    private static void ValidateAggregateLimits(ProjectModel project, string operation)
    {
        if (project.Cutouts.Count > WorkspacePolicy.MaxCutouts)
        {
            throw new InvalidDataException($"This workspace contains more than {WorkspacePolicy.MaxCutouts:N0} cut-outs and cannot be {operation} safely.");
        }

        if (project.SavedShapes.Count > WorkspacePolicy.MaxSavedShapes)
        {
            throw new InvalidDataException($"This workspace contains more than {WorkspacePolicy.MaxSavedShapes:N0} saved shapes and cannot be {operation} safely.");
        }

        var totalPoints = project.Cutouts
            .OfType<CutoutModel>()
            .Sum(cutout => (long)(cutout.Geometry?.Points?.Count ?? 0));
        totalPoints += project.SavedShapes
            .OfType<SavedShapeModel>()
            .Sum(shape => (long)(shape.Geometry?.Points?.Count ?? 0));
        if (totalPoints > WorkspacePolicy.MaxGeometryPoints)
        {
            throw new InvalidDataException($"This workspace contains more than {WorkspacePolicy.MaxGeometryPoints:N0} geometry points and cannot be {operation} safely.");
        }
    }

    private static string NormalizeSha256(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;
        return normalized.Length == 64 && normalized.All(Uri.IsHexDigit)
            ? normalized
            : string.Empty;
    }
}
