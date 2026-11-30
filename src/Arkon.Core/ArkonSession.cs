using System;
using System.Collections.Generic;
using System.Linq;

namespace Arkon.Core
{
    /// <summary>Outcome of saving a profile.</summary>
    public enum ProfileSaveResult
    {
        Created,
        Updated,
        InvalidName,
    }

    /// <summary>
    /// The live state of Arkon: which items are hidden and which profiles exist.
    /// Every change is saved to disk at once. Keys of items that are not on the ribbon right now
    /// (a plugin that failed to load, for example) are kept, so their state survives.
    /// </summary>
    public sealed class ArkonSession
    {
        public const int MaxProfileNameLength = 60;

        private readonly StateStore _store;
        private readonly ArkonState _state;
        private readonly HashSet<string> _hidden;

        private ArkonSession(StateStore store, ArkonState state)
        {
            _store = store;
            _state = state;
            _hidden = new HashSet<string>(state.Hidden, StringComparer.Ordinal);
        }

        public static ArkonSession Load(StateStore store)
        {
            if (store is null) throw new ArgumentNullException(nameof(store));
            return new ArkonSession(store, store.Load());
        }

        /// <summary>Raised after any change to hidden items or profiles.</summary>
        public event EventHandler? Changed;

        /// <summary>False if the last attempt to write the file failed.</summary>
        public bool LastSaveSucceeded { get; private set; } = true;

        public IReadOnlyCollection<string> Hidden => _hidden;

        public string? ActiveProfile => _state.ActiveProfile;

        public IReadOnlyList<string> ProfileNames =>
            _state.Profiles.Select(p => p.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();

        /// <summary>True when the hidden items no longer match the active profile.</summary>
        public bool IsActiveProfileModified
        {
            get
            {
                var profile = FindProfile(_state.ActiveProfile);
                return profile != null && !_hidden.SetEquals(profile.Hidden);
            }
        }

        public bool IsHidden(string key) => _hidden.Contains(key);

        public void SetHidden(string key, bool hidden)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Chave vazia.", nameof(key));
            if (key.StartsWith(ItemKey.HostPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Abas nativas do Revit não podem ser ocultadas.");

            var changed = hidden ? _hidden.Add(key) : _hidden.Remove(key);
            if (changed) Commit();
        }

        public void ShowAll()
        {
            if (_hidden.Count == 0) return;
            _hidden.Clear();
            Commit();
        }

        public void HideAll(RibbonSnapshot snapshot)
        {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            var changed = false;
            foreach (var key in snapshot.TopLevelHideableKeys()) changed |= _hidden.Add(key);
            if (changed) Commit();
        }

        public bool ApplyProfile(string name)
        {
            var profile = FindProfile(name);
            if (profile is null) return false;
            _hidden.Clear();
            _hidden.UnionWith(profile.Hidden);
            _state.ActiveProfile = profile.Name;
            Commit();
            return true;
        }

        /// <summary>Saves the hidden items as a profile, replacing one with the same name (any case).</summary>
        public ProfileSaveResult SaveProfile(string name)
        {
            var clean = name?.Trim() ?? "";
            if (clean.Length == 0 || clean.Length > MaxProfileNameLength) return ProfileSaveResult.InvalidName;

            var existing = FindProfile(clean);
            var result = existing is null ? ProfileSaveResult.Created : ProfileSaveResult.Updated;
            if (existing is null)
            {
                existing = new Profile();
                _state.Profiles.Add(existing);
            }
            existing.Name = clean;
            existing.Hidden = ArkonState.CleanKeys(_hidden);
            _state.ActiveProfile = clean;
            Commit();
            return result;
        }

        public bool DeleteProfile(string name)
        {
            var profile = FindProfile(name);
            if (profile is null) return false;
            _state.Profiles.Remove(profile);
            if (string.Equals(_state.ActiveProfile, profile.Name, StringComparison.OrdinalIgnoreCase))
                _state.ActiveProfile = null;
            Commit();
            return true;
        }

        private Profile? FindProfile(string? name)
        {
            var clean = name?.Trim();
            if (string.IsNullOrEmpty(clean)) return null;
            return _state.Profiles.FirstOrDefault(p => string.Equals(p.Name, clean, StringComparison.OrdinalIgnoreCase));
        }

        private void Commit()
        {
            _state.Hidden = ArkonState.CleanKeys(_hidden);
            try
            {
                _store.Save(_state);
                LastSaveSucceeded = true;
            }
            catch (Exception ex)
            {
                LastSaveSucceeded = false;
                ArkonLog.Error($"Não foi possível salvar {_store.FilePath}.", ex);
            }
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
