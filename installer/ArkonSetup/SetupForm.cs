using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArkonSetup
{
    /// <summary>The installer window: shows what is installed and offers Install / Uninstall.</summary>
    internal sealed class SetupForm : Form
    {
        private static readonly Color Accent = Color.FromArgb(0x2B, 0x6C, 0xB0);

        private readonly Label _status = new Label();
        private readonly Label _warning = new Label();
        private readonly Button _install = new Button();
        private readonly Button _uninstall = new Button();
        private readonly Button _close = new Button();

        public SetupForm()
        {
            Text = "Instalador do Arkon";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 300);
            BackColor = Color.White;

            var header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Accent };
            header.Controls.Add(new Label
            {
                Text = "Arkon",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 18f),
                AutoSize = true,
                Location = new Point(20, 10),
            });
            header.Controls.Add(new Label
            {
                Text = $"Versão {Setup.Version} · para Revit 2027",
                ForeColor = Color.FromArgb(0xDD, 0xE8, 0xF5),
                AutoSize = true,
                Location = new Point(23, 46),
            });

            var description = new Label
            {
                Text = "Organiza a ribbon do Revit: mostre ou oculte abas e painéis de plugins a qualquer momento, " +
                       "sem reiniciar. Abas nativas do Revit nunca são ocultadas.\n\n" +
                       "A instalação vale só para o seu usuário do Windows e não pede administrador.",
                Location = new Point(20, 88),
                Size = new Size(460, 80),
            };

            _status.Location = new Point(20, 172);
            _status.Size = new Size(460, 20);
            _status.Font = new Font("Segoe UI Semibold", 9f);

            _warning.Location = new Point(20, 194);
            _warning.Size = new Size(460, 36);
            _warning.ForeColor = Color.FromArgb(0x9A, 0x5B, 0x00);

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(12, 10, 12, 10),
                BackColor = Color.FromArgb(0xF3, 0xF4, 0xF6),
            };
            ConfigureButton(_close, "Fechar", (_, _) => Close());
            ConfigureButton(_install, "Instalar", (_, _) => Run(install: true));
            ConfigureButton(_uninstall, "Desinstalar", (_, _) => Run(install: false));
            buttons.Controls.Add(_close);
            buttons.Controls.Add(_install);
            buttons.Controls.Add(_uninstall);

            AcceptButton = _install;
            CancelButton = _close;

            Controls.Add(description);
            Controls.Add(_status);
            Controls.Add(_warning);
            Controls.Add(buttons);
            Controls.Add(header);

            RefreshState();
        }

        private static void ConfigureButton(Button button, string text, EventHandler onClick)
        {
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(96, 30);
            button.Margin = new Padding(6, 0, 0, 0);
            button.UseVisualStyleBackColor = true;
            button.Click += onClick;
        }

        private void RefreshState()
        {
            var installed = Setup.InstalledVersion();
            if (installed is null)
            {
                _status.Text = "Status: não instalado.";
                _install.Text = "Instalar";
            }
            else
            {
                _status.Text = $"Status: versão {installed} instalada.";
                _install.Text = installed == Setup.Version ? "Reinstalar" : "Atualizar";
            }
            _uninstall.Enabled = installed != null;
            _uninstall.Visible = installed != null;

            _warning.Text = Setup.IsRevit2027Detected()
                ? ""
                : "Aviso: o Revit 2027 não foi encontrado neste computador. O Arkon será instalado mesmo assim " +
                  "e funcionará quando o Revit 2027 estiver instalado.";
        }

        private void Run(bool install)
        {
            if (!install && MessageBox.Show(this, "Remover o Arkon do Revit 2027?", "Arkon",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            UseWaitCursor = true;
            _install.Enabled = _uninstall.Enabled = _close.Enabled = false;
            try
            {
                while (true)
                {
                    var (outcome, message) = install ? Setup.Install() : Setup.Uninstall();
                    if (outcome == SetupOutcome.RevitRunning)
                    {
                        if (MessageBox.Show(this, message, "Arkon", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Retry)
                            continue;
                        break;
                    }

                    MessageBox.Show(this, message, "Arkon", MessageBoxButtons.OK,
                        outcome == SetupOutcome.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                    if (outcome == SetupOutcome.Succeeded)
                    {
                        Close();
                        return;
                    }
                    break;
                }
            }
            finally
            {
                UseWaitCursor = false;
                _install.Enabled = _close.Enabled = true;
                if (!IsDisposed) RefreshState();
            }
        }
    }
}
