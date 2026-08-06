using System.Collections.ObjectModel;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using ImageUiSlicer.Services.Contracts;
using SkiaSharp;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly IProjectService _projectService;
    private readonly IImageService _imageService;
    private readonly AppSettings _settings;

    private SKBitmap? _sourceBitmap;

    public string GetInitialProjectFolder()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_settings.LastOpenFolder) &&
                Directory.Exists(_settings.LastOpenFolder))
            {
                return _settings.LastOpenFolder;
            }
        }
        catch
        {
            // Fall through to a known user folder if the remembered path is unavailable.
        }

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var legacyFolder = Path.Combine(documents, "ImageUiSlicer Projects");
        try
        {
            if (Directory.Exists(legacyFolder))
            {
                return legacyFolder;
            }
        }
        catch
        {
            // The new folder below remains the preferred fallback.
        }

        var preferredFolder = Path.Combine(documents, "Photo Cutter Workspaces");
        try
        {
            Directory.CreateDirectory(preferredFolder);
            return preferredFolder;
        }
        catch
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return Directory.Exists(pictures) ? pictures : Environment.CurrentDirectory;
        }
    }

    public string GetInitialImageFolder()
    {
        if (!string.IsNullOrWhiteSpace(_settings.LastImageFolder) && Directory.Exists(_settings.LastImageFolder))
        {
            return _settings.LastImageFolder;
        }

        var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        return Directory.Exists(pictures) ? pictures : GetInitialProjectFolder();
    }

    public bool IsSupportedImage(string path) => _imageService.IsSupportedImage(path);

    public SKBitmap LoadBitmap(string path) => _imageService.LoadBitmap(path);

    public SourceImageFingerprint ReadSourceImageFingerprint(string path) => _imageService.ReadFingerprint(path);

    public ProjectLoadResult LoadProjectMetadata(string path) => _projectService.LoadWithReport(path);

    public void ApplyImageProject(
        string imagePath,
        SKBitmap bitmap,
        SourceImageFingerprint? fingerprint = null)
    {
        var reusableShapes = new ObservableCollection<SavedShapeModel>(
            Project.SavedShapes.Select(shape => shape.DeepClone()));
        var project = new ProjectModel
        {
            ProjectName = Path.GetFileNameWithoutExtension(imagePath),
            SourceImage = new SourceImageModel
            {
                Path = imagePath,
                PixelWidth = bitmap.Width,
                PixelHeight = bitmap.Height,
                FileSizeBytes = fingerprint?.FileSizeBytes ?? 0,
                ContentSha256 = fingerprint?.ContentSha256 ?? string.Empty,
            },
            Defaults = CreateDefaultsForNewImage(),
            ExportSettings = new ProjectExportSettingsModel
            {
                Preset = ExportPreset,
                NamingMode = ExportNamingMode,
                Prefix = ExportPrefix,
            },
            SavedShapes = reusableShapes,
            ShowCutoutsOverlay = true,
        };

        ApplyProject(project, bitmap, imagePath, isDirty: false);
        StatusText = $"Loaded image {Path.GetFileName(imagePath)}. Use Shape Cut, Draw Around, or Click Around, then save your cut-out.";
    }

    public void ApplyLoadedProject(ProjectModel project, SKBitmap bitmap, string projectPath)
    {
        project.ProjectFilePath = projectPath;
        project.SourceImage.PixelWidth = bitmap.Width;
        project.SourceImage.PixelHeight = bitmap.Height;
        ApplyProject(project, bitmap, project.SourceImage.Path, isDirty: false);
        RememberProjectFolder(projectPath);
        StatusText = $"Opened workspace {Path.GetFileName(projectPath)}.";
    }

    public void SaveProject(string filePath)
    {
        SyncProjectExportSettings();
        _projectService.Save(Project, filePath);
        RememberProjectFolder(filePath);
        IsDirty = false;
        _undoStack.Clear();
        _redoStack.Clear();
        RefreshCommands();
        StatusText = $"Saved {Path.GetFileName(filePath)}.";
    }

    private void ApplyProject(ProjectModel project, SKBitmap bitmap, string imagePath, bool isDirty)
    {
        var previousDirtyTrackingState = _suspendDirtyTracking;
        var previousPreviewRefreshState = _suspendPreviewRefresh;
        _suspendDirtyTracking = true;
        _suspendPreviewRefresh = true;
        try
        {
            _sourceBitmap?.Dispose();
            _sourceBitmap = bitmap;

            Project = project;
            Project.SourceImage.Path = imagePath;
            Project.SourceImage.PixelWidth = bitmap.Width;
            Project.SourceImage.PixelHeight = bitmap.Height;
            Project.ProjectName = string.IsNullOrWhiteSpace(Project.ProjectName)
                ? Path.GetFileNameWithoutExtension(imagePath)
                : Project.ProjectName;
            ApplyProjectExportSettings();
            ReconcileExportPresetWithProjectDefaults();

            ClearActiveSelection(recordHistory: false);
            SetSelectedCutouts(Array.Empty<CutoutModel>(), requestSync: true);
            SyncSavedShapeSelectionWithProject();
            RefreshShapeLibraryOptions();
            _undoStack.Clear();
            _redoStack.Clear();
            IsDirty = isDirty;
            ResetCanvasView();

            if (string.IsNullOrWhiteSpace(ExportFolder))
            {
                ExportFolder = Path.GetDirectoryName(imagePath) ?? string.Empty;
            }

            RememberImageFolder(imagePath);
        }
        finally
        {
            _suspendPreviewRefresh = previousPreviewRefreshState;
            _suspendDirtyTracking = previousDirtyTrackingState;
        }

        RefreshAllCutoutPreviews();
        RaisePropertyChanged(nameof(HasImage));
        RaisePropertyChanged(nameof(CanCommitOrFinalizeSelection));
        RaisePropertyChanged(nameof(HasBrushTarget));
        RaisePropertyChanged(nameof(BrushTargetLabel));
        RaisePropertyChanged(nameof(HasReusableShape));
        RaisePropertyChanged(nameof(ReusableShapeSourceLabel));
        RaisePropertyChanged(nameof(HasSelectedSavedShape));
        RaisePropertyChanged(nameof(HasSavedShapes));
        RaisePropertyChanged(nameof(SavedShapesHeader));
        RaisePropertyChanged(nameof(ExportScaleChoice));
        RaisePropertyChanged(nameof(ExportOutlineMode));
        RaisePropertyChanged(nameof(SourceImageLabel));
        RaisePropertyChanged(nameof(SourceImagePathLabel));
        RaisePropertyChanged(nameof(SourceImageFullPathLabel));
        RaisePropertyChanged(nameof(WindowTitle));
        RefreshSelectedCutoutInspectorPreview();
        PersistSettings();

        RefreshCommands();
    }

    private ExportOptionsModel CreateDefaultsForNewImage()
    {
        var preset = ExportPresetCatalog.Get(ExportPreset);
        if (preset.AppliesDefaults)
        {
            return preset.CreateOptions();
        }

        var defaults = Project.Defaults.DeepClone();
        if (defaults.TargetPixelSize == 0)
        {
            defaults.TargetPixelSize = -1;
        }

        return defaults;
    }

    private void PersistSettings()
    {
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Photo Cutter settings persist failed: {ex.Message}");
        }
    }

    private void RememberProjectFolder(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        _settings.LastOpenFolder = folder;
        PersistSettings();
    }

    private void RememberImageFolder(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        _settings.LastImageFolder = folder;
        PersistSettings();
    }
}
