using System.Windows;
using System.Windows.Controls;

namespace ImageUiSlicer.Views.Components;

public partial class ExportBar : UserControl
{
    public ExportBar()
    {
        InitializeComponent();
    }

    public event RoutedEventHandler? BrowseRequested;

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        BrowseRequested?.Invoke(this, e);
    }
}
