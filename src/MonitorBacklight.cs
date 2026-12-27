using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace VisioNAT
{
    /// <summary>
    /// Snapshot of a single display's hardware backlight/contrast state.
    /// </summary>
    internal sealed class MonitorBacklightSnapshot
    {
        internal string DeviceName { get; set; }
        internal int? BrightnessPercent { get; set; }
        internal int? ContrastPercent { get; set; }
        internal string Source { get; set; }
    }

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
    /// Optional per-display extension implemented by Win32BacklightBackend and multi-monitor test doubles.
    /// </summary>
    internal interface IMultiMonitorBacklightBackend : IBacklightBackend
    {
        bool TryReadForDevice(string deviceName, out int percent, out string source);
        bool TryWriteForDevice(string deviceName, int percent);
        bool TryReadContrastForDevice(string deviceName, out int percent);
        bool TryWriteContrastForDevice(string deviceName, int percent);
    }

    /// <summary>
    /// Pure on-demand Win32 DDC/CI (dxva2.dll) + late-bound WMI laptop panel brightness backend.
    /// Enumerates all active HMONITORs to support multi-monitor &amp; projector setups without blocking UI.
    /// Zero extra assembly references, zero background polling, 0.0% idle CPU.
    /// Strict C# 5 compatible.
    /// </summary>
    internal sealed class Win32BacklightBackend : IMultiMonitorBacklightBackend
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        private const uint MONITOR_DEFAULTTOPRIMARY = 1;

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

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

        private readonly object cacheGate = new object();
        private readonly Dictionary<string, int> sourceKindByDevice = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private int GetSourceKind(string key)
        {
            lock (cacheGate)
            {
                int k;
                return sourceKindByDevice.TryGetValue(key ?? "", out k) ? k : 0;
            }
        }

        private void SetSourceKind(string key, int kind)
        {
            lock (cacheGate) { sourceKindByDevice[key ?? ""] = kind; }
        }

        private static IntPtr FindHMonitorForDevice(string deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName))
            {
                POINT origin = new POINT { X = 0, Y = 0 };
                return MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
            }
            IntPtr found = IntPtr.Zero;
            try
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr hMon, IntPtr hdcMon, ref RECT rc, IntPtr data)
                {
                    MONITORINFOEX info = new MONITORINFOEX();
                    info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                    if (GetMonitorInfo(hMon, ref info) &&
                        string.Equals(info.szDevice, deviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        found = hMon;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return found;
        }

        private static bool IsPrimaryDevice(string deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName)) return true;
            IntPtr hMon = FindHMonitorForDevice(deviceName);
            if (hMon == IntPtr.Zero) return false;
            try
            {
                MONITORINFOEX info = new MONITORINFOEX();
                info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                return GetMonitorInfo(hMon, ref info) && (info.dwFlags & 1u) != 0;
            }
            catch { return false; }
        }

        public bool TryRead(out int percent, out string source)
        {
            return TryReadForDevice(null, out percent, out source);
        }

        public bool TryWrite(int percent)
        {
            return TryWriteForDevice(null, percent);
        }

        public bool TryReadContrast(out int percent)
        {
            return TryReadContrastForDevice(null, out percent);
        }

        public bool TryWriteContrast(int percent)
        {
            return TryWriteContrastForDevice(null, percent);
        }

        public bool TryReadForDevice(string deviceName, out int percent, out string source)
        {
            percent = 0;
            source = "";
            string key = deviceName ?? "";
            int cached = GetSourceKind(key);
            if (cached != 2 && TryReadDdc(deviceName, out percent))
            {
                SetSourceKind(key, 1);
                source = "DDC/CI";
                return true;
            }
            if (cached != 1 && IsPrimaryDevice(deviceName) && TryReadWmi(out percent))
            {
                SetSourceKind(key, 2);
                source = "WMI";
                return true;
            }
            SetSourceKind(key, -1);
            return false;
        }

        public bool TryWriteForDevice(string deviceName, int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            string key = deviceName ?? "";
            int cached = GetSourceKind(key);
            if (cached == 1) return TryWriteDdc(deviceName, clamped);
            if (cached == 2) return TryWriteWmi(clamped);
            if (TryWriteDdc(deviceName, clamped)) { SetSourceKind(key, 1); return true; }
            if (IsPrimaryDevice(deviceName) && TryWriteWmi(clamped)) { SetSourceKind(key, 2); return true; }
            return false;
        }

        public bool TryReadContrastForDevice(string deviceName, out int percent)
        {
            percent = 0;
            int cached = GetSourceKind(deviceName ?? "");
            if (cached == 2 || cached == -1) return false;
            return TryReadDdcContrast(deviceName, out percent);
        }

        public bool TryWriteContrastForDevice(string deviceName, int percent)
        {
            int cached = GetSourceKind(deviceName ?? "");
            if (cached == 2 || cached == -1) return false;
            return TryWriteDdcContrast(deviceName, Math.Max(0, Math.Min(100, percent)));
        }

        private static bool TryReadDdcContrast(string deviceName, out int percent)
        {
            percent = 0;
            try
            {
                IntPtr hMon = FindHMonitorForDevice(deviceName);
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

        private static bool TryWriteDdcContrast(string deviceName, int percent)
        {
            try
            {
                IntPtr hMon = FindHMonitorForDevice(deviceName);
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

        private static bool TryReadDdc(string deviceName, out int percent)
        {
            percent = 0;
            try
            {
                IntPtr hMon = FindHMonitorForDevice(deviceName);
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

        private static bool TryWriteDdc(string deviceName, int percent)
        {
            try
            {
                IntPtr hMon = FindHMonitorForDevice(deviceName);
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
    /// Thread-safe, per-monitor coalescing async controller for hardware monitor brightness &amp; contrast.
    /// Spawns a ThreadPool worker only while writes/reads are queued; exits cleanly when idle (0.0% idle CPU).
    /// </summary>
    internal sealed class MonitorBacklightController : IDisposable
    {
        private readonly IBacklightBackend backend;
        private readonly object gate = new object();
        private readonly Dictionary<string, int> pendingBrightness = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> pendingContrast = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, MonitorBacklightSnapshot> cache = new Dictionary<string, MonitorBacklightSnapshot>(StringComparer.OrdinalIgnoreCase);
        private bool workerRunning;
        private bool disposed;
        private int readGeneration;
        private int? lastKnownPercent;
        private int? lastKnownContrast;
        private string lastKnownSource = "";

        internal MonitorBacklightController() : this(new Win32BacklightBackend()) { }

        internal MonitorBacklightController(IBacklightBackend customBackend)
        {
            backend = customBackend ?? new Win32BacklightBackend();
        }

        private static string NormalizeKey(string deviceName)
        {
            return string.IsNullOrWhiteSpace(deviceName) ? "" : deviceName.Trim();
        }

        internal MonitorBacklightSnapshot GetCachedSnapshot(string deviceName)
        {
            string key = NormalizeKey(deviceName);
            lock (gate)
            {
                MonitorBacklightSnapshot snap;
                if (cache.TryGetValue(key, out snap))
                    return new MonitorBacklightSnapshot
                    {
                        DeviceName = snap.DeviceName,
                        BrightnessPercent = snap.BrightnessPercent,
                        ContrastPercent = snap.ContrastPercent,
                        Source = snap.Source
                    };
                return null;
            }
        }

        internal int ReadMonitorAsync(string deviceName, Action<int, MonitorBacklightSnapshot> completed)
        {
            string key = NormalizeKey(deviceName);
            int token;
            lock (gate)
            {
                if (disposed) return -1;
                token = ++readGeneration;
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                int bPct;
                string src;
                bool gotB;
                int cPct;
                bool gotC = false;
                var multi = backend as IMultiMonitorBacklightBackend;
                if (multi != null && key.Length > 0)
                {
                    gotB = multi.TryReadForDevice(key, out bPct, out src);
                    if (gotB && src == "DDC/CI")
                        gotC = multi.TryReadContrastForDevice(key, out cPct);
                    else cPct = 0;
                }
                else
                {
                    gotB = backend.TryRead(out bPct, out src);
                    if (gotB && src == "DDC/CI")
                        gotC = backend.TryReadContrast(out cPct);
                    else cPct = 0;
                }

                var snap = new MonitorBacklightSnapshot
                {
                    DeviceName = key,
                    BrightnessPercent = gotB ? (int?)Math.Max(0, Math.Min(100, bPct)) : null,
                    ContrastPercent = gotC ? (int?)Math.Max(0, Math.Min(100, cPct)) : null,
                    Source = gotB ? (src ?? "") : ""
                };
                lock (gate)
                {
                    cache[key] = snap;
                    if (gotB)
                    {
                        lastKnownPercent = snap.BrightnessPercent;
                        lastKnownSource = snap.Source;
                    }
                    if (gotC) lastKnownContrast = snap.ContrastPercent;
                    if (disposed || token != readGeneration) return;
                }
                if (completed != null) completed(token, snap);
            });
            return token;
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
            SetBrightnessAsync(null, percent);
        }

        internal void SetBrightnessAsync(string deviceName, int percent)
        {
            string key = NormalizeKey(deviceName);
            int clamped = Math.Max(0, Math.Min(100, percent));
            lock (gate)
            {
                if (disposed) return;
                pendingBrightness[key] = clamped;
                lastKnownPercent = clamped;
                MonitorBacklightSnapshot snap;
                if (!cache.TryGetValue(key, out snap))
                {
                    snap = new MonitorBacklightSnapshot { DeviceName = key, Source = lastKnownSource };
                    cache[key] = snap;
                }
                snap.BrightnessPercent = clamped;
                if (workerRunning) return;
                workerRunning = true;
            }
            ThreadPool.QueueUserWorkItem(delegate { DrainWrites(); });
        }

        internal void SetContrastAsync(int percent)
        {
            SetContrastAsync(null, percent);
        }

        internal void SetContrastAsync(string deviceName, int percent)
        {
            string key = NormalizeKey(deviceName);
            int clamped = Math.Max(0, Math.Min(100, percent));
            lock (gate)
            {
                if (disposed) return;
                pendingContrast[key] = clamped;
                lastKnownContrast = clamped;
                MonitorBacklightSnapshot snap;
                if (!cache.TryGetValue(key, out snap))
                {
                    snap = new MonitorBacklightSnapshot { DeviceName = key, Source = "DDC/CI" };
                    cache[key] = snap;
                }
                snap.ContrastPercent = clamped;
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
                List<KeyValuePair<string, int>> batchB = null;
                List<KeyValuePair<string, int>> batchC = null;
                lock (gate)
                {
                    if (disposed || (pendingBrightness.Count == 0 && pendingContrast.Count == 0))
                    {
                        workerRunning = false;
                        return;
                    }
                    if (pendingBrightness.Count > 0)
                    {
                        batchB = new List<KeyValuePair<string, int>>(pendingBrightness);
                        pendingBrightness.Clear();
                    }
                    if (pendingContrast.Count > 0)
                    {
                        batchC = new List<KeyValuePair<string, int>>(pendingContrast);
                        pendingContrast.Clear();
                    }
                }
                var multi = backend as IMultiMonitorBacklightBackend;
                if (batchB != null)
                {
                    foreach (var kv in batchB)
                    {
                        try
                        {
                            if (multi != null && kv.Key.Length > 0) multi.TryWriteForDevice(kv.Key, kv.Value);
                            else backend.TryWrite(kv.Value);
                        }
                        catch { }
                    }
                }
                if (batchC != null)
                {
                    foreach (var kv in batchC)
                    {
                        try
                        {
                            if (multi != null && kv.Key.Length > 0) multi.TryWriteContrastForDevice(kv.Key, kv.Value);
                            else backend.TryWriteContrast(kv.Value);
                        }
                        catch { }
                    }
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
                pendingBrightness.Clear();
                pendingContrast.Clear();
            }
        }
    }
}
