using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private SavedShapeModel? _selectedSavedShape;
    private string _savedShapeNameDraft = string.Empty;

    public RelayCommand SaveSelectedShapeCommand { get; private set; } = null!;

    public RelayCommand RenameSavedShapeCommand { get; private set; } = null!;

    public RelayCommand DeleteSelectedSavedShapeCommand { get; private set; } = null!;

    public SavedShapeModel? SelectedSavedShape
    {
        get => _selectedSavedShape;
        set
        {
            if (!SetProperty(ref _selectedSavedShape, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(HasSelectedSavedShape));
            RaisePropertyChanged(nameof(SelectedSavedShapeSizeLabel));
            SavedShapeNameDraft = value?.Name ?? string.Empty;
            RefreshCommands();
        }
    }

    public string SavedShapeNameDraft
    {
        get => _savedShapeNameDraft;
        set
        {
            if (SetProperty(ref _savedShapeNameDraft, value))
            {
                RenameSavedShapeCommand?.RaiseCanExecuteChanged();
            }
        }
    }

    public string SelectedSavedShapeSizeLabel => SelectedSavedShape is null
        ? "No saved shape selected."
        : $"Exact size: {SelectedSavedShape.BBox.W} × {SelectedSavedShape.BBox.H} px";

    public bool HasSelectedSavedShape => SelectedSavedShape is not null;

    public bool HasSavedShapes => Project.SavedShapes.Count > 0;

    public string SavedShapesHeader => Project.SavedShapes.Count == 1
        ? "This workspace: 1 saved shape"
        : $"This workspace: {Project.SavedShapes.Count} saved shapes";

    public bool HasReusableShape =>
        (HasActiveSelection && GeometryHelper.IsValidGeometry(ActiveSelection.Geometry)) ||
        (HasSingleSelectedCutout &&
         PrimarySelectedCutout is not null &&
         GeometryHelper.IsValidGeometry(PrimarySelectedCutout.Geometry));

    public string ReusableShapeSourceLabel
    {
        get
        {
            if (!HasImage)
            {
                return "Open an image to create or reuse shapes.";
            }

            if (HasActiveSelection && GeometryHelper.IsValidGeometry(ActiveSelection.Geometry))
            {
                var bounds = GeometryHelper.ComputeBBox(ActiveSelection.Geometry.Points);
                return $"Ready: active outline ({bounds.W} × {bounds.H} px)";
            }

            if (HasSingleSelectedCutout &&
                PrimarySelectedCutout is not null &&
                GeometryHelper.IsValidGeometry(PrimarySelectedCutout.Geometry))
            {
                var bounds = GeometryHelper.ComputeBBox(PrimarySelectedCutout.Geometry.Points);
                return $"Ready: {PrimarySelectedCutout.Name} ({bounds.W} × {bounds.H} px)";
            }

            if (SelectedCutouts.Count > 1)
            {
                return "Select one cut-out only before saving it as a shape.";
            }

            return "Create an outline or select a committed cut-out first.";
        }
    }

    private void InitializeSavedShapeLibrary()
    {
        SaveSelectedShapeCommand = new RelayCommand(SaveSelectedCutoutAsShape, () => HasImage && HasReusableShape);
        RenameSavedShapeCommand = new RelayCommand(RenameSelectedSavedShape, CanRenameSelectedSavedShape);
        DeleteSelectedSavedShapeCommand = new RelayCommand(
            DeleteSelectedSavedShape,
            () => HasSelectedSavedShape);
        DuplicateSelectedCutoutCommand = new RelayCommand(
            DuplicateSelectedCutout,
            () => HasImage && HasSingleSelectedCutout);
        SyncSavedShapeSelectionWithProject();
    }

    private void OnRefreshCommands()
    {
        SaveSelectedShapeCommand?.RaiseCanExecuteChanged();
        RenameSavedShapeCommand?.RaiseCanExecuteChanged();
        DeleteSelectedSavedShapeCommand?.RaiseCanExecuteChanged();
        DuplicateSelectedCutoutCommand?.RaiseCanExecuteChanged();
    }

    private void SyncSavedShapeSelectionWithProject()
    {
        if (SelectedSavedShape is not null)
        {
            var matchingShape = Project.SavedShapes.FirstOrDefault(shape => shape.Id == SelectedSavedShape.Id);
            if (matchingShape is not null)
            {
                if (!ReferenceEquals(matchingShape, SelectedSavedShape))
                {
                    SelectedSavedShape = matchingShape;
                }

                return;
            }
        }

        SelectedSavedShape = Project.SavedShapes.FirstOrDefault();
    }
}
