using System;
using System.IO;
using System.Linq;
using Arkon.Core;
using Xunit;

namespace Arkon.Core.Tests
{
    public sealed class TempDir : IDisposable
    {
        public TempDir()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "arkon-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string File(string name) => System.IO.Path.Combine(Path, name);

        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); } catch { }
        }
    }

    public class ItemKeyTests
    {
        [Fact]
        public void Keys_have_expected_shape()
        {
            Assert.Equal("tab:Minha Aba", ItemKey.ForTab("Minha Aba"));
            Assert.Equal("panel:Minha Aba/Painel", ItemKey.ForPanel("Minha Aba", "Painel"));
            Assert.Equal("host:Add-Ins", ItemKey.ForHost("Add-Ins"));
        }

        [Fact]
        public void Names_are_trimmed()
        {
            Assert.Equal(ItemKey.ForTab("Aba"), ItemKey.ForTab("  Aba "));
        }

        [Fact]
        public void Slashes_cannot_make_two_panels_collide()
        {
            Assert.NotEqual(ItemKey.ForPanel("A/B", "C"), ItemKey.ForPanel("A", "B/C"));
            Assert.NotEqual(ItemKey.ForPanel("A\\", "B"), ItemKey.ForPanel("A", "\\B"));
        }

        [Fact]
        public void Kind_checks()
        {
            Assert.True(ItemKey.IsTab(ItemKey.ForTab("x")));
            Assert.True(ItemKey.IsPanel(ItemKey.ForPanel("x", "y")));
            Assert.False(ItemKey.IsTab(ItemKey.ForHost("x")));
        }
    }

    public class RibbonRulesTests
    {
        [Theory]
        [InlineData("Architecture", null)]
        [InlineData(null, "Arquitetura")]
        [InlineData("Manage", "Gerenciar")]
        [InlineData("add-ins", null)]
        public void Native_tabs_are_recognised(string? id, string? title)
        {
            Assert.True(RibbonRules.IsNativeTab(id, title));
        }

        [Fact]
        public void Plugin_tab_is_not_native()
        {
            Assert.False(RibbonRules.IsNativeTab("Minhas Ferramentas", "Minhas Ferramentas"));
        }

        [Fact]
        public void Plugin_tab_with_panels_is_hideable()
        {
            Assert.Equal(TabKind.PluginTab, RibbonRules.Classify("Ferramentas", "Ferramentas", false, 2));
        }

        [Fact]
        public void Native_tab_with_plugin_panels_only_exposes_panels()
        {
            Assert.Equal(TabKind.NativeWithPluginPanels, RibbonRules.Classify("Manage", "Gerenciar", false, 1));
        }

        [Fact]
        public void Native_tab_without_plugin_panels_is_ignored()
        {
            Assert.Equal(TabKind.Ignore, RibbonRules.Classify("Architecture", "Arquitetura", false, 0));
        }

        [Fact]
        public void Contextual_and_empty_tabs_are_ignored()
        {
            Assert.Equal(TabKind.Ignore, RibbonRules.Classify("Ferramentas", "Ferramentas", true, 3));
            Assert.Equal(TabKind.Ignore, RibbonRules.Classify("Ferramentas", "Ferramentas", false, 0));
            Assert.Equal(TabKind.Ignore, RibbonRules.Classify(" ", null, false, 3));
        }

        [Fact]
        public void Host_tabs_are_recognised_in_both_languages()
        {
            Assert.True(RibbonRules.IsHostTab("Add-Ins", null));
            Assert.True(RibbonRules.IsHostTab(null, "Suplementos"));
            Assert.True(RibbonRules.IsHostTab(null, "Analisar"));
            Assert.False(RibbonRules.IsHostTab("Manage", "Gerenciar"));
        }

        [Fact]
        public void Arkon_panel_is_recognised()
        {
            Assert.True(RibbonRules.IsArkonPanel("Arkon"));
            Assert.True(RibbonRules.IsArkonPanel(" Arkon "));
            Assert.False(RibbonRules.IsArkonPanel("arkon tools"));
            Assert.False(RibbonRules.IsArkonPanel(null));
        }
    }

    public class SnapshotTests
    {
        [Fact]
        public void Top_level_keys_are_plugin_tabs_and_panels_on_native_tabs()
        {
            var snapshot = new RibbonSnapshot(new[]
            {
                new RibbonGroup("Add-Ins", "Suplementos", false, new[] { new RibbonPanelItem("Add-Ins", "P1", "P1") }),
                new RibbonGroup("Ferramentas", "Ferramentas", true, new[] { new RibbonPanelItem("Ferramentas", "P2", "") }),
            });

            var keys = snapshot.TopLevelHideableKeys().ToList();

            Assert.Equal(new[] { ItemKey.ForPanel("Add-Ins", "P1"), ItemKey.ForTab("Ferramentas") }, keys);
            Assert.Equal("P2", snapshot.Groups[1].Panels[0].DisplayName);
            Assert.Equal(ItemKey.ForHost("Add-Ins"), snapshot.Groups[0].Key);
        }
    }

    public class StateStoreTests
    {
        [Fact]
        public void Missing_file_gives_empty_state()
        {
            using var dir = new TempDir();
            var state = new StateStore(dir.File("arkon.json")).Load();
            Assert.Empty(state.Hidden);
            Assert.Empty(state.Profiles);
            Assert.Null(state.ActiveProfile);
        }

        [Fact]
        public void Round_trip_keeps_everything()
        {
            using var dir = new TempDir();
            var store = new StateStore(dir.File("sub/arkon.json"));
            store.Save(new ArkonState
            {
                Hidden = { "tab:B", "tab:A" },
                ActiveProfile = "MEP",
                Profiles = { new Profile { Name = "MEP", Hidden = { "tab:A" } } },
            });

            var loaded = store.Load();

            Assert.Equal(new[] { "tab:A", "tab:B" }, loaded.Hidden);
            Assert.Equal("MEP", loaded.ActiveProfile);
            Assert.Single(loaded.Profiles);
            Assert.False(File.Exists(store.FilePath + ".tmp"));
        }

        [Fact]
        public void Corrupt_file_is_kept_aside_and_state_resets()
        {
            using var dir = new TempDir();
            var path = dir.File("arkon.json");
            File.WriteAllText(path, "{ isto não é json");

            var state = new StateStore(path).Load();

            Assert.Empty(state.Hidden);
            Assert.Single(Directory.GetFiles(dir.Path, "arkon.json.corrompido-*.json"));
            Assert.True(File.Exists(path));
        }

        [Fact]
        public void Null_json_resets_state()
        {
            using var dir = new TempDir();
            var path = dir.File("arkon.json");
            File.WriteAllText(path, "null");
            Assert.Empty(new StateStore(path).Load().Hidden);
        }

        [Fact]
        public void Bad_values_are_normalised()
        {
            using var dir = new TempDir();
            var path = dir.File("arkon.json");
            File.WriteAllText(path, @"{
                ""hidden"": [""tab:A"", ""tab:A"", """", null],
                ""activeProfile"": ""nao existe"",
                ""profiles"": [
                    { ""name"": ""MEP"", ""hidden"": null },
                    { ""name"": ""mep"", ""hidden"": [""tab:X""] },
                    { ""name"": ""  "" },
                    null
                ],
            }");

            var state = new StateStore(path).Load();

            Assert.Equal(new[] { "tab:A" }, state.Hidden);
            Assert.Null(state.ActiveProfile);
            var profile = Assert.Single(state.Profiles);
            Assert.Equal("MEP", profile.Name);
            Assert.Empty(profile.Hidden);
        }
    }

    public class SessionTests
    {
        private static ArkonSession NewSession(TempDir dir) =>
            ArkonSession.Load(new StateStore(dir.File("arkon.json")));

        [Fact]
        public void Hiding_is_saved_and_reloaded()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SetHidden("tab:A", true);
            session.SetHidden("panel:Add-Ins/P", true);
            session.SetHidden("tab:A", true);

            var reloaded = NewSession(dir);

            Assert.True(reloaded.IsHidden("tab:A"));
            Assert.True(reloaded.IsHidden("panel:Add-Ins/P"));
            Assert.Equal(2, reloaded.Hidden.Count);
            Assert.True(session.LastSaveSucceeded);
        }

        [Fact]
        public void Native_host_tabs_can_never_be_hidden()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            Assert.Throws<InvalidOperationException>(() => session.SetHidden(ItemKey.ForHost("Add-Ins"), true));
        }

        [Fact]
        public void Changed_fires_only_on_real_changes()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            var count = 0;
            session.Changed += (_, _) => count++;

            session.SetHidden("tab:A", true);
            session.SetHidden("tab:A", true);
            session.SetHidden("tab:B", false);
            session.ShowAll();
            session.ShowAll();

            Assert.Equal(2, count);
        }

        [Fact]
        public void Show_all_also_clears_items_that_are_not_on_the_ribbon_now()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SetHidden("tab:Plugin que nao carregou", true);
            session.ShowAll();
            Assert.Empty(session.Hidden);
        }

        [Fact]
        public void Hide_all_hides_plugin_tabs_and_native_tab_panels_and_keeps_others()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SetHidden("tab:Ausente", true);
            var snapshot = new RibbonSnapshot(new[]
            {
                new RibbonGroup("Add-Ins", "Suplementos", false, new[] { new RibbonPanelItem("Add-Ins", "P1", "P1") }),
                new RibbonGroup("T", "T", true, new[] { new RibbonPanelItem("T", "P2", "P2") }),
            });

            session.HideAll(snapshot);

            Assert.True(session.IsHidden(ItemKey.ForPanel("Add-Ins", "P1")));
            Assert.True(session.IsHidden(ItemKey.ForTab("T")));
            Assert.False(session.IsHidden(ItemKey.ForPanel("T", "P2")));
            Assert.False(session.IsHidden(ItemKey.ForHost("Add-Ins")));
            Assert.True(session.IsHidden("tab:Ausente"));
        }

        [Fact]
        public void Profiles_save_apply_and_track_modification()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SetHidden("tab:A", true);
            Assert.Equal(ProfileSaveResult.Created, session.SaveProfile(" Estrutura "));
            Assert.Equal("Estrutura", session.ActiveProfile);
            Assert.False(session.IsActiveProfileModified);

            session.SetHidden("tab:B", true);
            Assert.True(session.IsActiveProfileModified);

            Assert.True(session.ApplyProfile("estrutura"));
            Assert.Equal(new[] { "tab:A" }, session.Hidden.ToArray());
            Assert.False(session.IsActiveProfileModified);
            Assert.False(session.ApplyProfile("nao existe"));
        }

        [Fact]
        public void Saving_same_name_in_other_case_updates_profile()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SaveProfile("MEP");
            session.SetHidden("tab:A", true);

            Assert.Equal(ProfileSaveResult.Updated, session.SaveProfile("mep"));
            Assert.Equal(new[] { "mep" }, session.ProfileNames);

            var reloaded = NewSession(dir);
            reloaded.ShowAll();
            reloaded.ApplyProfile("MEP");
            Assert.True(reloaded.IsHidden("tab:A"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Invalid_profile_names_are_rejected(string? name)
        {
            using var dir = new TempDir();
            Assert.Equal(ProfileSaveResult.InvalidName, NewSession(dir).SaveProfile(name!));
        }

        [Fact]
        public void Too_long_profile_name_is_rejected()
        {
            using var dir = new TempDir();
            Assert.Equal(ProfileSaveResult.InvalidName,
                NewSession(dir).SaveProfile(new string('x', ArkonSession.MaxProfileNameLength + 1)));
        }

        [Fact]
        public void Deleting_active_profile_clears_it_but_keeps_hidden_items()
        {
            using var dir = new TempDir();
            var session = NewSession(dir);
            session.SetHidden("tab:A", true);
            session.SaveProfile("Doc");

            Assert.True(session.DeleteProfile("DOC"));
            Assert.Null(session.ActiveProfile);
            Assert.Empty(session.ProfileNames);
            Assert.True(session.IsHidden("tab:A"));
            Assert.False(session.DeleteProfile("Doc"));
        }

        [Fact]
        public void Save_failure_is_reported_not_thrown()
        {
            using var dir = new TempDir();
            var blocker = dir.File("bloqueio");
            File.WriteAllText(blocker, "x");
            // The state file's folder is a regular file, so writing must fail.
            var session = ArkonSession.Load(new StateStore(Path.Combine(blocker, "arkon.json")));

            session.SetHidden("tab:A", true);

            Assert.False(session.LastSaveSucceeded);
            Assert.True(session.IsHidden("tab:A"));
        }
    }
}
