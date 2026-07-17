using System.Windows;

namespace ImageUiSlicer.Infrastructure;

public static class ThemeResourceManager
{
    private static readonly Uri DarkThemeSource =
        new("/ImageUiSlicer;component/Themes/DarkTheme.xaml", UriKind.RelativeOrAbsolute);

    private static readonly Uri LightThemeSource =
        new("/ImageUiSlicer;component/Themes/LightTheme.xaml", UriKind.RelativeOrAbsolute);

    public static void Apply(ResourceDictionary resources, bool lightMode)
    {
        ArgumentNullException.ThrowIfNull(resources);

        var requestedSource = lightMode ? LightThemeSource : DarkThemeSource;
        var existingIndex = FindThemeDictionaryIndex(resources.MergedDictionaries);
        if (existingIndex >= 0 &&
            Uri.Compare(
                resources.MergedDictionaries[existingIndex].Source,
                requestedSource,
                UriComponents.Path,
                UriFormat.Unescaped,
                StringComparison.OrdinalIgnoreCase) == 0)
        {
            return;
        }

        var replacement = new ResourceDictionary { Source = requestedSource };
        if (existingIndex >= 0)
        {
            resources.MergedDictionaries[existingIndex] = replacement;
            return;
        }

        resources.MergedDictionaries.Insert(0, replacement);
    }

    private static int FindThemeDictionaryIndex(IList<ResourceDictionary> dictionaries)
    {
        for (var index = 0; index < dictionaries.Count; index++)
        {
            var path = dictionaries[index].Source?.OriginalString;
            if (path is not null &&
                (path.EndsWith("/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 path.EndsWith("/LightTheme.xaml", StringComparison.OrdinalIgnoreCase)))
            {
                return index;
            }
        }

        return -1;
    }
}
