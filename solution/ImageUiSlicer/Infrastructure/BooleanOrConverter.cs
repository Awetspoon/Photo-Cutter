using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ImageUiSlicer.Infrastructure;

public sealed class BooleanOrConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        return values.Any(value => value is true);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return targetTypes.Select(_ => DependencyProperty.UnsetValue).ToArray();
    }
}
