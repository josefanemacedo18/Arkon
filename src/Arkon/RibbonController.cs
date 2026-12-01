using System;
using System.Collections.Generic;
using System.Linq;
using Arkon.Core;
using Autodesk.Revit.UI;
using AW = Autodesk.Windows;
using RevitRibbonPanel = Autodesk.Revit.UI.RibbonPanel;

namespace Arkon
{
    /// <summary>
    /// Reads plugin tabs and panels from the Revit ribbon and shows or hides them.
    /// Panels are handled through the documented Revit API (RibbonPanel.Visible).
    /// Whole tabs are handled through AdWindows (RibbonTab.IsVisible), the library Revit's ribbon is built on.
    /// Native Revit tabs are never hidden.
    /// </summary>
    internal sealed class RibbonController
    {
        private readonly Dictionary<string, RevitRibbonPanel> _panels = new Dictionary<string, RevitRibbonPanel>(StringComparer.Ordinal);

        // Tabs already reported as missing. Apply runs on every view switch, so each one is logged once.
        private readonly HashSet<string> _reportedMissingTabs = new HashSet<string>(StringComparer.Ordinal);

        public RibbonSnapshot Discover(UIApplication uiApplication)
        {
            if (uiApplication is null) throw new ArgumentNullException(nameof(uiApplication));
            _panels.Clear();
            var groups = new List<RibbonGroup>();

            // Native tabs that the API lets plugins add panels to.
            AddHostGroup(groups, RibbonRules.AddInsHost, "Suplementos (Add-Ins)", () => uiApplication.GetRibbonPanels(Tab.AddIns));
            AddHostGroup(groups, RibbonRules.AnalyzeHost, "Analisar (Analyze)", () => uiApplication.GetRibbonPanels(Tab.Analyze));

            var ribbon = AW.ComponentManager.Ribbon;
            if (ribbon is null)
            {
                ArkonLog.Error("A ribbon do Revit não está disponível.");
                return new RibbonSnapshot(groups);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tab in ribbon.Tabs.ToList())
            {
                if (tab is null || tab.IsContextualTab) continue;
                var id = tab.Id ?? "";
                var title = tab.Title ?? "";
                if (RibbonRules.IsHostTab(id, title)) continue;

                var (tabName, panels) = ReadTabPanels(uiApplication, id, title);
                if (tabName is null || !seen.Add(tabName)) continue;

                var kind = RibbonRules.Classify(id, title, tab.IsContextualTab, panels.Count);
                if (kind == TabKind.Ignore) continue;

                var displayName = string.IsNullOrWhiteSpace(title) ? tabName : title;
                if (kind == TabKind.NativeWithPluginPanels) displayName += " (aba nativa)";
                groups.Add(new RibbonGroup(tabName, displayName, kind == TabKind.PluginTab, ToItems(tabName, panels)));
            }

            ArkonLog.Info($"Ribbon lida: {groups.Count} grupo(s), {_panels.Count} painel(is) de plugins.");
            return new RibbonSnapshot(groups);
        }

        /// <summary>Shows or hides every item of the snapshot to match <paramref name="hidden"/>.</summary>
        public void Apply(RibbonSnapshot snapshot, IReadOnlyCollection<string> hidden)
        {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            var hiddenSet = new HashSet<string>(hidden ?? Array.Empty<string>(), StringComparer.Ordinal);

            foreach (var group in snapshot.Groups)
            {
                foreach (var panel in group.Panels)
                {
                    SetPanelVisible(panel, !hiddenSet.Contains(panel.Key));
                }
                if (group.CanHideTab)
                {
                    SetTabVisible(group.TabName, !hiddenSet.Contains(group.Key));
                }
            }
        }

        private void AddHostGroup(List<RibbonGroup> groups, string tabName, string displayName, Func<IList<RevitRibbonPanel>> read)
        {
            IList<RevitRibbonPanel>? panels = null;
            try
            {
                panels = read();
            }
            catch (Exception ex)
            {
                ArkonLog.Error($"Não foi possível ler os painéis da aba {tabName}.", ex);
            }
            if (panels is null) return;

            var items = ToItems(tabName, panels);
            if (items.Count > 0) groups.Add(new RibbonGroup(tabName, displayName, canHideTab: false, items));
        }

        /// <summary>
        /// Asks the Revit API for the panels of a tab, first by its id, then by its title.
        /// The API only knows tabs and panels that plugins created, so native tabs yield nothing.
        /// </summary>
        private static (string? TabName, IList<RevitRibbonPanel> Panels) ReadTabPanels(UIApplication uiApplication, string id, string title)
        {
            foreach (var candidate in new[] { id, title })
            {
                if (string.IsNullOrWhiteSpace(candidate)) continue;
                try
                {
                    var panels = uiApplication.GetRibbonPanels(candidate);
                    if (panels != null && panels.Count > 0) return (candidate, panels);
                }
                catch (Exception)
                {
                    // Not a tab the API knows by this name (for example, a native tab): try the next name.
                }
            }
            return (null, Array.Empty<RevitRibbonPanel>());
        }

        private List<RibbonPanelItem> ToItems(string tabName, IEnumerable<RevitRibbonPanel> panels)
        {
            var items = new List<RibbonPanelItem>();
            foreach (var panel in panels)
            {
                if (panel is null) continue;
                string name;
                string title;
                try
                {
                    name = panel.Name ?? "";
                    title = panel.Title ?? "";
                }
                catch (Exception ex)
                {
                    ArkonLog.Error($"Painel ilegível na aba {tabName}.", ex);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name) || RibbonRules.IsArkonPanel(name)) continue;

                var item = new RibbonPanelItem(tabName, name, title);
                if (_panels.ContainsKey(item.Key)) continue;
                _panels[item.Key] = panel;
                items.Add(item);
            }
            return items;
        }

        private void SetPanelVisible(RibbonPanelItem item, bool visible)
        {
            if (!_panels.TryGetValue(item.Key, out var panel)) return;
            try
            {
                if (panel.Visible != visible) panel.Visible = visible;
            }
            catch (Exception ex)
            {
                ArkonLog.Error($"Não foi possível {(visible ? "mostrar" : "ocultar")} o painel {item.DisplayName}.", ex);
            }
        }

        private void SetTabVisible(string tabName, bool visible)
        {
            try
            {
                var ribbon = AW.ComponentManager.Ribbon;
                if (ribbon is null) return;

                var tab = FindTab(ribbon, tabName);
                if (tab is null)
                {
                    if (_reportedMissingTabs.Add(tabName)) ArkonLog.Error($"Aba {tabName} não encontrada na ribbon.");
                    return;
                }
                _reportedMissingTabs.Remove(tabName);
                if (RibbonRules.IsNativeTab(tab.Id, tab.Title)) return; // Safety net: never touch native tabs.
                if (tab.IsVisible == visible) return;

                if (!visible && tab.IsActive) ActivateAnotherTab(ribbon, tab);
                tab.IsVisible = visible;
            }
            catch (Exception ex)
            {
                ArkonLog.Error($"Não foi possível {(visible ? "mostrar" : "ocultar")} a aba {tabName}.", ex);
            }
        }

        private static AW.RibbonTab? FindTab(AW.RibbonControl ribbon, string tabName)
        {
            var tabs = ribbon.Tabs.Where(t => t != null && !t.IsContextualTab).ToList();
            return tabs.FirstOrDefault(t => string.Equals(t.Id, tabName, StringComparison.Ordinal))
                ?? tabs.FirstOrDefault(t => string.Equals(t.Title, tabName, StringComparison.Ordinal));
        }

        /// <summary>Moves the ribbon off a tab that is about to be hidden, so it is not left on an empty tab.</summary>
        private static void ActivateAnotherTab(AW.RibbonControl ribbon, AW.RibbonTab leaving)
        {
            var target = ribbon.Tabs.FirstOrDefault(t =>
                t != null && !ReferenceEquals(t, leaving) && t.IsVisible && t.IsEnabled && !t.IsContextualTab);
            if (target != null) ribbon.ActiveTab = target;
        }
    }
}
