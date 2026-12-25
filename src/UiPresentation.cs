using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace VisioNAT
{
    // UI-only preferences deliberately separate from the strictly validated profiles.ini.
    // Older binaries can continue to open the same profiles without a schema change.
    internal sealed class UiPresentation
    {
        internal bool Compact;
        internal int Width = 420, Height = 536;
        internal static UiPresentation Read(string path)
        {
            var result = new UiPresentation();
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 128) return result;
                string[] lines = File.ReadAllLines(path);
                int w, h;
                if (lines.Length != 4 || lines[0] != "VISIONAT-UI-1" ||
                    (lines[1] != "compact" && lines[1] != "full") ||
                    !int.TryParse(lines[2], NumberStyles.None, CultureInfo.InvariantCulture, out w) ||
                    !int.TryParse(lines[3], NumberStyles.None, CultureInfo.InvariantCulture, out h) ||
                    w < 380 || w > 1200 || h < 420 || h > 1600) return result;
                result.Compact = lines[1] == "compact"; result.Width = w; result.Height = h;
            }
            catch { }
            return result;
        }
        internal bool Save(string path)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.ASCII.GetBytes("VISIONAT-UI-1\n" + (Compact ? "compact" : "full") + "\n" +
                    Width.ToString(CultureInfo.InvariantCulture) + "\n" + Height.ToString(CultureInfo.InvariantCulture) + "\n");
                using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                return true;
            }
            catch { return false; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
        }
        internal static Rectangle Fit(Rectangle bounds, Rectangle area)
        {
            int w = Math.Min(Math.Max(1, bounds.Width), Math.Max(1, area.Width));
            int h = Math.Min(Math.Max(1, bounds.Height), Math.Max(1, area.Height));
            return new Rectangle(Math.Min(Math.Max(bounds.X, area.Left), area.Right - w),
                Math.Min(Math.Max(bounds.Y, area.Top), area.Bottom - h), w, h);
        }
    }

    internal static class UiContrast
    {
        private static double Linear(int channel)
        {
            double c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        private static double Luminance(Color color)
        { return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B); }
        internal static double Ratio(Color foreground, Color background)
        {
            double a = Luminance(foreground), b = Luminance(background);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }
        internal static Color Readable(Color wanted, Color background)
        {
            if (Ratio(wanted, background) >= 4.5) return wanted;
            Color end = Ratio(Color.White, background) >= Ratio(Color.Black, background) ? Color.White : Color.Black;
            for (int n = 1; n <= 100; n++)
            {
                Color candidate = Color.FromArgb((wanted.R * (100-n) + end.R*n)/100,
                    (wanted.G * (100-n) + end.G*n)/100, (wanted.B * (100-n) + end.B*n)/100);
                if (Ratio(candidate, background) >= 4.5) return candidate;
            }
            return end;
        }
        internal static void Improve(ThemeDefinition theme)
        {
            // Muted copy occurs on multiple surfaces. Use a single color that works
            // on all of them, or the existing primary text as a conservative fallback.
            Color[] backgrounds = { theme.WindowBack, theme.CardBack, theme.StatusBack, theme.HeaderBack, theme.ControlBack };
            Color start = theme.TextMuted, end = theme.IsDark ? Color.White : Color.Black;
            for (int n = 0; n <= 100; n++)
            {
                Color candidate = Color.FromArgb((start.R * (100-n) + end.R*n)/100,
                    (start.G * (100-n) + end.G*n)/100, (start.B * (100-n) + end.B*n)/100);
                bool ok = true;
                foreach (Color background in backgrounds)
                    if (Ratio(candidate, background) < 4.5) { ok = false; break; }
                if (ok) { theme.TextMuted = candidate; break; }
            }
        }
    }
}
