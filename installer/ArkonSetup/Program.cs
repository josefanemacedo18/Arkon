using System;
using System.Linq;
using System.Windows.Forms;

namespace ArkonSetup
{
    /// <summary>
    /// ArkonSetup.exe                       opens the installer window
    /// ArkonSetup.exe /uninstall            asks for confirmation, then uninstalls
    /// ArkonSetup.exe /silent               installs with no window
    /// ArkonSetup.exe /uninstall /silent    uninstalls with no window
    /// Exit code: 0 success, 1 failure, 2 Revit is open.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            var flags = args.Select(a => a.Trim().TrimStart('/', '-').ToLowerInvariant()).ToList();
            var silent = flags.Any(f => f == "silent" || f == "quiet" || f == "s" || f == "q");
            var uninstall = flags.Any(f => f == "uninstall" || f == "u");

            if (silent)
            {
                return (int)(uninstall ? Setup.Uninstall() : Setup.Install()).Outcome;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (uninstall)
            {
                var answer = MessageBox.Show("Remover o Arkon do Revit 2027?", "Arkon",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) return (int)SetupOutcome.Succeeded;

                while (true)
                {
                    var (outcome, message) = Setup.Uninstall();
                    if (outcome == SetupOutcome.RevitRunning &&
                        MessageBox.Show(message, "Arkon", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Retry)
                    {
                        continue;
                    }
                    if (outcome != SetupOutcome.RevitRunning)
                    {
                        MessageBox.Show(message, "Arkon", MessageBoxButtons.OK,
                            outcome == SetupOutcome.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                    }
                    return (int)outcome;
                }
            }

            using (var form = new SetupForm())
            {
                Application.Run(form);
            }
            return (int)SetupOutcome.Succeeded;
        }
    }
}
