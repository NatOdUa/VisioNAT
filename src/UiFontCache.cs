using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    /// <summary>
    /// Shared GDI Font cache, child control disposer and scrollbar-free / dark-themed scroll helpers.
    /// Fonts stored here live for the process lifetime and must not be manually disposed by callers.
    /// </summary>
    internal static class UiFontCache
    {
        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_MAINWINDOW = 2;

        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>(StringComparer.Ordinal);
        private static Icon cachedAppIcon;
        private static bool appIconResolved;

        internal static Icon ResolveAppIcon()
        {
            lock (Gate)
            {
                if (appIconResolved) return cachedAppIcon;
                appIconResolved = true;
                try
                {
                    string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico");
                    if (File.Exists(icoPath))
                    {
                        cachedAppIcon = new Icon(icoPath);
                        return cachedAppIcon;
                    }
                }
                catch { }
                try
                {
                    string asmPath = typeof(UiFontCache).Assembly.Location;
                    Icon assoc = !string.IsNullOrEmpty(asmPath) && File.Exists(asmPath)
                        ? Icon.ExtractAssociatedIcon(asmPath)
                        : Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (assoc != null)
                    {
                        cachedAppIcon = (Icon)assoc.Clone();
                        assoc.Dispose();
                    }
                }
                catch { }
                return cachedAppIcon;
            }
        }

        internal static void ApplyWindowChrome(Form form, ThemeDefinition theme)
        {
            if (form == null || form.IsDisposed || !form.IsHandleCreated) return;
            try
            {
                bool isDark = theme == null || theme.IsDark;
                int darkMode = isDark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 19, ref darkMode, sizeof(int));
                int cornerPref = 2;
                DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

                if (theme != null && isDark)
                {
                    int captionColor = (theme.HeaderBack.R) | (theme.HeaderBack.G << 8) | (theme.HeaderBack.B << 16);
                    DwmSetWindowAttribute(form.Handle, 35, ref captionColor, sizeof(int));
                    int textColor = (theme.TextPrimary.R) | (theme.TextPrimary.G << 8) | (theme.TextPrimary.B << 16);
                    DwmSetWindowAttribute(form.Handle, 36, ref textColor, sizeof(int));
                }
                else
                {
                    int defColor = unchecked((int)0xFFFFFFFF);
                    DwmSetWindowAttribute(form.Handle, 35, ref defColor, sizeof(int));
                    DwmSetWindowAttribute(form.Handle, 36, ref defColor, sizeof(int));
                }

                // Win11 22H2+ native Mica backdrop & subtle cyan glass border for Liquid Glass theme.
                // On Windows 10 DwmSetWindowAttribute simply returns non-zero HRESULT safely.
                bool isGlass = theme != null && theme.IsGlass;
                int backdrop = isGlass ? DWMSBT_MAINWINDOW : DWMSBT_NONE;
                DwmSetWindowAttribute(form.Handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                int borderColor = isGlass ? 0x00A87A2C : unchecked((int)0xFFFFFFFF);
                DwmSetWindowAttribute(form.Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
            }
            catch { }
        }

        internal static int CachedCount
        {
            get { lock (Gate) { return Cache.Count; } }
        }

        internal static Font Get(string family, float size)
        {
            return Get(family, size, FontStyle.Regular);
        }

        internal static Font Get(string family, float size, FontStyle style)
        {
            string f = string.IsNullOrEmpty(family) ? "Segoe UI" : family;
            float clampedSize = size > 1f ? size : 8f;
            string key = f + "|" + clampedSize.ToString("R", CultureInfo.InvariantCulture) + "|" + ((int)style).ToString(CultureInfo.InvariantCulture);
            lock (Gate)
            {
                Font cached;
                if (Cache.TryGetValue(key, out cached)) return cached;
                cached = new Font(f, clampedSize, style);
                Cache[key] = cached;
                return cached;
            }
        }

        internal static void DisposeChildren(Control container)
        {
            if (container == null || container.IsDisposed) return;
            while (container.Controls.Count > 0)
            {
                Control child = container.Controls[0];
                container.Controls.RemoveAt(0);
                child.Dispose();
            }
        }

        internal static void ApplyScrollTheme(Control control, bool isDark)
        {
            if (control == null || control.IsDisposed) return;
            if (control.IsHandleCreated)
            {
                try { SetWindowTheme(control.Handle, isDark ? "DarkMode_Explorer" : "Explorer", null); }
                catch { }
            }
        }

        internal static int BeginVerticalLayout(ScrollableControl panel, int contentHeight, int dpi)
        {
            if (panel == null || panel.IsDisposed) return 1;
            int availH = Math.Max(1, panel.Height);
            bool needV = contentHeight > availH;
            panel.HorizontalScroll.Maximum = 0;
            panel.HorizontalScroll.Enabled = false;
            panel.HorizontalScroll.Visible = false;
            if (!needV)
            {
                if (panel.AutoScroll)
                {
                    panel.AutoScrollPosition = Point.Empty;
                    panel.AutoScrollMinSize = Size.Empty;
                    panel.AutoScroll = false;
                }
                panel.VerticalScroll.Visible = false;
                return Math.Max(1, panel.Width);
            }
            return Math.Max(1, panel.Width - DpiGeometry.ScrollBar(dpi));
        }

        internal static void EndVerticalLayout(ScrollableControl panel, int contentHeight)
        {
            if (panel == null || panel.IsDisposed) return;
            int availH = Math.Max(1, panel.Height);
            bool needV = contentHeight > availH;
            panel.HorizontalScroll.Maximum = 0;
            panel.HorizontalScroll.Enabled = false;
            panel.HorizontalScroll.Visible = false;
            if (needV)
            {
                if (!panel.AutoScroll) panel.AutoScroll = true;
                panel.AutoScrollMinSize = new Size(0, contentHeight);
                panel.HorizontalScroll.Maximum = 0;
                panel.HorizontalScroll.Enabled = false;
                panel.HorizontalScroll.Visible = false;
            }
            else if (panel.AutoScroll)
            {
                panel.AutoScrollPosition = Point.Empty;
                panel.AutoScrollMinSize = Size.Empty;
                panel.AutoScroll = false;
                panel.VerticalScroll.Visible = false;
            }
        }
    }
}
