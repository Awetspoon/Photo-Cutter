using System.Windows;
using System.Windows.Input;
using ImageUiSlicer.Infrastructure;

namespace ImageUiSlicer.Views.Dialogs;

public partial class DroppedImagePickerWindow : Window
{
    public DroppedImagePickerWindow(IEnumerable<string> imagePaths, bool lightMode)
    {
        Choice = new DroppedImageChoiceModel(imagePaths);
        InitializeComponent();
        DataContext = Choice;
        ThemeResourceManager.Apply(Resources, lightMode);
    }

    public DroppedImageChoiceModel Choice { get; }

    private void OpenSelected_Click(object sender, RoutedEventArgs e)
    {
        ConfirmSelection();
    }

    private void ImageList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ConfirmSelection();
    }

    private void ConfirmSelection()
    {
        if (Choice.SelectedOption is not null)
        {
            DialogResult = true;
        }
    }
}
