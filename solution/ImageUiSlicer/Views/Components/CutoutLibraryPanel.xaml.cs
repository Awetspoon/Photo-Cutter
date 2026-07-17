using System.Windows;
using System.Windows.Controls;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.Views.Components;

public partial class CutoutLibraryPanel : UserControl
{
    public static readonly DependencyProperty CanFinalizePendingPolygonProperty =
        DependencyProperty.Register(
            nameof(CanFinalizePendingPolygon),
            typeof(bool),
            typeof(CutoutLibraryPanel),
            new PropertyMetadata(false));

    public CutoutLibraryPanel()
    {
        InitializeComponent();
    }

    public event RoutedEventHandler? CommitRequested;
    public event RoutedEventHandler? DeleteRequested;
    public event RoutedEventHandler? GalleryRequested;
    public event SelectionChangedEventHandler? CutoutSelectionChanged;

    public bool CanFinalizePendingPolygon
    {
        get => (bool)GetValue(CanFinalizePendingPolygonProperty);
        set => SetValue(CanFinalizePendingPolygonProperty, value);
    }

    public IEnumerable<CutoutModel> SelectedCutouts =>
        CutoutsList.SelectedItems.Cast<CutoutModel>();

    public void SetSelectedCutouts(IEnumerable<CutoutModel> cutouts)
    {
        CutoutsList.SelectedItems.Clear();
        foreach (var cutout in cutouts)
        {
            CutoutsList.SelectedItems.Add(cutout);
        }
    }

    private void Commit_Click(object sender, RoutedEventArgs e) => CommitRequested?.Invoke(this, e);

    private void Delete_Click(object sender, RoutedEventArgs e) => DeleteRequested?.Invoke(this, e);

    private void Gallery_Click(object sender, RoutedEventArgs e) => GalleryRequested?.Invoke(this, e);

    private void CutoutsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        CutoutSelectionChanged?.Invoke(this, e);
    }
}
