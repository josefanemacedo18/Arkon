using System.Windows;
using System.Windows.Media;
using Autodesk.Revit.UI;

namespace Arkon.UI
{
    /// <summary>Follows Revit's light or dark theme by swapping the page's colour resources.</summary>
    internal static class ThemeService
    {
        public static void Apply(FrameworkElement page, UITheme theme)
        {
            var dark = theme == UITheme.Dark;
            Set(page, "ArkonBg", dark ? "#2B2F36" : "#F5F6F7");
            Set(page, "ArkonSurface", dark ? "#333A44" : "#FFFFFF");
            Set(page, "ArkonFg", dark ? "#E6E9ED" : "#1F2328");
            Set(page, "ArkonMuted", dark ? "#A0A8B3" : "#5F6B76");
            Set(page, "ArkonBorder", dark ? "#4A5260" : "#D0D5DB");
            Set(page, "ArkonHover", dark ? "#3D4552" : "#E8ECF0");
            Set(page, "ArkonAccent", dark ? "#5AA2E8" : "#2B6CB0");
            Set(page, "ArkonAccentFg", dark ? "#10161D" : "#FFFFFF");
        }

        private static void Set(FrameworkElement page, string key, string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            page.Resources[key] = brush;
        }
    }
}
