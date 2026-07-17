using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.ViewModels;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsLightMode) && sender is MainViewModel viewModel)
        {
            ApplyTheme(viewModel.IsLightMode);
            _galleryWindow?.ApplyTheme(viewModel.IsLightMode);
        }
    }

    private void ApplyTheme(bool lightMode)
    {
        ThemeResourceManager.Apply(Resources, lightMode);
    }

    private void ViewModel_GalleryRefreshRequested(object? sender, EventArgs e)
    {
        ScheduleGalleryRefresh();
    }

    private void ScheduleGalleryRefresh()
    {
        if (_galleryRefreshPending || _galleryWindow is null || !_galleryWindow.IsVisible)
        {
            return;
        }

        _galleryRefreshPending = true;
        Dispatcher.BeginInvoke(() =>
        {
            _galleryRefreshPending = false;
            RefreshGalleryWindow(activateIfVisible: false);
        }, DispatcherPriority.Background);
    }

    private void RefreshGalleryWindow(bool activateIfVisible)
    {
        if (_galleryWindow is null || !_galleryWindow.IsVisible)
        {
            return;
        }

        _galleryWindow.UpdateItems(VM.BuildGalleryPreviewItems());

        if (activateIfVisible && _galleryWindow.IsVisible)
        {
            _galleryWindow.Activate();
        }
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyTheme(VM.IsLightMode);
        ApplyPaneLayout();
    }

    private void TogglePreviewFocus_Click(object sender, RoutedEventArgs e)
    {
        if (!VM.IsPreviewFocusMode)
        {
            PersistVisiblePaneWidths();
        }

        VM.SetPreviewFocusMode(!VM.IsPreviewFocusMode);
        ApplyPaneLayout();
        CanvasHost.FocusCanvas();
    }

    private void PaneSplitter_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        PersistVisiblePaneWidths();
        ApplyPaneLayout();
    }

    private void PaneSplitter_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        PersistVisiblePaneWidths();
        ApplyPaneLayout();
    }

    private void ApplyPaneLayout()
    {
        if (DataContext is not MainViewModel)
        {
            return;
        }

        _applyingPaneLayout = true;
        try
        {
            var isFocused = VM.IsPreviewFocusMode;
            LeftPaneCard.Visibility = isFocused ? Visibility.Collapsed : Visibility.Visible;
            RightPaneCard.Visibility = isFocused ? Visibility.Collapsed : Visibility.Visible;
            LeftPaneSplitter.Visibility = isFocused ? Visibility.Collapsed : Visibility.Visible;
            RightPaneSplitter.Visibility = isFocused ? Visibility.Collapsed : Visibility.Visible;
            LeftPaneColumn.MinWidth = isFocused ? 0 : LeftPaneCard.MinWidth;
            RightPaneColumn.MinWidth = isFocused ? 0 : RightPaneCard.MinWidth;
            LeftPaneColumn.Width = isFocused ? new GridLength(0) : new GridLength(VM.LeftPaneWidth);
            LeftSplitterColumn.Width = isFocused ? new GridLength(0) : new GridLength(PaneSplitterWidth);
            RightSplitterColumn.Width = isFocused ? new GridLength(0) : new GridLength(PaneSplitterWidth);
            RightPaneColumn.Width = isFocused ? new GridLength(0) : new GridLength(VM.RightPaneWidth);
        }
        finally
        {
            _applyingPaneLayout = false;
        }
    }

    private void PersistVisiblePaneWidths()
    {
        if (_applyingPaneLayout || VM.IsPreviewFocusMode)
        {
            return;
        }

        VM.StorePaneWidths(LeftPaneColumn.ActualWidth, RightPaneColumn.ActualWidth);
    }

    private void OpenGallery_Click(object sender, RoutedEventArgs e)
    {
        if (VM.SourceBitmap is null)
        {
            MessageBox.Show(this, "Open an image first, then save a cut-out to see it in the gallery.", "Photo Cutter", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (_galleryWindow is null)
        {
            _galleryWindow = new CutoutGalleryWindow(VM.IsLightMode)
            {
                Owner = this,
            };
            _galleryWindow.Closed += (_, _) =>
            {
                _galleryWindow = null;
                _galleryRefreshPending = false;
            };
        }

        if (_galleryWindow.IsVisible)
        {
            RefreshGalleryWindow(activateIfVisible: true);
            return;
        }

        _galleryWindow.Show();
        RefreshGalleryWindow(activateIfVisible: false);
    }
}
