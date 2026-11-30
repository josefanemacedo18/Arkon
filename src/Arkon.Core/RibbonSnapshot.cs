using System;
using System.Collections.Generic;
using System.Linq;

namespace Arkon.Core
{
    /// <summary>A plugin panel found on the ribbon.</summary>
    public sealed class RibbonPanelItem
    {
        public RibbonPanelItem(string tabName, string panelName, string displayName)
        {
            TabName = tabName ?? throw new ArgumentNullException(nameof(tabName));
            PanelName = panelName ?? throw new ArgumentNullException(nameof(panelName));
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? panelName : displayName.Trim();
            Key = ItemKey.ForPanel(tabName, panelName);
        }

        public string Key { get; }
        public string TabName { get; }
        public string PanelName { get; }
        public string DisplayName { get; }
    }

    /// <summary>
    /// A tab as shown in Arkon: either a plugin tab (hideable) or a native tab that
    /// groups plugin panels (only its panels are hideable).
    /// </summary>
    public sealed class RibbonGroup
    {
        public RibbonGroup(string tabName, string displayName, bool canHideTab, IEnumerable<RibbonPanelItem> panels)
        {
            TabName = tabName ?? throw new ArgumentNullException(nameof(tabName));
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? tabName : displayName.Trim();
            CanHideTab = canHideTab;
            Panels = (panels ?? throw new ArgumentNullException(nameof(panels))).ToList().AsReadOnly();
            Key = canHideTab ? ItemKey.ForTab(tabName) : ItemKey.ForHost(tabName);
        }

        public string Key { get; }
        public string TabName { get; }
        public string DisplayName { get; }
        public bool CanHideTab { get; }
        public IReadOnlyList<RibbonPanelItem> Panels { get; }
    }

    /// <summary>What Arkon found on the ribbon at the last scan.</summary>
    public sealed class RibbonSnapshot
    {
        public static readonly RibbonSnapshot Empty = new RibbonSnapshot(Array.Empty<RibbonGroup>());

        public RibbonSnapshot(IEnumerable<RibbonGroup> groups)
        {
            Groups = (groups ?? throw new ArgumentNullException(nameof(groups))).ToList().AsReadOnly();
        }

        public IReadOnlyList<RibbonGroup> Groups { get; }

        /// <summary>
        /// The keys "Ocultar tudo" hides: every plugin tab, plus every plugin panel on a native tab.
        /// Panels inside a plugin tab disappear with their tab, so they are not included.
        /// </summary>
        public IEnumerable<string> TopLevelHideableKeys()
        {
            foreach (var group in Groups)
            {
                if (group.CanHideTab)
                {
                    yield return group.Key;
                }
                else
                {
                    foreach (var panel in group.Panels) yield return panel.Key;
                }
            }
        }
    }
}
