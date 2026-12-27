using System;
using System.Drawing;
using System.Globalization;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace VisioNAT
{
    /// <summary>
    /// Custom modern Steam/Discord/Fluent style slider with filled accent progress bar and anti-aliased glowing thumb.
    /// </summary>
    public class DarkTrackBar : Control
    {
        internal int LayoutDpi { get; set; }
        internal Func<int, string> AccessibleValueFormatter { get; set; }
        internal Func<string, int?> AccessibleValueParser { get; set; }

        internal static int? ParseGammaAccessibleValue(string raw, int min, int max)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();
            if (s.IndexOf(',') >= 0 && s.IndexOf('.') >= 0) return null;
            string norm = s.Replace(',', '.');
            double dval;
            if (!double.TryParse(norm, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out dval)) return null;
            if (double.IsNaN(dval) || double.IsInfinity(dval)) return null;
            double scaledD = dval * 100.0;
            if (double.IsNaN(scaledD) || double.IsInfinity(scaledD) || scaledD < int.MinValue || scaledD > int.MaxValue) return null;
            int scaled = (int)Math.Round(scaledD);
            if (scaled < min || scaled > max) return null;
            return scaled;
        }

        internal static int? ParsePercentAccessibleValue(string raw, int min, int max)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();
            if (s.EndsWith("%", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 1).Trim();
            if (s.IndexOf(',') >= 0 && s.IndexOf('.') >= 0) return null;
            string norm = s.Replace(',', '.');
            double dval;
            if (!double.TryParse(norm, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out dval)) return null;
            if (double.IsNaN(dval) || double.IsInfinity(dval) || dval < int.MinValue || dval > int.MaxValue) return null;
            int rounded = (int)Math.Round(dval);
            if (rounded < min || rounded > max) return null;
            return rounded;
        }
        private int Dp(int n) { return DpiGeometry.Pixels(n, LayoutDpi == 0 ? 96 : LayoutDpi); }
        private int minimum = 0;
        private int maximum = 100;
        private int value = 50;
        private bool isDragging = false;
        private bool isHovered = false;

        public Color TrackBackColor { get; set; }
        public Color TrackFillColor { get; set; }
        public Color ThumbColor { get; set; }
        public Color ThumbHoverColor { get; set; }
        public Color ThumbBorderColor { get; set; }

        public event EventHandler ValueChanged;

        protected override AccessibleObject CreateAccessibilityInstance() { return new SliderAccessibility(this); }
        private sealed class SliderAccessibility : ControlAccessibleObject
        {
            private readonly DarkTrackBar slider;
            internal SliderAccessibility(DarkTrackBar owner) : base(owner) { slider = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.Slider; } }
            public override string Name { get { return slider.AccessibleName ?? slider.Text; } set { slider.AccessibleName = value; } }
            public override string Value
            {
                get
                {
                    return slider.AccessibleValueFormatter != null
                        ? slider.AccessibleValueFormatter(slider.Value)
                        : slider.Value.ToString(CultureInfo.InvariantCulture);
                }
                set
                {
                    if (string.IsNullOrWhiteSpace(value)) return;
                    if (slider.AccessibleValueParser != null)
                    {
                        int? parsed = slider.AccessibleValueParser(value);
                        if (parsed.HasValue && parsed.Value >= slider.Minimum && parsed.Value <= slider.Maximum)
                        {
                            AccessibleUiAction.Run(slider, delegate { slider.Value = parsed.Value; });
                        }
                        return;
                    }
                    int next;
                    if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out next) &&
                        next >= slider.Minimum && next <= slider.Maximum)
                    {
                        AccessibleUiAction.Run(slider, delegate { slider.Value = next; });
                    }
                }
            }
        }

        public DarkTrackBar()
        {
            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw |
                          ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            TabStop = true; AccessibleRole = AccessibleRole.Slider;

            this.Size = new Size(200, 26);
            this.Cursor = Cursors.Hand;
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        public void ApplyTheme(ThemeDefinition theme)
        {
            if (theme == null) return;
            this.TrackBackColor = theme.TrackBack;
            this.TrackFillColor = theme.TrackFill;
            this.ThumbColor = theme.ThumbColor;
            this.ThumbHoverColor = theme.ThumbHover;
            this.ThumbBorderColor = theme.ThumbBorder;
            Invalidate();
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                int clamped = Math.Max(minimum, Math.Min(maximum, value));
                if (this.value != clamped)
                {
                    this.value = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                    if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                Capture = true;
                isDragging = true;
                UpdateValueFromPoint(e.X);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isDragging && e.Button == MouseButtons.Left)
            {
                UpdateValueFromPoint(e.X);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            isDragging = false;
            Capture = false;
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) { isDragging = false; Invalidate(); }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ||
                key == Keys.Home || key == Keys.End || key == Keys.PageUp || key == Keys.PageDown || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled || e.Modifiers != Keys.None) return;
            int next = Value;
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: next--; break;
                case Keys.Right: case Keys.Up: next++; break;
                case Keys.PageDown: next -= Math.Max(1,(Maximum-Minimum)/10); break;
                case Keys.PageUp: next += Math.Max(1,(Maximum-Minimum)/10); break;
                case Keys.Home: next = Minimum; break;
                case Keys.End: next = Maximum; break;
                default: return;
            }
            Value = next; e.Handled = true; e.SuppressKeyPress = true;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Focused || !Enabled) return;
            int step = Math.Max(1, (maximum - minimum) / 50);
            if (e.Delta > 0)
                this.Value += step;
            else if (e.Delta < 0)
                this.Value -= step;
        }

        private void UpdateValueFromPoint(int x)
        {
            int thumbRadius = Dp(7);
            int trackLeft = thumbRadius + Dp(2);
            int trackWidth = this.Width - (trackLeft * 2);
            if (trackWidth <= 0) return;

            int clampedX = Math.Max(trackLeft, Math.Min(trackLeft + trackWidth, x));
            double percent = (double)(clampedX - trackLeft) / trackWidth;
            int newVal = (int)Math.Round(minimum + percent * (maximum - minimum));
            this.Value = newVal;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int thumbRadius = Dp(7);
            int trackHeight = Dp(4);
            int trackLeft = thumbRadius + Dp(2);
            int trackWidth = this.Width - (trackLeft * 2);
            int trackTop = (this.Height - trackHeight) / 2;

            if (trackWidth <= 0) return;

            double ratio = (double)(value - minimum) / Math.Max(1, maximum - minimum);
            int thumbX = trackLeft + (int)Math.Round(ratio * trackWidth);
            int thumbY = this.Height / 2;

            // 1. Draw track background
            Rectangle bgRect = new Rectangle(trackLeft, trackTop, trackWidth, trackHeight);
            using (GraphicsPath bgPath = GetCapsulePath(bgRect))
            using (SolidBrush bgBrush = new SolidBrush(TrackBackColor))
            {
                g.FillPath(bgBrush, bgPath);
            }

            // 2. Draw filled progress bar
            int fillWidth = Math.Max(0, thumbX - trackLeft);
            if (fillWidth > 0)
            {
                Rectangle fillRect = new Rectangle(trackLeft, trackTop, fillWidth, trackHeight);
                using (GraphicsPath fillPath = GetCapsulePath(fillRect))
                {
                    Color startCol = Color.FromArgb(
                        Math.Max(0, TrackFillColor.R - 25),
                        Math.Max(0, TrackFillColor.G - 25),
                        Math.Max(0, TrackFillColor.B - 25));

                    using (LinearGradientBrush fillBrush = new LinearGradientBrush(fillRect, startCol, TrackFillColor, 0f))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }
            }

            // 3. Draw thumb
            Rectangle thumbRect = new Rectangle(thumbX - thumbRadius, thumbY - thumbRadius, thumbRadius * 2, thumbRadius * 2);

            // Subtle glow around thumb when hovered or dragged
            if (isHovered || isDragging)
            {
                using (Pen glowPen = new Pen(Color.FromArgb(90, TrackFillColor), 3f))
                {
                    g.DrawEllipse(glowPen, thumbX - thumbRadius - 1, thumbY - thumbRadius - 1, (thumbRadius * 2) + 2, (thumbRadius * 2) + 2);
                }
            }

            Color currentThumbColor = (isHovered || isDragging) ? ThumbHoverColor : ThumbColor;
            using (SolidBrush thBrush = new SolidBrush(currentThumbColor))
            {
                g.FillEllipse(thBrush, thumbRect);
            }

            using (Pen borderPen = new Pen(ThumbBorderColor, 1.5f))
            {
                g.DrawEllipse(borderPen, thumbRect);
            }
            if (Focused && ShowFocusCues && Width > 4 && Height > 4)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(1,1,Width-2,Height-2));
        }

        private static GraphicsPath GetCapsulePath(Rectangle rect)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(1, rect.Height);
            if (rect.Width < diameter)
            {
                path.AddEllipse(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, diameter, diameter, 90, 180);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 180);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Modern flat button with rounded corners, subtle top depth highlight and responsive theme styling.
    /// Pure managed WinForms control to avoid native Win32 button state smearing / ghosting.
    /// Implements IButtonControl for seamless dialog result and keyboard Enter/Esc support.
    /// </summary>
    public enum ButtonGlyph
    {
        None, Search, Folder, Target, Save, Share, Import, Reset, Restore, Power, Plus, Delete, Sliders, Compare
    }

    public class DarkButton : Control, IButtonControl
    {
        private bool isHovered = false;
        private bool isPressed = false;
        private bool keyboardPressed;
        private DialogResult dialogResult = DialogResult.None;
        private bool isDefault;

        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public Color BorderColor { get; set; }
        public Color HoverForeColor { get; set; }
        private ButtonGlyph glyph = ButtonGlyph.None;
        public ButtonGlyph Glyph
        {
            get { return glyph; }
            set { if (glyph != value) { glyph = value; Invalidate(); } }
        }
        private bool iconOnly;
        public bool IconOnly
        {
            get { return iconOnly; }
            set { if (iconOnly != value) { iconOnly = value; Invalidate(); } }
        }

        public DialogResult DialogResult
        {
            get { return dialogResult; }
            set { dialogResult = value; }
        }

        public void NotifyDefault(bool value)
        {
            if (isDefault != value) { isDefault = value; Invalidate(); }
        }

        public void PerformClick()
        {
            if (this.CanSelect)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            Form form = FindForm();
            if (form != null && dialogResult != DialogResult.None) form.DialogResult = dialogResult;
            base.OnClick(e);
        }
        protected override AccessibleObject CreateAccessibilityInstance() { return new ButtonAccessibility(this); }
        private sealed class ButtonAccessibility : ControlAccessibleObject
        {
            private readonly DarkButton button;
            internal ButtonAccessibility(DarkButton owner) : base(owner) { button = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.PushButton; } }
            public override string Name { get { return button.AccessibleName ?? button.Text; } set { button.AccessibleName = value; } }
            public override AccessibleStates State { get { return base.State | (button.isDefault ? AccessibleStates.Default : AccessibleStates.None); } }
            public override string DefaultAction { get { return Localization.Tr("ProjectOpen"); } }
            public override void DoDefaultAction() { AccessibleUiAction.Run(button, button.PerformClick); }
        }

        public DarkButton()
        {
            TabStop = true; AccessibleRole = AccessibleRole.PushButton;
            this.Cursor = Cursors.Hand;
            this.Font = UiFontCache.Get("Segoe UI", 9f, FontStyle.Regular);
            this.ForeColor = Color.White;
            this.DoubleBuffered = true;

            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw |
                          ControlStyles.Selectable |
                          ControlStyles.SupportsTransparentBackColor, true);

            ApplyTheme(ThemeManager.CurrentTheme);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                return cp;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Background is completely cleared in OnPaint
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size textSize = TextRenderer.MeasureText(this.Text, this.Font);
            int padX = this.Padding.Left + this.Padding.Right;
            if (padX == 0) padX = 20;
            int padY = this.Padding.Top + this.Padding.Bottom;
            if (padY == 0) padY = 8;
            return new Size(textSize.Width + padX, Math.Max(this.Height, textSize.Height + padY));
        }

        public void ApplyTheme(ThemeDefinition theme, bool isAccent = false, bool isDanger = false, bool isSuccess = false)
        {
            if (theme == null) return;

            if (isAccent)
            {
                this.NormalColor = theme.Accent;
                this.HoverColor = Color.FromArgb(
                    Math.Min(255, theme.Accent.R + 25),
                    Math.Min(255, theme.Accent.G + 25),
                    Math.Min(255, theme.Accent.B + 25));
                this.PressedColor = Color.FromArgb(
                    Math.Max(0, theme.Accent.R - 25),
                    Math.Max(0, theme.Accent.G - 25),
                    Math.Max(0, theme.Accent.B - 25));
                this.BorderColor = theme.Accent;
                this.ForeColor = theme.IsDark ? Color.Black : Color.White;
            }
            else if (isDanger)
            {
                if (theme.IsDark)
                {
                    this.NormalColor = Color.FromArgb(50, 22, 28);
                    this.HoverColor = Color.FromArgb(75, 30, 38);
                    this.PressedColor = Color.FromArgb(35, 15, 20);
                    this.BorderColor = Color.FromArgb(110, 45, 55);
                    this.ForeColor = Color.FromArgb(255, 180, 190);
                }
                else
                {
                    this.NormalColor = Color.FromArgb(254, 242, 242);
                    this.HoverColor = Color.FromArgb(254, 226, 226);
                    this.PressedColor = Color.FromArgb(252, 165, 165);
                    this.BorderColor = Color.FromArgb(239, 68, 68);
                    this.ForeColor = Color.FromArgb(185, 28, 28);
                }
            }
            else if (isSuccess)
            {
                if (theme.IsDark)
                {
                    this.NormalColor = Color.FromArgb(20, 45, 32);
                    this.HoverColor = Color.FromArgb(30, 65, 45);
                    this.PressedColor = Color.FromArgb(15, 35, 25);
                    this.BorderColor = Color.FromArgb(45, 120, 75);
                    this.ForeColor = Color.FromArgb(180, 255, 210);
                }
                else
                {
                    this.NormalColor = Color.FromArgb(240, 253, 244);
                    this.HoverColor = Color.FromArgb(220, 252, 231);
                    this.PressedColor = Color.FromArgb(187, 247, 208);
                    this.BorderColor = Color.FromArgb(34, 197, 94);
                    this.ForeColor = Color.FromArgb(21, 128, 61);
                }
            }
            else
            {
                this.NormalColor = theme.ButtonNormal;
                this.HoverColor = theme.ButtonHover;
                this.PressedColor = theme.ButtonPressed;
                this.BorderColor = theme.ButtonBorder;
                this.ForeColor = theme.ButtonText;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { Focus(); isPressed = true; }
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            isPressed = false;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Space || key == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && e.Modifiers == Keys.None && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            { keyboardPressed = true; isPressed = true; Invalidate(); e.Handled = true; }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (e.KeyChar == ' ' || e.KeyChar == '\r') e.Handled = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode != Keys.Space && e.KeyCode != Keys.Enter) return;
            bool invoke = keyboardPressed && Focused && Enabled;
            keyboardPressed = false; isPressed = false; Invalidate(); e.Handled = true;
            if (invoke) OnClick(EventArgs.Empty);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e)
        { base.OnLostFocus(e); keyboardPressed = false; isPressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 1. Wipe entire rectangle with solid parent background color (zero pixel accumulation!)
            Color parentBg = Color.FromArgb(14, 18, 26);
            Control p = this.Parent;
            while (p != null)
            {
                if (!p.BackColor.IsEmpty && p.BackColor != Color.Transparent && p.BackColor.A == 255)
                {
                    parentBg = p.BackColor;
                    break;
                }
                p = p.Parent;
            }

            using (SolidBrush pb = new SolidBrush(parentBg))
            {
                g.FillRectangle(pb, this.ClientRectangle);
            }

            Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
            Color rawBg = !Enabled ? parentBg : isPressed ? PressedColor : (isHovered ? HoverColor : NormalColor);

            // 2. Blend alpha with parent background to guarantee a 100% solid, crisp fill
            Color bg = rawBg;
            if (rawBg.A < 255)
            {
                int a = rawBg.A;
                int r = (rawBg.R * a + parentBg.R * (255 - a)) / 255;
                int gr = (rawBg.G * a + parentBg.G * (255 - a)) / 255;
                int b = (rawBg.B * a + parentBg.B * (255 - a)) / 255;
                bg = Color.FromArgb(255, r, gr, b);
            }

            using (GraphicsPath path = GetRoundedRect(rect, 4))
            {
                using (SolidBrush b = new SolidBrush(bg))
                {
                    g.FillPath(b, path);
                }

                Color border = BorderColor;
                if (border.IsEmpty || border.A == 0) border = bg;
                using (Pen pen = new Pen(border, 1f))
                {
                    g.DrawPath(pen, path);
                }
            }

            // 3. Draw crisp optional vector glyph + text
            Color txtColor = (isHovered && HoverForeColor != Color.Empty) ? HoverForeColor : this.ForeColor;
            txtColor = UiContrast.Readable(Enabled ? txtColor : ThemeManager.CurrentTheme.TextMuted, bg);
            if (glyph != ButtonGlyph.None)
            {
                float dpiScale = Math.Max(1f, g.DpiX / 96f);
                int iconSz = Math.Max(10, Math.Min(this.Height - 8, (int)Math.Round(12f * dpiScale)));
                string display = iconOnly ? "" : (this.Text ?? "");
                if (string.IsNullOrEmpty(display))
                {
                    float ix = (this.Width - iconSz) / 2f;
                    float iy = (this.Height - iconSz) / 2f;
                    DrawGlyph(g, glyph, new RectangleF(ix, iy, iconSz, iconSz), txtColor, Math.Max(1.25f, 1.35f * dpiScale));
                }
                else
                {
                    int gap = (int)Math.Round(5f * dpiScale);
                    int textW = TextRenderer.MeasureText(g, display, this.Font, new Size(int.MaxValue, int.MaxValue),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    int maxTextW = Math.Max(1, this.Width - iconSz - gap - (int)Math.Round(12f * dpiScale));
                    int drawTextW = Math.Min(textW, maxTextW);
                    int totalW = iconSz + gap + drawTextW;
                    int startX = Math.Max((int)Math.Round(6f * dpiScale), (this.Width - totalW) / 2);
                    float iy = (this.Height - iconSz) / 2f;
                    DrawGlyph(g, glyph, new RectangleF(startX, iy, iconSz, iconSz), txtColor, Math.Max(1.2f, 1.3f * dpiScale));
                    Rectangle textRect = new Rectangle(startX + iconSz + gap, 0, Math.Max(1, this.Width - (startX + iconSz + gap) - 4), this.Height);
                    TextRenderer.DrawText(g, display, this.Font, textRect, txtColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
            }
            else
            {
                TextRenderer.DrawText(g, this.Text, this.Font, this.ClientRectangle, txtColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
            Form hostForm = FindForm();
            if (isDefault && Enabled && Width > 8 && Height > 8 && hostForm != null && hostForm.AcceptButton == this)
                using (var pen = new Pen(UiContrast.Readable(ThemeManager.CurrentTheme.Accent, bg))) g.DrawRectangle(pen, 2, 2, Width - 5, Height - 5);
            if (Focused && ShowFocusCues && Width > 6 && Height > 6)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(3,3,Width-6,Height-6), txtColor, bg);
        }

        private static void DrawGlyph(Graphics g, ButtonGlyph kind, RectangleF r, Color color, float stroke)
        {
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            using (Pen p = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (SolidBrush br = new SolidBrush(color))
            {
                switch (kind)
                {
                    case ButtonGlyph.Search:
                        g.DrawEllipse(p, x + w * 0.08f, y + h * 0.08f, w * 0.58f, h * 0.58f);
                        g.DrawLine(p, x + w * 0.58f, y + h * 0.58f, x + w * 0.90f, y + h * 0.90f);
                        break;
                    case ButtonGlyph.Folder:
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + w * 0.08f, y + h * 0.24f),
                            new PointF(x + w * 0.38f, y + h * 0.24f),
                            new PointF(x + w * 0.48f, y + h * 0.36f),
                            new PointF(x + w * 0.92f, y + h * 0.36f),
                            new PointF(x + w * 0.92f, y + h * 0.84f),
                            new PointF(x + w * 0.08f, y + h * 0.84f),
                            new PointF(x + w * 0.08f, y + h * 0.24f)
                        });
                        break;
                    case ButtonGlyph.Target:
                        g.DrawEllipse(p, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.04f, x + w * 0.50f, y + h * 0.28f);
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.72f, x + w * 0.50f, y + h * 0.96f);
                        g.DrawLine(p, x + w * 0.04f, y + h * 0.50f, x + w * 0.28f, y + h * 0.50f);
                        g.DrawLine(p, x + w * 0.72f, y + h * 0.50f, x + w * 0.96f, y + h * 0.50f);
                        g.FillEllipse(br, x + w * 0.40f, y + h * 0.40f, w * 0.20f, h * 0.20f);
                        break;
                    case ButtonGlyph.Save:
                        g.DrawRectangle(p, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                        g.DrawRectangle(p, x + w * 0.30f, y + h * 0.14f, w * 0.40f, h * 0.26f);
                        g.DrawRectangle(p, x + w * 0.28f, y + h * 0.56f, w * 0.44f, h * 0.30f);
                        break;
                    case ButtonGlyph.Share:
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.62f, x + w * 0.50f, y + h * 0.12f);
                        g.DrawLine(p, x + w * 0.30f, y + h * 0.32f, x + w * 0.50f, y + h * 0.12f);
                        g.DrawLine(p, x + w * 0.70f, y + h * 0.32f, x + w * 0.50f, y + h * 0.12f);
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + w * 0.16f, y + h * 0.58f),
                            new PointF(x + w * 0.16f, y + h * 0.86f),
                            new PointF(x + w * 0.84f, y + h * 0.86f),
                            new PointF(x + w * 0.84f, y + h * 0.58f)
                        });
                        break;
                    case ButtonGlyph.Import:
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.12f, x + w * 0.50f, y + h * 0.64f);
                        g.DrawLine(p, x + w * 0.30f, y + h * 0.44f, x + w * 0.50f, y + h * 0.64f);
                        g.DrawLine(p, x + w * 0.70f, y + h * 0.44f, x + w * 0.50f, y + h * 0.64f);
                        g.DrawLines(p, new PointF[] {
                            new PointF(x + w * 0.16f, y + h * 0.60f),
                            new PointF(x + w * 0.16f, y + h * 0.86f),
                            new PointF(x + w * 0.84f, y + h * 0.86f),
                            new PointF(x + w * 0.84f, y + h * 0.60f)
                        });
                        break;
                    case ButtonGlyph.Reset:
                        g.DrawArc(p, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f, -45f, 270f);
                        g.DrawLine(p, x + w * 0.16f, y + h * 0.14f, x + w * 0.16f, y + h * 0.42f);
                        g.DrawLine(p, x + w * 0.16f, y + h * 0.42f, x + w * 0.44f, y + h * 0.42f);
                        break;
                    case ButtonGlyph.Restore:
                        g.DrawArc(p, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, 35f, 290f);
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.28f, x + w * 0.50f, y + h * 0.54f);
                        g.FillEllipse(br, x + w * 0.43f, y + h * 0.62f, w * 0.14f, h * 0.14f);
                        break;
                    case ButtonGlyph.Power:
                        g.DrawArc(p, x + w * 0.14f, y + h * 0.18f, w * 0.72f, h * 0.72f, -52f, 284f);
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.08f, x + w * 0.50f, y + h * 0.46f);
                        break;
                    case ButtonGlyph.Plus:
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.18f, x + w * 0.50f, y + h * 0.82f);
                        g.DrawLine(p, x + w * 0.18f, y + h * 0.50f, x + w * 0.82f, y + h * 0.50f);
                        break;
                    case ButtonGlyph.Delete:
                        g.DrawLine(p, x + w * 0.22f, y + h * 0.22f, x + w * 0.78f, y + h * 0.78f);
                        g.DrawLine(p, x + w * 0.78f, y + h * 0.22f, x + w * 0.22f, y + h * 0.78f);
                        break;
                    case ButtonGlyph.Sliders:
                        g.DrawLine(p, x + w * 0.10f, y + h * 0.28f, x + w * 0.90f, y + h * 0.28f);
                        g.DrawLine(p, x + w * 0.10f, y + h * 0.72f, x + w * 0.90f, y + h * 0.72f);
                        g.FillEllipse(br, x + w * 0.26f, y + h * 0.14f, w * 0.28f, h * 0.28f);
                        g.FillEllipse(br, x + w * 0.52f, y + h * 0.58f, w * 0.28f, h * 0.28f);
                        break;
                    case ButtonGlyph.Compare:
                        g.DrawRectangle(p, x + w * 0.10f, y + h * 0.18f, w * 0.80f, h * 0.64f);
                        g.DrawLine(p, x + w * 0.50f, y + h * 0.18f, x + w * 0.50f, y + h * 0.82f);
                        g.FillRectangle(br, x + w * 0.12f, y + h * 0.20f, w * 0.36f, h * 0.60f);
                        break;
                }
            }
        }

        private static GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Modern card container panel with rounded corners, subtle border and integrated accent title.
    /// </summary>
    public class ModernCardPanel : Panel
    {
        public string Title { get; set; }
        public Color BorderColor { get; set; }
        public Color HeaderTextColor { get; set; }

        public ModernCardPanel()
        {
            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);

            this.Title = "";
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                return cp;
            }
        }

        public void ApplyTheme(ThemeDefinition theme)
        {
            if (theme == null) return;
            this.BackColor = theme.CardBack;
            this.BorderColor = theme.CardBorder;
            this.HeaderTextColor = theme.Accent;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentBg = this.Parent != null ? this.Parent.BackColor : Color.FromArgb(14, 18, 26);
            if (parentBg.A < 255) parentBg = Color.FromArgb(255, parentBg.R, parentBg.G, parentBg.B);
            using (SolidBrush pb = new SolidBrush(parentBg))
            {
                g.FillRectangle(pb, this.ClientRectangle);
            }

            Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
            using (GraphicsPath path = GetRoundedRect(rect, 6))
            {
                using (SolidBrush b = new SolidBrush(this.BackColor))
                {
                    g.FillPath(b, path);
                }
                using (Pen p = new Pen(BorderColor, 1f))
                {
                    g.DrawPath(p, path);
                }
            }

            // Draw Section Title if set
            if (!string.IsNullOrEmpty(Title))
            {
                Font f = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold);
                using (SolidBrush tb = new SolidBrush(HeaderTextColor))
                {
                    g.DrawString(Title.ToUpperInvariant(), f, tb, 14, 5);
                }
            }
        }

        private static GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Sleek OwnerDrawn ComboBox with flat styling, custom arrow chevron and seamless theme colors.
    /// </summary>
    public class DarkComboBox : ComboBox
    {
        internal int LayoutDpi { get; set; }
        private int Dp(int n) { return DpiGeometry.Pixels(n, LayoutDpi == 0 ? 96 : LayoutDpi); }
        public Color BorderColor { get; set; }
        public Color ChevronColor { get; set; }
        private bool isHovered = false;

        public DarkComboBox()
        {
            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);

            this.DropDownStyle = ComboBoxStyle.DropDownList;
            this.DrawMode = DrawMode.OwnerDrawFixed;
            this.FlatStyle = FlatStyle.Flat;
            this.ItemHeight = 22;
            this.Font = UiFontCache.Get("Segoe UI", 9f);
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                return cp;
            }
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            int maxW = this.Width;
            foreach (object item in this.Items)
            {
                string s = item != null ? item.ToString() : "";
                int tw = TextRenderer.MeasureText(s, this.Font, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                if (tw + Dp(24) > maxW) maxW = tw + Dp(24);
            }
            if (this.Items.Count > this.MaxDropDownItems)
                maxW += SystemInformation.VerticalScrollBarWidth;
            this.DropDownWidth = Math.Max(this.Width, Math.Min(Dp(340), maxW));
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            this.Invalidate();
            if (this.Parent != null)
            {
                this.Parent.Invalidate(true);
            }
        }

        public void ApplyTheme(ThemeDefinition theme)
        {
            if (theme == null) return;
            this.BackColor = theme.ControlBack;
            this.ForeColor = theme.ControlText;
            this.BorderColor = theme.ControlBorder;
            this.ChevronColor = theme.Accent;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 1. Fill entire surface with dark theme background
            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            using (SolidBrush b = new SolidBrush(this.BackColor))
            {
                g.FillRectangle(b, rect);
            }

            // 2. Draw border
            Color currentBorder = (this.Focused || isHovered || this.DroppedDown) ? this.ChevronColor : this.BorderColor;
            using (Pen p = new Pen(currentBorder, 1f))
            {
                g.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
            }

            // 3. Draw text
            string text = this.SelectedItem != null ? this.SelectedItem.ToString() : this.Text;
            if (!string.IsNullOrEmpty(text))
            {
                Rectangle textRect = new Rectangle(Dp(8), 0, Math.Max(0, this.Width - Dp(26)), this.Height);
                using (SolidBrush tb = new SolidBrush(this.ForeColor))
                {
                    using (StringFormat sf = new StringFormat
                    {
                        LineAlignment = StringAlignment.Center,
                        Alignment = StringAlignment.Near,
                        Trimming = StringTrimming.EllipsisCharacter,
                        FormatFlags = StringFormatFlags.NoWrap
                    })
                    {
                        g.DrawString(text, this.Font, tb, textRect, sf);
                    }
                }
            }

            // 4. Draw modern Chevron Arrow ▼
            int arrowX = this.Width - Dp(14);
            int arrowY = this.Height / 2 - Dp(1);
            Point[] chevron = new Point[]
            {
                new Point(arrowX - Dp(4), arrowY - Dp(2)),
                new Point(arrowX + Dp(4), arrowY - Dp(2)),
                new Point(arrowX, arrowY + Dp(3))
            };
            using (SolidBrush ab = new SolidBrush(this.ChevronColor))
            {
                g.FillPolygon(ab, chevron);
            }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color itemBg = isSelected ?
                (ThemeManager.CurrentTheme.IsDark ? Color.FromArgb(45, 60, 85) : Color.FromArgb(220, 235, 252)) :
                this.BackColor;

            Color itemFg = isSelected ?
                (ThemeManager.CurrentTheme.IsDark ? Color.White : Color.FromArgb(10, 40, 100)) :
                this.ForeColor;

            using (SolidBrush b = new SolidBrush(itemBg))
            {
                g.FillRectangle(b, e.Bounds);
            }

            string text = this.Items[e.Index].ToString();
            using (SolidBrush tb = new SolidBrush(itemFg))
            {
                using (StringFormat sf = new StringFormat
                {
                    LineAlignment = StringAlignment.Center,
                    Alignment = StringAlignment.Near,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    Rectangle textRect = new Rectangle(e.Bounds.X + Dp(6), e.Bounds.Y, Math.Max(0, e.Bounds.Width - Dp(12)), e.Bounds.Height);
                    g.DrawString(text, this.Font, tb, textRect, sf);
                }
            }
        }
    }

    /// <summary>
    /// Custom sleek modern cyberpunk/fluent style checkbox with rounded dark glass box and glowing neon checkmark.
    /// </summary>
    public class DarkCheckBox : Control
    {
        internal int LayoutDpi { get; set; }
        private int Dp(int n) { return DpiGeometry.Pixels(n, LayoutDpi == 0 ? 96 : LayoutDpi); }
        private bool isChecked = false;
        private bool isHovered = false;
        private bool keyboardPressed;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                    if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                }
            }
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new CheckAccessibility(this); }
        private sealed class CheckAccessibility : ControlAccessibleObject
        {
            private readonly DarkCheckBox check;
            internal CheckAccessibility(DarkCheckBox owner) : base(owner) { check = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.CheckButton; } }
            public override string Name { get { return check.AccessibleName ?? check.Text; } set { check.AccessibleName = value; } }
            public override AccessibleStates State { get { return base.State | (check.Checked ? AccessibleStates.Checked : AccessibleStates.None); } }
            public override string DefaultAction { get { return Localization.Tr("A11yToggleAction"); } }
            public override void DoDefaultAction() { AccessibleUiAction.Run(check, delegate { check.OnClick(EventArgs.Empty); }); }
        }
        public DarkCheckBox()
        {
            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw |
                          ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            TabStop = true; AccessibleRole = AccessibleRole.CheckButton;
            this.Cursor = Cursors.Hand;
            this.Font = UiFontCache.Get("Segoe UI", 8.5f);
            this.Size = new Size(240, 22);
        }

        public void ApplyTheme(ThemeDefinition theme)
        {
            if (theme == null) return;
            this.ForeColor = theme.TextPrimary;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Focus(); }

        protected override bool IsInputKey(Keys keyData)
        { return (keyData & Keys.KeyCode) == Keys.Space || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && e.KeyCode == Keys.Space && e.Modifiers == Keys.None)
            { keyboardPressed = true; e.Handled = true; }
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (e.KeyChar == ' ' || e.KeyChar == '\r') e.Handled = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode != Keys.Space) return;
            bool invoke = keyboardPressed && Focused && Enabled;
            keyboardPressed = false; e.Handled = true;
            if (invoke) OnClick(EventArgs.Empty);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); keyboardPressed=false; Invalidate(); }
        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            base.OnClick(e);
            this.Checked = !this.Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var theme = ThemeManager.CurrentTheme;
            Color back = theme != null ? theme.CardBack : Color.FromArgb(23, 24, 38);
            Color boxBorder = isHovered 
                ? (theme != null ? theme.Accent : Color.FromArgb(0, 242, 254))
                : (isChecked ? (theme != null ? theme.Accent : Color.FromArgb(0, 242, 254)) : (theme != null ? theme.CardBorder : Color.FromArgb(38, 40, 59)));
            Color boxFill = isChecked 
                ? (theme != null ? Color.FromArgb(35, theme.Accent) : Color.FromArgb(35, 0, 242, 254))
                : (theme != null ? theme.ControlBack : Color.FromArgb(31, 33, 51));
            Color textColor = theme != null ? theme.TextPrimary : Color.FromArgb(192, 202, 245);
            Color checkColor = theme != null ? theme.Accent : Color.FromArgb(0, 242, 254);

            if (!Enabled && theme != null) { textColor = UiContrast.Readable(theme.TextMuted, back); boxBorder = theme.TextMuted; boxFill = theme.ControlBack; checkColor = theme.TextMuted; }
            int boxSize = Dp(16);
            int boxY = (this.Height - boxSize) / 2;
            Rectangle boxRect = new Rectangle(Dp(2), boxY, boxSize, boxSize);

            // Draw box rounded rect
            using (GraphicsPath path = GetRoundedRect(boxRect, Dp(4)))
            {
                using (SolidBrush b = new SolidBrush(boxFill)) g.FillPath(b, path);
                using (Pen p = new Pen(boxBorder, isChecked ? 1.5f : 1f)) g.DrawPath(p, path);
            }

            // Draw checkmark if checked
            if (isChecked)
            {
                using (Pen checkPen = new Pen(checkColor, Dp(2)))
                {
                    checkPen.StartCap = LineCap.Round;
                    checkPen.EndCap = LineCap.Round;
                    PointF p1 = new PointF(boxRect.Left + boxSize * 3.5f / 16f, boxRect.Top + boxSize * 8f / 16f);
                    PointF p2 = new PointF(boxRect.Left + boxSize * 6.5f / 16f, boxRect.Top + boxSize * 11.5f / 16f);
                    PointF p3 = new PointF(boxRect.Left + boxSize * 12.5f / 16f, boxRect.Top + boxSize * 4.5f / 16f);
                    g.DrawLines(checkPen, new PointF[] { p1, p2, p3 });
                }
            }

            // Draw text
            if (!string.IsNullOrEmpty(this.Text))
            {
                Rectangle textRect = new Rectangle(boxRect.Right + Dp(8), 0, Math.Max(0, this.Width - boxRect.Right - Dp(8)), this.Height);
                TextRenderer.DrawText(g, this.Text, this.Font, textRect, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.WordEllipsis);
            }
            if (Focused && ShowFocusCues && Width > 4 && Height > 4)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(1,1,Width-2,Height-2), textColor, back);
        }

        private static GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// High-performance double-buffered panels to eliminate GDI sibling control bleed and flicker.
    /// Cleanly fills background on paint without dirty unpainted memory artifacts.
    /// </summary>
    public class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color bg = this.BackColor;
            if (bg.IsEmpty || bg == Color.Transparent || bg.A < 255)
            {
                Control p = this.Parent;
                while (p != null && (p.BackColor.IsEmpty || p.BackColor == Color.Transparent || p.BackColor.A < 255))
                {
                    p = p.Parent;
                }
                bg = p != null ? p.BackColor : Color.FromArgb(14, 18, 26);
            }

            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(b, e.ClipRectangle);
            }
        }

        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST)
            {
                Form f = this.FindForm();
                if (f != null && f.FormBorderStyle == FormBorderStyle.None)
                {
                    int x = (short)(m.LParam.ToInt32() & 0xFFFF);
                    int y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                    Point clientPt = f.PointToClient(new Point(x, y));
                    int grip = 8;
                    if (clientPt.X <= grip || clientPt.X >= f.ClientSize.Width - grip ||
                        clientPt.Y <= grip || clientPt.Y >= f.ClientSize.Height - grip)
                    {
                        m.Result = (IntPtr)HTTRANSPARENT;
                        return;
                    }
                }
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                return cp;
            }
        }
    }

    public class DoubleBufferedFlowLayoutPanel : FlowLayoutPanel
    {
        public DoubleBufferedFlowLayoutPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color bg = this.BackColor;
            if (bg.IsEmpty || bg == Color.Transparent || bg.A < 255)
            {
                Control p = this.Parent;
                while (p != null && (p.BackColor.IsEmpty || p.BackColor == Color.Transparent || p.BackColor.A < 255))
                {
                    p = p.Parent;
                }
                bg = p != null ? p.BackColor : Color.FromArgb(14, 18, 26);
            }

            using (SolidBrush b = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(b, e.ClipRectangle);
            }
        }

        private const int WM_NCHITTEST = 0x0084;
        private const int HTTRANSPARENT = -1;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST)
            {
                Form f = this.FindForm();
                if (f != null && f.FormBorderStyle == FormBorderStyle.None)
                {
                    int x = (short)(m.LParam.ToInt32() & 0xFFFF);
                    int y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                    Point clientPt = f.PointToClient(new Point(x, y));
                    int grip = 8;
                    if (clientPt.X <= grip || clientPt.X >= f.ClientSize.Width - grip ||
                        clientPt.Y <= grip || clientPt.Y >= f.ClientSize.Height - grip)
                    {
                        m.Result = (IntPtr)HTTRANSPARENT;
                        return;
                    }
                }
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                return cp;
            }
        }
    }

    /// <summary>
    /// Interactive button that captures keystrokes (Ctrl, Alt, Shift, Win + Key) for hotkey configuration.
    /// </summary>
    public class HotkeyRecorderButton : Button
    {
        private bool isRecording = false;
        private string hotkeyString = "";
        internal bool RegistrationWarning { get; set; }

        public event EventHandler<string> HotkeyChanged;

        public string HotkeyString
        {
            get { return hotkeyString; }
            set
            {
                hotkeyString = value ?? "";
                if (!isRecording)
                {
                    this.Text = (RegistrationWarning ? "⚠ " : "") + (string.IsNullOrEmpty(hotkeyString) ? "—" : hotkeyString);
                }
                Invalidate();
            }
        }

        public bool IsRecording
        {
            get { return isRecording; }
        }

        public HotkeyRecorderButton()
        {
            this.SetStyle(ControlStyles.UserPaint |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw |
                          ControlStyles.Selectable, true);
            this.Cursor = Cursors.Hand;
            this.Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold);
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.Size = new Size(135, 26);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return true;
        }

        public void StartRecording()
        {
            isRecording = true;
            this.Text = Localization.Tr("HotkeyRecordPrompt");
            this.Focus();
            Invalidate();
        }

        public void CancelRecording()
        {
            isRecording = false;
            this.Text = (RegistrationWarning ? "⚠ " : "") + (string.IsNullOrEmpty(hotkeyString) ? "—" : hotkeyString);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!isRecording)
            {
                StartRecording();
            }
            else
            {
                CancelRecording();
            }
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (isRecording)
            {
                CancelRecording();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!isRecording)
            {
                base.OnKeyDown(e);
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;

            if (e.KeyCode == Keys.Escape)
            {
                CancelRecording();
                return;
            }

            // Standalone modifier press - keep waiting for the base key
            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || 
                e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
            {
                return;
            }

            // Build formatted string
            StringBuilder sb = new StringBuilder();
            if ((e.Modifiers & Keys.Control) == Keys.Control) sb.Append("Ctrl+");
            if ((e.Modifiers & Keys.Alt) == Keys.Alt) sb.Append("Alt+");
            if ((e.Modifiers & Keys.Shift) == Keys.Shift) sb.Append("Shift+");

            Keys baseKey = e.KeyCode;
            string keyName = baseKey.ToString();
            if (baseKey >= Keys.D0 && baseKey <= Keys.D9)
            {
                keyName = ((int)(baseKey - Keys.D0)).ToString();
            }
            else if (baseKey >= Keys.NumPad0 && baseKey <= Keys.NumPad9)
            {
                keyName = "NumPad" + ((int)(baseKey - Keys.NumPad0)).ToString();
            }
            else if (baseKey == Keys.Oemplus) keyName = "Plus";
            else if (baseKey == Keys.OemMinus) keyName = "Minus";
            else if (baseKey == Keys.Oemtilde) keyName = "Tilde";
            else if (baseKey == Keys.OemOpenBrackets) keyName = "[";
            else if (baseKey == Keys.OemCloseBrackets) keyName = "]";
            else if (baseKey == Keys.Space) keyName = "Space";

            sb.Append(keyName);
            string newHk = sb.ToString();

            isRecording = false;
            this.HotkeyString = newHk;

            if (HotkeyChanged != null)
            {
                HotkeyChanged(this, newHk);
            }
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var theme = ThemeManager.CurrentTheme;
            Color parentBg = this.Parent != null ? this.Parent.BackColor : (theme.IsDark ? Color.FromArgb(23, 24, 38) : Color.White);
            if (parentBg.A < 255) parentBg = Color.FromArgb(255, parentBg.R, parentBg.G, parentBg.B);
            using (SolidBrush pb = new SolidBrush(parentBg))
            {
                g.FillRectangle(pb, this.ClientRectangle);
            }

            Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);

            Color bg;
            Color border;
            Color textCol;

            if (isRecording)
            {
                bg = theme.IsDark ? Color.FromArgb(24, 36, 60) : Color.FromArgb(224, 242, 254);
                border = theme.Accent;
                textCol = theme.Accent;
            }
            else
            {
                bg = theme.IsDark ? Color.FromArgb(26, 30, 44) : Color.FromArgb(241, 245, 249);
                border = this.Focused ? theme.Accent : (theme.IsDark ? Color.FromArgb(45, 52, 72) : Color.FromArgb(203, 213, 225));
                textCol = theme.IsDark ? Color.FromArgb(240, 245, 255) : Color.FromArgb(15, 23, 42);
            }

            using (GraphicsPath path = GetRoundedRect(rect, 4))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, path);
                using (Pen p = new Pen(border, isRecording ? 1.5f : 1f)) g.DrawPath(p, path);
            }

            TextRenderer.DrawText(g, this.Text, this.Font, this.ClientRectangle, textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private static GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Custom dark-themed numeric stepper replacing Windows white NumericUpDown arrows.
    /// </summary>
    public class DarkNumericStepper : Control
    {
        private int minimum = 0;
        private int maximum = 100;
        private int increment = 1;
        private int currentValue = 0;
        private ThemeDefinition theme;
        private bool hoverMinus, hoverPlus;
        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; if (currentValue < minimum) Value = minimum; Invalidate(); }
        }
        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; if (currentValue > maximum) Value = maximum; Invalidate(); }
        }
        public int Increment
        {
            get { return increment; }
            set { increment = Math.Max(1, value); }
        }
        public int Value
        {
            get { return currentValue; }
            set
            {
                int clamped = Math.Max(minimum, Math.Min(maximum, value));
                if (clamped != currentValue)
                {
                    currentValue = clamped;
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        public DarkNumericStepper()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.SpinButton;
            Font = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            Size = new Size(116, 30);
            Cursor = Cursors.Hand;
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        public void ApplyTheme(ThemeDefinition t)
        {
            theme = t ?? ThemeManager.CurrentTheme;
            BackColor = theme.ControlBack;
            ForeColor = theme.ControlText;
            Invalidate();
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new StepperAccessibleObject(this);
        }

        private sealed class StepperAccessibleObject : ControlAccessibleObject
        {
            private readonly DarkNumericStepper owner;
            internal StepperAccessibleObject(DarkNumericStepper owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.SpinButton; } }
            public override string Value
            {
                get { return owner.Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
                set
                {
                    int parsed;
                    if (int.TryParse(value, out parsed)) owner.Value = parsed;
                }
            }
        }

        private int BtnWidth() { return Math.Max(22, Math.Min(30, Height)); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int bw = BtnWidth();
            bool hm = e.X < bw;
            bool hp = e.X >= Width - bw;
            if (hm != hoverMinus || hp != hoverPlus) { hoverMinus = hm; hoverPlus = hp; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverMinus || hoverPlus) { hoverMinus = false; hoverPlus = false; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            Focus();
            int bw = BtnWidth();
            if (e.X < bw) Value = currentValue - increment;
            else if (e.X >= Width - bw) Value = currentValue + increment;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled) return;
            Value = currentValue + (e.Delta > 0 ? increment : -increment);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled) return;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Right) { Value = currentValue + increment; e.Handled = true; }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Left) { Value = currentValue - increment; e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { Value = minimum; e.Handled = true; }
            else if (e.KeyCode == Keys.End) { Value = maximum; e.Handled = true; }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var t = theme ?? ThemeManager.CurrentTheme;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color parentBg = Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : t.WindowBack;
            using (var pb = new SolidBrush(parentBg)) g.FillRectangle(pb, ClientRectangle);

            Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            int bw = BtnWidth();
            using (GraphicsPath path = GetRoundedRect(rect, 4))
            using (var bg = new SolidBrush(t.ControlBack))
            {
                g.FillPath(bg, path);
                if (hoverMinus && currentValue > minimum)
                    using (var hb = new SolidBrush(t.ButtonHover)) g.FillRectangle(hb, 1, 1, bw - 1, Height - 2);
                if (hoverPlus && currentValue < maximum)
                    using (var hb = new SolidBrush(t.ButtonHover)) g.FillRectangle(hb, Width - bw, 1, bw - 1, Height - 2);
                using (var div = new Pen(t.CardBorder))
                {
                    g.DrawLine(div, bw, 4, bw, Height - 5);
                    g.DrawLine(div, Width - bw, 4, Width - bw, Height - 5);
                }
                using (var border = new Pen(Focused ? t.Accent : t.CardBorder))
                    g.DrawPath(border, path);
            }

            Color minusCol = currentValue > minimum ? t.TextPrimary : t.TextMuted;
            Color plusCol = currentValue < maximum ? t.TextPrimary : t.TextMuted;
            TextRenderer.DrawText(g, "−", Font, new Rectangle(0, 0, bw, Height), minusCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, currentValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Font, new Rectangle(bw, 0, Math.Max(1, Width - bw * 2), Height),
                UiContrast.Readable(t.Accent, t.ControlBack),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, "+", Font, new Rectangle(Width - bw, 0, bw, Height), plusCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private static GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Owner-drawn themed ListBox eliminating white borders and system #0078D7 selection highlight.
    /// </summary>
    public class DarkListBox : ListBox
    {
        private ThemeDefinition theme;

        public DarkListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            ItemHeight = 36;
            Font = UiFontCache.Get("Segoe UI", 9f);
            ApplyTheme(ThemeManager.CurrentTheme);
        }

        public void ApplyTheme(ThemeDefinition t)
        {
            theme = t ?? ThemeManager.CurrentTheme;
            BackColor = theme.ControlBack;
            ForeColor = theme.TextPrimary;
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            var t = theme ?? ThemeManager.CurrentTheme;
            using (var bg = new SolidBrush(t.ControlBack))
                e.Graphics.FillRectangle(bg, e.Bounds);
            if (e.Index < 0 || e.Index >= Items.Count) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle card = new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 3, Math.Max(1, e.Bounds.Width - 8), Math.Max(1, e.Bounds.Height - 6));
            Color rowBg = selected
                ? (t.IsDark ? Color.FromArgb(24, 38, 60) : Color.FromArgb(224, 236, 255))
                : t.CardBack;
            Color rowBorder = selected ? t.Accent : t.CardBorder;

            using (var rb = new SolidBrush(rowBg)) e.Graphics.FillRectangle(rb, card);
            using (var rp = new Pen(rowBorder)) e.Graphics.DrawRectangle(rp, card);
            if (selected)
                using (var bar = new SolidBrush(t.Accent)) e.Graphics.FillRectangle(bar, card.X, card.Y, 3, card.Height);

            string text = Items[e.Index] == null ? "" : Items[e.Index].ToString();
            Color textCol = UiContrast.Readable(selected ? t.TextPrimary : t.TextSecondary, rowBg);
            Rectangle textRect = new Rectangle(card.X + 10, card.Y, Math.Max(1, card.Width - 16), card.Height);
            TextRenderer.DrawText(e.Graphics, text, Font, textRect, textCol,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }
}
