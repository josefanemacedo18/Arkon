using System;
using System.IO;

namespace ArkonSetup
{
    /// <summary>Where Arkon's files go for one user.</summary>
    public sealed class InstallLayout
    {
        public InstallLayout(string addinsDirectory, string setupDirectory)
        {
            if (string.IsNullOrWhiteSpace(addinsDirectory)) throw new ArgumentException("Pasta vazia.", nameof(addinsDirectory));
            if (string.IsNullOrWhiteSpace(setupDirectory)) throw new ArgumentException("Pasta vazia.", nameof(setupDirectory));
            AddinsDirectory = Path.GetFullPath(addinsDirectory);
            SetupDirectory = Path.GetFullPath(setupDirectory);
        }

        /// <summary>%APPDATA%\Autodesk\Revit\Addins\2027</summary>
        public string AddinsDirectory { get; }

        /// <summary>%LOCALAPPDATA%\Arkon\Setup: a copy of the installer, used to uninstall.</summary>
        public string SetupDirectory { get; }

        public string PluginDirectory => Path.Combine(AddinsDirectory, "Arkon");
        public string PluginDll => Path.Combine(PluginDirectory, "Arkon.dll");
        public string ManifestPath => Path.Combine(AddinsDirectory, "Arkon.addin");

        public static InstallLayout ForCurrentUser() => new InstallLayout(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Revit", "Addins", "2027"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Arkon", "Setup"));
    }

    /// <summary>
    /// Copies Arkon's files in and out. Platform-neutral, so it is unit-tested.
    /// The DLL is written before the manifest, so a failed update never leaves a manifest
    /// pointing at a missing or half-written DLL.
    /// </summary>
    public static class InstallerEngine
    {
        public static bool IsInstalled(InstallLayout layout) =>
            File.Exists(layout.ManifestPath) && File.Exists(layout.PluginDll);

        public static void Install(InstallLayout layout, Stream pluginDll, Stream manifest)
        {
            if (layout is null) throw new ArgumentNullException(nameof(layout));
            if (pluginDll is null) throw new ArgumentNullException(nameof(pluginDll));
            if (manifest is null) throw new ArgumentNullException(nameof(manifest));

            Directory.CreateDirectory(layout.PluginDirectory);
            WriteAtomically(layout.PluginDll, pluginDll);
            // A .pdb left by install.ps1 would no longer match the new DLL.
            TryDelete(Path.Combine(layout.PluginDirectory, "Arkon.pdb"));
            WriteAtomically(layout.ManifestPath, manifest);
        }

        /// <summary>
        /// Removes the manifest first (Revit then stops loading Arkon), then the plugin folder.
        /// Settings in %APPDATA%\Arkon are kept.
        /// </summary>
        public static void Uninstall(InstallLayout layout)
        {
            if (layout is null) throw new ArgumentNullException(nameof(layout));
            if (File.Exists(layout.ManifestPath)) File.Delete(layout.ManifestPath);
            if (Directory.Exists(layout.PluginDirectory)) Directory.Delete(layout.PluginDirectory, recursive: true);
        }

        private static void WriteAtomically(string path, Stream content)
        {
            var temp = path + ".novo";
            try
            {
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    content.CopyTo(file);
                }

                if (File.Exists(path))
                {
                    File.Replace(temp, path, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            finally
            {
                TryDelete(temp);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
