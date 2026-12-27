using System;
using System.Drawing;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    // Shared manual scaling for secondary windows. Do not recreate controls or
    // dispatch a new hardware action on a DPI notification.
    public class DpiDialog : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private const int ChromeLogicalHeight = 32;

        private int layoutDpi = 96;
        private bool loaded, scaling;
        private bool chromeInitialized, chromeResizable;
        private Panel chromeHeader;
        private Panel chromeIcon;
        private Label chromeTitle;
        private DarkButton chromeClose;
        private Size logicalMinimum;
        private readonly Dictionary<RowStyle, float> absoluteRows = new Dictionary<RowStyle, float>();
        private readonly Dictionary<ColumnStyle, float> absoluteColumns = new Dictionary<ColumnStyle, float>();
        protected virtual bool UseCustomChrome { get { return true; } }
        private void CaptureLogicalLayout(Control root)
        {
            var table = root as TableLayoutPanel;
            if (table != null)
            {
                foreach (RowStyle row in table.RowStyles)
                    if (row.SizeType == SizeType.Absolute) absoluteRows[row] = row.Height;
                foreach (ColumnStyle col in table.ColumnStyles)
                    if (col.SizeType == SizeType.Absolute) absoluteColumns[col] = col.Width;
            }
            foreach (Control child in root.Controls) CaptureLogicalLayout(child);
        }
        protected DpiDialog()
        {
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            Icon resolved = UiFontCache.ResolveAppIcon();
            if (resolved != null) this.Icon = resolved;
        }
        protected void AttachCustomChrome() { EnsureCustomChrome(); }
        private void EnsureCustomChrome()
        {
            if (chromeInitialized || !UseCustomChrome) return;
            chromeInitialized = true;
            ThemeDefinition th = ThemeManager.CurrentTheme;
            Color headerBg = th != null ? th.HeaderBack : Color.FromArgb(18, 22, 32);
            Color borderCol = th != null ? th.CardBorder : Color.FromArgb(42, 52, 72);
            Color titleCol = th != null ? UiContrast.Readable(th.TextPrimary, headerBg) : Color.White;

            chromeResizable = FormBorderStyle == FormBorderStyle.Sizable || FormBorderStyle == FormBorderStyle.SizableToolWindow;
            Size origClient = ClientSize;
            Size origMin = MinimumSize;

            FormBorderStyle = FormBorderStyle.None;
            Padding = new Padding(1, 0, 1, 1);

            chromeHeader = new Panel
            {
                Name = "dpiChromeHeader",
                Dock = DockStyle.Top,
                Size = new Size(origClient.Width, ChromeLogicalHeight),
                BackColor = headerBg
            };
            chromeHeader.Paint += delegate(object s, PaintEventArgs pe)
            {
                ThemeDefinition ct = ThemeManager.CurrentTheme;
                Color bc = ct != null ? ct.CardBorder : borderCol;
                using (var pen = new Pen(bc, 1f))
                {
                    pe.Graphics.DrawLine(pen, 0, 0, chromeHeader.Width - 1, 0);
                    pe.Graphics.DrawLine(pen, 0, 0, 0, chromeHeader.Height - 1);
                    pe.Graphics.DrawLine(pen, chromeHeader.Width - 1, 0, chromeHeader.Width - 1, chromeHeader.Height - 1);
                    pe.Graphics.DrawLine(pen, 0, chromeHeader.Height - 1, chromeHeader.Width - 1, chromeHeader.Height - 1);
                }
            };
            chromeHeader.MouseDown += ChromeDrag_MouseDown;

            chromeIcon = new Panel
            {
                Name = "dpiChromeIcon",
                Location = new Point(10, 8),
                Size = new Size(16, 16),
                BackColor = headerBg,
                TabStop = false
            };
            chromeIcon.Paint += delegate(object s, PaintEventArgs pe)
            {
                Icon ic = this.Icon ?? UiFontCache.ResolveAppIcon();
                if (ic != null) pe.Graphics.DrawIcon(ic, chromeIcon.ClientRectangle);
            };
            chromeIcon.MouseDown += ChromeDrag_MouseDown;

            chromeClose = new DarkButton
            {
                Name = "dpiChromeClose",
                Text = "",
                Glyph = ButtonGlyph.Delete,
                AccessibleName = Localization.Tr("Close"),
                Size = new Size(30, ChromeLogicalHeight - 4),
                TabStop = false,
                Cursor = Cursors.Hand
            };
            if (th != null) chromeClose.ApplyTheme(th);
            chromeClose.NormalColor = headerBg;
            chromeClose.BorderColor = Color.Transparent;
            chromeClose.HoverColor = Color.FromArgb(220, 38, 38);
            chromeClose.ForeColor = th != null ? th.TextSecondary : Color.LightGray;
            chromeClose.HoverForeColor = Color.White;
            chromeClose.Click += delegate { this.Close(); };

            chromeTitle = new Label
            {
                Name = "dpiChromeTitle",
                Text = this.Text ?? "",
                Font = UiFontCache.Get("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = titleCol,
                BackColor = headerBg,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            chromeTitle.MouseDown += ChromeDrag_MouseDown;

            chromeHeader.Controls.AddRange(new Control[] { chromeIcon, chromeTitle, chromeClose });
            Action layoutChrome = delegate
            {
                if (chromeHeader == null || chromeHeader.IsDisposed) return;
                int cw = Math.Max(80, chromeHeader.ClientSize.Width);
                int ch = Math.Max(20, chromeHeader.ClientSize.Height);
                int closeW = DialogPixels(30);
                int closeH = Math.Max(16, ch - DialogPixels(4));
                int iconSz = Math.Max(12, DialogPixels(16));
                int iconX = DialogPixels(10);
                chromeIcon.SetBounds(iconX, (ch - iconSz) / 2, iconSz, iconSz);
                chromeClose.SetBounds(cw - closeW - DialogPixels(2), (ch - closeH) / 2, closeW, closeH);
                int titleX = iconX + iconSz + DialogPixels(7);
                chromeTitle.SetBounds(titleX, 0, Math.Max(20, chromeClose.Left - titleX - DialogPixels(6)), ch - 1);
            };
            chromeHeader.Resize += delegate { layoutChrome(); };
            layoutChrome();
            Controls.Add(chromeHeader);
            // Put at end of Controls so WinForms docks it at the outer top edge without shifting existing indices.
            chromeHeader.SendToBack();

            ClientSize = new Size(origClient.Width + 2, origClient.Height + ChromeLogicalHeight + 1);
            if (!origMin.IsEmpty)
                MinimumSize = new Size(origMin.Width + 2, origMin.Height + ChromeLogicalHeight + 1);
        }
        private void ChromeDrag_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (chromeTitle != null && !chromeTitle.IsDisposed) chromeTitle.Text = this.Text ?? "";
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!chromeInitialized) return;
            ThemeDefinition th = ThemeManager.CurrentTheme;
            Color bc = th != null ? th.CardBorder : Color.FromArgb(42, 52, 72);
            using (var pen = new Pen(bc, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }
        protected int DialogPixels(int logical) { return DpiGeometry.Pixels(logical, layoutDpi); }
        internal int DialogDpi { get { return layoutDpi; } }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiFontCache.ApplyWindowChrome(this, ThemeManager.CurrentTheme);
        }
        protected override void OnLoad(EventArgs e)
        {
            if (Owner != null && Owner.Icon != null) this.Icon = Owner.Icon;
            EnsureCustomChrome();
            if (!loaded) { logicalMinimum = MinimumSize; CaptureLogicalLayout(this); }
            loaded = true;
            ApplyDialogDpi(DpiGeometry.ForWindow(this), null);
            UiFontCache.ApplyWindowChrome(this, ThemeManager.CurrentTheme);
            base.OnLoad(e);
        }
        internal void ApplyDialogDpi(int dpi, Rectangle? suggested)
        {
            if (scaling || IsDisposed) return;
            if (!loaded) { EnsureCustomChrome(); logicalMinimum = MinimumSize; CaptureLogicalLayout(this); loaded = true; }
            dpi = DpiGeometry.ClampDpi(dpi);
            scaling = true;
            SuspendLayout();
            try
            {
                Size previous = Size;
                float ratio = (float)dpi / layoutDpi;
                MinimumSize = Size.Empty;
                if (dpi != layoutDpi)
                {
                    layoutDpi = dpi;
                    Scale(new SizeF(ratio, ratio));
                }
                // TableLayoutPanel absolute row/column metrics must not drift over round trips.
                foreach (var row in absoluteRows) row.Key.Height = row.Value * dpi / 96f;
                foreach (var col in absoluteColumns) col.Key.Width = col.Value * dpi / 96f;
                ConfigureMetrics(this, dpi);
                Rectangle area = Screen.FromRectangle(suggested ?? Bounds).WorkingArea;
                Size desired = suggested.HasValue ? suggested.Value.Size :
                    new Size(Math.Max(1, (int)Math.Round(previous.Width * ratio)), Math.Max(1, (int)Math.Round(previous.Height * ratio)));
                Size min = new Size(Math.Min(area.Width, DialogPixels(logicalMinimum.Width)), Math.Min(area.Height, DialogPixels(logicalMinimum.Height)));
                MinimumSize = min;
                int width = Math.Min(area.Width, Math.Max(min.Width, desired.Width));
                int height = Math.Min(area.Height, Math.Max(min.Height, desired.Height));
                Point origin = suggested.HasValue ? suggested.Value.Location : Location;
                Bounds = new Rectangle(Math.Max(area.Left, Math.Min(origin.X, area.Right - width)),
                    Math.Max(area.Top, Math.Min(origin.Y, area.Bottom - height)), width, height);
            }
            finally { scaling = false; ResumeLayout(true); }
        }
        private static void ConfigureMetrics(Control root, int dpi)
        {
            var slider = root as DarkTrackBar; if (slider != null) slider.LayoutDpi = dpi;
            var check = root as DarkCheckBox; if (check != null) check.LayoutDpi = dpi;
            var combo = root as DarkComboBox;
            if (combo != null) { combo.LayoutDpi = dpi; combo.ItemHeight = Math.Max(combo.Font.Height + 2, DpiGeometry.Pixels(24, dpi)); }
            foreach (Control child in root.Controls) ConfigureMetrics(child, dpi);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && chromeInitialized && chromeResizable && FormBorderStyle == FormBorderStyle.None)
            {
                base.WndProc(ref m);
                if ((int)m.Result == HTCLIENT)
                {
                    int x = (short)(m.LParam.ToInt32() & 0xFFFF);
                    int y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                    Point cp = PointToClient(new Point(x, y));
                    int grip = DialogPixels(6);
                    bool onLeft = cp.X <= grip;
                    bool onRight = cp.X >= ClientSize.Width - grip;
                    bool onTop = cp.Y <= grip;
                    bool onBottom = cp.Y >= ClientSize.Height - grip;
                    if (onTop && onLeft) m.Result = (IntPtr)HTTOPLEFT;
                    else if (onTop && onRight) m.Result = (IntPtr)HTTOPRIGHT;
                    else if (onBottom && onLeft) m.Result = (IntPtr)HTBOTTOMLEFT;
                    else if (onBottom && onRight) m.Result = (IntPtr)HTBOTTOMRIGHT;
                    else if (onLeft) m.Result = (IntPtr)HTLEFT;
                    else if (onRight) m.Result = (IntPtr)HTRIGHT;
                    else if (onTop) m.Result = (IntPtr)HTTOP;
                    else if (onBottom) m.Result = (IntPtr)HTBOTTOM;
                }
                return;
            }
            if (m.Msg == DpiGeometry.WmDpiChanged && loaded && DpiGeometry.IsPerMonitorV2 && m.LParam != IntPtr.Zero)
            {
                var rect = (DpiGeometry.NativeRect)Marshal.PtrToStructure(m.LParam, typeof(DpiGeometry.NativeRect));
                ApplyDialogDpi((int)(m.WParam.ToInt64() & 0xffff), rect.Rectangle);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }
    }
}
