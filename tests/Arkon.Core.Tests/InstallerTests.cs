using System.IO;
using System.Text;
using ArkonSetup;
using Xunit;

namespace Arkon.Core.Tests
{
    public class InstallerTests
    {
        private static MemoryStream Bytes(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));

        private static InstallLayout NewLayout(TempDir dir) =>
            new InstallLayout(dir.File("Addins/2027"), dir.File("Setup"));

        [Fact]
        public void Install_writes_dll_and_manifest()
        {
            using var dir = new TempDir();
            var layout = NewLayout(dir);
            Assert.False(InstallerEngine.IsInstalled(layout));

            InstallerEngine.Install(layout, Bytes("dll-v1"), Bytes("<addin/>"));

            Assert.True(InstallerEngine.IsInstalled(layout));
            Assert.Equal("dll-v1", File.ReadAllText(layout.PluginDll));
            Assert.Equal("<addin/>", File.ReadAllText(layout.ManifestPath));
            Assert.Equal(Path.Combine(layout.AddinsDirectory, "Arkon", "Arkon.dll"), layout.PluginDll);
            Assert.Empty(Directory.GetFiles(layout.AddinsDirectory, "*.novo", SearchOption.AllDirectories));
        }

        [Fact]
        public void Install_over_existing_version_replaces_files_and_drops_stale_pdb()
        {
            using var dir = new TempDir();
            var layout = NewLayout(dir);
            InstallerEngine.Install(layout, Bytes("dll-v1"), Bytes("m1"));
            File.WriteAllText(Path.Combine(layout.PluginDirectory, "Arkon.pdb"), "old");

            InstallerEngine.Install(layout, Bytes("dll-v2"), Bytes("m2"));

            Assert.Equal("dll-v2", File.ReadAllText(layout.PluginDll));
            Assert.Equal("m2", File.ReadAllText(layout.ManifestPath));
            Assert.False(File.Exists(Path.Combine(layout.PluginDirectory, "Arkon.pdb")));
        }

        [Fact]
        public void Uninstall_removes_plugin_and_manifest_but_not_other_addins()
        {
            using var dir = new TempDir();
            var layout = NewLayout(dir);
            InstallerEngine.Install(layout, Bytes("dll"), Bytes("m"));
            var otherAddin = Path.Combine(layout.AddinsDirectory, "OutroPlugin.addin");
            File.WriteAllText(otherAddin, "x");

            InstallerEngine.Uninstall(layout);

            Assert.False(InstallerEngine.IsInstalled(layout));
            Assert.False(Directory.Exists(layout.PluginDirectory));
            Assert.True(File.Exists(otherAddin));
        }

        [Fact]
        public void Uninstall_when_not_installed_does_nothing()
        {
            using var dir = new TempDir();
            InstallerEngine.Uninstall(NewLayout(dir));
        }

        [Fact]
        public void Failed_dll_write_leaves_previous_install_intact()
        {
            using var dir = new TempDir();
            var layout = NewLayout(dir);
            InstallerEngine.Install(layout, Bytes("dll-v1"), Bytes("m1"));

            Assert.ThrowsAny<IOException>(() => InstallerEngine.Install(layout, new FailingStream(), Bytes("m2")));

            Assert.Equal("dll-v1", File.ReadAllText(layout.PluginDll));
            Assert.Equal("m1", File.ReadAllText(layout.ManifestPath));
            Assert.Empty(Directory.GetFiles(layout.AddinsDirectory, "*.novo", SearchOption.AllDirectories));
        }

        private sealed class FailingStream : MemoryStream
        {
            public override int Read(byte[] buffer, int offset, int count) => throw new IOException("falha simulada");
            public override int Read(System.Span<byte> buffer) => throw new IOException("falha simulada");
        }
    }
}
