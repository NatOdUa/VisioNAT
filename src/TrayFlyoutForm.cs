using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace VisioNAT
{
    /// <summary>
    /// Compact native WinForms tray quick-flyout popup (~304x284 logical px).
    /// Auto-closes on Deactivate or Escape. Delegates all state mutations back to MainForm.
    /// Strict C# 5 compatible.
    /// </summary>
    internal sealed class TrayFlyoutForm : Form
    {
        private readonly Panel pnlHeader;
        private readonly Panel logoBox;
        private readonly Label lblTitle;
        private readonly Label lblGame;
        private readonly DarkButton btnOpen;
        private readonly DarkButton btnMaster;
        private readonly DarkButton btnPause;
        private readonly Label lblPreset;
        private readonly DarkComboBox cbPreset;
        private readonly Label lblGamma;
        private readonly Label lblGammaVal;
        private readonly DarkTrackBar tbGamma;
        private readonly Label lblBacklight;
        private readonly Label lblBacklightVal;
        private readonly DarkTrackBar tbBacklight;
        private readonly Label lblHwContrast;
        private readonly Label lblHwContrastVal;
        private readonly DarkTrackBar tbHwContrast;
        private readonly DarkComboBox cbMonitor;
        private readonly DarkButton btnHdrToggle;
        private readonly DarkButton btnRestore;
        private readonly ToolTip flyoutTip;

        private readonly Action onToggleMaster;
        private readonly Action onTogglePause;
        private readonly Action<string> onSelectPreset;
        private readonly Action<int> onGammaChanged;
        private readonly Action<int> onBacklightChanged;
        private readonly Action<int> onHwContrastChanged;
        private readonly Action<string> onMonitorSelected;
        private readonly Action<string, bool> onToggleHdr;
        private readonly Action onRestoreColors;
        private readonly Action onOpenWindow;

        private bool syncing;
        private bool showBacklight;
        private bool showHwContrast;
        private bool showMonitorSelector;
        private bool showHdrButton;
        private bool selectedDisplayHdrOn;
        private string selectedDisplayDevice = "";
        private readonly System.Collections.Generic.List<string> monitorDevices = new System.Collections.Generic.List<string>();
        private int dpi = 96;

        internal TrayFlyoutForm(
            Action toggleMaster,
            Action togglePause,
            Action<string> selectPreset,
            Action<int> gammaChanged,
            Action restoreColors,
            Action openWindow)
            : this(toggleMaster, togglePause, selectPreset, gammaChanged, restoreColors, openWindow, null)
        {
        }

        internal TrayFlyoutForm(
            Action toggleMaster,
            Action togglePause,
            Action<string> selectPreset,
            Action<int> gammaChanged,
            Action restoreColors,
            Action openWindow,
            Action<int> backlightChanged)
            : this(toggleMaster, togglePause, selectPreset, gammaChanged, restoreColors, openWindow, backlightChanged, null)
        {
        }

        internal TrayFlyoutForm(
            Action toggleMaster,
            Action togglePause,
            Action<string> selectPreset,
            Action<int> gammaChanged,
            Action restoreColors,
            Action openWindow,
            Action<int> backlightChanged,
            Action<int> hwContrastChanged)
            : this(toggleMaster, togglePause, selectPreset, gammaChanged, restoreColors, openWindow, backlightChanged, hwContrastChanged, null, null)
        {
        }

        internal TrayFlyoutForm(
            Action toggleMaster,
            Action togglePause,
            Action<string> selectPreset,
            Action<int> gammaChanged,
            Action restoreColors,
            Action openWindow,
            Action<int> backlightChanged,
            Action<int> hwContrastChanged,
            Action<string> monitorSelected,
            Action<string, bool> toggleHdr)
        {
            onToggleMaster = toggleMaster;
            onTogglePause = togglePause;
            onSelectPreset = selectPreset;
            onGammaChanged = gammaChanged;
            onBacklightChanged = backlightChanged;
            onHwContrastChanged = hwContrastChanged;
            onMonitorSelected = monitorSelected;
            onToggleHdr = toggleHdr;
            onRestoreColors = restoreColors;
            onOpenWindow = openWindow;

            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.DoubleBuffered = true;
            this.AutoScaleMode = AutoScaleMode.None;
            this.Text = "VisioNAT";
            Icon resolved = UiFontCache.ResolveAppIcon();
            if (resolved != null) this.Icon = resolved;

            pnlHeader = new Panel { TabStop = false };
            logoBox = new Panel { TabStop = false };
            logoBox.Paint += delegate(object s, PaintEventArgs e)
            {
                if (this.Icon != null)
                {
                    e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    e.Graphics.DrawIcon(this.Icon, logoBox.ClientRectangle);
                }
            };
            lblTitle = new Label { Text = "VisioNAT", Font = UiFontCache.Get("Segoe UI", 9.5f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
            btnOpen = new DarkButton { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnOpen.Click += delegate { if (onOpenWindow != null) onOpenWindow(); this.Close(); };

            lblGame = new Label { Font = UiFontCache.Get("Segoe UI", 8.25f), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };

            btnMaster = new DarkButton { Glyph = ButtonGlyph.Power, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnMaster.Click += delegate { if (onToggleMaster != null) onToggleMaster(); };

            btnPause = new DarkButton { Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnPause.Click += delegate { if (onTogglePause != null) onTogglePause(); };

            lblPreset = new Label { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
            cbPreset = new DarkComboBox();
            cbPreset.SelectionChangeCommitted += delegate
            {
                if (!syncing && cbPreset.SelectedItem != null && onSelectPreset != null)
                    onSelectPreset(cbPreset.SelectedItem.ToString());
            };

            lblGamma = new Label { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
            lblGammaVal = new Label { Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleRight };
            tbGamma = new DarkTrackBar
            {
                Minimum = 30,
                Maximum = 250,
                Value = 100,
                AccessibleValueFormatter = v => (v / 100.0).ToString("0.00", CultureInfo.InvariantCulture),
                AccessibleValueParser = raw => DarkTrackBar.ParseGammaAccessibleValue(raw, 30, 250)
            };
            tbGamma.ValueChanged += delegate
            {
                if (syncing) return;
                lblGammaVal.Text = (tbGamma.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                if (onGammaChanged != null) onGammaChanged(tbGamma.Value);
            };

            lblBacklight = new Label { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Visible = false };
            lblBacklightVal = new Label { Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Visible = false };
            tbBacklight = new DarkTrackBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = 50,
                Visible = false,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100)
            };
            tbBacklight.ValueChanged += delegate
            {
                if (syncing) return;
                lblBacklightVal.Text = tbBacklight.Value.ToString(CultureInfo.InvariantCulture) + "%";
                if (onBacklightChanged != null) onBacklightChanged(tbBacklight.Value);
            };
            tbBacklight.MouseWheel += OnHardwareWheel;

            lblHwContrast = new Label { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Visible = false };
            lblHwContrastVal = new Label { Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Visible = false };
            tbHwContrast = new DarkTrackBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = 50,
                Visible = false,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100)
            };
            tbHwContrast.ValueChanged += delegate
            {
                if (syncing) return;
                lblHwContrastVal.Text = tbHwContrast.Value.ToString(CultureInfo.InvariantCulture) + "%";
                if (onHwContrastChanged != null) onHwContrastChanged(tbHwContrast.Value);
            };
            tbHwContrast.MouseWheel += OnHardwareWheel;

            cbMonitor = new DarkComboBox { Visible = false };
            cbMonitor.SelectionChangeCommitted += delegate
            {
                if (syncing || cbMonitor.SelectedIndex < 0 || cbMonitor.SelectedIndex >= monitorDevices.Count) return;
                selectedDisplayDevice = monitorDevices[cbMonitor.SelectedIndex];
                if (onMonitorSelected != null) onMonitorSelected(selectedDisplayDevice);
            };
            btnHdrToggle = new DarkButton { Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), Cursor = Cursors.Hand, Visible = false };
            btnHdrToggle.Click += delegate
            {
                if (!string.IsNullOrEmpty(selectedDisplayDevice) && onToggleHdr != null)
                    onToggleHdr(selectedDisplayDevice, !selectedDisplayHdrOn);
            };

            btnRestore = new DarkButton { Glyph = ButtonGlyph.Restore, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnRestore.Click += delegate { if (onRestoreColors != null) onRestoreColors(); };

            flyoutTip = new ToolTip { ShowAlways = true, AutoPopDelay = 8000 };
            // Twinkle-style wheel gestures inside flyout only (zero global mouse hooks):
            // Wheel -> DDC/CI Brightness ±5%, Ctrl+Wheel -> DDC/CI Contrast ±5%
            this.MouseWheel += OnHardwareWheel;
            foreach (Control wc in new Control[] { pnlHeader, logoBox, lblTitle, lblGame, lblPreset, lblBacklight, lblBacklightVal, lblHwContrast, lblHwContrastVal })
                wc.MouseWheel += OnHardwareWheel;

            pnlHeader.Controls.AddRange(new Control[] { logoBox, lblTitle, btnOpen });
            this.Controls.AddRange(new Control[] {
                pnlHeader, lblGame, btnMaster, btnPause,
                lblPreset, cbPreset, lblGamma, lblGammaVal, tbGamma,
                cbMonitor, btnHdrToggle,
                lblBacklight, lblBacklightVal, tbBacklight,
                lblHwContrast, lblHwContrastVal, tbHwContrast, btnRestore
            });

            this.Deactivate += delegate { if (!this.IsDisposed) this.Close(); };
            LayoutForDpi(DpiGeometry.ForWindow(this));
        }

        private int U(int v) { return (int)Math.Round(v * (dpi / 96.0), MidpointRounding.AwayFromZero); }

        private void LayoutForDpi(int targetDpi)
        {
            dpi = DpiGeometry.ClampDpi(targetDpi);
            int w = U(352);
            int extraDisplayRow = (showMonitorSelector || showHdrButton) ? U(34) : 0;
            int h = U(256 + (showBacklight ? 52 : 0) + (showHwContrast ? 52 : 0)) + extraDisplayRow;
            int pad = U(12);
            int inner = w - 2 * pad;
            this.ClientSize = new Size(w, h);

            pnlHeader.SetBounds(0, 0, w, U(42));
            logoBox.SetBounds(pad, U(11), U(20), U(20));
            lblTitle.SetBounds(pad + U(26), U(10), U(130), U(22));
            btnOpen.SetBounds(w - pad - U(92), U(7), U(92), U(28));

            int y = U(50);
            lblGame.SetBounds(pad, y, inner, U(20)); y += U(24);

            int half = (inner - U(8)) / 2;
            btnMaster.SetBounds(pad, y, half, U(32));
            btnPause.SetBounds(pad + half + U(8), y, inner - half - U(8), U(32));
            y += U(40);

            lblPreset.SetBounds(pad, y, U(74), U(24));
            cbPreset.LayoutDpi = dpi;
            cbPreset.ItemHeight = U(22);
            cbPreset.SetBounds(pad + U(76), y, inner - U(76), U(26));
            y += U(34);

            lblGamma.SetBounds(pad, y, inner - U(60), U(18));
            lblGammaVal.SetBounds(w - pad - U(58), y, U(58), U(18));
            y += U(20);
            tbGamma.LayoutDpi = dpi;
            tbGamma.SetBounds(pad, y, inner, U(24));
            y += U(34);

            cbMonitor.Visible = showMonitorSelector;
            btnHdrToggle.Visible = showHdrButton;
            if (showMonitorSelector || showHdrButton)
            {
                int hdrW = showHdrButton ? U(96) : 0;
                if (showMonitorSelector && showHdrButton)
                {
                    cbMonitor.LayoutDpi = dpi;
                    cbMonitor.ItemHeight = U(22);
                    cbMonitor.SetBounds(pad, y, inner - hdrW - U(8), U(26));
                    btnHdrToggle.SetBounds(w - pad - hdrW, y, hdrW, U(26));
                }
                else if (showMonitorSelector)
                {
                    cbMonitor.LayoutDpi = dpi;
                    cbMonitor.ItemHeight = U(22);
                    cbMonitor.SetBounds(pad, y, inner, U(26));
                }
                else
                {
                    btnHdrToggle.SetBounds(pad, y, inner, U(26));
                }
                y += U(34);
            }

            lblBacklight.Visible = showBacklight;
            lblBacklightVal.Visible = showBacklight;
            tbBacklight.Visible = showBacklight;
            if (showBacklight)
            {
                lblBacklight.SetBounds(pad, y, inner - U(56), U(18));
                lblBacklightVal.SetBounds(w - pad - U(54), y, U(54), U(18));
                y += U(20);
                tbBacklight.LayoutDpi = dpi;
                tbBacklight.SetBounds(pad, y, inner, U(24));
                y += U(32);
            }

            lblHwContrast.Visible = showHwContrast;
            lblHwContrastVal.Visible = showHwContrast;
            tbHwContrast.Visible = showHwContrast;
            if (showHwContrast)
            {
                lblHwContrast.SetBounds(pad, y, inner - U(56), U(18));
                lblHwContrastVal.SetBounds(w - pad - U(54), y, U(54), U(18));
                y += U(20);
                tbHwContrast.LayoutDpi = dpi;
                tbHwContrast.SetBounds(pad, y, inner, U(24));
                y += U(32);
            }

            btnRestore.SetBounds(pad, y, inner, U(32));
        }

        internal void PositionNearCursor()
        {
            Point pt = Cursor.Position;
            Screen scr = Screen.FromPoint(pt);
            Rectangle wa = scr.WorkingArea;
            int x = pt.X - this.Width / 2;
            int y = wa.Bottom - this.Height - U(8);
            if (pt.Y < wa.Top + wa.Height / 2)
                y = wa.Top + U(8);
            Rectangle fitted = UiPresentation.Fit(new Rectangle(x, y, this.Width, this.Height), wa);
            this.Location = fitted.Location;
        }

        internal void SyncDisplays(System.Collections.Generic.List<DisplayEndpointInfo> displays, string activeDevice)
        {
            syncing = true;
            try
            {
                monitorDevices.Clear();
                cbMonitor.Items.Clear();
                bool hdrCapable = false;
                bool hdrOn = false;
                int selIdx = 0;
                if (displays != null && displays.Count > 0)
                {
                    for (int i = 0; i < displays.Count; i++)
                    {
                        DisplayEndpointInfo ep = displays[i];
                        monitorDevices.Add(ep.DeviceName);
                        cbMonitor.Items.Add(ep.FormatLabel(false));
                        if (!string.IsNullOrEmpty(activeDevice) &&
                            string.Equals(ep.DeviceName, activeDevice, StringComparison.OrdinalIgnoreCase))
                        {
                            selIdx = i;
                            hdrCapable = ep.HdrSupported;
                            hdrOn = ep.IsHdr;
                        }
                    }
                    if (string.IsNullOrEmpty(activeDevice) || selIdx >= displays.Count)
                    {
                        selIdx = 0;
                        hdrCapable = displays[0].HdrSupported;
                        hdrOn = displays[0].IsHdr;
                    }
                    selectedDisplayDevice = displays[selIdx].DeviceName;
                    cbMonitor.SelectedIndex = selIdx;
                }
                else
                {
                    selectedDisplayDevice = activeDevice ?? "";
                }
                selectedDisplayHdrOn = hdrOn;
                bool wantMon = monitorDevices.Count >= 2;
                bool wantHdr = hdrCapable && onToggleHdr != null;
                if (wantMon != showMonitorSelector || wantHdr != showHdrButton)
                {
                    showMonitorSelector = wantMon;
                    showHdrButton = wantHdr;
                    LayoutForDpi(dpi);
                    if (this.Visible) PositionNearCursor();
                }
                ThemeDefinition t = ThemeManager.CurrentTheme;
                cbMonitor.ApplyTheme(t);
                btnHdrToggle.Text = hdrOn ? "HDR: ON" : "HDR: OFF";
                btnHdrToggle.ApplyTheme(t, isSuccess: hdrOn);
                if (hdrOn)
                {
                    Color warn = Color.FromArgb(245, 158, 11);
                    btnHdrToggle.BorderColor = warn;
                    btnHdrToggle.ForeColor = UiContrast.Readable(warn, btnHdrToggle.NormalColor);
                }
            }
            finally { syncing = false; }
        }

        internal void SyncState(GameProfile target, bool masterOn, int pauseRemainingMins, int gammaSliderVal)
        {
            SyncState(target, masterOn, pauseRemainingMins, gammaSliderVal, null, null, null);
        }

        internal void SyncState(GameProfile target, bool masterOn, int pauseRemainingMins, int gammaSliderVal,
            int? hwBrightnessPct, string hwSource)
        {
            SyncState(target, masterOn, pauseRemainingMins, gammaSliderVal, hwBrightnessPct, hwSource, null);
        }

        internal void SyncState(GameProfile target, bool masterOn, int pauseRemainingMins, int gammaSliderVal,
            int? hwBrightnessPct, string hwSource, int? hwContrastPct)
        {
            syncing = true;
            try
            {
                bool wantBacklight = hwBrightnessPct.HasValue;
                bool wantContrast = hwContrastPct.HasValue;
                if (wantBacklight != showBacklight || wantContrast != showHwContrast)
                {
                    showBacklight = wantBacklight;
                    showHwContrast = wantContrast;
                    LayoutForDpi(dpi);
                    if (this.Visible) PositionNearCursor();
                }

                ThemeDefinition t = ThemeManager.CurrentTheme;
                this.BackColor = t.WindowBack;
                pnlHeader.BackColor = t.HeaderBack;
                lblTitle.ForeColor = t.TextPrimary;
                lblGame.ForeColor = t.TextSecondary;
                lblPreset.ForeColor = t.TextPrimary;
                lblGamma.ForeColor = t.TextPrimary;
                lblGammaVal.ForeColor = UiContrast.Readable(t.Accent, t.WindowBack);
                lblBacklight.ForeColor = t.TextPrimary;
                lblBacklightVal.ForeColor = UiContrast.Readable(t.Accent, t.WindowBack);
                lblHwContrast.ForeColor = t.TextPrimary;
                lblHwContrastVal.ForeColor = UiContrast.Readable(t.Accent, t.WindowBack);

                btnOpen.Text = Localization.Tr("FlyoutOpen");
                btnOpen.ApplyTheme(t);

                btnMaster.Text = StripLeadingBullet(Localization.Tr(masterOn ? "MasterOn" : "MasterOff"));
                btnMaster.ApplyTheme(t, isSuccess: masterOn);
                if (!masterOn)
                {
                    Color offBorder = Color.FromArgb(245, 158, 11);
                    btnMaster.BorderColor = offBorder;
                    btnMaster.ForeColor = UiContrast.Readable(offBorder, btnMaster.NormalColor);
                }

                btnPause.Text = pauseRemainingMins > 0
                    ? string.Format(Localization.Tr("TrayResumePause"), pauseRemainingMins)
                    : Localization.Tr("FlyoutPause1h");
                btnPause.ApplyTheme(t);
                if (pauseRemainingMins > 0)
                {
                    Color warn = Color.FromArgb(245, 158, 11);
                    btnPause.BorderColor = warn;
                    btnPause.ForeColor = UiContrast.Readable(warn, btnPause.NormalColor);
                }

                lblPreset.Text = Localization.Tr("PresetLabel");
                lblGamma.Text = Localization.Tr("GammaLabel");
                btnRestore.Text = Localization.Tr("UiRestore");
                btnRestore.ApplyTheme(t, isDanger: true);

                cbPreset.ApplyTheme(t);
                cbPreset.Items.Clear();
                if (target != null)
                {
                    lblGame.Text = target.IsDesktop ? Localization.Tr("DesktopProfileName") : target.Name;
                    foreach (ColorPreset p in target.Presets)
                        cbPreset.Items.Add(p.Name);
                    int sel = 0;
                    for (int i = 0; i < target.Presets.Count; i++)
                    {
                        if (string.Equals(target.Presets[i].Name, target.SelectedPresetName, StringComparison.OrdinalIgnoreCase))
                        {
                            sel = i;
                            break;
                        }
                    }
                    if (cbPreset.Items.Count > 0) cbPreset.SelectedIndex = sel;
                }
                else
                {
                    lblGame.Text = "—";
                }

                tbGamma.ApplyTheme(t);
                int clamped = Math.Max(tbGamma.Minimum, Math.Min(tbGamma.Maximum, gammaSliderVal));
                tbGamma.Value = clamped;
                lblGammaVal.Text = (clamped / 100.0).ToString("0.00", CultureInfo.InvariantCulture);

                if (showBacklight && hwBrightnessPct.HasValue)
                {
                    string src = string.IsNullOrEmpty(hwSource) ? "DDC/CI" : hwSource;
                    lblBacklight.Text = string.Format("{0} ({1})", Localization.Tr("FlyoutHwBrightness"), src);
                    tbBacklight.ApplyTheme(t);
                    int bp = Math.Max(0, Math.Min(100, hwBrightnessPct.Value));
                    tbBacklight.Value = bp;
                    lblBacklightVal.Text = bp.ToString(CultureInfo.InvariantCulture) + "%";
                }

                if (showHwContrast && hwContrastPct.HasValue)
                {
                    lblHwContrast.Text = Localization.Tr("FlyoutMonitorContrast") + " (DDC/CI)";
                    tbHwContrast.ApplyTheme(t);
                    int cp = Math.Max(0, Math.Min(100, hwContrastPct.Value));
                    tbHwContrast.Value = cp;
                    lblHwContrastVal.Text = cp.ToString(CultureInfo.InvariantCulture) + "%";
                }

                string wheelHint = (showBacklight || showHwContrast) ? Localization.Tr("FlyoutDdcWheelHint") : "";
                flyoutTip.SetToolTip(lblBacklight, wheelHint);
                flyoutTip.SetToolTip(tbBacklight, wheelHint);
                flyoutTip.SetToolTip(lblHwContrast, wheelHint);
                flyoutTip.SetToolTip(tbHwContrast, wheelHint);

                if (this.IsHandleCreated) UiFontCache.ApplyWindowChrome(this, t);
            }
            finally
            {
                syncing = false;
            }
        }

        private static string StripLeadingBullet(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.TrimStart('●', '○', '•', ' ');
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiFontCache.ApplyWindowChrome(this, ThemeManager.CurrentTheme);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            ThemeDefinition t = ThemeManager.CurrentTheme;
            if (t != null)
            {
                using (Pen p = new Pen(t.CardBorder, 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, this.ClientSize.Width - 1, this.ClientSize.Height - 1);
                }
            }
        }

        internal void ApplyHardwareWheelDelta(int delta, bool ctrlPressed)
        {
            if (delta == 0) return;
            int step = delta > 0 ? 5 : -5;
            if (ctrlPressed && showHwContrast)
            {
                int next = Math.Max(tbHwContrast.Minimum, Math.Min(tbHwContrast.Maximum, tbHwContrast.Value + step));
                if (next != tbHwContrast.Value) tbHwContrast.Value = next;
            }
            else if (!ctrlPressed && showBacklight)
            {
                int next = Math.Max(tbBacklight.Minimum, Math.Min(tbBacklight.Maximum, tbBacklight.Value + step));
                if (next != tbBacklight.Value) tbBacklight.Value = next;
            }
        }

        private void OnHardwareWheel(object sender, MouseEventArgs me)
        {
            if (!showBacklight && !showHwContrast) return;
            bool ctrl = (Control.ModifierKeys & Keys.Control) == Keys.Control;
            ApplyHardwareWheelDelta(me.Delta, ctrl);
            HandledMouseEventArgs hme = me as HandledMouseEventArgs;
            if (hme != null) hme.Handled = true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && flyoutTip != null) flyoutTip.Dispose();
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                this.Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
