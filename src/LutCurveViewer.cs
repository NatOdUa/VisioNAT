using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VisioNAT
{
    public class LutCurveViewer : Control
    {
        private double gamma = 1.0;
        private double brightness = 50.0;
        private double contrast = 50.0;
        private int curveMode = 1;
        private AdvancedPresetOptions advanced = AdvancedPresetOptions.Default;
        private double[] warmthGains = new double[] { 1, 1, 1 };
        private bool isHovering = false;
        private double hoverNormX = 0.5;

        private ThemeDefinition theme;

        public LutCurveViewer()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.Font = UiFontCache.Get("Segoe UI", 7.5f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int padL = 12;
            int padR = 12;
            int gw = this.Width - padL - padR;
            if (gw > 10 && e.X >= padL && e.X <= padL + gw)
            {
                isHovering = true;
                hoverNormX = Math.Max(0.0, Math.Min(1.0, (double)(e.X - padL) / gw));
                this.Invalidate();
            }
            else if (isHovering)
            {
                isHovering = false;
                this.Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (isHovering)
            {
                isHovering = false;
                this.Invalidate();
            }
        }

        public double CalculateLutValue(double input)
        {
            if (double.IsNaN(input)) input = 0;
            input = Math.Max(0, Math.Min(1, input));
            return LutMath.Evaluate(AdvancedLutMath.ShadowValue(input, advanced.ShadowStrength / 100.0, advanced.ShadowCutoff / 100.0), gamma, brightness, contrast, curveMode);
        }

        public void SetParameters(double g, double b, double c, int mode, AdvancedPresetOptions options = null)
        {
            this.gamma = g;
            this.brightness = b;
            this.contrast = c;
            this.curveMode = mode;
            advanced = options ?? AdvancedPresetOptions.Default;
            warmthGains = AdvancedLutMath.EffectiveChannelGains(advanced.Kelvin, advanced.RedGain, advanced.GreenGain, advanced.BlueGain);
            this.Invalidate();
        }

        public void SetHoverInspection(double? normX)
        {
            if (normX.HasValue)
            {
                isHovering = true;
                hoverNormX = Math.Max(0.0, Math.Min(1.0, normX.Value));
            }
            else
            {
                isHovering = false;
            }
            this.Invalidate();
        }

        public void ApplyTheme(ThemeDefinition th)
        {
            this.theme = th;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color backColor = theme != null ? theme.WindowBack : Color.FromArgb(12, 16, 24);
            Color borderColor = theme != null ? theme.CardBorder : Color.FromArgb(40, 52, 72);
            Color accentColor = theme != null ? theme.Accent : Color.FromArgb(0, 180, 216);
            Color textSec = theme != null ? theme.TextSecondary : Color.FromArgb(140, 160, 180);
            Color textMuted = theme != null ? theme.TextMuted : Color.FromArgb(80, 100, 120);

            int w = this.Width;
            int h = this.Height;

            // Background with subtle rounded card
            using (GraphicsPath path = GetRoundedRect(new Rectangle(0, 0, w - 1, h - 1), 6))
            {
                using (SolidBrush br = new SolidBrush(backColor)) g.FillPath(br, path);
                using (Pen pen = new Pen(borderColor, 1f)) g.DrawPath(pen, path);
            }

            // Inner padding for the graph
            int padL = 12;
            int padR = 12;
            int padT = 24;
            int padB = 16;
            int gw = w - padL - padR;
            int gh = h - padT - padB;

            if (gw <= 10 || gh <= 10) return;

            // Grid lines (25%, 50%, 75%)
            using (Pen gridPen = new Pen(Color.FromArgb(25, borderColor), 1f))
            {
                gridPen.DashStyle = DashStyle.Dash;
                for (int step = 1; step <= 3; step++)
                {
                    float y = padT + gh * (step / 4f);
                    g.DrawLine(gridPen, padL, y, padL + gw, y);
                    float x = padL + gw * (step / 4f);
                    g.DrawLine(gridPen, x, padT, x, padT + gh);
                }
            }

            // Diagonal reference 1.0 (Linear desktop curve)
            using (Pen refPen = new Pen(Color.FromArgb(60, textMuted), 1f))
            {
                refPen.DashStyle = DashStyle.Dot;
                g.DrawLine(refPen, padL, padT + gh, padL + gw, padT);
            }

            // Compute the 64 sampled points for the curve
            PointF[] curvePoints = new PointF[65];
            PointF[] fillPoints = new PointF[67];

            for (int i = 0; i <= 64; i++)
            {
                double input = i / 64.0;
                double val = CalculateLutValue(input);

                float px = (float)(padL + input * gw);
                float py = (float)(padT + gh - val * gh);
                curvePoints[i] = new PointF(px, py);
                fillPoints[i] = new PointF(px, py);
            }

            // Fill polygon points down to base
            fillPoints[65] = new PointF(padL + gw, padT + gh);
            fillPoints[66] = new PointF(padL, padT + gh);

            // Draw glowing gradient underneath curve
            using (GraphicsPath fillPath = new GraphicsPath())
            {
                fillPath.AddLines(fillPoints);
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    new Point(padL, padT),
                    new Point(padL, padT + gh),
                    Color.FromArgb(55, accentColor),
                    Color.FromArgb(5, accentColor)))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            // Draw primary curve line
            using (Pen curvePen = new Pen(accentColor, 2f))
            {
                g.DrawLines(curvePen, curvePoints);
            }

            // Additional nominal R/G/B curves when warmth or per-channel RGB balance is active.
            if (advanced.Kelvin != 6500 || advanced.HasRgbBalance)
            {
                Color[] chColors = { Color.IndianRed, Color.MediumSeaGreen, Color.CornflowerBlue };
                for (int channel = 0; channel < 3; channel++)
                {
                    if (Math.Abs(warmthGains[channel] - 1.0) < 0.0005) continue;
                    var rgb = new PointF[65];
                    for (int i = 0; i <= 64; i++)
                        rgb[i] = new PointF(curvePoints[i].X, (float)(padT + gh - CalculateLutValue(i / 64.0) * warmthGains[channel] * gh));
                    using (var pen = new Pen(chColors[channel], 1.4f)) g.DrawLines(pen, rgb);
                }
            }

            // Hover inspection overlay: crosshair + marker + live readout
            if (isHovering)
            {
                double hoverVal = CalculateLutValue(hoverNormX);
                float hx = (float)(padL + hoverNormX * gw);
                float hy = (float)(padT + gh - hoverVal * gh);

                // Vertical crosshair guide
                using (Pen chPen = new Pen(Color.FromArgb(130, accentColor), 1f))
                {
                    chPen.DashStyle = DashStyle.Dash;
                    g.DrawLine(chPen, hx, padT, hx, padT + gh);
                }

                // Glowing outer halo + inner core point on curve
                using (SolidBrush glowBr = new SolidBrush(Color.FromArgb(90, accentColor)))
                {
                    g.FillEllipse(glowBr, hx - 6, hy - 6, 12, 12);
                }
                using (SolidBrush pointBr = new SolidBrush(Color.White))
                {
                    g.FillEllipse(pointBr, hx - 3, hy - 3, 6, 6);
                }
                using (Pen borderPen = new Pen(accentColor, 1.5f))
                {
                    g.DrawEllipse(borderPen, hx - 3, hy - 3, 6, 6);
                }

                // Top readout pill: Zone In->Out (delta) — never truncate with ellipsis
                int inPct = (int)Math.Round(hoverNormX * 100);
                int outPct = (int)Math.Round(hoverVal * 100);
                int diff = outPct - inPct;
                string lang = Localization.CurrentLanguage ?? "EN";
                string ppUnit = (lang == "RU" || lang == "UA") ? "п.п." : "p.p.";
                string zone = inPct < 35 ? (lang == "RU" ? "Тени" : (lang == "UA" ? "Тіні" : "Shadows")) :
                             (inPct < 70 ? (lang == "RU" ? "Сред." : (lang == "UA" ? "Сер." : "Mids")) :
                                           (lang == "RU" ? "Света" : (lang == "UA" ? "Світло" : "Highs")));
                string sign = diff > 0 ? "+" : "";
                Font tipFont = UiFontCache.Get("Segoe UI", 7.25f, FontStyle.Bold);
                string tipText;
                if (advanced.Kelvin != 6500)
                {
                    tipText = string.Format("R {0}% / G {1}% / B {2}%", outPct,
                        (int)Math.Round(hoverVal * warmthGains[1] * 100),
                        (int)Math.Round(hoverVal * warmthGains[2] * 100));
                }
                else
                {
                    tipText = string.Format("{0} {1}→{2}% ({3}{4} {5})", zone, inPct, outPct, sign, diff, ppUnit);
                    if (g.MeasureString(tipText, tipFont).Width + 10 > w - 8)
                        tipText = string.Format("{0} {1}→{2}% ({3}{4})", zone, inPct, outPct, sign, diff);
                    if (g.MeasureString(tipText, tipFont).Width + 10 > w - 8)
                        tipText = string.Format("{0}→{1}% ({2}{3})", inPct, outPct, sign, diff);
                }

                {
                    SizeF tipSz = g.MeasureString(tipText, tipFont);
                    float maxTipW = Math.Max(40, w - 8);
                    float tipW = Math.Min(maxTipW, Math.Max(tipSz.Width + 10, 72));
                    float tipX = Math.Max(4, padL - 8);
                    RectangleF tipRect = new RectangleF(tipX, 3, tipW, 17);
                    using (GraphicsPath tipPath = GetRoundedRect(Rectangle.Round(tipRect), 3))
                    {
                        using (SolidBrush bgBr = new SolidBrush(Color.FromArgb(238, backColor))) g.FillPath(bgBr, tipPath);
                        using (Pen penBr = new Pen(accentColor, 1f)) g.DrawPath(penBr, tipPath);
                    }
                    using (SolidBrush txtBr = new SolidBrush(accentColor))
                    {
                        using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                            g.DrawString(tipText, tipFont, txtBr, new RectangleF(tipX + 2, 3, tipW - 4, 17), fmt);
                    }
                }
            }
            else
            {
                // Default Header label
                using (SolidBrush textBrush = new SolidBrush(textSec))
                {
                    g.DrawString(Localization.Tr(advanced.HasColorEffect ? "LutRgbTitle" : "LutCurveTitle"), this.Font, textBrush, padL - 2, 6);
                }
            }

            if (!isHovering)
            {
                // Badge indicator
                string badge = Localization.Tr(curveMode == 1 ? "LutSCurveShort" : "LutLinearShort");
                if (gamma > 1.25 && w > 220) badge += " • Boost";
                using (SolidBrush badgeBrush = new SolidBrush(theme != null ? theme.AccentSecondary : Color.LightGreen))
                {
                    SizeF sz = g.MeasureString(badge, this.Font);
                    g.DrawString(badge, this.Font, badgeBrush, w - padR - sz.Width, 6);
                }
            }

            // Axis labels (0 and 100%)
            using (SolidBrush axisBrush = new SolidBrush(textMuted))
            {
                g.DrawString("0", this.Font, axisBrush, padL, h - 14);
                g.DrawString("100%", this.Font, axisBrush, padL + gw - 24, h - 14);
            }
        }

        private static GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
