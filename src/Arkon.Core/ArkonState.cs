using System;
using System.Collections.Generic;
using System.Linq;

namespace Arkon.Core
{
    /// <summary>A named set of hidden items.</summary>
    public sealed class Profile
    {
        public string Name { get; set; } = "";
        public List<string> Hidden { get; set; } = new List<string>();
    }

    /// <summary>Everything Arkon saves to disk.</summary>
    public sealed class ArkonState
    {
        public const int CurrentVersion = 1;

        public int Version { get; set; } = CurrentVersion;

        /// <summary>Keys of the tabs and panels that are hidden now.</summary>
        public List<string> Hidden { get; set; } = new List<string>();

        public string? ActiveProfile { get; set; }

        public List<Profile> Profiles { get; set; } = new List<Profile>();

        /// <summary>
        /// Repairs a state read from disk: no null lists, no blank or duplicate keys,
        /// no unnamed or duplicate profiles, and an active profile that exists.
        /// </summary>
        public ArkonState Normalize()
        {
            Version = CurrentVersion;
            Hidden = CleanKeys(Hidden);

            var profiles = new List<Profile>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var profile in Profiles ?? new List<Profile>())
            {
                if (profile is null) continue;
                var name = profile.Name?.Trim();
                if (string.IsNullOrEmpty(name) || !names.Add(name)) continue;
                profiles.Add(new Profile { Name = name, Hidden = CleanKeys(profile.Hidden) });
            }
            Profiles = profiles;

            var active = ActiveProfile?.Trim();
            ActiveProfile = profiles.FirstOrDefault(p => string.Equals(p.Name, active, StringComparison.OrdinalIgnoreCase))?.Name;
            return this;
        }

        internal static List<string> CleanKeys(IEnumerable<string>? keys) =>
            (keys ?? Enumerable.Empty<string>())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();
    }
}
