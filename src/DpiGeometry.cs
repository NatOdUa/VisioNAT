using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    // No dependency on .NET 4.7+ WinForms APIs: the existing .NET Framework
    // compiler scripts can build this on older Windows 10 installations too.
    internal static class DpiGeometry
    {
        internal const int WmDpiChanged = 0x02E0;
        private static readonly IntPtr PerMonitorV2 = new IntPtr(-4);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        private static extern bool IsProcessDPIAware();
        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDpiAwarenessContext();
        [DllImport("user32.dll")]
        private static extern bool AreDpiAwarenessContextsEqual(IntPtr a, IntPtr b);
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern int GetSystemMetricsForDpi(int index, uint dpi);

        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeRect
        {
            internal int Left, Top, Right, Bottom;
            internal Rectangle Rectangle { get { return System.Drawing.Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }

        internal static bool IsPerMonitorV2
        {
            get
            {
                try { return AreDpiAwarenessContextsEqual(GetThreadDpiAwarenessContext(), PerMonitorV2); }
                catch (EntryPointNotFoundException) { return false; }
            }
        }

        internal static bool RequestPerMonitor(string[] args)
        {
#if VISIONAT_PMV2_RELEASE && !NATVISION_DEV
            return true;
#elif NATVISION_DEV
            return args != null && Array.Exists(args, a => string.Equals(a, "--dpi-pmv2", StringComparison.OrdinalIgnoreCase));
#else
            return false;
#endif
        }

        internal static void Configure(string[] args)
        {
            // DEV opt-in; production only with an explicitly approved build symbol.
            if (RequestPerMonitor(args))
            {
                try { if (SetProcessDpiAwarenessContext(PerMonitorV2) || IsPerMonitorV2) { Program.Log("DPI: PerMonitorV2"); return; } }
                catch (EntryPointNotFoundException) { }
            }
            bool aware = false;
            try { aware = SetProcessDPIAware() || IsProcessDPIAware(); }
            catch (EntryPointNotFoundException) { }
            Program.Log("DPI: " + (IsPerMonitorV2 ? "PerMonitorV2 (external context)" :
                aware ? "DPI-aware fallback (PMv2 not confirmed)" : "DPI awareness not confirmed"));
        }

        internal static int ClampDpi(int dpi) { return Math.Max(96, Math.Min(480, dpi)); }
        internal static int Pixels(int logical, int dpi)
        { return (int)Math.Round(logical * ClampDpi(dpi) / 96.0, MidpointRounding.AwayFromZero); }
        internal static int Logical(int pixels, int dpi)
        { return (int)Math.Round(pixels * 96.0 / ClampDpi(dpi), MidpointRounding.AwayFromZero); }

        internal static int ForWindow(Control control)
        {
            try
            {
                uint dpi = GetDpiForWindow(control.Handle);
                if (dpi != 0) return ClampDpi((int)dpi);
            }
            catch (EntryPointNotFoundException) { }
            using (Graphics g = control.CreateGraphics()) return ClampDpi((int)Math.Round(g.DpiX));
        }

        internal static int ScrollBar(int dpi)
        {
            try { return Math.Max(1, GetSystemMetricsForDpi(2, (uint)ClampDpi(dpi))); }
            catch (EntryPointNotFoundException) { return SystemInformation.VerticalScrollBarWidth; }
        }
    }
}
