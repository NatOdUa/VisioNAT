using System;
using System.Drawing;
using System.Windows.Forms;

namespace VisioNAT
{
    // Modeless UI. No hardware API on UI thread. A selected scan record is the
    // consent token; Resolve revalidates file, owner, SDR and exact observed LUT.
    internal sealed class RecoveryDialog : DpiDialog
    {
        private readonly HardwareWorkQueue<ApplyResult> lane;
        private readonly CrashRecoveryJournal journal;
        private readonly ThemeDefinition theme;
        private readonly DarkListBox records = new DarkListBox();
        private readonly Panel recordsFrame = new Panel();
        private readonly Label info = new Label();
        private readonly DarkButton restore = new DarkButton(), keep = new DarkButton(), refresh = new DarkButton();
        private bool busy;
        internal RecoveryDialog(HardwareWorkQueue<ApplyResult> lane, CrashRecoveryJournal journal, RecoveryScan initial)
        {
            this.lane = lane; this.journal = journal;
            Text = Localization.Tr("RecoveryTitle"); StartPosition = FormStartPosition.CenterParent;
            int itemCount = initial != null && initial.Items != null ? initial.Items.Count : 0;
            int initH = itemCount <= 2 ? 290 : (itemCount <= 4 ? 340 : 390);
            ClientSize = new Size(580, initH); MinimumSize = new Size(440, 270);
            theme = ThemeManager.CurrentTheme; Font = UiFontCache.Get("Segoe UI", 9f);
            BackColor = theme.WindowBack; ForeColor = theme.TextPrimary;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(14) };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            var note = new Label { Text = Localization.Tr("RecoveryNote"), Dock = DockStyle.Fill, ForeColor = theme.TextPrimary };
            recordsFrame.Dock = DockStyle.Fill;
            recordsFrame.BackColor = theme.ControlBack;
            recordsFrame.Padding = new Padding(1);
            recordsFrame.Margin = new Padding(0, 4, 0, 6);
            recordsFrame.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var p = new Pen(theme.CardBorder))
                    e.Graphics.DrawRectangle(p, 0, 0, recordsFrame.Width - 1, recordsFrame.Height - 1);
            };
            records.AccessibleName = Localization.Tr("RecoveryTitle");
            records.Dock = DockStyle.Fill;
            records.ApplyTheme(theme);
            records.HandleCreated += delegate { UiFontCache.ApplyScrollTheme(records, theme.IsDark); };
            records.SelectedIndexChanged += delegate { UpdateButtons(); };
            recordsFrame.Controls.Add(records);
            info.AccessibleName = Localization.Tr("RecoveryTitle"); info.Dock = DockStyle.Fill; info.ForeColor = theme.TextSecondary;
            var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            for (int i = 0; i < 3; i++) buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            restore.Text = Localization.Tr("RecoveryRestore"); keep.Text = Localization.Tr("RecoveryKeep"); refresh.Text = Localization.Tr("RecoveryRefresh");
            restore.Margin = new Padding(3);
            keep.Margin = new Padding(3);
            refresh.Margin = new Padding(3);
            restore.Dock = DockStyle.Fill;
            keep.Dock = DockStyle.Fill;
            refresh.Dock = DockStyle.Fill;
            restore.Glyph = ButtonGlyph.Restore;
            refresh.Glyph = ButtonGlyph.Reset;
            restore.ApplyTheme(theme, isDanger: true);
            keep.ApplyTheme(theme);
            refresh.ApplyTheme(theme);
            buttons.Controls.Add(restore);
            buttons.Controls.Add(keep);
            buttons.Controls.Add(refresh);
            restore.Click += delegate { Resolve(true); }; keep.Click += delegate { Resolve(false); }; refresh.Click += delegate { Run(null, false); };
            layout.Controls.Add(note, 0, 0); layout.Controls.Add(recordsFrame, 0, 1); layout.Controls.Add(info, 0, 2); layout.Controls.Add(buttons, 0, 3); Controls.Add(layout);
            AttachCustomChrome();
            Render(initial);
        }
        private void Render(RecoveryScan scan)
        {
            records.Items.Clear();
            if (scan != null) foreach (var item in scan.Items) records.Items.Add(item);
            if (records.Items.Count > 0) records.SelectedIndex = 0;
            UpdateButtons();
        }
        private void UpdateButtons()
        {
            var item = records.SelectedItem as RecoveryItem;
            bool available = !busy && item != null && item.Error == null && !item.Archived && item.Evidence != null;
            restore.Enabled = available && item.Decision == RecoveryDecision.OfferExplicitRestore;
            keep.Enabled = available; refresh.Enabled = !busy;
            restore.ApplyTheme(theme, isDanger: restore.Enabled);
            keep.ApplyTheme(theme, isSuccess: !restore.Enabled && keep.Enabled);
            if (!busy)
            {
                if (records.Items.Count == 0) info.Text = Localization.Tr("RecoveryEmpty");
                else if (item == null) info.Text = Localization.Tr("RecoverySelect");
                else if (item.Error != null) info.Text = Localization.Tr("RecoveryError");
                else if (item.Archived || item.Decision == RecoveryDecision.CurrentRampChanged) info.Text = Localization.Tr("RecoveryHintChanged");
                else if (item.Decision == RecoveryDecision.OfferExplicitRestore) info.Text = Localization.Tr("RecoveryHintOffer");
                else info.Text = Localization.Tr("RecoveryHintDeferred");
            }
        }
        private void Resolve(bool apply)
        {
            var item = records.SelectedItem as RecoveryItem;
            if (item == null || busy || (apply && !restore.Enabled) || (!apply && !keep.Enabled)) return;
            Run(item, apply);
        }
        private void Run(RecoveryItem item, bool apply)
        {
            if (lane == null || journal == null || busy || lane.IsSealed) return;
            busy = true; UpdateButtons(); info.Text = Localization.Tr("RecoveryReading");
            long gen = lane.Submit(true, delegate(Func<bool> unused)
            {
                var outcome = item == null ? null : journal.Resolve(item, apply);
                RecoveryScan scan = journal.Scan(outcome == null || outcome.Success);
                if (outcome != null) { scan.Success = outcome.Success && scan.Success; scan.SummaryMessage = outcome.SummaryMessage; }
                return scan;
            }, delegate(HardwareWorkQueue<ApplyResult>.Completion done)
            {
                try { BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed) return;
                    busy = false;
                    var scan = done.Result as RecoveryScan;
                    if (done.Error != null || scan == null) { info.Text = Localization.Tr("RecoveryError"); UpdateButtons(); return; }
                    Render(scan);
                    if (item != null && scan.Success && records.Items.Count == 0) { Close(); return; }
                    if (item != null && !scan.Success) info.Text = Localization.Tr("RecoveryError");
                }); } catch (InvalidOperationException) { }
            });
            if (gen < 0) { busy = false; info.Text = Localization.Tr("RecoveryError"); UpdateButtons(); }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Closing a window while an explicit restore is queued must not enable
            // another apply. The owner keeps Master OFF on close regardless.
            base.OnFormClosing(e);
        }
    }
}
