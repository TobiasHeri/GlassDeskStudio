using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GlassDesk
{
    internal sealed class RecoveryForm : Form
    {
        public RecoveryForm()
        {
            bool de = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
            Text = "GlassDesk Studio · " + (de ? "Wiederherstellung" : "Recovery");
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(490, 220); AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            var info = new Label { Location = new Point(22, 24), Size = new Size(446, 80),
                Text = de ? "Sicherer Start\n\nDock, Widgets und Shell-Integration sind angehalten. Sie können die gespeicherten Einstellungen verwenden oder mit einem neuen Layout starten."
                : "Safe startup\n\nThe dock, widgets and shell integration are paused. Continue with your saved settings or start with fresh settings." };
            var open = new Button { Text = de ? "Diagnoseordner" : "Diagnostics folder", Bounds = new Rectangle(22, 108, 145, 34) };
            open.Click += delegate { Directory.CreateDirectory(StudioStorage.Root); System.Diagnostics.Process.Start("explorer.exe", "\"" + StudioStorage.Root + "\""); };
            var reset = new Button { Text = de ? "Neue Einstellungen" : "Fresh settings", Bounds = new Rectangle(22, 164, 170, 34) };
            reset.Click += delegate {
                try {
                    string dir = Path.Combine(StudioStorage.Root, "Recovery", Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(dir);
                    foreach (string name in new[] { "settings.ini.bak", "settings.ini" }) {
                        string p = Path.Combine(StudioStorage.Root, name);
                        if (File.Exists(p)) File.Move(p, Path.Combine(dir, name));
                    }
                    DialogResult = DialogResult.OK;
                } catch (IOException ex) { Program.Log(ex); MessageBox.Show(this, ex.Message); }
            };
            var resume = new Button { Text = de ? "Normal starten" : "Continue", Bounds = new Rectangle(310, 164, 158, 34), DialogResult = DialogResult.OK };
            Controls.AddRange(new Control[] { info, open, reset, resume });
        }
    }
}

