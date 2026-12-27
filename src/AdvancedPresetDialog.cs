using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    // Modal draft editor. Hardware preview is explicit, bounded and never mutates a preset.
    internal sealed class AdvancedPresetDialog : DpiDialog
    {
        private readonly DarkNumericStepper strength, cutoff, warmth, smooth, redGain, greenGain, blueGain;
        private readonly DarkCheckBox preserve;
        private readonly LutCurveViewer graph;
        private readonly DarkCheckBox compare;
        private readonly double gamma, brightness, contrast;
        private readonly int mode;
        private readonly ThemeDefinition theme;
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        private HardwarePreviewSession hardwarePreview;
        private Func<bool> canStartPreview;
        private Timer previewUiTimer;
        private DarkButton previewA, previewB;
        private Label previewStatus;
        private FlowLayoutPanel previewPanel;
        private TableLayoutPanel previewFooter;
        private Label previewNote;
        private Panel advScroll;
        private TableLayoutPanel advTable;
        public AdvancedPresetOptions Options
        { get { return new AdvancedPresetOptions((int)strength.Value, (int)cutoff.Value, (int)warmth.Value, (int)smooth.Value, preserve.Checked,
            (int)redGain.Value, (int)greenGain.Value, (int)blueGain.Value); } }

        public AdvancedPresetDialog(ColorPreset preset, double g, double b, double c, int m)
        {
            gamma = g; brightness = b; contrast = c; mode = m;
            theme = ThemeManager.CurrentTheme;
            Text = Localization.Tr("AdvancedPreset") + " — " + preset.Name;
            Font = UiFontCache.Get("Segoe UI", 9f);
            ClientSize = new Size(510, 620);
            MinimumSize = new Size(370, 340);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false; MinimizeBox = false; MaximizeBox = false;
            BackColor = theme.WindowBack; ForeColor = theme.TextPrimary;
            var scroll = new Panel { Name = "advScroll", Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
            var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Padding = new Padding(4) };
            advScroll = scroll;
            advTable = table;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            scroll.Controls.Add(table); Controls.Add(scroll);
            scroll.SizeChanged += delegate { FitScrollWidth(); };
            scroll.HandleCreated += delegate { UiFontCache.ApplyScrollTheme(scroll, theme.IsDark); FitScrollWidth(); };
            var p = preset.Advanced;
            int row = 0;
            strength = AddNumber(table, row++, "ShadowBoost", 0, 100, 5, p.ShadowStrength);
            cutoff = AddNumber(table, row++, "ShadowRange", 25, 50, 5, p.ShadowCutoff);
            warmth = AddNumber(table, row++, "WarmthRelative", 4500, 6500, 100, p.Kelvin);
            smooth = AddNumber(table, row++, "SmoothTransition", 0, 500, 50, p.TransitionMs);
            var rgbRow = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, RowCount = 2, AutoSize = true, Margin = new Padding(3, 2, 3, 2) };
            rgbRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            rgbRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            rgbRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            redGain = AddCompactRgbCell(rgbRow, 0, "RgbRedGain", p.RedGain);
            greenGain = AddCompactRgbCell(rgbRow, 1, "RgbGreenGain", p.GreenGain);
            blueGain = AddCompactRgbCell(rgbRow, 2, "RgbBlueGain", p.BlueGain);
            AddFull(table, rgbRow, row++);
            preserve = new DarkCheckBox { Dock = DockStyle.Top, Height = 24, Text = Localization.Tr("PreserveCalibration"), Checked = p.PreserveCalibration, Margin = new Padding(3, 4, 3, 2) };
            preserve.ApplyTheme(theme);
            AddFull(table, preserve, row++);
            compare = new DarkCheckBox { Dock = DockStyle.Top, Height = 24, Text = Localization.Tr("PreviewOriginal"), Margin = new Padding(3, 2, 3, 2) };
            compare.ApplyTheme(theme);
            AddFull(table, compare, row++);
            graph = new LutCurveViewer { Height = 128, Dock = DockStyle.Top, Margin = new Padding(3, 2, 3, 4) };
            graph.ApplyTheme(theme); AddFull(table, graph, row++);
            var note = new Label { Text = Localization.Tr("AdvancedPreviewNote"), AutoSize = true, Dock = DockStyle.Fill, ForeColor = theme.TextSecondary, Margin = new Padding(3, 4, 3, 8) };
            AddFull(table, note, row++);
            // Fixed footer keeps A and the countdown available even in a short window.
            previewFooter = new TableLayoutPanel { Dock = DockStyle.Bottom, ColumnCount = 1, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12, 3, 12, 6), Visible = false };
            previewFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            previewPanel = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
            previewA = Button("HardwarePreviewA", DialogResult.None);
            previewB = Button("HardwarePreviewB", DialogResult.None);
            previewA.Click += delegate { if (hardwarePreview != null) hardwarePreview.PrepareOrRetry(); UpdatePreviewStatus(); };
            previewB.Click += delegate { StartHardwarePreview(); };
            previewPanel.Controls.Add(previewA); previewPanel.Controls.Add(previewB);
            previewFooter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            previewFooter.Controls.Add(previewPanel, 0, 0);
            previewStatus = new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 3, 3, 5) };
            previewFooter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            previewFooter.Controls.Add(previewStatus, 0, 1);
            previewNote = new Label { Text = Localization.Tr("HardwarePreviewNote"), AutoSize = true, Dock = DockStyle.Fill, ForeColor = theme.TextSecondary, Margin = new Padding(3, 3, 3, 5) };
            previewFooter.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            previewFooter.Controls.Add(previewNote, 0, 2);
            Controls.Add(previewFooter);
            Controls.SetChildIndex(previewFooter, Controls.Count - 1);
            var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
            var reset = Button("AdvancedReset", DialogResult.None);
            reset.Click += delegate { var d = AdvancedPresetOptions.Default; strength.Value = d.ShadowStrength; cutoff.Value = d.ShadowCutoff; warmth.Value = d.Kelvin; smooth.Value = d.TransitionMs; redGain.Value = d.RedGain; greenGain.Value = d.GreenGain; blueGain.Value = d.BlueGain; preserve.Checked = d.PreserveCalibration; };
            var ok = Button("AdvancedSave", DialogResult.OK);
            var cancel = Button("Close", DialogResult.Cancel);
            actions.Controls.Add(reset); actions.Controls.Add(ok); actions.Controls.Add(cancel); AddFull(table, actions, row++);
            AcceptButton = ok; CancelButton = cancel;
            strength.ValueChanged += Changed; cutoff.ValueChanged += Changed; warmth.ValueChanged += Changed;
            smooth.ValueChanged += Changed; redGain.ValueChanged += Changed; greenGain.ValueChanged += Changed; blueGain.ValueChanged += Changed;
            preserve.CheckedChanged += Changed; compare.CheckedChanged += Changed;
            Changed(null, EventArgs.Empty);
            AttachCustomChrome();
        }
        internal void AttachHardwarePreview(HardwarePreviewSession session, Func<bool> canStart)
        {
            hardwarePreview = session; canStartPreview = canStart;
            previewFooter.Visible = true;
            ResizePreviewFooter();
            previewUiTimer = new Timer { Interval = 100 };
            previewUiTimer.Tick += delegate { UpdatePreviewStatus(); };
            previewUiTimer.Start(); // presentation only: watchdog lives outside this message loop
            session.PrepareOrRetry();
            UpdatePreviewStatus();
        }
        private void UpdatePreviewStatus()
        {
            if (hardwarePreview == null || IsDisposed) return;
            var state = hardwarePreview.State;
            previewA.Enabled = state != HardwarePreviewState.Restoring && state != HardwarePreviewState.Closed;
            previewB.Enabled = state == HardwarePreviewState.Ready && canStartPreview != null && canStartPreview();
            string key = state == HardwarePreviewState.Active ? "HardwarePreviewActive" :
                state == HardwarePreviewState.Applying ? "HardwarePreviewApplying" :
                state == HardwarePreviewState.Restoring ? "HardwarePreviewRestoring" :
                state == HardwarePreviewState.Failed ? "HardwarePreviewFailed" :
                state == HardwarePreviewState.Closed ? "HardwarePreviewUnavailable" : "HardwarePreviewReady";
            string text = Localization.Tr(key);
            if (state == HardwarePreviewState.Active || state == HardwarePreviewState.Applying)
                text = string.Format(text, (hardwarePreview.RemainingMilliseconds + 999) / 1000);
            if (state == HardwarePreviewState.Ready && !previewB.Enabled) text = Localization.Tr("HardwarePreviewUnavailable");
            previewStatus.Text = text;
            previewStatus.ForeColor = state == HardwarePreviewState.Failed ? Color.FromArgb(255, 140, 60) : theme.TextPrimary;
            // Detailed driver errors stay in the log, never claim B applied on failure.
            if (state == HardwarePreviewState.Ready && !string.IsNullOrEmpty(hardwarePreview.Detail))
                previewStatus.Text += " • " + Localization.Tr("HardwarePreviewRejected");
        }
        private void StartHardwarePreview()
        {
            if (hardwarePreview == null || canStartPreview == null || !canStartPreview() || !IsHandleCreated) return;
            IntPtr window = Handle;
            string device = GammaEngine.GetMonitorDeviceFromWindow(window);
            // Worker/watchdog read native immutable HWND and device only, not WinForms controls.
            Func<bool> allowed = delegate
            {
                return GetForegroundWindow() == window && !string.IsNullOrEmpty(device) &&
                    string.Equals(GammaEngine.GetMonitorDeviceFromWindow(window), device, StringComparison.OrdinalIgnoreCase);
            };
            hardwarePreview.Start(device, gamma, brightness, contrast, mode, Options, allowed);
            UpdatePreviewStatus();
        }
        internal void CancelHardwarePreview(bool retryFailed = false)
        {
            if (hardwarePreview == null) return;
            if (retryFailed && hardwarePreview.State == HardwarePreviewState.Failed) hardwarePreview.PrepareOrRetry();
            else hardwarePreview.Cancel();
        }
        // Caller is responsible for a final restore barrier. Cancel watchdog before that
        // barrier so a late timer callback cannot supersede the owner's close completion.
        internal void DetachHardwarePreview()
        {
            if (previewUiTimer != null) { previewUiTimer.Stop(); previewUiTimer.Dispose(); previewUiTimer = null; }
            if (hardwarePreview != null) { hardwarePreview.DetachForOwnerRestore(); hardwarePreview = null; }
            canStartPreview = null;
            if (!IsDisposed && previewPanel != null) { previewPanel.Enabled = false; previewStatus.Text = Localization.Tr("HardwarePreviewUnavailable"); }
        }
        private void FitScrollWidth()
        {
            if (advScroll == null || advTable == null || advScroll.IsDisposed) return;
            advScroll.HorizontalScroll.Maximum = 0;
            advScroll.HorizontalScroll.Enabled = false;
            advScroll.HorizontalScroll.Visible = false;
            int maxW = Math.Max(DialogPixels(180), advScroll.ClientSize.Width - advScroll.Padding.Horizontal - 2);
            if (advTable.MaximumSize.Width != maxW)
                advTable.MaximumSize = new Size(maxW, 0);
            int contentH = advTable.Height + advScroll.Padding.Vertical;
            bool needV = contentH > advScroll.Height;
            if (!needV && advScroll.AutoScroll)
            {
                advScroll.AutoScrollPosition = Point.Empty;
                advScroll.AutoScrollMinSize = Size.Empty;
                advScroll.AutoScroll = false;
            }
            else if (needV)
            {
                if (!advScroll.AutoScroll) advScroll.AutoScroll = true;
                advScroll.AutoScrollMinSize = new Size(0, contentH);
            }
            advScroll.HorizontalScroll.Maximum = 0;
            advScroll.HorizontalScroll.Enabled = false;
            advScroll.HorizontalScroll.Visible = false;
        }
        private void ResizePreviewFooter()
        {
            if (previewNote == null || previewStatus == null) return;
            var max = new Size(Math.Max(DialogPixels(140), ClientSize.Width - DialogPixels(38)), 0);
            previewNote.MaximumSize = max; previewStatus.MaximumSize = max;
        }
        protected override void OnResize(EventArgs e)
        { base.OnResize(e); ResizePreviewFooter(); FitScrollWidth(); }
        protected override void OnDeactivate(EventArgs e)
        { CancelHardwarePreview(); base.OnDeactivate(e); }
        protected override void OnLocationChanged(EventArgs e)
        { CancelHardwarePreview(); base.OnLocationChanged(e); }
        protected override void OnFormClosing(FormClosingEventArgs e)
        { CancelHardwarePreview(); base.OnFormClosing(e); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x007E || m.Msg == 0x0218 || m.Msg == DpiGeometry.WmDpiChanged) CancelHardwarePreview(); // display change / power broadcast
            base.WndProc(ref m);
        }
        private void Changed(object sender, EventArgs e)
        {
            CancelHardwarePreview();
            if (compare.Checked) graph.SetParameters(1, 50, 50, 0, AdvancedPresetOptions.Default);
            else graph.SetParameters(gamma, brightness, contrast, mode, Options);
        }
        private DarkNumericStepper AddCompactRgbCell(TableLayoutPanel parent, int col, string key, int value)
        {
            var lbl = new Label { AutoSize = true, Text = Localization.Tr(key), Dock = DockStyle.Fill, Margin = new Padding(2, 2, 2, 1), ForeColor = theme.TextSecondary };
            var num = new DarkNumericStepper { AccessibleName = Localization.Tr(key), Minimum = 50, Maximum = 100, Increment = 2, Value = value, Dock = DockStyle.Top, Margin = new Padding(2, 0, 4, 2), Height = 26 };
            num.ApplyTheme(theme);
            parent.Controls.Add(lbl, col, 0);
            parent.Controls.Add(num, col, 1);
            return num;
        }
        private DarkNumericStepper AddNumber(TableLayoutPanel table, int row, string key, int min, int max, int increment, int value)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var stack = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(3) };
            var label = new Label { AutoSize = true, Text = Localization.Tr(key), Dock = DockStyle.Fill, Margin = new Padding(3, 4, 3, 0) };
            var slider = new DarkTrackBar { AccessibleName = Localization.Tr(key), Minimum = min, Maximum = max, Value = value, Height = 26, Dock = DockStyle.Top, Margin = new Padding(3, 0, 3, 3) };
            slider.ApplyTheme(theme); stack.Controls.Add(label, 0, 0); stack.Controls.Add(slider, 0, 1);
            var number = new DarkNumericStepper { AccessibleName = Localization.Tr(key), Minimum = min, Maximum = max, Increment = increment, Value = value, Dock = DockStyle.Fill, Margin = new Padding(3, 14, 3, 6), Height = 28 };
            number.ApplyTheme(theme);
            slider.ValueChanged += delegate { if (number.Value != slider.Value) number.Value = slider.Value; };
            number.ValueChanged += delegate { if (slider.Value != number.Value) slider.Value = number.Value; };
            table.Controls.Add(stack, 0, row); table.Controls.Add(number, 1, row);
            return number;
        }
        private static void AddFull(TableLayoutPanel table, Control c, int row)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(c, 0, row); table.SetColumnSpan(c, 2);
        }
        private DarkButton Button(string key, DialogResult result)
        {
            var b = new DarkButton { Text = Localization.Tr(key), AutoSize = true, Height = 33, Padding = new Padding(8, 0, 8, 0), DialogResult = result };
            b.ApplyTheme(theme, isSuccess: result == DialogResult.OK);
            return b;
        }
    }
}
