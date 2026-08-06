using System.Collections.ObjectModel;
using ImageUiSlicer.CanvasEngine.Contracts;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;
using ImageUiSlicer.Presentation.Preview;
using ImageUiSlicer.Services;
using ImageUiSlicer.Services.Contracts;
using ImageUiSlicer.Workflows.Exporting;
using SkiaSharp;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel : ObservableObject, ICanvasEditorContext
{
    private ProjectModel _project = new();
    private SelectionModel _activeSelection = new();
    private string _statusText = "Open an image, then use Shape Cut, Draw Around, or Click Around to create your first cut-out.";
    private bool _isDirty;
    private bool _suspendDirtyTracking;

    public MainViewModel()
        : this(
            new SettingsService(),
            new ProjectService(),
            new ImageService(),
            new ExportBatchCoordinator(),
            new CutoutPreviewFactory())
    {
    }

    public MainViewModel(
        ISettingsService settingsService,
        IProjectService? projectService = null,
        IImageService? imageService = null,
        IExportBatchCoordinator? exportBatchCoordinator = null,
        ICutoutPreviewFactory? cutoutPreviewFactory = null)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _projectService = projectService ?? new ProjectService();
        _imageService = imageService ?? new ImageService();
        _exportBatchCoordinator = exportBatchCoordinator ?? new ExportBatchCoordinator();
        _cutoutPreviewFactory = cutoutPreviewFactory ?? new CutoutPreviewFactory();
        _settings = _settingsService.Load();
        InitializeLayoutPreferences();
        _exportFolder = _settings.DefaultExportFolder;
        _exportNamingMode = _settings.LastExportNamingMode;
        _exportPrefix = _settings.LastExportPrefix;
        _exportPreset = NormalizeExportPreset(_settings.LastExportPreset);
        SelectedCutouts = new ObservableCollection<CutoutModel>();
        AttachProject(Project);

        ExportAllCommand = new AsyncRelayCommand(
            cancellationToken => ExportCutoutsAsync(selectedCutouts: null, cancellationToken),
            () => IsNotBusy && HasImage && Project.Cutouts.Count > 0 && !string.IsNullOrWhiteSpace(ExportFolder));
        ExportSelectedCommand = new AsyncRelayCommand(
            cancellationToken => ExportCutoutsAsync(SelectedCutouts, cancellationToken),
            () => IsNotBusy && HasImage && SelectedCutouts.Count > 0 && !string.IsNullOrWhiteSpace(ExportFolder));
        CancelOperationCommand = new RelayCommand(CancelCurrentOperation, () => IsBusy);
        CommitSelectionCommand = new RelayCommand(CommitSelection, () => CanCommitOrFinalizeSelection);
        ClearSelectionCommand = new RelayCommand(() => ClearActiveSelection(), () => HasActiveSelection);
        DeleteSelectedCommand = new RelayCommand(DeleteSelectedCutouts, () => SelectedCutouts.Count > 0);
        MoveUpCommand = new RelayCommand(MoveUp, CanMoveUp);
        MoveDownCommand = new RelayCommand(MoveDown, CanMoveDown);
        UndoCommand = new RelayCommand(Undo, () => _undoStack.Count > 0);
        RedoCommand = new RelayCommand(Redo, () => _redoStack.Count > 0);

        InitializeShapeTool();
        InitializeCutoutNaming();
        InitializeSavedShapeLibrary();
        ApplyExportPreset(ExportPreset, markDirty: false, applyToExistingCutouts: false);
        SyncProjectExportSettings();
        RefreshSelectedCutoutInspectorPreview();

        UpdateComputedState();
    }

    public event EventHandler? SelectionSyncRequested;

    public ProjectModel Project
    {
        get => _project;
        private set
        {
            if (ReferenceEquals(_project, value))
            {
                return;
            }

            DetachProject(_project);
            _project = value;
            AttachProject(_project);
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(ShowCutoutsOverlay));
        }
    }

    public SelectionModel ActiveSelection
    {
        get => _activeSelection;
        private set
        {
            if (SetProperty(ref _activeSelection, value))
            {
                RaisePropertyChanged(nameof(HasActiveSelection));
                RaisePropertyChanged(nameof(CanCommitOrFinalizeSelection));
                RaisePropertyChanged(nameof(HasBrushTarget));
                RaisePropertyChanged(nameof(BrushTargetLabel));
                RaisePropertyChanged(nameof(ActiveSelectionMode));
                RaisePropertyChanged(nameof(ActiveSelectionPointCount));
                RaisePropertyChanged(nameof(HasReusableShape));
                RaisePropertyChanged(nameof(ReusableShapeSourceLabel));
            }
        }
    }

    public ObservableCollection<CutoutModel> SelectedCutouts { get; }

    public CutoutModel? PrimarySelectedCutout => SelectedCutouts.FirstOrDefault();

    public RelayCommand CommitSelectionCommand { get; }

    public RelayCommand ClearSelectionCommand { get; }

    public RelayCommand DeleteSelectedCommand { get; }

    public RelayCommand MoveUpCommand { get; }

    public RelayCommand MoveDownCommand { get; }

    public RelayCommand UndoCommand { get; }

    public RelayCommand RedoCommand { get; }

    public SKBitmap? SourceBitmap => _sourceBitmap;

    public bool HasImage => _sourceBitmap is not null;

    public bool HasActiveSelection => ActiveSelection.HasSelection;

    public bool CanCommitOrFinalizeSelection =>
        HasImage &&
        HasActiveSelection &&
        WorkspacePolicy.CanAddCutout(Project.Cutouts.Count);

    public bool HasSelectedCutout => PrimarySelectedCutout is not null;

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (SetProperty(ref _isDirty, value))
            {
                RaisePropertyChanged(nameof(WindowTitle));
            }
        }
    }

    public string WindowTitle => IsDirty
        ? $"Photo Cutter - {Project.ProjectName} *"
        : $"Photo Cutter - {Project.ProjectName}";

    public void HandleProjectOrderChanged()
    {
        MarkDirty("Cut-out order updated.", touchProjectTimestamp: false);
        RefreshCommands();
    }

    public void MarkDirty(string? statusText = null, bool touchProjectTimestamp = true)
    {
        if (_suspendDirtyTracking)
        {
            return;
        }

        if (touchProjectTimestamp)
        {
            Project.ModifiedUtc = DateTime.UtcNow;
        }

        IsDirty = true;
        if (!string.IsNullOrWhiteSpace(statusText))
        {
            StatusText = statusText;
        }
    }

}

