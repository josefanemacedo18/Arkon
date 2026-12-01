using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace ArkonSetup
{
    public enum SetupOutcome
    {
        Succeeded = 0,
        Failed = 1,
        RevitRunning = 2,
    }

    /// <summary>Install and uninstall for the current user, including the "Installed apps" entry.</summary>
    internal static class Setup
    {
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Arkon";

        public static string Version
        {
            get
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
                return $"{v.Major}.{v.Minor}.{v.Build}";
            }
        }

        public static InstallLayout Layout { get; } = InstallLayout.ForCurrentUser();

        public static bool IsRevitRunning()
        {
            var processes = Process.GetProcessesByName("Revit");
            try
            {
                return processes.Length > 0;
            }
            finally
            {
                foreach (var p in processes) p.Dispose();
            }
        }

        /// <summary>Best-effort check, used only to warn: Arkon is installed either way.</summary>
        public static bool IsRevit2027Detected()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Autodesk\Revit\2027"))
                {
                    if (key != null) return true;
                }
            }
            catch (Exception)
            {
                // Registry not readable: fall back to the folder check.
            }

            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Directory.Exists(Path.Combine(programFiles, "Autodesk", "Revit 2027"))
                || Directory.Exists(Layout.AddinsDirectory);
        }

        /// <summary>Version of the Arkon.dll already installed, or null.</summary>
        public static string? InstalledVersion()
        {
            if (!InstallerEngine.IsInstalled(Layout)) return null;
            try
            {
                var v = AssemblyName.GetAssemblyName(Layout.PluginDll).Version;
                return v is null ? "?" : $"{v.Major}.{v.Minor}.{v.Build}";
            }
            catch (Exception)
            {
                return "?";
            }
        }

        public static (SetupOutcome Outcome, string Message) Install()
        {
            if (IsRevitRunning()) return (SetupOutcome.RevitRunning, "Feche o Revit antes de instalar o Arkon.");

            try
            {
                using (var dll = OpenPayload("Payload.Arkon.dll"))
                using (var manifest = OpenPayload("Payload.Arkon.addin"))
                {
                    InstallerEngine.Install(Layout, dll, manifest);
                }
            }
            catch (Exception ex)
            {
                return (SetupOutcome.Failed, "Não foi possível instalar o Arkon:\n" + ex.Message);
            }

            // The plugin itself is installed; failures below only affect the "Installed apps" entry.
            var warning = "";
            try
            {
                var setupExe = CopySelfToSetupDirectory();
                RegisterUninstallEntry(setupExe);
            }
            catch (Exception ex)
            {
                warning = "\n\nAviso: o Arkon não foi registrado em \"Aplicativos instalados\" (" + ex.Message +
                          "). Para desinstalar, rode este instalador de novo e clique em Desinstalar.";
            }

            return (SetupOutcome.Succeeded,
                $"Arkon {Version} instalado.\n\nAbra o Revit 2027: o botão Arkon fica na aba Suplementos (Add-Ins).{warning}");
        }

        public static (SetupOutcome Outcome, string Message) Uninstall()
        {
            if (IsRevitRunning()) return (SetupOutcome.RevitRunning, "Feche o Revit antes de desinstalar o Arkon.");

            try
            {
                InstallerEngine.Uninstall(Layout);
            }
            catch (Exception ex)
            {
                return (SetupOutcome.Failed, "Não foi possível remover o Arkon:\n" + ex.Message);
            }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, throwOnMissingSubKey: false);
            }
            catch (Exception)
            {
                // A leftover entry is harmless: running it again finds nothing to remove.
            }

            RemoveSetupCopy();
            return (SetupOutcome.Succeeded,
                "Arkon removido.\n\nSuas configurações e perfis ficaram em %APPDATA%\\Arkon, caso você instale de novo.");
        }

        private static Stream OpenPayload(string name) =>
            Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"O instalador está incompleto ({name} ausente).");

        private static string CurrentExe => Assembly.GetExecutingAssembly().Location;

        private static bool IsRunningFromSetupCopy =>
            string.Equals(Path.GetDirectoryName(CurrentExe)?.TrimEnd('\\'), Layout.SetupDirectory.TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase);

        private static string CopySelfToSetupDirectory()
        {
            var target = Path.Combine(Layout.SetupDirectory, "ArkonSetup.exe");
            if (!IsRunningFromSetupCopy)
            {
                Directory.CreateDirectory(Layout.SetupDirectory);
                File.Copy(CurrentExe, target, overwrite: true);
            }
            return target;
        }

        private static void RegisterUninstallEntry(string setupExe)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (key is null) throw new InvalidOperationException("chave do registro não criada");
                key.SetValue("DisplayName", "Arkon para Revit 2027");
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "Arkon");
                key.SetValue("DisplayIcon", setupExe);
                key.SetValue("InstallLocation", Layout.PluginDirectory);
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                key.SetValue("UninstallString", $"\"{setupExe}\" /uninstall");
                key.SetValue("QuietUninstallString", $"\"{setupExe}\" /uninstall /silent");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", EstimatedSizeKb(), RegistryValueKind.DWord);
            }
        }

        private static int EstimatedSizeKb()
        {
            try
            {
                return (int)Math.Max(1, new FileInfo(Layout.PluginDll).Length / 1024);
            }
            catch (Exception)
            {
                return 1;
            }
        }

        /// <summary>
        /// Deletes the installer copy in %LOCALAPPDATA%\Arkon\Setup. If this process is that copy,
        /// a hidden command deletes the folder a few seconds after the installer closes.
        /// </summary>
        private static void RemoveSetupCopy()
        {
            try
            {
                if (!Directory.Exists(Layout.SetupDirectory)) return;
                if (!IsRunningFromSetupCopy)
                {
                    Directory.Delete(Layout.SetupDirectory, recursive: true);
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                    Arguments = $"/d /c ping 127.0.0.1 -n 4 > nul & rmdir /s /q \"{Layout.SetupDirectory}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetTempPath(),
                })?.Dispose();
            }
            catch (Exception)
            {
                // Leaving a copy of the installer behind is harmless.
            }
        }
    }
}
