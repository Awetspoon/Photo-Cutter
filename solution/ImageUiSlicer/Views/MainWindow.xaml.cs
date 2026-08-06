using System.Windows;
using System.Windows.Threading;
using ImageUiSlicer.ViewModels;

namespace ImageUiSlicer.Views;

public partial class MainWindow : Window
{
    private const double PaneSplitterWidth = 6;
    private CutoutGalleryWindow? _galleryWindow;
    private bool _syncingSelection;
    private bool _applyingPaneLayout;
    private bool _galleryRefreshPending;
    private const int PolygonEscapeClearHoldMilliseconds = 3000;
    private readonly DispatcherTimer _polygonEscapeHoldTimer = new();
    private bool _polygonEscapeHoldPending;
    private bool _polygonEscapeHoldTriggered;

    public MainWindow()
        : this(new MainViewModel())
    {
    }

    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        DataContext = viewModel;
        PreviewKeyDown += MainWindow_PreviewKeyDown;
        PreviewKeyUp += MainWindow_PreviewKeyUp;
        DataContextChanged += MainWindow_DataContextChanged;
        Loaded += MainWindow_Loaded;
        Deactivated += MainWindow_Deactivated;
        _polygonEscapeHoldTimer.Interval = TimeSpan.FromMilliseconds(PolygonEscapeClearHoldMilliseconds);
        _polygonEscapeHoldTimer.Tick += PolygonEscapeHoldTimer_Tick;
        HookViewModel(null, viewModel);
    }

    private MainViewModel VM => (MainViewModel)DataContext;

    private void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        HookViewModel(e.OldValue as MainViewModel, e.NewValue as MainViewModel);
    }

    private void HookViewModel(MainViewModel? oldViewModel, MainViewModel? newViewModel)
    {
        if (oldViewModel is not null)
        {
            oldViewModel.SelectionSyncRequested -= ViewModel_SelectionSyncRequested;
            oldViewModel.GalleryRefreshRequested -= ViewModel_GalleryRefreshRequested;
            oldViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        }

        if (newViewModel is not null)
        {
            newViewModel.SelectionSyncRequested += ViewModel_SelectionSyncRequested;
            newViewModel.GalleryRefreshRequested += ViewModel_GalleryRefreshRequested;
            newViewModel.PropertyChanged += ViewModel_PropertyChanged;
            ApplyTheme(newViewModel.IsLightMode);
            if (IsLoaded)
            {
                ApplyPaneLayout();
            }
        }
    }
}
