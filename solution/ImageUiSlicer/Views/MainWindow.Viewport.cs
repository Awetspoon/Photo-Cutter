using System.Windows;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void FitView_Click(object sender, RoutedEventArgs e)
    {
        CanvasHost.FitToView();
        VM.StatusText = "Image fitted to the preview. Export size is unchanged.";
        CanvasHost.FocusCanvas();
    }

    private void ZoomActual_Click(object sender, RoutedEventArgs e)
    {
        CanvasHost.ZoomActualPixels();
        VM.StatusText = "View reset to 100%. One image pixel equals one preview pixel.";
        CanvasHost.FocusCanvas();
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        CanvasHost.ZoomIn();
        VM.StatusText = $"View {VM.ZoomText}. Export size is unchanged.";
        CanvasHost.FocusCanvas();
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        CanvasHost.ZoomOut();
        VM.StatusText = $"View {VM.ZoomText}. Export size is unchanged.";
        CanvasHost.FocusCanvas();
    }
}
