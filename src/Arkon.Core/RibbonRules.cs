using System;
using System.Collections.Generic;

namespace Arkon.Core
{
    /// <summary>How Arkon treats one tab found on the Revit ribbon.</summary>
    public enum TabKind
    {
        /// <summary>Not listed: contextual, native without plugin panels, or empty.</summary>
        Ignore,

        /// <summary>A tab created by a plugin: the whole tab and each of its panels can be hidden.</summary>
        PluginTab,

        /// <summary>A native Revit tab that holds plugin panels: only those panels can be hidden, never the tab.</summary>
        NativeWithPluginPanels,
    }

    /// <summary>
    /// Rules that decide what Arkon may hide. Native Revit tabs are never hidden.
    /// </summary>
    public static class RibbonRules
    {
        /// <summary>Name of Arkon's own panel, which is never listed and never hidden.</summary>
        public const string ArkonPanelName = "Arkon";

        /// <summary>Stable names used for the two native tabs that the Revit API lets plugins add panels to.</summary>
        public const string AddInsHost = "Add-Ins";
        public const string AnalyzeHost = "Analyze";

        // Names (ids and titles, English and Portuguese) of Revit's native tabs.
        // A tab on this list is never hidden as a whole, even if a plugin added panels to it.
        private static readonly HashSet<string> NativeTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Architecture", "Arquitetura",
            "Structure", "Estrutura",
            "Steel", "Aço",
            "Precast", "Pré-moldado", "Pré-moldados",
            "Systems", "Sistemas",
            "Insert", "Inserir",
            "Annotate", "Anotar",
            "Analyze", "Analisar",
            "Massing & Site", "Massa e terreno", "Massa e local",
            "Site", "Terreno",
            "Collaborate", "Colaborar",
            "View", "Vista", "Exibir",
            "Manage", "Gerenciar",
            "Add-Ins", "Add-ins", "Suplementos",
            "Modify", "Modificar",
            "Create", "Criar",
            "Fabrication", "Fabricação",
            "Family Editor", "Editor de família",
            "In-Place Model", "Modelo no local",
            "Quick Access Toolbar",
        };

        private static readonly HashSet<string> AddInsAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Add-Ins", "Add-ins", "AddIns", "Suplementos",
        };

        private static readonly HashSet<string> AnalyzeAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Analyze", "Analisar",
        };

        public static bool IsNativeTab(string? id, string? title) =>
            Matches(NativeTabs, id) || Matches(NativeTabs, title);

        /// <summary>
        /// True for the Add-Ins and Analyze tabs, whose plugin panels Arkon reads through the
        /// Revit API's Tab enumeration instead of by name.
        /// </summary>
        public static bool IsHostTab(string? id, string? title) =>
            Matches(AddInsAliases, id) || Matches(AddInsAliases, title) ||
            Matches(AnalyzeAliases, id) || Matches(AnalyzeAliases, title);

        public static bool IsArkonPanel(string? panelName) =>
            string.Equals(panelName?.Trim(), ArkonPanelName, StringComparison.Ordinal);

        /// <summary>
        /// Classifies a ribbon tab. <paramref name="pluginPanelCount"/> is how many panels the Revit API
        /// reports for the tab; the API only ever reports panels that plugins created.
        /// </summary>
        public static TabKind Classify(string? id, string? title, bool isContextual, int pluginPanelCount)
        {
            if (isContextual) return TabKind.Ignore;
            if (pluginPanelCount <= 0) return TabKind.Ignore;
            if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(title)) return TabKind.Ignore;
            return IsNativeTab(id, title) ? TabKind.NativeWithPluginPanels : TabKind.PluginTab;
        }

        private static bool Matches(HashSet<string> set, string? value) =>
            !string.IsNullOrWhiteSpace(value) && set.Contains(value.Trim());
    }
}
