using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using ImageUiSlicer.Models;
using ImageUiSlicer.ViewModels;

namespace ImageUiSlicer.Views;

public partial class SkiaCanvasView
{
    private readonly HashSet<CutoutModel> _observedCutouts = new();
    private MainViewModel? _viewModel;
    private ProjectModel? _observedProject;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldViewModel)
        {
            oldViewModel.PropertyChanged -= ViewModelOnPropertyChanged;
            UnobserveProject(_observedProject);
        }

        _viewModel = e.NewValue as MainViewModel;
        _controller.Attach(_viewModel);
        UpdatePendingPolygonState();
        if (_viewModel is null)
        {
            _observedProject = null;
            return;
        }

        _viewModel.PropertyChanged += ViewModelOnPropertyChanged;
        ObserveProject(_viewModel.Project);
        InvalidateCanvas();
    }

    private void ViewModelOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        if (e.PropertyName == nameof(MainViewModel.Project))
        {
            UnobserveProject(_observedProject);
            ObserveProject(_viewModel.Project);
        }

        if (e.PropertyName == nameof(MainViewModel.ActiveTool))
        {
            _controller.NotifyToolChanged();
            UpdatePendingPolygonState();
        }

        InvalidateCanvas();
    }

    private void ObserveProject(ProjectModel project)
    {
        _observedProject = project;
        _observedProject.Cutouts.CollectionChanged += CutoutsOnCollectionChanged;
        SynchronizeCutoutSubscriptions(_observedProject.Cutouts);
    }

    private void UnobserveProject(ProjectModel? project)
    {
        if (project is null)
        {
            return;
        }

        project.Cutouts.CollectionChanged -= CutoutsOnCollectionChanged;
        ClearCutoutSubscriptions();
        if (ReferenceEquals(_observedProject, project))
        {
            _observedProject = null;
        }
    }

    private void CutoutsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            SynchronizeCutoutSubscriptions(_observedProject?.Cutouts ?? []);
            InvalidateCanvas();
            return;
        }

        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            InvalidateCanvas();
            return;
        }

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
            }
        }

        InvalidateCanvas();
    }

    private void CutoutOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        InvalidateCanvas();
    }

    private void SynchronizeCutoutSubscriptions(IEnumerable<CutoutModel> cutouts)
    {
        var currentCutouts = cutouts.ToHashSet();
        foreach (var removedCutout in _observedCutouts.Except(currentCutouts).ToList())
        {
            UnsubscribeCutout(removedCutout);
        }

        foreach (var cutout in cutouts)
        {
            SubscribeCutout(cutout);
        }
    }

    private void SubscribeCutout(CutoutModel cutout)
    {
        if (_observedCutouts.Add(cutout))
        {
            cutout.PropertyChanged += CutoutOnPropertyChanged;
        }
    }

    private void UnsubscribeCutout(CutoutModel cutout)
    {
        if (_observedCutouts.Remove(cutout))
        {
            cutout.PropertyChanged -= CutoutOnPropertyChanged;
        }
    }

    private void ClearCutoutSubscriptions()
    {
        foreach (var cutout in _observedCutouts.ToList())
        {
            UnsubscribeCutout(cutout);
        }
    }
}
