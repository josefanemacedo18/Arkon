using System;
using System.Collections.ObjectModel;
using System.Linq;
using Arkon.Core;

namespace Arkon.UI
{
    /// <summary>One plugin panel, shown as a checkbox.</summary>
    public sealed class PanelViewModel : ObservableObject
    {
        private readonly Action<string, bool> _onToggle;
        private bool _isShownOnRibbon;
        private bool _isMatch = true;

        internal PanelViewModel(RibbonPanelItem item, bool isShownOnRibbon, Action<string, bool> onToggle)
        {
            Key = item.Key;
            DisplayName = item.DisplayName;
            _isShownOnRibbon = isShownOnRibbon;
            _onToggle = onToggle;
        }

        public string Key { get; }
        public string DisplayName { get; }

        /// <summary>Bound to the checkbox. Setting it from the UI hides or shows the panel.</summary>
        public bool IsShownOnRibbon
        {
            get => _isShownOnRibbon;
            set
            {
                if (Set(ref _isShownOnRibbon, value)) _onToggle(Key, value);
            }
        }

        public bool IsMatch
        {
            get => _isMatch;
            set => Set(ref _isMatch, value);
        }

        /// <summary>Updates the checkbox without treating it as a user click.</summary>
        internal void Sync(bool shown)
        {
            if (_isShownOnRibbon == shown) return;
            _isShownOnRibbon = shown;
            OnPropertyChanged(nameof(IsShownOnRibbon));
        }
    }

    /// <summary>One tab: a plugin tab with its own checkbox, or a native tab that only groups plugin panels.</summary>
    public sealed class GroupViewModel : ObservableObject
    {
        private readonly Action<string, bool> _onToggle;
        private bool _isShownOnRibbon;
        private bool _isMatch = true;

        internal GroupViewModel(RibbonGroup group, Func<string, bool> isHidden, Action<string, bool> onToggle)
        {
            Key = group.Key;
            DisplayName = group.DisplayName;
            CanHideTab = group.CanHideTab;
            _onToggle = onToggle;
            _isShownOnRibbon = !CanHideTab || !isHidden(Key);
            Panels = new ObservableCollection<PanelViewModel>(
                group.Panels.Select(p => new PanelViewModel(p, !isHidden(p.Key), onToggle)));
        }

        public string Key { get; }
        public string DisplayName { get; }
        public bool CanHideTab { get; }
        public bool ShowPlainHeader => !CanHideTab;
        public ObservableCollection<PanelViewModel> Panels { get; }

        public string KindText => CanHideTab
            ? $"Aba de plugin · {Panels.Count} painel(is)"
            : "Aba nativa do Revit: só os painéis de plugins podem ser ocultados";

        public bool IsShownOnRibbon
        {
            get => _isShownOnRibbon;
            set
            {
                if (!CanHideTab) return;
                if (Set(ref _isShownOnRibbon, value))
                {
                    OnPropertyChanged(nameof(PanelsEnabled));
                    _onToggle(Key, value);
                }
            }
        }

        /// <summary>Panels of a hidden tab are greyed out: they cannot be seen anyway.</summary>
        public bool PanelsEnabled => !CanHideTab || _isShownOnRibbon;

        public bool IsMatch
        {
            get => _isMatch;
            set => Set(ref _isMatch, value);
        }

        internal void Sync(Func<string, bool> isHidden)
        {
            var shown = !CanHideTab || !isHidden(Key);
            if (_isShownOnRibbon != shown)
            {
                _isShownOnRibbon = shown;
                OnPropertyChanged(nameof(IsShownOnRibbon));
                OnPropertyChanged(nameof(PanelsEnabled));
            }
            foreach (var panel in Panels) panel.Sync(!isHidden(panel.Key));
        }

        internal void ApplyFilter(string filter)
        {
            if (filter.Length == 0)
            {
                IsMatch = true;
                foreach (var panel in Panels) panel.IsMatch = true;
                return;
            }

            var groupMatches = Contains(DisplayName, filter);
            var anyPanel = false;
            foreach (var panel in Panels)
            {
                panel.IsMatch = groupMatches || Contains(panel.DisplayName, filter);
                anyPanel |= panel.IsMatch;
            }
            IsMatch = groupMatches || anyPanel;
        }

        private static bool Contains(string text, string filter) =>
            text.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0;
    }

    /// <summary>One saved profile.</summary>
    public sealed class ProfileViewModel
    {
        public ProfileViewModel(string name, bool isActive, bool isModified)
        {
            Name = name;
            IsActive = isActive;
            Label = !isActive ? name : isModified ? name + "  (ativo, alterado)" : name + "  (ativo)";
        }

        public string Name { get; }
        public bool IsActive { get; }
        public string Label { get; }
    }
}
