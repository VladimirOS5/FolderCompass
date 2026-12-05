using System.Windows;

namespace FolderCompass.Services;

/// <summary>
/// Переключение тем на лету: подменяет словарь-тему в MergedDictionaries приложения.
/// Стили используют DynamicResource, поэтому все элементы перекрашиваются мгновенно.
/// </summary>
public static class ThemeService
{
    public const string Light = "light";
    public const string Dark = "dark";

    public static void Apply(string theme)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;

        for (int i = dictionaries.Count - 1; i >= 0; i--)
        {
            var source = dictionaries[i].Source?.OriginalString ?? "";
            if (source.Contains("LightTheme") || source.Contains("DarkTheme"))
                dictionaries.RemoveAt(i);
        }

        var name = theme == Dark ? "DarkTheme" : "LightTheme";
        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"Themes/{name}.xaml", UriKind.Relative)
        });
    }
}