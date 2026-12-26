using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace NzbDrone
{
    internal static class PreviewPortDialog
    {
        public static bool Choose(string folder)
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "web-port.txt");
            var preferred = PreviewPort.Load(file);
            var suggestion = PreviewPort.Suggest(preferred);
            using var dialog = new Form
            {
                Text = "Gridironarr for Windows",
                Icon = Properties.Resources.Gridironarr,
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(460, 210),
                Font = SystemFonts.MessageBoxFont
            };
            var title = new Label { Text = "&Web port", Left = 24, Top = 21, AutoSize = true, TabIndex = 0 };
            var input = new TextBox { Text = suggestion == 0 ? "" : suggestion.ToString(), Left = 24, Top = 47, Width = 106, TabIndex = 1 };
            var url = new Label { Left = 144, Top = 51, Width = 295 };
            var note = new Label
            {
                Text = preferred == suggestion ? "Only this PC can connect. Gridironarr will remember your port." :
                    $"Port {preferred} is unavailable. Use a different port or accept the suggested one.",
                Left = 24, Top = 89, Width = 410, Height = 56
            };
            var start = new Button { Text = "&Start Gridironarr", Left = 293, Top = 154, Width = 143, Height = 33, TabIndex = 2 };
            var cancel = new Button { Text = "Cancel", Left = 191, Top = 154, Width = 94, Height = 33, DialogResult = DialogResult.Cancel, TabIndex = 3 };
            void ShowAddress()
            {
                start.Enabled = PreviewPort.TryParse(input.Text, out var port);
                url.Text = start.Enabled ? $"http://localhost:{port}" : "Enter a port from 1 to 65535.";
            }

            input.TextChanged += (_, _) => ShowAddress();
            start.Click += (_, _) =>
            {
                if (!PreviewPort.TryParse(input.Text, out var port) || !PreviewPort.Available(port))
                {
                    note.Text = "That port is unavailable. Choose another port.";
                    input.Focus();
                    input.SelectAll();
                    return;
                }

                File.WriteAllText(file, port.ToString());
                Environment.SetEnvironmentVariable("Sonarr__Server__Port", port.ToString());
                Environment.SetEnvironmentVariable("Sonarr__Server__BindAddress", "localhost");
                dialog.DialogResult = DialogResult.OK;
            };
            dialog.Controls.AddRange(new Control[] { title, input, url, note, start, cancel });
            dialog.AcceptButton = start;
            dialog.CancelButton = cancel;
            ShowAddress();
            return dialog.ShowDialog() == DialogResult.OK;
        }
    }
}
