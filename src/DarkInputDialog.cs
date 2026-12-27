using System;
using System.Drawing;
using System.Windows.Forms;

namespace VisioNAT
{
    public class DarkInputDialog : DpiDialog
    {
        private TextBox txtInput;
        private DarkButton btnOk;
        private DarkButton btnCancel;

        public string InputText
        {
            get { return txtInput != null ? txtInput.Text : ""; }
        }

        public DarkInputDialog(string title, string prompt, string defaultText, ThemeDefinition theme = null)
        {
            theme = theme ?? ThemeManager.CurrentTheme;

            this.Text = title;
            this.ClientSize = new Size(420, 190);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.AutoScroll = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = theme.WindowBack;
            this.ForeColor = theme.TextPrimary;
            this.Font = UiFontCache.Get("Segoe UI", 9f);

            Label lblPrompt = new Label
            {
                Text = prompt,
                Location = new Point(20, 16),
                Size = new Size(380, 52),
                ForeColor = theme.TextPrimary
            };

            txtInput = new TextBox
            {
                Text = defaultText,
                Location = new Point(22, 76),
                Size = new Size(376, 26),
                AccessibleName = prompt,
                BackColor = theme.CardBack,
                ForeColor = theme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = UiFontCache.Get("Segoe UI", 9.5f)
            };

            btnOk = new DarkButton
            {
                Text = "OK",
                Location = new Point(190, 128),
                Size = new Size(100, 32),
                DialogResult = DialogResult.OK
            };
            btnOk.ApplyTheme(theme, isSuccess: true);

            btnCancel = new DarkButton
            {
                Text = Localization.Tr("Close"),
                Location = new Point(298, 128),
                Size = new Size(100, 32),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.ApplyTheme(theme);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;

            Panel body = new Panel { Dock = DockStyle.Fill, BackColor = theme.WindowBack };
            body.Controls.AddRange(new Control[] { lblPrompt, txtInput, btnOk, btnCancel });
            this.Controls.Add(body);
            AttachCustomChrome();
            txtInput.SelectAll();
        }

        public static string Prompt(IWin32Window owner, string title, string prompt, string defaultText, ThemeDefinition theme = null)
        {
            using (var dlg = new DarkInputDialog(title, prompt, defaultText, theme))
            {
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                {
                    return dlg.InputText.Trim();
                }
            }
            return null;
        }
    }
}
