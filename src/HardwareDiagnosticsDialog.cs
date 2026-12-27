using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VisioNAT
{
    internal sealed class HardwareDiagnosticsDialog : DpiDialog
    {
        private readonly HardwareWorkQueue<ApplyResult> lane;
        private readonly DarkComboBox displays;
        private readonly DarkButton refresh, export, unlockGammaRange;
        private readonly Label status, note, gammaRangeStatus;
        private readonly DarkCheckBox cached;
        private readonly DiagnosticGraph graph;
        private HardwareDiagnosticsResult latest;
        private int request;
        internal HardwareDiagnosticsDialog(HardwareWorkQueue<ApplyResult> lane)
        {
            this.lane = lane;
            var theme = ThemeManager.CurrentTheme;
            Text = Localization.Tr("DiagTitle");
            Font = UiFontCache.Get("Segoe UI", 9f);
            ClientSize = new Size(650, 530); MinimumSize = new Size(440, 430);
            StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; MinimizeBox = false;
            BackColor = theme.WindowBack; ForeColor = theme.TextPrimary;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 5 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var head = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 4) };
            this.HandleCreated += delegate { UiFontCache.ApplyScrollTheme(this, theme.IsDark); UiFontCache.ApplyScrollTheme(root, theme.IsDark); };
            displays = new DarkComboBox { AccessibleName = Localization.Tr("DiagTitle"), Width = 180 };
            displays.ApplyTheme(theme);
            refresh = NewButton("DiagRefresh", theme); export = NewButton("DiagExport", theme); export.Enabled = false;
            string cachedText = Localization.Tr("DiagCached");
            int cachedW = Math.Max(120, TextRenderer.MeasureText(cachedText, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + 30);
            cached = new DarkCheckBox { Text = cachedText, Width = cachedW, Height = 26, Margin = new Padding(4, 2, 4, 2), Enabled = false };
            cached.ApplyTheme(theme);
            head.Controls.Add(displays); head.Controls.Add(refresh); head.Controls.Add(export); head.Controls.Add(cached);
            root.Controls.Add(head, 0, 0);
            status = new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 4, 3, 6) };
            root.Controls.Add(status, 0, 1);
            graph = new DiagnosticGraph(theme) { AccessibleName = Localization.Tr("DiagLegend"), Dock = DockStyle.Fill, MinimumSize = new Size(100, 90) };
            root.Controls.Add(graph, 0, 2);
            note = new Label { AutoSize = true, Dock = DockStyle.Fill, ForeColor = theme.TextSecondary, Text = Localization.Tr("DiagNote") + "\n" + Localization.Tr("DiagLegend"), Margin = new Padding(3, 6, 3, 5) };
            root.Controls.Add(note, 0, 3);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = true };
            var close = NewButton("Close", theme); close.Click += delegate { Close(); };
            unlockGammaRange = NewButton("DiagUnlockGammaRange", theme);
            unlockGammaRange.Click += delegate { UnlockGammaRange(); };
            gammaRangeStatus = new Label { AutoSize = true, ForeColor = theme.TextSecondary, Margin = new Padding(3, 8, 12, 4) };
            actions.Controls.Add(close);
            actions.Controls.Add(unlockGammaRange);
            actions.Controls.Add(gammaRangeStatus);
            root.Controls.Add(actions, 0, 4); Controls.Add(root);
            UpdateGammaRangeStatus();
            displays.SelectedIndexChanged += delegate { ShowSelection(); };
            cached.CheckedChanged += delegate { ShowSelection(); };
            refresh.Click += delegate { RefreshRead(); };
            export.Click += delegate { ExportSample(); };
            Shown += delegate { RefreshRead(); };
            AttachCustomChrome();
        }
        private static DarkButton NewButton(string key, ThemeDefinition theme)
        {
            var b = new DarkButton { Text = Localization.Tr(key), AutoSize = true, Height = 30, Padding = new Padding(8, 0, 8, 0) };
            b.ApplyTheme(theme); return b;
        }
        private void RefreshRead()
        {
            int token = ++request;
            refresh.Enabled = false; export.Enabled = false; cached.Enabled = false;
            status.Text = Localization.Tr("DiagReading");
            graph.Sample = null; graph.Invalidate();
            if (lane == null)
            {
                refresh.Enabled = true; latest = null; displays.Items.Clear();
                status.Text = Localization.Tr("DiagUnavailable");
                return;
            }
            bool accepted = lane.TryObserve(delegate(Func<bool> current) { return GammaEngine.ReadDiagnostics(current); },
                delegate(HardwareWorkQueue<ApplyResult>.Completion done)
                {
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (IsDisposed || request != token) return;
                            refresh.Enabled = true;
                            latest = done.Error == null ? done.Result as HardwareDiagnosticsResult : null;
                            var old = displays.SelectedItem as DisplayDiagnosticSample;
                            displays.Items.Clear();
                            if (latest != null && !latest.Partial)
                            {
                                foreach (var s in latest.Displays) displays.Items.Add(s);
                                if (displays.Items.Count > 0)
                                {
                                    int selection = 0;
                                    for (int i = 0; i < latest.Displays.Count; i++)
                                        if (old != null && string.Equals(latest.Displays[i].DeviceName, old.DeviceName, StringComparison.OrdinalIgnoreCase)) selection = i;
                                    displays.SelectedIndex = selection;
                                }
                            }
                            ShowSelection();
                        });
                    }
                    catch (InvalidOperationException) { /* Form closed before read completed. */ }
                });
            if (!accepted) { refresh.Enabled = true; latest = null; displays.Items.Clear(); status.Text = Localization.Tr("DiagUnavailable"); }
        }
        private static string Number(double? n) { return n.HasValue ? n.Value.ToString("0.0", CultureInfo.CurrentCulture) : "—"; }
        private static string Integer(int? n) { return n.HasValue ? n.Value.ToString(CultureInfo.CurrentCulture) : "—"; }
        private DisplayDiagnosticSample SelectedSample()
        {
            var s = displays.SelectedItem as DisplayDiagnosticSample;
            return s != null && cached.Checked && s.Historical != null ? s.Historical : s;
        }
        private void ShowSelection()
        {
            var fresh = displays.SelectedItem as DisplayDiagnosticSample;
            // A refresh in flight must not accidentally display/export stale data.
            if (!refresh.Enabled) return;
            cached.Enabled = fresh != null && fresh.Historical != null;
            if (!cached.Enabled && cached.Checked) { cached.Checked = false; return; }
            var s = SelectedSample();
            graph.Sample = s; graph.Invalidate(); export.Enabled = s != null && s.Observed.HasValue;
            status.ForeColor = ThemeManager.CurrentTheme.TextPrimary;
            if (s == null) { status.Text = Localization.Tr("DiagUnavailable"); return; }
            status.Text = (s.IsHistorical ? Localization.Tr("DiagCached") + " | " : "") + s.DeviceName + " | " + s.HdrStatus + " | " + s.ReadStatus + " | " + s.LastOperation +
                "\n" + string.Format(Localization.Tr("DiagMetrics"), Number(s.IsHistorical ? (double?)null : s.ReadMilliseconds), Number(s.LastWriteMilliseconds), Integer(s.DeltaToBaseline), Integer(s.DeltaToRequested)) +
                "\n" + string.Format(Localization.Tr("DiagDirty"), fresh != null && fresh.Dirty.HasValue ? (fresh.Dirty.Value ? "1" : "0") : "?", latest == null ? 0 : latest.DisconnectedDirty) + " | Σ: " + (latest == null ? 0 : latest.PendingDirty) +
                " | " + s.SampleUtc.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.CurrentCulture) +
                (s.LastWriteAtUtc.HasValue ? " | GDI: " + s.LastWriteAtUtc.Value.ToLocalTime().ToString("HH:mm:ss.fff", CultureInfo.CurrentCulture) : "");
        }
        private const string IcmRegPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM";
        private static int? ReadGdiIcmGammaRange()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(IcmRegPath, false))
                {
                    if (key == null) return null;
                    object val = key.GetValue("GdiIcmGammaRange", null);
                    if (val == null) return null;
                    return Convert.ToInt32(val, CultureInfo.InvariantCulture);
                }
            }
            catch { return null; }
        }
        private void UpdateGammaRangeStatus()
        {
            if (gammaRangeStatus == null || unlockGammaRange == null) return;
            int? range = ReadGdiIcmGammaRange();
            bool unlocked = range.HasValue && range.Value >= 256;
            gammaRangeStatus.Text = unlocked
                ? Localization.Tr("DiagGammaRangeUnlocked")
                : Localization.Tr("DiagGammaRangeDefault");
            gammaRangeStatus.ForeColor = unlocked ? ThemeManager.CurrentTheme.Accent : ThemeManager.CurrentTheme.TextSecondary;
            unlockGammaRange.Visible = !unlocked;
            unlockGammaRange.Enabled = !unlocked;
        }
        private void UnlockGammaRange()
        {
            if (MessageBox.Show(this, Localization.Tr("DiagUnlockGammaRangeConfirm"), "VisioNAT",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "reg.exe",
                    Arguments = "add \"HKLM\\" + IcmRegPath + "\" /v GdiIcmGammaRange /t REG_DWORD /d 256 /f",
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(10000);
                }
            }
            catch { }
            UpdateGammaRangeStatus();
        }
        private void ExportSample()
        {
            var s = SelectedSample();
            if (s == null || !s.Observed.HasValue || !refresh.Enabled) return;
            using (var save = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = (s.IsHistorical ? "VisioNAT-last-boost-" : "VisioNAT-current-") + s.SampleUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv", AddExtension = true, DefaultExt = "csv" })
                if (save.ShowDialog(this) == DialogResult.OK)
                {
                    try { File.WriteAllText(save.FileName, s.ToCsv()); }
                    catch (Exception ex) { status.Text = ex.Message; status.ForeColor = Color.Orange; }
                }
        }
    }

    internal sealed class DiagnosticGraph : Control
    {
        private readonly ThemeDefinition theme;
        internal DisplayDiagnosticSample Sample;
        private static readonly Color[] Channels = { Color.FromArgb(240, 100, 100), Color.FromArgb(95, 220, 153), Color.FromArgb(106, 156, 245) };
        internal DiagnosticGraph(ThemeDefinition theme)
        {
            this.theme = theme; DoubleBuffered = true; ResizeRedraw = true; BackColor = theme.CardBack; ForeColor = theme.TextPrimary;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; g.Clear(BackColor);
            int dpi = DpiGeometry.ClampDpi((int)Math.Round(g.DpiX));
            Func<int, int> dp = n => DpiGeometry.Pixels(n, dpi);
            var area = new RectangleF(dp(34), dp(12), Math.Max(1, Width - dp(52)), Math.Max(1, Height - dp(39)));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var grid = new Pen(Color.FromArgb(70, ForeColor)))
            using (var text = new SolidBrush(ForeColor))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float x = area.Left + area.Width * i / 4, y = area.Top + area.Height * i / 4;
                    g.DrawLine(grid, x, area.Top, x, area.Bottom); g.DrawLine(grid, area.Left, y, area.Right, y);
                }
                g.DrawString("0", Font, text, area.Left, area.Bottom + dp(4));
                g.DrawString("255", Font, text, area.Right - dp(26), area.Bottom + dp(4));
                if (Sample == null || !Sample.Observed.HasValue)
                { g.DrawString(Localization.Tr("DiagNoRead"), Font, text, new RectangleF(area.Left + dp(6), area.Top + dp(9), Math.Max(1, area.Width - dp(12)), Math.Max(1, area.Height - dp(12)))); return; }
            }
            DrawRamp(g, area, Sample.Baseline, DashStyle.Dot, true, 1);
            DrawRamp(g, area, Sample.Requested, DashStyle.Dash, false, 1);
            DrawRamp(g, area, Sample.Observed, DashStyle.Solid, false, 2);
        }
        private void DrawRamp(Graphics g, RectangleF area, GammaEngine.RAMP? ramp, DashStyle dash, bool baseline, float width)
        {
            if (!ramp.HasValue || !HardwareDiagnosticsResult.ValidRamp(ramp.Value)) return;
            var r = ramp.Value; var arrays = new ushort[][] { r.Red, r.Green, r.Blue };
            for (int c = 0; c < 3; c++)
            {
                var points = new PointF[256];
                for (int i = 0; i < 256; i++) points[i] = new PointF(area.Left + area.Width * i / 255f, area.Bottom - area.Height * arrays[c][i] / 65535f);
                using (var pen = new Pen(baseline ? theme.TextSecondary : Channels[c], width) { DashStyle = dash }) g.DrawLines(pen, points);
            }
        }
    }
}
