using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace VisioNAT
{
    /// <summary>
    /// Abstraction for hardware monitor backlight control (DDC/CI and laptop WMI).
    /// Enables deterministic unit testing without touching physical displays.
    /// </summary>
    internal interface IBacklightBackend
    {
        bool TryRead(out int percent, out string source);
        bool TryWrite(int percent);
        bool TryReadContrast(out int percent);
        bool TryWriteContrast(int percent);
    }

    /// <summary>
    /// Pure on-demand Win32 DDC/CI (dxva2.dll) + late-bound WMI laptop panel brightness backend.
    /// Zero extra assembly references, zero background polling, 0.0% idle CPU.
    /// Strict C# 5 compatible.
    /// </summary>
    internal sealed class Win32BacklightBackend : IBacklightBackend
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        private const uint MONITOR_DEFAULTTOPRIMARY = 1;

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorContrast(IntPtr hMonitor, out uint pdwMinimumContrast, out uint pdwCurrentContrast, out uint pdwMaximumContrast);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorContrast(IntPtr hMonitor, uint dwNewContrast);

        private int cachedSourceKind; // 0 = unknown, 1 = DDC/CI, 2 = WMI, -1 = unsupported

        public bool TryRead(out int percent, out string source)
        {
            percent = 0;
            source = "";
            if (cachedSourceKind != 2 && TryReadDdc(out percent))
            {
                cachedSourceKind = 1;
                source = "DDC/CI";
                return true;
            }
            if (cachedSourceKind != 1 && TryReadWmi(out percent))
            {
                cachedSourceKind = 2;
                source = "WMI";
                return true;
            }
            cachedSourceKind = -1;
            return false;
        }

        public bool TryWrite(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            if (cachedSourceKind == 1) return TryWriteDdc(clamped);
            if (cachedSourceKind == 2) return TryWriteWmi(clamped);
            if (TryWriteDdc(clamped)) { cachedSourceKind = 1; return true; }
            if (TryWriteWmi(clamped)) { cachedSourceKind = 2; return true; }
            return false;
        }

        public bool TryReadContrast(out int percent)
        {
            percent = 0;
            if (cachedSourceKind == 2 || cachedSourceKind == -1) return false;
            return TryReadDdcContrast(out percent);
        }

        public bool TryWriteContrast(int percent)
        {
            if (cachedSourceKind == 2 || cachedSourceKind == -1) return false;
            return TryWriteDdcContrast(Math.Max(0, Math.Min(100, percent)));
        }

        private static bool TryReadDdcContrast(out int percent)
        {
            percent = 0;
            try
            {
                POINT origin = new POINT { X = 0, Y = 0 };
                IntPtr hMon = MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
                if (hMon == IntPtr.Zero) return false;

                uint count;
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;

                PHYSICAL_MONITOR[] monitors = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(hMon, count, monitors)) return false;
                try
                {
                    uint minVal, curVal, maxVal;
                    if (GetMonitorContrast(monitors[0].hPhysicalMonitor, out minVal, out curVal, out maxVal) && maxVal > minVal)
                    {
                        double norm = ((double)(curVal - minVal) * 100.0) / (double)(maxVal - minVal);
                        percent = Math.Max(0, Math.Min(100, (int)Math.Round(norm)));
                        return true;
                    }
                }
                finally
                {
                    try { DestroyPhysicalMonitors(count, monitors); } catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool TryWriteDdcContrast(int percent)
        {
            try
            {
                POINT origin = new POINT { X = 0, Y = 0 };
                IntPtr hMon = MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
                if (hMon == IntPtr.Zero) return false;

                uint count;
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;

                PHYSICAL_MONITOR[] monitors = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(hMon, count, monitors)) return false;
                try
                {
                    uint minVal, curVal, maxVal;
                    if (!GetMonitorContrast(monitors[0].hPhysicalMonitor, out minVal, out curVal, out maxVal) || maxVal <= minVal)
                        return false;
                    uint target = minVal + (uint)Math.Round((percent / 100.0) * (double)(maxVal - minVal));
                    if (target < minVal) target = minVal;
                    if (target > maxVal) target = maxVal;
                    return SetMonitorContrast(monitors[0].hPhysicalMonitor, target);
                }
                finally
                {
                    try { DestroyPhysicalMonitors(count, monitors); } catch { }
                }
            }
            catch { return false; }
        }

        private static bool TryReadDdc(out int percent)
        {
            percent = 0;
            try
            {
                POINT origin = new POINT { X = 0, Y = 0 };
                IntPtr hMon = MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
                if (hMon == IntPtr.Zero) return false;

                uint count;
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;

                PHYSICAL_MONITOR[] monitors = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(hMon, count, monitors)) return false;
                try
                {
                    uint minVal, curVal, maxVal;
                    if (GetMonitorBrightness(monitors[0].hPhysicalMonitor, out minVal, out curVal, out maxVal) && maxVal > minVal)
                    {
                        double norm = ((double)(curVal - minVal) * 100.0) / (double)(maxVal - minVal);
                        percent = Math.Max(0, Math.Min(100, (int)Math.Round(norm)));
                        return true;
                    }
                }
                finally
                {
                    try { DestroyPhysicalMonitors(count, monitors); } catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool TryWriteDdc(int percent)
        {
            try
            {
                POINT origin = new POINT { X = 0, Y = 0 };
                IntPtr hMon = MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
                if (hMon == IntPtr.Zero) return false;

                uint count;
                if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) || count == 0) return false;

                PHYSICAL_MONITOR[] monitors = new PHYSICAL_MONITOR[count];
                if (!GetPhysicalMonitorsFromHMONITOR(hMon, count, monitors)) return false;
                try
                {
                    uint minVal, curVal, maxVal;
                    if (!GetMonitorBrightness(monitors[0].hPhysicalMonitor, out minVal, out curVal, out maxVal) || maxVal <= minVal)
                        return false;
                    uint target = minVal + (uint)Math.Round((percent / 100.0) * (double)(maxVal - minVal));
                    if (target < minVal) target = minVal;
                    if (target > maxVal) target = maxVal;
                    return SetMonitorBrightness(monitors[0].hPhysicalMonitor, target);
                }
                finally
                {
                    try { DestroyPhysicalMonitors(count, monitors); } catch { }
                }
            }
            catch { return false; }
        }

        private static object ConnectWmiNamespace()
        {
            Type locatorType = Type.GetTypeFromProgID("WbemScripting.SWbemLocator", false);
            if (locatorType == null) return null;
            object locator = Activator.CreateInstance(locatorType);
            return locatorType.InvokeMember("ConnectServer", BindingFlags.InvokeMethod, null, locator,
                new object[] { ".", "root\\wmi" });
        }

        private static bool TryReadWmi(out int percent)
        {
            percent = 0;
            object svc = null;
            try
            {
                svc = ConnectWmiNamespace();
                if (svc == null) return false;
                object items = svc.GetType().InvokeMember("InstancesOf", BindingFlags.InvokeMethod, null, svc,
                    new object[] { "WmiMonitorBrightness" });
                System.Collections.IEnumerable enumerable = items as System.Collections.IEnumerable;
                if (enumerable == null) return false;
                foreach (object item in enumerable)
                {
                    try
                    {
                        object val = item.GetType().InvokeMember("CurrentBrightness", BindingFlags.GetProperty, null, item, null);
                        if (val != null)
                        {
                            percent = Math.Max(0, Math.Min(100, Convert.ToInt32(val)));
                            return true;
                        }
                    }
                    finally
                    {
                        try { if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                try { if (svc != null && Marshal.IsComObject(svc)) Marshal.ReleaseComObject(svc); } catch { }
            }
            return false;
        }

        private static bool TryWriteWmi(int percent)
        {
            object svc = null;
            try
            {
                svc = ConnectWmiNamespace();
                if (svc == null) return false;
                object items = svc.GetType().InvokeMember("InstancesOf", BindingFlags.InvokeMethod, null, svc,
                    new object[] { "WmiMonitorBrightnessMethods" });
                System.Collections.IEnumerable enumerable = items as System.Collections.IEnumerable;
                if (enumerable == null) return false;
                foreach (object item in enumerable)
                {
                    try
                    {
                        item.GetType().InvokeMember("WmiSetBrightness", BindingFlags.InvokeMethod, null, item,
                            new object[] { (uint)1, (byte)percent });
                        return true;
                    }
                    finally
                    {
                        try { if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                try { if (svc != null && Marshal.IsComObject(svc)) Marshal.ReleaseComObject(svc); } catch { }
            }
            return false;
        }
    }

    /// <summary>
    /// Thread-safe, coalescing async controller for hardware monitor brightness.
    /// Spawns a worker only while writes are queued; exits cleanly when idle (0.0% idle CPU).
    /// </summary>
    internal sealed class MonitorBacklightController : IDisposable
    {
        private readonly IBacklightBackend backend;
        private readonly object gate = new object();
        private int? pendingPercent;
        private int? pendingContrast;
        private bool workerRunning;
        private bool disposed;
        private int? lastKnownPercent;
        private int? lastKnownContrast;
        private string lastKnownSource = "";

        internal MonitorBacklightController() : this(new Win32BacklightBackend()) { }

        internal MonitorBacklightController(IBacklightBackend customBackend)
        {
            backend = customBackend ?? new Win32BacklightBackend();
        }

        internal bool TryReadCurrent(out int percent, out string source)
        {
            percent = 0;
            source = "";
            if (disposed) return false;
            int val;
            string src;
            if (backend.TryRead(out val, out src))
            {
                int clamped = Math.Max(0, Math.Min(100, val));
                lock (gate)
                {
                    lastKnownPercent = clamped;
                    lastKnownSource = src ?? "";
                }
                percent = clamped;
                source = src ?? "";
                return true;
            }
            return false;
        }

        internal bool TryReadCurrentContrast(out int percent)
        {
            percent = 0;
            if (disposed) return false;
            int val;
            if (backend.TryReadContrast(out val))
            {
                int clamped = Math.Max(0, Math.Min(100, val));
                lock (gate) { lastKnownContrast = clamped; }
                percent = clamped;
                return true;
            }
            return false;
        }

        internal void SetBrightnessAsync(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            lock (gate)
            {
                if (disposed) return;
                pendingPercent = clamped;
                lastKnownPercent = clamped;
                if (workerRunning) return;
                workerRunning = true;
            }
            ThreadPool.QueueUserWorkItem(delegate { DrainWrites(); });
        }

        internal void SetContrastAsync(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            lock (gate)
            {
                if (disposed) return;
                pendingContrast = clamped;
                lastKnownContrast = clamped;
                if (workerRunning) return;
                workerRunning = true;
            }
            ThreadPool.QueueUserWorkItem(delegate { DrainWrites(); });
        }

        internal int? LastKnownPercent
        {
            get { lock (gate) return lastKnownPercent; }
        }

        internal int? LastKnownContrast
        {
            get { lock (gate) return lastKnownContrast; }
        }

        internal string LastKnownSource
        {
            get { lock (gate) return lastKnownSource; }
        }

        private void DrainWrites()
        {
            while (true)
            {
                int? nextB = null;
                int? nextC = null;
                lock (gate)
                {
                    if (disposed || (!pendingPercent.HasValue && !pendingContrast.HasValue))
                    {
                        workerRunning = false;
                        return;
                    }
                    nextB = pendingPercent;
                    pendingPercent = null;
                    nextC = pendingContrast;
                    pendingContrast = null;
                }
                if (nextB.HasValue) { try { backend.TryWrite(nextB.Value); } catch { } }
                if (nextC.HasValue) { try { backend.TryWriteContrast(nextC.Value); } catch { } }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
                pendingPercent = null;
                pendingContrast = null;
            }
        }
    }
}
