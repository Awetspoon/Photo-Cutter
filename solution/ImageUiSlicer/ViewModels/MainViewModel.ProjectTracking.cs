using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private readonly HashSet<CutoutModel> _subscribedCutouts = new();
    private readonly HashSet<SavedShapeModel> _subscribedSavedShapes = new();

    private ObservableCollection<CutoutModel>? _attachedCutouts;
    private ObservableCollection<SavedShapeModel>? _attachedSavedShapes;

    private void AttachProject(ProjectModel project)
    {
        project.PropertyChanged += ProjectOnPropertyChanged;
        AttachCutoutCollection(project.Cutouts);
        AttachSavedShapeCollection(project.SavedShapes);
    }

    private void DetachProject(ProjectModel project)
    {
        project.PropertyChanged -= ProjectOnPropertyChanged;
        DetachCutoutCollection();
        DetachSavedShapeCollection();
    }

    private void AttachCutoutCollection(ObservableCollection<CutoutModel> cutouts)
    {
        if (ReferenceEquals(_attachedCutouts, cutouts))
        {
            return;
        }

        DetachCutoutCollection();
        _attachedCutouts = cutouts;
        _attachedCutouts.CollectionChanged += CutoutsOnCollectionChanged;
        SyncCutoutSubscriptions();
    }

    private void DetachCutoutCollection()
    {
        if (_attachedCutouts is not null)
        {
            _attachedCutouts.CollectionChanged -= CutoutsOnCollectionChanged;
            _attachedCutouts = null;
        }

        foreach (var cutout in _subscribedCutouts.ToList())
        {
            UnsubscribeCutout(cutout);
        }
    }

    private void AttachSavedShapeCollection(ObservableCollection<SavedShapeModel> savedShapes)
    {
        if (ReferenceEquals(_attachedSavedShapes, savedShapes))
        {
            return;
        }

        DetachSavedShapeCollection();
        _attachedSavedShapes = savedShapes;
        _attachedSavedShapes.CollectionChanged += SavedShapesOnCollectionChanged;
        SyncSavedShapeSubscriptions();
    }

    private void DetachSavedShapeCollection()
    {
        if (_attachedSavedShapes is not null)
        {
            _attachedSavedShapes.CollectionChanged -= SavedShapesOnCollectionChanged;
            _attachedSavedShapes = null;
        }

        foreach (var savedShape in _subscribedSavedShapes.ToList())
        {
            UnsubscribeSavedShape(savedShape);
        }
    }

    private void SubscribeCutout(CutoutModel cutout)
    {
        if (_subscribedCutouts.Add(cutout))
        {
            cutout.PropertyChanged += CutoutOnPropertyChanged;
        }
    }

    private void UnsubscribeCutout(CutoutModel cutout)
    {
        if (_subscribedCutouts.Remove(cutout))
        {
            cutout.PropertyChanged -= CutoutOnPropertyChanged;
        }
    }

    private void SyncCutoutSubscriptions()
    {
        var currentCutouts = _attachedCutouts?.ToHashSet() ?? new HashSet<CutoutModel>();
        foreach (var cutout in _subscribedCutouts.Where(item => !currentCutouts.Contains(item)).ToList())
        {
            UnsubscribeCutout(cutout);
        }

        foreach (var cutout in currentCutouts)
        {
            SubscribeCutout(cutout);
        }
    }

    private void SubscribeSavedShape(SavedShapeModel savedShape)
    {
        if (_subscribedSavedShapes.Add(savedShape))
        {
            savedShape.PropertyChanged += SavedShapeOnPropertyChanged;
        }
    }

    private void UnsubscribeSavedShape(SavedShapeModel savedShape)
    {
        if (_subscribedSavedShapes.Remove(savedShape))
        {
            savedShape.PropertyChanged -= SavedShapeOnPropertyChanged;
        }
    }

    private void SyncSavedShapeSubscriptions()
    {
        var currentSavedShapes = _attachedSavedShapes?.ToHashSet() ?? new HashSet<SavedShapeModel>();
        foreach (var savedShape in _subscribedSavedShapes.Where(item => !currentSavedShapes.Contains(item)).ToList())
        {
            UnsubscribeSavedShape(savedShape);
        }

        foreach (var savedShape in currentSavedShapes)
        {
            SubscribeSavedShape(savedShape);
        }
    }

    private void ProjectOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ProjectModel.ProjectName))
        {
            RaisePropertyChanged(nameof(WindowTitle));
        }

        if (e.PropertyName is nameof(ProjectModel.ShowCutoutsOverlay))
        {
            RaisePropertyChanged(nameof(ShowCutoutsOverlay));
        }

        if (e.PropertyName is nameof(ProjectModel.Cutouts))
        {
            AttachCutoutCollection(Project.Cutouts);
            UpdateComputedState();
            RequestGalleryRefresh();
        }

        if (e.PropertyName is nameof(ProjectModel.SavedShapes))
        {
            AttachSavedShapeCollection(Project.SavedShapes);
            SyncSavedShapeSelectionWithProject();
            RefreshShapeLibraryOptions();
            RaisePropertyChanged(nameof(HasSavedShapes));
            RaisePropertyChanged(nameof(SavedShapesHeader));
            RefreshCommands();
        }
    }

    private void CutoutsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            SyncCutoutSubscriptions();
        }
        else
        {
            if (e.OldItems is not null)
            {
                foreach (CutoutModel cutout in e.OldItems)
                {
                    UnsubscribeCutout(cutout);
                }
            }

            if (e.NewItems is not null)
            {
                foreach (CutoutModel cutout in e.NewItems)
                {
                    SubscribeCutout(cutout);
                    UpdateCutoutPreview(cutout, notifyGallery: false);
                }
            }
        }

        UpdateComputedState();
        RequestGalleryRefresh();
    }

    private void SavedShapesOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            SyncSavedShapeSubscriptions();
        }
        else
        {
            if (e.OldItems is not null)
            {
                foreach (SavedShapeModel savedShape in e.OldItems)
                {
                    UnsubscribeSavedShape(savedShape);
                }
            }

            if (e.NewItems is not null)
            {
                foreach (SavedShapeModel savedShape in e.NewItems)
                {
                    SubscribeSavedShape(savedShape);
                }
            }
        }

        SyncSavedShapeSelectionWithProject();
        RefreshShapeLibraryOptions();
        RaisePropertyChanged(nameof(HasSavedShapes));
        RaisePropertyChanged(nameof(SavedShapesHeader));
        RefreshCommands();
        if (!_suspendDirtyTracking)
        {
            MarkDirty(touchProjectTimestamp: false);
        }
    }

    private void SavedShapeOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SavedShapeModel.Name) or
            nameof(SavedShapeModel.Geometry) or
            nameof(SavedShapeModel.BBox)))
        {
            return;
        }

        var selectedShapeId = SelectedShapeLibraryOption?.SavedShape?.Id;
        RefreshShapeLibraryOptions(selectedShapeId);
        if (sender is SavedShapeModel changedShape &&
            ReferenceEquals(changedShape, SelectedSavedShape))
        {
            if (e.PropertyName == nameof(SavedShapeModel.Name))
            {
                SavedShapeNameDraft = changedShape.Name;
            }

            RaisePropertyChanged(nameof(SelectedSavedShapeSizeLabel));
            RaisePropertyChanged(nameof(HasSelectedSavedShape));
        }

        RefreshCommands();
        if (!_suspendDirtyTracking)
        {
            MarkDirty(touchProjectTimestamp: false);
        }
    }

    private void CutoutOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_suspendDirtyTracking)
        {
            return;
        }

        if (sender is CutoutModel cutout && e.PropertyName is nameof(CutoutModel.Geometry) or nameof(CutoutModel.BBox) or nameof(CutoutModel.Export))
        {
            RaisePropertyChanged(nameof(SelectedCutoutBounds));
            RaisePropertyChanged(nameof(SelectedCutoutSize));
            RaisePropertyChanged(nameof(SelectedCutoutMode));
            UpdateCutoutPreview(cutout);
            RefreshSelectedCutoutInspectorPreview();
        }
        else if (e.PropertyName is nameof(CutoutModel.Name) or nameof(CutoutModel.IsVisible) or nameof(CutoutModel.AutoConfidence))
        {
            RequestGalleryRefresh();
        }

        if (e.PropertyName is nameof(CutoutModel.Name) or nameof(CutoutModel.IsVisible) or nameof(CutoutModel.BBox) or nameof(CutoutModel.Geometry) or nameof(CutoutModel.Export) or nameof(CutoutModel.Notes))
        {
            MarkDirty(touchProjectTimestamp: false);
        }
    }
}
