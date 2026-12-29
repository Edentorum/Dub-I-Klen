using System.Windows;
using Microsoft.Win32;

namespace DubIKlen.Services;

public static class ThemeService
{
    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int i) return i == 0;
        }
        catch
        {
            // ignore
        }
        return false;
    }

    public static void ApplyTheme(bool dark)
    {
        var app = Application.Current;
        if (app == null) return;

        var source = dark ? "Resources/Themes/Dark.xaml" : "Resources/Themes/Light.xaml";
        var dict = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
        var merged = app.Resources.MergedDictionaries;

        for (var i = 0; i < merged.Count; i++)
        {
            var candidate = merged[i];
            if ((candidate.Source != null && candidate.Source.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase))
                || candidate.Contains("Brush.Window"))
            {
                merged[i] = dict;
                return;
            }
        }
        merged.Insert(0, dict);
    }
}
