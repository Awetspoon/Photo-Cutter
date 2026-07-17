using System.ComponentModel;
using System.Windows;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Presentation.Preview;

namespace ImageUiSlicer.Views;

public partial class CutoutGalleryWindow : Window
{
    private bool _allowClose;

    public CutoutGalleryWindow(bool lightMode)
    {
        InitializeComponent();
        ApplyTheme(lightMode);
        Closing += CutoutGalleryWindow_Closing;
    }

    public void ApplyTheme(bool lightMode)
    {
        ThemeResourceManager.Apply(Resources, lightMode);
    }

    public void UpdateItems(IReadOnlyList<CutoutPreviewItem> items)
    {
        if (!IsVisible)
        {
            return;
        }

        GalleryItemsControl.ItemsSource = items;
        GalleryCountText.Text = items.Count == 1 ? "1 cut-out" : $"{items.Count} cut-outs";
        var hasItems = items.Count > 0;
        EmptyStatePanel.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
        GalleryScrollViewer.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
    }

    public void CloseForShutdown()
    {
        _allowClose = true;
        Close();
    }

    private void CutoutGalleryWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        e.Cancel = true;
        Hide();
    }
}
