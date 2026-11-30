using System;
using System.Text;

namespace Arkon.Core
{
    /// <summary>
    /// Builds the stable keys under which the visibility of a ribbon tab or panel is saved.
    /// Keys are compared ordinally (case-sensitive), matching Revit's own tab and panel names.
    /// </summary>
    public static class ItemKey
    {
        public const string TabPrefix = "tab:";
        public const string PanelPrefix = "panel:";
        public const string HostPrefix = "host:";

        /// <summary>Key of a whole plugin tab.</summary>
        public static string ForTab(string tabName) => TabPrefix + Escape(tabName);

        /// <summary>Key of one panel, identified by its tab and its internal name.</summary>
        public static string ForPanel(string tabName, string panelName) =>
            PanelPrefix + Escape(tabName) + "/" + Escape(panelName);

        /// <summary>Key of a native tab that only groups plugin panels. Never hidden itself.</summary>
        public static string ForHost(string tabName) => HostPrefix + Escape(tabName);

        public static bool IsTab(string key) => key.StartsWith(TabPrefix, StringComparison.Ordinal);

        public static bool IsPanel(string key) => key.StartsWith(PanelPrefix, StringComparison.Ordinal);

        /// <summary>
        /// Escapes "/" and "\" so that a tab named "A/B" with panel "C" never collides
        /// with a tab "A" holding a panel "B/C".
        /// </summary>
        private static string Escape(string value)
        {
            if (value is null) throw new ArgumentNullException(nameof(value));
            var trimmed = value.Trim();
            var sb = new StringBuilder(trimmed.Length + 4);
            foreach (var c in trimmed)
            {
                if (c == '\\' || c == '/') sb.Append('\\');
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
