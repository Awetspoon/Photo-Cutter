using System.Windows;
using System.Windows.Controls;

namespace ImageUiSlicer.Views.Components;

public partial class EditorHeader : UserControl
{
    public EditorHeader()
    {
        InitializeComponent();
    }

    public event RoutedEventHandler? OpenRequested;
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? SaveAsRequested;
    public event RoutedEventHandler? ZoomOutRequested;
    public event RoutedEventHandler? ZoomInRequested;
    public event RoutedEventHandler? FitRequested;
    public event RoutedEventHandler? ActualPixelsRequested;
    public event RoutedEventHandler? PreviewFocusRequested;

    private void Open_Click(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(this, e);

    private void Save_Click(object sender, RoutedEventArgs e) => SaveRequested?.Invoke(this, e);

    private void SaveAs_Click(object sender, RoutedEventArgs e) => SaveAsRequested?.Invoke(this, e);

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => ZoomOutRequested?.Invoke(this, e);

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => ZoomInRequested?.Invoke(this, e);

    private void Fit_Click(object sender, RoutedEventArgs e) => FitRequested?.Invoke(this, e);

    private void ActualPixels_Click(object sender, RoutedEventArgs e) => ActualPixelsRequested?.Invoke(this, e);

    private void PreviewFocus_Click(object sender, RoutedEventArgs e) => PreviewFocusRequested?.Invoke(this, e);

    private void ViewSettings_Click(object sender, RoutedEventArgs e)
    {
        ViewSettingsPopup.IsOpen = !ViewSettingsPopup.IsOpen;
    }
}
