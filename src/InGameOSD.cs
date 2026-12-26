using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    /// <summary>
    /// Non-interactive, click-through overlay window displaying active preset HUD notifications.
    /// Uses pure Win32 WS_EX_TRANSPARENT and WS_EX_LAYERED styles: zero input interception,
    /// zero mouse hooks, 100% click-through to underlying application.
    /// Disabled by default in configuration.
    /// </summary>
    public class InGameOSD : Form
    {
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;

        private Label lblTitle;
        private Label lblSubtitle;
        private Timer displayTimer;
        private Timer fadeTimer;
        private bool placing;
        private int layoutDpi = 96;

        public InGameOSD()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(320, 72);
            this.BackColor = Color.FromArgb(16, 20, 28);
            this.Opacity = 0.92;
            this.DoubleBuffered = true;

            lblTitle = new Label
            {
                Text = "VisioNAT",
                Font = UiFontCache.Get("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 229, 255),
                Location = new Point(12, 10),
                AutoSize = false, AutoEllipsis = true
            };

            lblSubtitle = new Label
            {
                Text = Localization.Tr("EngineGdiShort"),
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular),
                ForeColor = Color.FromArgb(200, 210, 225),
                Location = new Point(12, 34),
                AutoSize = false, AutoEllipsis = true
            };

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblSubtitle);

            displayTimer = new Timer();
            displayTimer.Interval = 2500;
            displayTimer.Tick += delegate
            {
                displayTimer.Stop();
                fadeTimer.Start();
            };

            fadeTimer = new Timer();
            fadeTimer.Interval = 25;
            fadeTimer.Tick += delegate
            {
                if (this.Opacity > 0.05)
                {
                    this.Opacity -= 0.10;
                }
                else
                {
                    fadeTimer.Stop();
                    this.Hide();
                    this.Opacity = 0.92;
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED | WS_EX_TRANSPARENT;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST)
            {
                // Full click-through: all mouse messages pass directly to game window below
                m.Result = (IntPtr)HTTRANSPARENT;
                return;
            }
            if (m.Msg == DpiGeometry.WmDpiChanged && DpiGeometry.IsPerMonitorV2 && m.LParam != IntPtr.Zero)
            {
                if (!placing)
                {
                    var proposed = (DpiGeometry.NativeRect)Marshal.PtrToStructure(m.LParam, typeof(DpiGeometry.NativeRect));
                    PlaceNotice(Screen.FromRectangle(proposed.Rectangle), (int)(m.WParam.ToInt64() & 0xffff));
                }
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

#pragma warning disable 0067
        public event EventHandler NextPresetRequested;
        public event EventHandler ToggleRequested;
        public event EventHandler OpenAppRequested;
#pragma warning restore 0067

        public void UpdateMenu(GameProfile profile, Action<string> onPresetSelected)
        {
            // OSD context menu intentionally purged for pure WS_EX_TRANSPARENT HUD (NV-05)
        }

        public void ShowNotification(string title, string details, Color accentColor, Screen targetScreen)
        {
            ShowPresetNotice(title, details, accentColor, targetScreen);
        }

        public void ShowPresetNotice(string title, string details, Color accentColor, Screen targetScreen)
        {
            if (targetScreen == null) targetScreen = Screen.PrimaryScreen;

            lblTitle.Text = title ?? "VisioNAT";
            lblTitle.ForeColor = UiContrast.Readable(accentColor, BackColor);
            lblSubtitle.Text = details ?? "";

            // Move the non-activating HWND to the selected monitor before querying its DPI.
            placing = true;
            try { Bounds = NoticeBounds(targetScreen.WorkingArea, layoutDpi); }
            finally { placing = false; }
            PlaceNotice(targetScreen, DpiGeometry.ForWindow(this));

            this.Opacity = 0.92;
            this.Show();

            displayTimer.Stop();
            fadeTimer.Stop();
            displayTimer.Start();
        }

        internal static Rectangle NoticeBounds(Rectangle area, int dpi)
        {
            int margin = Math.Min(DpiGeometry.Pixels(24, dpi), Math.Max(0, Math.Min(area.Width, area.Height) / 8));
            int width = Math.Max(1, Math.Min(DpiGeometry.Pixels(320, dpi), area.Width - 2 * margin));
            int height = Math.Max(1, Math.Min(DpiGeometry.Pixels(72, dpi), area.Height - 2 * margin));
            return new Rectangle(area.Right - width - margin, area.Top + margin, width, height);
        }
        private void PlaceNotice(Screen screen, int dpi)
        {
            if (placing) return;
            placing = true;
            try
            {
                layoutDpi = DpiGeometry.ClampDpi(dpi);
                Bounds = NoticeBounds(screen.WorkingArea, layoutDpi);
                int pad = DpiGeometry.Pixels(12, layoutDpi);
                int width = Math.Max(1, ClientSize.Width - pad * 2);
                int height = Math.Max(1, (ClientSize.Height - pad * 2) / 2);
                lblTitle.SetBounds(pad, pad, width, height);
                lblSubtitle.SetBounds(pad, pad + height, width, height);
                Invalidate();
            }
            finally { placing = false; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen borderPen = new Pen(Color.FromArgb(40, 52, 70), 1))
            {
                e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
            using (Pen accentPen = new Pen(lblTitle.ForeColor, DpiGeometry.Pixels(2, layoutDpi)))
            {
                e.Graphics.DrawLine(accentPen, 0, 0, 0, this.Height);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (displayTimer != null) displayTimer.Dispose();
                if (fadeTimer != null) fadeTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
