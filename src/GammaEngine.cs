using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    public enum DisplayApplyStatus
    {
        Uninitialized,
        Applied,
        Restored,
        Rejected,
        Unsupported,
        Unverified,
        HdrBypassed
    }

    public enum DisplayHdrStatus
    {
        Sdr = 0,
        HdrOrAdvancedColor = 1,
        Unknown = 2
    }

    public class DisplayState
    {
        public string DeviceName { get; set; }
        public string FriendlyName { get; set; }
        public string HardwareId { get; set; }
        public string BaselineOwnerHardwareId { get; set; }
        public bool HasReliableHardwareId { get; set; }
        public bool IsPrimary { get; set; }
        public bool HasBaseline { get; set; }
        public GammaEngine.RAMP BaselineRamp;
        public GammaEngine.RAMP LastRequestedRamp;
        public GammaEngine.RAMP LastObservedRamp;
        public bool HasLastObserved { get; set; }
        // Separate ownership evidence from diagnostics. An unverified readback
        // is not permission to overwrite a potentially foreign calibration.
        internal GammaEngine.RAMP? LastOwnedObserved;
        internal GammaEngine.RAMP? PendingCustomAttempt;
        internal double LastWriteMilliseconds = 100;
        internal DateTime? LastNativeAttemptUtc;
        // Historical verified non-restore readback; not overwritten by desktop restore.
        internal DisplayDiagnosticSample LastBoostSample;
        public bool IsModifiedByUs { get; set; }
        public DisplayHdrStatus HdrStatus { get; set; }
        public bool IsHdrActive { get { return HdrStatus == DisplayHdrStatus.HdrOrAdvancedColor; } }
        public DisplayApplyStatus LastStatus { get; set; }
        public string LastStatusMessage { get; set; }

        public DisplayState(string deviceName, string hardwareId = "")
        {
            this.DeviceName = deviceName ?? "";
            this.FriendlyName = deviceName ?? "";
            this.HardwareId = hardwareId ?? "";
            this.BaselineOwnerHardwareId = "";
            this.HasReliableHardwareId = false;
            this.IsPrimary = false;
            this.HasBaseline = false;
            this.IsModifiedByUs = false;
            this.HdrStatus = DisplayHdrStatus.Unknown;
            this.LastStatus = DisplayApplyStatus.Uninitialized;
            this.LastStatusMessage = "Ready";
        }
    }

    public class ApplyResult
    {
        public bool Success { get; set; }
        public bool Partial { get; set; }
        public string SummaryMessage { get; set; }
        public Dictionary<string, DisplayApplyStatus> PerDisplayStatus { get; private set; }

        public ApplyResult(bool success, string summary)
        {
            this.Success = success;
            this.SummaryMessage = summary ?? "";
            this.PerDisplayStatus = new Dictionary<string, DisplayApplyStatus>(StringComparer.OrdinalIgnoreCase);
        }

        public static implicit operator bool(ApplyResult res)
        {
            return res != null && res.Success;
        }
    }

    public class DisplayDeviceInfo
    {
        public string DeviceName { get; set; }
        public bool IsPrimary { get; set; }
        public string HardwareId { get; set; }

        public DisplayDeviceInfo(string name, bool isPrimary, string hardwareId = "")
        {
            DeviceName = name;
            IsPrimary = isPrimary;
            HardwareId = hardwareId ?? "";
        }
    }

    internal sealed class DisplayEndpointInfo
    {
        internal string DeviceName { get; set; }
        internal string FriendlyName { get; set; }
        internal bool IsPrimary { get; set; }
        internal bool IsHdr { get; set; }
        internal bool HdrSupported { get; set; }

        internal string FormatLabel(bool includeDeviceName)
        {
            string baseName = string.IsNullOrWhiteSpace(FriendlyName) ? DeviceName : FriendlyName;
            string label = includeDeviceName && !string.Equals(baseName, DeviceName, StringComparison.OrdinalIgnoreCase)
                ? baseName + " (" + DeviceName + ")"
                : baseName;
            if (IsPrimary) label += " *";
            return label;
        }
    }

    /// <summary>
    /// Hardware display backend interface for GDI gamma ramp and CCD topology operations.
    /// Default implementation uses Win32 gdi32.dll / user32.dll.
    /// Pluggable interface enables deterministic unit testing without requiring physical displays.
    /// </summary>
    public interface IDisplayBackend
    {
        List<DisplayDeviceInfo> EnumerateDisplays();
        IntPtr CreateDisplayDC(string deviceName);
        void DeleteDisplayDC(IntPtr hdc);
        bool GetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp);
        bool SetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp);
        int QueryDisplayConfigHdr(string gdiDeviceName, out bool isHdr);
    }

    public class Win32DisplayBackend : IDisplayBackend
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        private const uint EDD_GET_DEVICE_INTERFACE_NAME = 0x00000001;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        public List<DisplayDeviceInfo> EnumerateDisplays()
        {
            var list = new List<DisplayDeviceInfo>();
            foreach (Screen s in Screen.AllScreens)
            {
                string hwId = "";
                try
                {
                    DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
                    dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                    // Request per-monitor registered device interface name (GUID_DEVINTERFACE_MONITOR).
                    // Do NOT fall back to generic EnumDisplayDevices(..., 0) DeviceID because it is
                    // NOT guaranteed to be a globally unique physical monitor interface identifier!
                    if (EnumDisplayDevices(s.DeviceName, 0, ref dd, EDD_GET_DEVICE_INTERFACE_NAME))
                    {
                        hwId = dd.DeviceID ?? "";
                    }
                }
                catch { }

                list.Add(new DisplayDeviceInfo(s.DeviceName, s.Primary, hwId));
            }
            return list;
        }

        [DllImport("gdi32.dll", EntryPoint = "SetDeviceGammaRamp", SetLastError = true)]
        private static extern bool NativeSetDeviceGammaRamp(IntPtr hDC, ref GammaEngine.RAMP lpRamp);

        [DllImport("gdi32.dll", EntryPoint = "GetDeviceGammaRamp", SetLastError = true)]
        private static extern bool NativeGetDeviceGammaRamp(IntPtr hDC, ref GammaEngine.RAMP lpRamp);

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CreateDC(string lpszDriver, string lpszDevice, string lpszOutput, IntPtr lpInitData);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] GammaEngine.DISPLAYCONFIG_PATH_INFO[] pathInfoArray, ref uint numModeInfoArrayElements, [Out] GammaEngine.DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref GammaEngine.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO requestPacket);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref GammaEngine.DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref GammaEngine.DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigSetDeviceInfo(ref GammaEngine.DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE requestPacket);

        public IntPtr CreateDisplayDC(string deviceName)
        {
            return CreateDC(null, deviceName, null, IntPtr.Zero);
        }

        public void DeleteDisplayDC(IntPtr hdc)
        {
            if (hdc != IntPtr.Zero) DeleteDC(hdc);
        }

        public bool GetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
        {
            return NativeGetDeviceGammaRamp(hdc, ref ramp);
        }

        public bool SetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
        {
            return NativeSetDeviceGammaRamp(hdc, ref ramp);
        }

        public int QueryDisplayConfigHdr(string gdiDeviceName, out bool isHdr)
        {
            isHdr = false;
            try
            {
                uint pathCount, modeCount;
                if (GetDisplayConfigBufferSizes(2 /* QDC_ONLY_ACTIVE_PATHS */, out pathCount, out modeCount) != 0 || pathCount == 0)
                {
                    return -1;
                }

                var paths = new GammaEngine.DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new GammaEngine.DISPLAYCONFIG_MODE_INFO[modeCount];

                if (QueryDisplayConfig(2, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
                {
                    return -1;
                }

                var sourceNames = new List<string>();
                var targetColors = new List<bool?>();
                for (int i = 0; i < pathCount; i++)
                {
                    var srcNameReq = new GammaEngine.DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                    srcNameReq.header.type = 1; // DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME
                    srcNameReq.header.size = (uint)Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                    srcNameReq.header.adapterId = paths[i].sourceInfo.adapterId;
                    srcNameReq.header.id = paths[i].sourceInfo.id;

                    // If even one source could not be resolved, it could be a
                    // clone of the requested source. Fail closed rather than guess.
                    if (DisplayConfigGetDeviceInfo(ref srcNameReq) != 0 ||
                        string.IsNullOrWhiteSpace(srcNameReq.viewGdiDeviceName)) return -1;
                    sourceNames.Add(srcNameReq.viewGdiDeviceName);
                    bool? color = null;
                    if (string.Equals(srcNameReq.viewGdiDeviceName, gdiDeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        var advReq = new GammaEngine.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
                        advReq.header.type = 9;
                        advReq.header.size = (uint)Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
                        advReq.header.adapterId = paths[i].targetInfo.adapterId;
                        advReq.header.id = paths[i].targetInfo.id;
                        if (DisplayConfigGetDeviceInfo(ref advReq) == 0)
                            color = (advReq.value & 0x2) != 0;
                    }
                    targetColors.Add(color);
                }
                return ClassifySingleTarget(gdiDeviceName, sourceNames, targetColors, out isHdr);
            }
            catch
            {
                return -1;
            }
        }
        // Pure classifier used by the actual CCD loop and fake tests.
        internal static int ClassifySingleTarget(string device, IList<string> sources, IList<bool?> colors, out bool isHdr)
        {
            isHdr = false;
            if (string.IsNullOrWhiteSpace(device) || sources == null || colors == null || sources.Count != colors.Count) return -1;
            int matches = 0; bool? found = null;
            for (int i = 0; i < sources.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(sources[i])) return -1;
                if (!string.Equals(sources[i], device, StringComparison.OrdinalIgnoreCase)) continue;
                matches++;
                found = colors[i];
            }
            if (matches == 0) return 1;
            // GDI writes cannot target one physical panel of a cloned source.
            if (matches != 1 || !found.HasValue) return -1;
            isHdr = found.Value;
            return 0;
        }
    }

    /// <summary>
    /// Hardware GDI Gamma Ramp Controller with Per-Display Calibration Preservation and HDR Detection.
    /// Operates directly through the Windows Display Driver (GDI SetDeviceGammaRamp/GetDeviceGammaRamp).
    /// Safe architecture: isolates non-target monitors, preserves ICC profiles, verifies readback,
    /// and restores original hardware calibration on exit, focus loss, or master toggle.
    /// </summary>
    public static class GammaEngine
    {
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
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

        public static string GetMonitorDeviceFromWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return null;
            try
            {
                IntPtr hMon = MonitorFromWindow(hWnd, MONITOR_DEFAULTTONEAREST);
                if (hMon != IntPtr.Zero)
                {
                    MONITORINFOEX info = new MONITORINFOEX();
                    info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                    if (GetMonitorInfo(hMon, ref info))
                    {
                        return info.szDevice;
                    }
                }
            }
            catch { }
            return null;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct RAMP
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Red;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Green;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] Blue;
        }

        #region Win32 DisplayConfig Structs (Public for Direct Production ABI Verification)
        [StructLayout(LayoutKind.Sequential)]
        public struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public uint refreshRateNum;
            public uint refreshRateDen;
            public uint scanLineOrdering;
            public bool targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        // Native DISPLAYCONFIG_MODE_INFO is 16 bytes header + 48 bytes union = 64 bytes total
        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] details;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public int type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value; // bit 1: advancedColorEnabled
            public int colorEncoding;
            public int bitsPerColorChannel;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string monitorDevicePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value; // bit 0: enableAdvancedColor
        }
        #endregion

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO requestPacket);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigSetDeviceInfo(ref DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE requestPacket);

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] DISPLAYCONFIG_PATH_INFO[] pathInfoArray, ref uint numModeInfoArrayElements, [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);

        internal static List<DisplayEndpointInfo> GetActiveDisplaysInfo()
        {
            var result = new List<DisplayEndpointInfo>();
            var byDevice = new Dictionary<string, DisplayEndpointInfo>(StringComparer.OrdinalIgnoreCase);
            try
            {
                Screen[] all = Screen.AllScreens;
                if (all != null)
                {
                    foreach (Screen sc in all)
                    {
                        if (sc == null || string.IsNullOrWhiteSpace(sc.DeviceName)) continue;
                        var ep = new DisplayEndpointInfo
                        {
                            DeviceName = sc.DeviceName,
                            FriendlyName = sc.DeviceName,
                            IsPrimary = sc.Primary,
                            IsHdr = false,
                            HdrSupported = false
                        };
                        result.Add(ep);
                        byDevice[ep.DeviceName] = ep;
                    }
                }
            }
            catch { }

            try
            {
                uint pathCount, modeCount;
                if (GetDisplayConfigBufferSizes(2 /* QDC_ONLY_ACTIVE_PATHS */, out pathCount, out modeCount) == 0 && pathCount > 0)
                {
                    var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                    var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                    if (QueryDisplayConfig(2, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) == 0)
                    {
                        for (int i = 0; i < pathCount; i++)
                        {
                            var srcReq = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                            srcReq.header.type = 1; // GET_SOURCE_NAME
                            srcReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                            srcReq.header.adapterId = paths[i].sourceInfo.adapterId;
                            srcReq.header.id = paths[i].sourceInfo.id;
                            if (DisplayConfigGetDeviceInfo(ref srcReq) != 0 || string.IsNullOrWhiteSpace(srcReq.viewGdiDeviceName))
                                continue;

                            DisplayEndpointInfo ep;
                            if (!byDevice.TryGetValue(srcReq.viewGdiDeviceName, out ep))
                                continue;

                            var tgtReq = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
                            tgtReq.header.type = 2; // GET_TARGET_NAME
                            tgtReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
                            tgtReq.header.adapterId = paths[i].targetInfo.adapterId;
                            tgtReq.header.id = paths[i].targetInfo.id;
                            if (DisplayConfigGetDeviceInfo(ref tgtReq) == 0 && !string.IsNullOrWhiteSpace(tgtReq.monitorFriendlyDeviceName))
                                ep.FriendlyName = tgtReq.monitorFriendlyDeviceName.Trim();

                            var advReq = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
                            advReq.header.type = 9; // GET_ADVANCED_COLOR_INFO
                            advReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
                            advReq.header.adapterId = paths[i].targetInfo.adapterId;
                            advReq.header.id = paths[i].targetInfo.id;
                            if (DisplayConfigGetDeviceInfo(ref advReq) == 0)
                            {
                                ep.HdrSupported = (advReq.value & 0x1) != 0;
                                ep.IsHdr = (advReq.value & 0x2) != 0;
                            }
                        }
                    }
                }
            }
            catch { }

            result.Sort(delegate(DisplayEndpointInfo a, DisplayEndpointInfo b)
            {
                if (a.IsPrimary != b.IsPrimary) return a.IsPrimary ? -1 : 1;
                return string.Compare(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        internal static bool TrySetDisplayHdr(string gdiDeviceName, bool enable, out string detail)
        {
            detail = "";
            if (string.IsNullOrWhiteSpace(gdiDeviceName))
            {
                detail = "Display device not specified";
                return false;
            }
            try
            {
                uint pathCount, modeCount;
                if (GetDisplayConfigBufferSizes(2 /* QDC_ONLY_ACTIVE_PATHS */, out pathCount, out modeCount) != 0 || pathCount == 0)
                {
                    detail = "DisplayConfig unavailable";
                    return false;
                }
                var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                if (QueryDisplayConfig(2, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
                {
                    detail = "QueryDisplayConfig failed";
                    return false;
                }

                int matchIndex = -1;
                int matches = 0;
                for (int i = 0; i < pathCount; i++)
                {
                    var srcReq = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                    srcReq.header.type = 1;
                    srcReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                    srcReq.header.adapterId = paths[i].sourceInfo.adapterId;
                    srcReq.header.id = paths[i].sourceInfo.id;
                    if (DisplayConfigGetDeviceInfo(ref srcReq) != 0 || string.IsNullOrWhiteSpace(srcReq.viewGdiDeviceName))
                    {
                        detail = "Unable to resolve display path";
                        return false;
                    }
                    if (string.Equals(srcReq.viewGdiDeviceName, gdiDeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        matchIndex = i;
                        matches++;
                    }
                }
                if (matches != 1 || matchIndex < 0)
                {
                    detail = matches == 0 ? "Display not found" : "Cloned display path is ambiguous";
                    return false;
                }

                var advReq = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
                advReq.header.type = 9;
                advReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
                advReq.header.adapterId = paths[matchIndex].targetInfo.adapterId;
                advReq.header.id = paths[matchIndex].targetInfo.id;
                if (DisplayConfigGetDeviceInfo(ref advReq) != 0 || (advReq.value & 0x1) == 0)
                {
                    detail = "Display does not support HDR";
                    return false;
                }

                var setReq = new DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE();
                setReq.header.type = 10; // DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE
                setReq.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE));
                setReq.header.adapterId = paths[matchIndex].targetInfo.adapterId;
                setReq.header.id = paths[matchIndex].targetInfo.id;
                setReq.value = enable ? 1u : 0u;
                int err = DisplayConfigSetDeviceInfo(ref setReq);
                if (err != 0)
                {
                    detail = "DisplayConfigSetDeviceInfo error " + err;
                    return false;
                }
                lock (syncLock)
                {
                    if (isInitialized) RefreshDisplays();
                }
                return true;
            }
            catch (Exception ex)
            {
                detail = ex.Message;
                return false;
            }
        }

        private static readonly object syncLock = new object();
        private static bool isInitialized = false;
        private static readonly Dictionary<string, DisplayState> displayStates = new Dictionary<string, DisplayState>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, DisplayState> disconnectedStates = new Dictionary<string, DisplayState>(StringComparer.OrdinalIgnoreCase);
        private static IDisplayBackend backend = new Win32DisplayBackend();
        internal static CrashRecoveryJournal RecoveryJournal; // enabled only by the real application entry point

        public const int MAX_VERIFIED_LUT_DELTA = 4096;

        public static void SetBackend(IDisplayBackend newBackend)
        {
            lock (syncLock)
            {
                backend = newBackend ?? new Win32DisplayBackend();
            }
        }

        public static IDisplayBackend GetBackend()
        {
            return backend;
        }

        public static bool IsHdrActive { get; private set; }
        public static int MonitorsCount { get { return Screen.AllScreens.Length; } }

        public static void Initialize()
        {
            lock (syncLock)
            {
                if (isInitialized) return;

                RefreshDisplays();
                isInitialized = true;
                Program.Log(string.Format("GammaEngine initialized. Found {0} screen(s). HDR Global = {1}", displayStates.Count, IsHdrActive));
            }
        }

        public static void RefreshDisplays()
        {
            lock (syncLock)
            {
                // 1. Enumerate all connected displays via backend and ensure DisplayState exists
                var screens = backend.EnumerateDisplays();
                if (screens == null || screens.Count == 0)
                {
                    screens = new List<DisplayDeviceInfo> { new DisplayDeviceInfo(@"\\.\DISPLAY1", true, "DEFAULT_DISPLAY1") };
                }

                // Preserve disconnected displays in disconnectedStates so baseline and dirty flag are NEVER lost!
                // Count HardwareId occurrences to detect duplicates/ambiguous identifiers.
                // DEFAULT_DISPLAY1, whitespace, and empty strings are never considered reliable unique identifiers!
                var idOccurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var s in screens)
                {
                    string hid = (s.HardwareId ?? "").Trim();
                    if (!string.IsNullOrEmpty(hid) && !string.Equals(hid, "DEFAULT_DISPLAY1", StringComparison.OrdinalIgnoreCase))
                    {
                        int occ;
                        idOccurrences.TryGetValue(hid, out occ);
                        idOccurrences[hid] = occ + 1;
                    }
                }

                // Resolve the whole topology before binding any owner to a GDI name.
                // This also handles renumbering/swaps and a reconnect initially reported without an ID.
                var connectedByName = new Dictionary<string, DisplayDeviceInfo>(StringComparer.OrdinalIgnoreCase);
                var reliableNameById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var screen in screens)
                {
                    connectedByName[screen.DeviceName] = screen;
                    string id = (screen.HardwareId ?? "").Trim();
                    int count;
                    if (idOccurrences.TryGetValue(id, out count) && count == 1)
                        reliableNameById[id] = screen.DeviceName;
                }

                var toDisconnect = new List<string>();
                foreach (var kvp in displayStates)
                {
                    var state = kvp.Value;
                    string owner = state.BaselineOwnerHardwareId;
                    DisplayDeviceInfo screen;
                    bool detach = !connectedByName.TryGetValue(kvp.Key, out screen);
                    if (!detach)
                    {
                        string id = (screen.HardwareId ?? "").Trim();
                        string ownerName;
                        string currentName;
                        bool currentReliable = reliableNameById.TryGetValue(id, out currentName);
                        // A verified owner moved elsewhere, or a different verified owner occupies this name.
                        detach = !string.IsNullOrEmpty(owner) &&
                            ((reliableNameById.TryGetValue(owner, out ownerName) &&
                              !string.Equals(ownerName, kvp.Key, StringComparison.OrdinalIgnoreCase)) ||
                             (currentReliable && !string.Equals(id, owner, StringComparison.OrdinalIgnoreCase)));
                    }
                    if (detach) toDisconnect.Add(kvp.Key);
                }
                foreach (var key in toDisconnect)
                {
                    var state = displayStates[key];
                    displayStates.Remove(key);
                    if (state.IsModifiedByUs && !string.IsNullOrEmpty(state.BaselineOwnerHardwareId))
                        disconnectedStates[state.BaselineOwnerHardwareId] = state;
                }

                foreach (var screen in screens)
                {
                    string dev = screen.DeviceName;
                    string hwId = (screen.HardwareId ?? "").Trim();
                    string reliableName;
                    bool isReliableUniqueId = reliableNameById.TryGetValue(hwId, out reliableName);
                    DisplayState state;
                    // A pending dirty owner takes precedence over a clean placeholder at this GDI name.
                    if (isReliableUniqueId && disconnectedStates.TryGetValue(hwId, out state))
                    {
                        disconnectedStates.Remove(hwId);
                        displayStates[dev] = state;
                    }
                    else if (!displayStates.TryGetValue(dev, out state))
                    {
                        state = new DisplayState(dev, isReliableUniqueId ? hwId : "");
                        displayStates[dev] = state;
                    }
                    state.DeviceName = dev;
                    state.IsPrimary = screen.IsPrimary;
                    state.HasReliableHardwareId = isReliableUniqueId;
                    state.HardwareId = isReliableUniqueId ? hwId : "";
                    if (isReliableUniqueId && string.IsNullOrEmpty(state.BaselineOwnerHardwareId))
                        state.BaselineOwnerHardwareId = hwId;

                    // If display is not currently modified by us, AND has reliable HardwareId, refresh its baseline calibration
                    // (captures user ICC / OS calibration changes while VisioNAT was idle)
                    if (!state.IsModifiedByUs && state.HasReliableHardwareId)
                    {
                        CaptureDisplayBaseline(state);
                    }
                }

                // 2. Query Win32 CCD topology and update HDR state for each display
                UpdateHdrStatusForAllDisplays();
            }
        }

        private static void UpdateHdrStatusForAllDisplays()
        {
            bool anyHdr = false;
            foreach (DisplayState state in displayStates.Values)
            {
                bool isHdr;
                int ret = backend.QueryDisplayConfigHdr(state.DeviceName, out isHdr);
                if (ret == 0)
                {
                    state.HdrStatus = isHdr ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
                    if (isHdr) anyHdr = true;
                }
                else
                {
                    // If CCD query failed or display mapping ambiguous: conservative Unknown
                    state.HdrStatus = DisplayHdrStatus.Unknown;
                }
            }
            IsHdrActive = anyHdr;
        }

        internal static bool HasAnyModifiedDisplay()
        {
            lock (syncLock)
            {
                foreach (var state in displayStates.Values)
                    if (state != null && state.IsModifiedByUs) return true;
                if (RecoveryJournal != null && RecoveryJournal.HasPendingRecords()) return true;
                return false;
            }
        }

        /// <summary>
        /// Safely reconciles ownership after OS sleep/wake or session unlock (Win+L).
        /// If Windows DWM silently reset a modified display back to its saved BaselineRamp
        /// or neutral linear 1.0, clears stale IsModifiedByUs so ReconcileHardware can re-apply.
        /// Never overwrites an unknown non-baseline/non-identity foreign calibration.
        /// </summary>
        internal static int OnOsPowerOrSessionResume()
        {
            int cleared = 0;
            lock (syncLock)
            {
                RefreshDisplays();
                RAMP linear = LutMath.BuildLinearRamp();
                foreach (var state in displayStates.Values)
                {
                    if (state == null || !state.IsModifiedByUs || state.IsHdrActive) continue;
                    IntPtr hdc = backend.CreateDisplayDC(state.DeviceName);
                    if (hdc == IntPtr.Zero) continue;
                    try
                    {
                        RAMP current = LutMath.CreateEmptyRamp();
                        if (!backend.GetDeviceGammaRamp(hdc, ref current)) continue;
                        bool matchesBaseline = state.HasBaseline && RampsEqual(current, state.BaselineRamp);
                        bool matchesLinear = RampsEqual(current, linear);
                        if (matchesBaseline || matchesLinear)
                        {
                            if (RecoveryJournal != null) RecoveryJournal.Finish(state);
                            state.IsModifiedByUs = false;
                            state.LastOwnedObserved = null;
                            state.PendingCustomAttempt = null;
                            state.LastStatus = DisplayApplyStatus.Restored;
                            state.LastStatusMessage = "OS reset ramp after sleep/unlock; ready to re-apply";
                            cleared++;
                        }
                    }
                    finally
                    {
                        backend.DeleteDisplayDC(hdc);
                    }
                }
            }
            if (cleared > 0)
                Program.Log("OS power/session resume cleared " + cleared + " DWM-reset display(s).");
            return cleared;
        }

        private static bool RampsEqual(RAMP a, RAMP b)
        {
            if (a.Red == null || b.Red == null || a.Green == null || b.Green == null || a.Blue == null || b.Blue == null) return false;
            if (a.Red.Length != 256 || b.Red.Length != 256 || a.Green.Length != 256 || b.Green.Length != 256 || a.Blue.Length != 256 || b.Blue.Length != 256) return false;
            for (int i = 0; i < 256; i++)
                if (a.Red[i] != b.Red[i] || a.Green[i] != b.Green[i] || a.Blue[i] != b.Blue[i]) return false;
            return true;
        }

        private static bool CaptureDisplayBaseline(DisplayState state)
        {
            // Never capture our own modified LUT as baseline!
            if (state.IsModifiedByUs)
            {
                Program.Log(string.Format("Safety: Refusing to capture baseline for {0} because IsModifiedByUs is TRUE.", state.DeviceName));
                return false;
            }

            // Never capture baseline if monitor lacks reliable hardware ID!
            if (!state.HasReliableHardwareId)
            {
                Program.Log(string.Format("Safety: Refusing to capture baseline for {0} because HardwareId is unreliable.", state.DeviceName));
                return false;
            }

            if (!VerifyWriteIdentity(state, false)) return false;
            IntPtr hdc = backend.CreateDisplayDC(state.DeviceName);
            if (hdc == IntPtr.Zero)
            {
                Program.Log(string.Format("Warning: Could not create DC for {0} to capture baseline.", state.DeviceName));
                return false;
            }

            try
            {
                RAMP baseline = LutMath.CreateEmptyRamp();
                if (backend.GetDeviceGammaRamp(hdc, ref baseline) && VerifyWriteIdentity(state, false))
                {
                    bool unchanged = state.HasBaseline &&
                        string.Equals(state.BaselineOwnerHardwareId, state.HardwareId, StringComparison.OrdinalIgnoreCase) &&
                        RampsEqual(state.BaselineRamp, baseline);
                    state.BaselineRamp = baseline;
                    state.LastOwnedObserved = null;
                    state.PendingCustomAttempt = null;
                    state.HasBaseline = true;
                    state.BaselineOwnerHardwareId = state.HardwareId;
                    if (!unchanged)
                        Program.Log(string.Format("Baseline hardware LUT successfully captured for display: {0} (Owner: {1})", state.DeviceName, state.BaselineOwnerHardwareId));
                    return true;
                }
                else
                {
                    Program.Log(string.Format("GetDeviceGammaRamp failed for {0}", state.DeviceName));
                    return false;
                }
            }
            finally
            {
                backend.DeleteDisplayDC(hdc);
            }
        }

        public static void CheckHdrStatus()
        {
            lock (syncLock)
            {
                UpdateHdrStatusForAllDisplays();
            }
        }

        public static bool IsDisplayHdr(string deviceName)
        {
            if (string.IsNullOrEmpty(deviceName)) return IsHdrActive;
            DisplayState st;
            if (displayStates.TryGetValue(deviceName, out st))
            {
                return st.IsHdrActive;
            }
            return IsHdrActive;
        }

        public static DisplayHdrStatus GetDisplayHdrStatus(string deviceName)
        {
            if (string.IsNullOrEmpty(deviceName))
            {
                return IsHdrActive ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
            }
            DisplayState st;
            if (displayStates.TryGetValue(deviceName, out st))
            {
                return st.HdrStatus;
            }
            return DisplayHdrStatus.Unknown;
        }

        public static DisplayState GetDisplayState(string deviceName)
        {
            lock (syncLock)
            {
                if (string.IsNullOrEmpty(deviceName))
                {
                    foreach (var s in displayStates.Values)
                    {
                        if (s.IsPrimary) return s;
                    }
                    if (displayStates.Count > 0)
                    {
                        var enumerator = displayStates.Values.GetEnumerator();
                        if (enumerator.MoveNext()) return enumerator.Current;
                    }
                    return null;
                }

                DisplayState st;
                if (displayStates.TryGetValue(deviceName, out st))
                {
                    return st;
                }
                return null;
            }
        }

        public static Dictionary<string, DisplayState> GetAllDisplayStates()
        {
            lock (syncLock)
            {
                return new Dictionary<string, DisplayState>(displayStates, StringComparer.OrdinalIgnoreCase);
            }
        }

        // Non-mutating diagnostic sampler. Does not call RefreshDisplays (which captures
        // baselines), does not set statuses on DisplayState, and NEVER writes a LUT.
        // Call only on the existing hardware lane in production.
        internal static HardwareDiagnosticsResult ReadDiagnostics(Func<bool> canContinue)
        {
            lock (syncLock)
            {
                var result = new HardwareDiagnosticsResult();
                foreach (var previous in disconnectedStates.Values)
                    if (previous.IsModifiedByUs) result.DisconnectedDirty++;
                result.PendingDirty = result.DisconnectedDirty;
                foreach (var currentState in displayStates.Values)
                    if (currentState.IsModifiedByUs) result.PendingDirty++;
                var screens = backend.EnumerateDisplays();
                if (screens == null) return result;
                foreach (var screen in screens)
                {
                    if (canContinue != null && !canContinue()) { result.Partial = true; break; }
                    var sample = new DisplayDiagnosticSample(screen.DeviceName, (screen.HardwareId ?? "").Trim(), screen.IsPrimary);
                    result.Displays.Add(sample);
                    var clock = Stopwatch.StartNew();
                    try
                    {
                        if (!DiagnosticIdentityMatches(screen.DeviceName, sample.HardwareId))
                        { sample.ReadStatus = DiagnosticReadStatus.IdentityUnknown; continue; }
                        DisplayState state;
                        if (displayStates.TryGetValue(screen.DeviceName, out state) &&
                            string.Equals(state.BaselineOwnerHardwareId, sample.HardwareId, StringComparison.OrdinalIgnoreCase))
                        {
                            sample.Dirty = state.IsModifiedByUs;
                            sample.LastOperation = state.LastStatus;
                            if (state.LastBoostSample != null) sample.Historical = state.LastBoostSample.CloneHistorical();
                            sample.LastWriteAtUtc = state.LastNativeAttemptUtc;
                            if (sample.LastWriteAtUtc.HasValue) sample.LastWriteMilliseconds = state.LastWriteMilliseconds;
                            if (state.HasBaseline && HardwareDiagnosticsResult.ValidRamp(state.BaselineRamp))
                                sample.Baseline = LutMath.CloneRamp(ref state.BaselineRamp);
                            if (HardwareDiagnosticsResult.ValidRamp(state.LastRequestedRamp))
                                sample.Requested = LutMath.CloneRamp(ref state.LastRequestedRamp);
                        }
                        bool hdr;
                        int status = backend.QueryDisplayConfigHdr(screen.DeviceName, out hdr);
                        sample.HdrStatus = status != 0 ? DisplayHdrStatus.Unknown : hdr ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
                        if (sample.HdrStatus != DisplayHdrStatus.Sdr)
                        { sample.ReadStatus = DiagnosticReadStatus.NotSdr; continue; }
                        if (!DiagnosticIdentityMatches(screen.DeviceName, sample.HardwareId))
                        { sample.ReadStatus = DiagnosticReadStatus.IdentityUnknown; continue; }
                        IntPtr dc = backend.CreateDisplayDC(screen.DeviceName);
                        if (dc == IntPtr.Zero) { sample.ReadStatus = DiagnosticReadStatus.ReadFailed; continue; }
                        try
                        {
                            RAMP observed = LutMath.CreateEmptyRamp();
                            if (!backend.GetDeviceGammaRamp(dc, ref observed) || !HardwareDiagnosticsResult.ValidRamp(observed))
                            { sample.ReadStatus = DiagnosticReadStatus.ReadFailed; continue; }
                            if (!DiagnosticIdentityMatches(screen.DeviceName, sample.HardwareId))
                            { sample.ReadStatus = DiagnosticReadStatus.IdentityUnknown; continue; }
                            status = backend.QueryDisplayConfigHdr(screen.DeviceName, out hdr);
                            sample.HdrStatus = status != 0 ? DisplayHdrStatus.Unknown : hdr ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
                            if (sample.HdrStatus != DisplayHdrStatus.Sdr)
                            { sample.ReadStatus = DiagnosticReadStatus.NotSdr; continue; }
                            if (!DiagnosticIdentityMatches(screen.DeviceName, sample.HardwareId))
                            { sample.ReadStatus = DiagnosticReadStatus.IdentityUnknown; continue; }
                            sample.Observed = LutMath.CloneRamp(ref observed);
                            sample.ReadStatus = DiagnosticReadStatus.Read;
                        }
                        finally { backend.DeleteDisplayDC(dc); }
                    }
                    catch (Exception ex)
                    {
                        sample.Observed = null;
                        sample.ReadStatus = DiagnosticReadStatus.ReadFailed;
                        Program.Log("Diagnostic read failed: " + ex.Message);
                    }
                    finally { sample.ReadMilliseconds = clock.Elapsed.TotalMilliseconds; sample.SampleUtc = DateTime.UtcNow; }
                }
                return result;
            }
        }

        // Re-enumerate without altering engine state; exact GDI name and unique physical owner.
        private static bool DiagnosticIdentityMatches(string deviceName, string owner)
        {
            if (string.IsNullOrWhiteSpace(owner) || string.Equals(owner, "DEFAULT_DISPLAY1", StringComparison.OrdinalIgnoreCase)) return false;
            var screens = backend.EnumerateDisplays();
            int names = 0, owners = 0; bool matched = false;
            if (screens == null) return false;
            foreach (var screen in screens)
            {
                bool sameName = string.Equals(deviceName, screen.DeviceName, StringComparison.OrdinalIgnoreCase);
                bool sameOwner = string.Equals(owner, (screen.HardwareId ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
                if (sameName) names++;
                if (sameOwner) owners++;
                if (sameName && sameOwner) matched = true;
            }
            return matched && names == 1 && owners == 1;
        }

        public static bool RestoreInitialRamp()
        {
            return RestoreAllDisplays();
        }

        /// <summary>
        /// Restores true initial hardware baseline calibration for all displays modified by VisioNAT.
        /// Does NOT touch screens that were never modified.
        /// </summary>
        public static bool RestoreAllDisplays()
        {
            lock (syncLock)
            {
                RefreshDisplays();
                bool allRestored = true;
                foreach (DisplayState state in displayStates.Values)
                {
                    if (state.IsModifiedByUs && state.HasBaseline)
                    {
                        bool ok = ApplyRampToSpecificDisplay(state, ref state.BaselineRamp, true);
                        if (ok && state.LastStatus == DisplayApplyStatus.Restored)
                        {
                            state.IsModifiedByUs = false;
                            state.LastStatus = DisplayApplyStatus.Restored;
                            state.LastStatusMessage = "Baseline hardware calibration restored";
                            Program.Log(string.Format("Restored baseline calibration for: {0}", state.DeviceName));
                        }
                        else
                        {
                            allRestored = false;
                            // Retain IsModifiedByUs = true if restore was unverified or rejected!
                            Program.Log(string.Format("Failed to fully restore baseline for: {0} ({1})", state.DeviceName, state.LastStatusMessage));
                        }
                    }
                }
                if (disconnectedStates.Count > 0)
                {
                    foreach (var ds in disconnectedStates.Values)
                    {
                        if (ds.IsModifiedByUs)
                        {
                            allRestored = false;
                            break;
                        }
                    }
                }
                return allRestored;
            }
        }

        /// <summary>
        /// Restores specific display to its baseline hardware calibration.
        /// Only operates if display was modified by VisioNAT.
        /// </summary>
        public static bool RestoreDisplay(string targetDevice)
        {
            lock (syncLock)
            {
                if (string.IsNullOrEmpty(targetDevice)) return RestoreAllDisplays();
                RefreshDisplays();

                DisplayState state;
                if (displayStates.TryGetValue(targetDevice, out state))
                {
                    if (state.IsModifiedByUs && state.HasBaseline)
                    {
                        bool ok = ApplyRampToSpecificDisplay(state, ref state.BaselineRamp, true);
                        if (ok && state.LastStatus == DisplayApplyStatus.Restored)
                        {
                            state.IsModifiedByUs = false;
                            state.LastStatusMessage = "Baseline hardware calibration restored";
                            Program.Log(string.Format("Restored baseline for {0}", targetDevice));
                            return true;
                        }
                        return false;
                    }
                    else if (!state.IsModifiedByUs)
                    {
                        // Untouched display: already at baseline, do not write!
                        return true;
                    }
                }
                return false;
            }
        }

        public static DisplayApplyStatus GetDisplayStatus(string deviceName)
        {
            lock (syncLock)
            {
                if (string.IsNullOrEmpty(deviceName)) deviceName = @"\\.\DISPLAY1";
                DisplayState state;
                if (displayStates.TryGetValue(deviceName, out state))
                {
                    return state.LastStatus;
                }
                return DisplayApplyStatus.Uninitialized;
            }
        }

        public static bool ResetToLinear()
        {
            RAMP linearRamp = LutMath.BuildLinearRamp();
            return ApplyCustomRamp(ref linearRamp, null).Success;
        }

        public static ApplyResult ApplyRamp(double gamma, double brightness, double contrast, int curveMode, string targetDevice = null)
        {
            if (!ColorPreset.ValidParameters(gamma, brightness, contrast, curveMode))
                return new ApplyResult(false, "Invalid color parameters; no hardware write");
            RAMP ramp = LutMath.BuildRamp(gamma, brightness, contrast, curveMode);
            return ApplyCustomRamp(ref ramp, targetDevice);
        }

        // Called only on the hardware lane. The returned identity is an immutable
        // preview pin; ApplyCustomRamp and WriteVerifiedRamp revalidate before writing.
        internal static string GetPreviewOwner(string targetDevice)
        {
            lock (syncLock)
            {
                if (string.IsNullOrWhiteSpace(targetDevice)) return null;
                RefreshDisplays();
                DisplayState state;
                if (IsAnyDisplayModified() || !displayStates.TryGetValue(targetDevice, out state) ||
                    !state.HasReliableHardwareId || state.HdrStatus != DisplayHdrStatus.Sdr ||
                    !VerifyWriteIdentity(state) || !CaptureDisplayBaseline(state) || !VerifyWriteIdentity(state)) return null;
                return state.BaselineOwnerHardwareId;
            }
        }

        public static ApplyResult ApplyCustomRamp(ref RAMP ramp, string targetDevice = null, Func<bool> canContinue = null, AdvancedPresetOptions options = null, string expectedHardwareId = null, bool allowGameIdentityReset = false)
        {
            lock (syncLock)
            {
                if (canContinue != null && !canContinue()) return new ApplyResult(false, "Superseded");
                if (!IsUsableCustomRamp(ref ramp)) return new ApplyResult(false, "Invalid or flat LUT; no hardware write");
                if (RecoveryJournal != null && !RecoveryJournal.CanApply()) return new ApplyResult(false, Localization.Tr("RecoveryBlocked"));
                if (!isInitialized) Initialize();
                RefreshDisplays();
                if (canContinue != null && !canContinue()) return new ApplyResult(false, "Superseded");

                // Preview is pinned to one physical owner. Never fall back to all displays
                // or a replacement panel that acquired the same GDI name.
                if (expectedHardwareId != null)
                {
                    DisplayState previewTarget;
                    if (string.IsNullOrEmpty(targetDevice) || string.IsNullOrEmpty(expectedHardwareId) ||
                        !displayStates.TryGetValue(targetDevice, out previewTarget) || !previewTarget.HasReliableHardwareId ||
                        !string.Equals(previewTarget.HardwareId, expectedHardwareId, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(previewTarget.BaselineOwnerHardwareId, expectedHardwareId, StringComparison.OrdinalIgnoreCase))
                        return new ApplyResult(false, "Preview owner changed; modification blocked");
                }

                bool hasTarget = !string.IsNullOrEmpty(targetDevice);
                bool appliedAny = false;
                bool skippedHdr = false;
                bool hadError = false;
                string summaryMsg = "";

                ApplyResult result = new ApplyResult(false, "");

                // Old targets must be restored before a new target begins a potentially slow transition.
                if (hasTarget)
                foreach (DisplayState state in displayStates.Values)
                {
                    if (canContinue != null && !canContinue()) return new ApplyResult(false, "Superseded");
                    string dev = state.DeviceName;
                    if (string.Equals(dev, targetDevice, StringComparison.OrdinalIgnoreCase)) continue;
                    // Non-target screen: if we previously modified it, restore its baseline!
                    if (state.IsModifiedByUs && state.HasBaseline)
                    {
                        bool restored = ApplyRampToSpecificDisplay(state, ref state.BaselineRamp, true);
                        if (restored && state.LastStatus == DisplayApplyStatus.Restored)
                        {
                            state.IsModifiedByUs = false;
                            result.PerDisplayStatus[dev] = DisplayApplyStatus.Restored;
                            Program.Log(string.Format("Non-target display {0} restored to baseline calibration.", dev));
                        }
                        else
                        {
                            hadError = true;
                            summaryMsg = state.LastStatusMessage;
                            result.PerDisplayStatus[dev] = state.LastStatus;
                        }
                    }
                }

                // A failed old-target restore is a hard barrier, not just a
                // warning accompanying a second modified monitor.
                if (hadError)
                {
                    result.SummaryMessage = "Previous monitor restoration pending; new application blocked. " + summaryMsg;
                    return result;
                }
                foreach (DisplayState state in disconnectedStates.Values)
                    if (state.IsModifiedByUs)
                        return new ApplyResult(false, "Disconnected monitor restoration pending; new application blocked");

                // A group apply must not modify a clean second screen when a dirty
                // owner has already been lost. Read-only preflight before any new write.
                if (!hasTarget)
                    foreach (DisplayState state in displayStates.Values)
                    {
                        if (!state.IsModifiedByUs) continue;
                        RAMP current = LutMath.CreateEmptyRamp();
                        if (!state.HasBaseline || !ReadTransitionStart(state, ref current) ||
                            (!CrashRecoveryJournal.Equal(current, state.BaselineRamp) && !KnownLiveRamp(state, current)) ||
                            (RecoveryJournal != null && !RecoveryJournal.AuthorizeLiveRestore(state, current)))
                            return new ApplyResult(false, "Group apply blocked: previous calibration ownership is unverified");
                    }

                foreach (DisplayState state in displayStates.Values)
                {
                    if (canContinue != null && !canContinue()) return new ApplyResult(false, "Superseded");
                    string dev = state.DeviceName;
                    bool isTarget = !hasTarget || string.Equals(dev, targetDevice, StringComparison.OrdinalIgnoreCase);

                    if (isTarget)
                    {
                        // 1. Reliable Hardware Identification Check:
                        // NEVER write custom LUT if display lacks reliable, unique hardware interface ID!
                        if (!state.HasReliableHardwareId)
                        {
                            state.LastStatus = DisplayApplyStatus.Unsupported;
                            state.LastStatusMessage = "Display hardware identification is missing, ambiguous, or unreliable. Modification blocked for safety.";
                            result.PerDisplayStatus[dev] = state.LastStatus;
                            summaryMsg = state.LastStatusMessage;
                            Program.Log(string.Format("Target display {0} lacks reliable HardwareId. Modification blocked.", dev));
                            hadError = true;
                            break; // No further writes after a failed target.
                        }

                        // 2. HDR Check: Do NOT write custom LUT to HDR display!
                        if (state.HdrStatus == DisplayHdrStatus.HdrOrAdvancedColor)
                        {
                            state.LastStatus = DisplayApplyStatus.HdrBypassed;
                            state.LastStatusMessage = "HDR Active: GDI Hardware LUT bypassed by Windows DWM. Use SDR for custom hardware ramps.";
                            result.PerDisplayStatus[dev] = DisplayApplyStatus.HdrBypassed;
                            summaryMsg = state.LastStatusMessage;
                            Program.Log(string.Format("Target display {0} is HDR. GDI Ramp bypassed.", dev));
                            skippedHdr = true;
                            continue;
                        }
                        else if (state.HdrStatus == DisplayHdrStatus.Unknown)
                        {
                            state.LastStatus = DisplayApplyStatus.Unsupported;
                            state.LastStatusMessage = "Display HDR/Color state is Unknown or Ambiguous. Modification bypassed for safety.";
                            result.PerDisplayStatus[dev] = DisplayApplyStatus.Unsupported;
                            summaryMsg = state.LastStatusMessage;
                            Program.Log(string.Format("Target display {0} color state unknown. Bypassed.", dev));
                            hadError = true;
                            break;
                        }

                        // 3. Baseline Check: NEVER write without valid baseline calibration!
                        if (!state.HasBaseline)
                        {
                            if (!CaptureDisplayBaseline(state))
                            {
                                state.LastStatus = DisplayApplyStatus.Unsupported;
                                state.LastStatusMessage = "Cannot capture initial baseline hardware calibration. Modification aborted for safety.";
                                result.PerDisplayStatus[dev] = state.LastStatus;
                                summaryMsg = state.LastStatusMessage;
                                hadError = true;
                                break; // No further writes after a failed target.
                            }
                        }

                        // 4. Apply custom LUT to target screen
                        bool ok = ApplyRampToSpecificDisplay(state, ref ramp, false, canContinue, options, allowGameIdentityReset);
                        result.PerDisplayStatus[dev] = state.LastStatus;

                        if (ok && state.LastStatus != DisplayApplyStatus.Unverified)
                        {
                            appliedAny = true;
                            summaryMsg = state.LastStatusMessage;
                        }
                        else if (state.LastStatus == DisplayApplyStatus.Unverified)
                        {
                            hadError = true;
                            summaryMsg = state.LastStatusMessage;
                            break;
                        }
                        else
                        {
                            hadError = true;
                            summaryMsg = state.LastStatusMessage;
                            break;
                        }
                    }

                }

                result.Success = appliedAny && !hadError;
                result.Partial = result.Success && skippedHdr;
                result.SummaryMessage = result.Success ? (string.IsNullOrEmpty(summaryMsg) ? "Hardware LUT Applied" : summaryMsg) :
                    (string.IsNullOrEmpty(summaryMsg) ? "Application Failed" : "LUT not fully applied/restored; " + summaryMsg);
                if (result.Partial) result.SummaryMessage = "Applied to SDR displays; HDR targets skipped";
                return result;
            }
        }

        public static bool IsAnyDisplayModified()
        {
            lock (syncLock)
            {
                foreach (DisplayState s in displayStates.Values)
                {
                    if (s.IsModifiedByUs) return true;
                }
                foreach (DisplayState s in disconnectedStates.Values)
                {
                    if (s.IsModifiedByUs) return true;
                }
                return false;
            }
        }

        public static bool AreAllDisplaysRestored()
        {
            lock (syncLock)
            {
                if (IsAnyDisplayModified()) return false;
                foreach (DisplayState s in displayStates.Values)
                {
                    if (s.LastStatus == DisplayApplyStatus.Unverified || s.LastStatus == DisplayApplyStatus.Unsupported)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private static bool ApplyRampToSpecificDisplay(DisplayState state, ref RAMP ramp, bool isRestoring, Func<bool> canContinue = null, AdvancedPresetOptions options = null, bool allowGameIdentityReset = false)
        {
            // P0 SAFETY: Both apply AND restore require a verified, reliable HardwareId matching the baseline owner!
            if (!state.HasReliableHardwareId)
            {
                state.LastStatus = DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = isRestoring ?
                    "Hardware identification unconfirmed. Restore deferred until original monitor is reconnected." :
                    "Display lacks reliable HardwareId. Modification blocked.";
                Program.Log(string.Format("Hardware write ({0}) refused on {1}: HasReliableHardwareId is false.", 
                    isRestoring ? "restore" : "apply", state.DeviceName));
                return false;
            }

            if (!string.IsNullOrEmpty(state.BaselineOwnerHardwareId) &&
                !string.Equals(state.HardwareId, state.BaselineOwnerHardwareId, StringComparison.OrdinalIgnoreCase))
            {
                state.LastStatus = DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = isRestoring ?
                    "Current monitor does not match baseline owner. Restore deferred." :
                    "Current monitor does not match baseline owner. Modification blocked.";
                Program.Log(string.Format("Hardware write ({0}) refused on {1}: Current HardwareId ({2}) != BaselineOwnerHardwareId ({3}).",
                    isRestoring ? "restore" : "apply", state.DeviceName, state.HardwareId, state.BaselineOwnerHardwareId));
                return false;
            }

            // Fresh HDR query immediately before any write (including restore)
            bool isHdr;
            int ret = backend.QueryDisplayConfigHdr(state.DeviceName, out isHdr);
            if (ret == 0)
            {
                state.HdrStatus = isHdr ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
            }
            else
            {
                state.HdrStatus = DisplayHdrStatus.Unknown;
            }

            // G3: Gate HDR and Unknown states even on restore paths
            if (state.HdrStatus == DisplayHdrStatus.HdrOrAdvancedColor)
            {
                state.LastStatus = DisplayApplyStatus.HdrBypassed;
                state.LastStatusMessage = isRestoring ?
                    "Display is in HDR mode. Hardware LUT restore deferred until SDR mode." :
                    "HDR Active: GDI Hardware LUT bypassed by Windows DWM. Use SDR for custom hardware ramps.";
                return false;
            }
            if (state.HdrStatus == DisplayHdrStatus.Unknown)
            {
                state.LastStatus = DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = "Display HDR/Color state is Unknown or Ambiguous. Modification bypassed for safety.";
                return false;
            }

            // Fresh baseline capture on new LUT ownership cycle
            if (!isRestoring && !state.IsModifiedByUs)
            {
                if (!CaptureDisplayBaseline(state))
                {
                    state.LastStatus = DisplayApplyStatus.Unsupported;
                    state.LastStatusMessage = "Unable to read baseline hardware calibration. Aborting write to prevent losing display colors.";
                    return false;
                }
            }

            if (!isRestoring && canContinue != null && !canContinue()) return false;
            RAMP target = ramp;
            if (!isRestoring && options != null && options.PreserveCalibration)
            {
                if (!AdvancedLutMath.IsMonotone(ref state.BaselineRamp))
                {
                    state.LastStatus = DisplayApplyStatus.Unsupported;
                    state.LastStatusMessage = "Captured calibration is not monotone; composition refused";
                    return false;
                }
                target = AdvancedLutMath.ComposeCalibration(ref state.BaselineRamp, ref ramp);
            }
            int duration = isRestoring || options == null ? 0 : options.TransitionMs;
            if (duration == 0)
                return WriteVerifiedRamp(state, ref target, isRestoring, canContinue, null, null, allowGameIdentityReset);

            // Read actual current ramp (not a guessed preset or another monitor's LUT).
            // A failed or nonmonotone read falls back to one guarded target write.
            RAMP start = LutMath.CreateEmptyRamp();
            if (!ReadTransitionStart(state, ref start) || !AdvancedLutMath.IsMonotone(ref start) ||
                !AdvancedLutMath.IsMonotone(ref target))
                return WriteVerifiedRamp(state, ref target, false, canContinue, null, null, allowGameIdentityReset);
            var clock = Stopwatch.StartNew();
            int budget = AdvancedLutMath.TransitionWriteBudget(duration, state.LastWriteMilliseconds);
            for (int i = 1; i < budget; i++)
            {
                if (canContinue != null && !canContinue()) return false;
                // Never queue animation writes; use the same lane and stop early on slow hardware.
                if (clock.ElapsedMilliseconds + Math.Max(40, state.LastWriteMilliseconds * 2) >= duration) break;
                RAMP step = AdvancedLutMath.Interpolate(ref start, ref target, (double)i / budget);
                if (!WriteVerifiedRamp(state, ref step, false, canContinue, null, null, allowGameIdentityReset)) return false;
                int due = duration * i / budget;
                while (clock.ElapsedMilliseconds < due)
                {
                    if (canContinue != null && !canContinue()) return false;
                    System.Threading.Thread.Sleep(Math.Min(10, Math.Max(1, due - (int)clock.ElapsedMilliseconds)));
                }
            }
            return WriteVerifiedRamp(state, ref target, false, canContinue, null, null, allowGameIdentityReset);
        }
        // Check topology and SDR for EVERY native write, including transition steps.
        // Do not refresh/mutate the dictionary being enumerated by ApplyCustomRamp.
        private static bool VerifyWriteIdentity(DisplayState state, bool requireSdr = true)
        {
            var screens = backend.EnumerateDisplays();
            int matches = 0, nameMatches = 0; bool correctName = false;
            if (screens != null)
                foreach (var d in screens)
                {
                    bool sameName = string.Equals(d.DeviceName, state.DeviceName, StringComparison.OrdinalIgnoreCase);
                    if (sameName) nameMatches++;
                    if (string.Equals((d.HardwareId ?? "").Trim(), state.BaselineOwnerHardwareId, StringComparison.OrdinalIgnoreCase))
                    {
                        matches++;
                        if (sameName) correctName = true;
                    }
                }
            if (!state.HasReliableHardwareId || string.IsNullOrWhiteSpace(state.BaselineOwnerHardwareId) || matches != 1 || nameMatches != 1 || !correctName)
            {
                state.LastStatus = DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = "Monitor identity changed; hardware write deferred";
                return false;
            }
            if (!requireSdr) return true;
            bool hdr;
            int ret = backend.QueryDisplayConfigHdr(state.DeviceName, out hdr);
            state.HdrStatus = ret != 0 ? DisplayHdrStatus.Unknown : hdr ? DisplayHdrStatus.HdrOrAdvancedColor : DisplayHdrStatus.Sdr;
            if (state.HdrStatus != DisplayHdrStatus.Sdr)
            {
                state.LastStatus = hdr && ret == 0 ? DisplayApplyStatus.HdrBypassed : DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = "Display is not confirmed SDR; hardware write deferred";
                return false;
            }
            return true;
        }

        private static bool ReadTransitionStart(DisplayState state, ref RAMP ramp)
        {
            if (!VerifyWriteIdentity(state)) return false;
            IntPtr dc = backend.CreateDisplayDC(state.DeviceName);
            if (dc == IntPtr.Zero) return false;
            try { return backend.GetDeviceGammaRamp(dc, ref ramp) && VerifyWriteIdentity(state); }
            finally { backend.DeleteDisplayDC(dc); }
        }

        // Explicit consent recovery uses the SAME native write site and an isolated state;
        // it never marks an old journal as a live dirty screen or schedules an automatic retry.
        internal static bool RestoreEvidence(string device, RecoveryEvidence evidence, RAMP approvedObserved, Action verifyRecord)
        {
            lock (syncLock)
            {
                var state = new DisplayState(device, evidence.Owner) { HasReliableHardwareId = true, HasBaseline = true, BaselineOwnerHardwareId = evidence.Owner };
                state.BaselineRamp = evidence.Baseline;
                if (!VerifyWriteIdentity(state)) return false;
                DisplayState live;
                if (displayStates.TryGetValue(device, out live) && live.IsModifiedByUs) return false;
                if (disconnectedStates.ContainsKey(evidence.Owner)) return false;
                var target = evidence.Baseline;
                return WriteVerifiedRamp(state, ref target, true, null, approvedObserved, verifyRecord);
            }
        }

        private static bool IsUsableCustomRamp(ref RAMP ramp)
        {
            return AdvancedLutMath.IsMonotone(ref ramp) &&
                ramp.Red[0] < ramp.Red[255] && ramp.Green[0] < ramp.Green[255] && ramp.Blue[0] < ramp.Blue[255];
        }

        internal static bool IsLinearIdentityRamp(ref RAMP ramp)
        {
            if (!HardwareDiagnosticsResult.ValidRamp(ramp)) return false;
            for (int i = 0; i < 256; i++)
            {
                int expected = i * 257;
                if (Math.Abs(ramp.Red[i] - expected) > 1 ||
                    Math.Abs(ramp.Green[i] - expected) > 1 ||
                    Math.Abs(ramp.Blue[i] - expected) > 1)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Checks whether an active fullscreen game silently wiped our applied LUT back to baseline
        /// or linear 1.00 identity. Leaves third-party curves (e.g. Night Light / DisplayCAL) untouched.
        /// </summary>
        internal static bool CheckNeedsReassert(string targetDevice, out bool foreignRampDetected)
        {
            foreignRampDetected = false;
            lock (syncLock)
            {
                if (!isInitialized) return false;
                bool hasTarget = !string.IsNullOrEmpty(targetDevice);
                bool needsReassert = false;
                foreach (DisplayState state in displayStates.Values)
                {
                    if (hasTarget && !string.Equals(state.DeviceName, targetDevice, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!state.IsModifiedByUs || !state.HasBaseline || state.HdrStatus != DisplayHdrStatus.Sdr)
                        continue;
                    if (!VerifyWriteIdentity(state)) continue;
                    IntPtr hdc = backend.CreateDisplayDC(state.DeviceName);
                    if (hdc == IntPtr.Zero) continue;
                    try
                    {
                        RAMP observed = LutMath.CreateEmptyRamp();
                        if (!backend.GetDeviceGammaRamp(hdc, ref observed)) continue;
                        if (KnownLiveRamp(state, observed)) continue;
                        if (CrashRecoveryJournal.Equal(observed, state.BaselineRamp) || IsLinearIdentityRamp(ref observed))
                        {
                            needsReassert = true;
                        }
                        else
                        {
                            foreignRampDetected = true;
                        }
                    }
                    finally { backend.DeleteDisplayDC(hdc); }
                }
                return needsReassert && !foreignRampDetected;
            }
        }

        private static bool KnownLiveRamp(DisplayState state, RAMP current)
        {
            return (state.LastOwnedObserved.HasValue && CrashRecoveryJournal.Equal(current, state.LastOwnedObserved.Value)) ||
                (state.PendingCustomAttempt.HasValue && CrashRecoveryJournal.Equal(current, state.PendingCustomAttempt.Value));
        }

        private static bool WriteVerifiedRamp(DisplayState state, ref RAMP ramp, bool isRestoring, Func<bool> canContinue,
            RAMP? approvedObserved = null, Action verifyRecord = null, bool allowGameIdentityReset = false)
        {
            if (!isRestoring && canContinue != null && !canContinue()) return false;
            if (!isRestoring && !IsUsableCustomRamp(ref ramp))
            {
                state.LastStatus = DisplayApplyStatus.Rejected;
                state.LastStatusMessage = "Invalid or flat LUT; no hardware write";
                return false;
            }
            var timer = Stopwatch.StartNew();
            if (!VerifyWriteIdentity(state)) return false;
            IntPtr hdc = backend.CreateDisplayDC(state.DeviceName);
            if (hdc == IntPtr.Zero)
            {
                state.LastStatus = DisplayApplyStatus.Unsupported;
                state.LastStatusMessage = "Unable to create GDI DC for " + state.DeviceName;
                return false;
            }
            try
            {
                // No long-lived DC across sleeps or topology changes.
                if (!VerifyWriteIdentity(state)) return false;
                if (!isRestoring && canContinue != null && !canContinue()) return false;
                // Write-ahead evidence must be durable before EVERY native custom step.
                if (!isRestoring && RecoveryJournal != null)
                {
                    RAMP prior = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref prior) || !VerifyWriteIdentity(state) ||
                        (!CrashRecoveryJournal.Equal(prior, state.BaselineRamp) && !KnownLiveRamp(state, prior) &&
                         !(allowGameIdentityReset && state.IsModifiedByUs && IsLinearIdentityRamp(ref prior))) ||
                        !RecoveryJournal.Prepare(state, ramp, prior, allowGameIdentityReset))
                    { state.LastStatus = DisplayApplyStatus.Unsupported; state.LastStatusMessage = Localization.Tr("RecoveryBlocked"); return false; }
                    RAMP recheckApply = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref recheckApply) || !CrashRecoveryJournal.Equal(prior, recheckApply) ||
                        !VerifyWriteIdentity(state) || (canContinue != null && !canContinue()))
                    {
                        // A previous dirty record is kept even if this new native attempt is cancelled.
                        if (!state.IsModifiedByUs) RecoveryJournal.Finish(state);
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = "Calibration or operation changed before write; apply blocked";
                        return false;
                    }
                }
                // Normal rollback needs current ownership, not simply a dirty bit.
                // Read before Set, verify topology again, and compare exact bytes.
                // GDI has no atomic compare-and-swap; a foreign change during Set
                // remains an unavoidable race, so never claim universal protection.
                if (isRestoring && !approvedObserved.HasValue)
                {
                    RAMP prior = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref prior) || !VerifyWriteIdentity(state))
                    {
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = "Current calibration cannot be verified; restore deferred";
                        return false;
                    }
                    bool baseline = CrashRecoveryJournal.Equal(prior, state.BaselineRamp);
                    if ((!baseline && !KnownLiveRamp(state, prior)) ||
                        (RecoveryJournal != null && !RecoveryJournal.AuthorizeLiveRestore(state, prior)))
                    {
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = "Current calibration changed or ownership unverified; no restore write";
                        return false;
                    }
                    if (baseline)
                    {
                        if (RecoveryJournal != null && !RecoveryJournal.Finish(state))
                        {
                            state.LastStatus = DisplayApplyStatus.Unverified;
                            state.LastStatusMessage = Localization.Tr("RecoveryBlocked");
                            return false;
                        }
                        state.LastStatus = DisplayApplyStatus.Restored;
                        state.LastStatusMessage = "Baseline already present; no hardware write";
                        state.IsModifiedByUs = false;
                        state.LastOwnedObserved = null;
                        state.PendingCustomAttempt = null;
                        return true;
                    }
                    // Close the window introduced by disk evidence validation.
                    RAMP recheck = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref recheck) ||
                        !VerifyWriteIdentity(state) || !CrashRecoveryJournal.Equal(prior, recheck))
                    {
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = "Current calibration changed during restore check; no write";
                        return false;
                    }
                }
                if (!isRestoring && RecoveryJournal == null)
                {
                    RAMP prior = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref prior) || !VerifyWriteIdentity(state) ||
                        (!CrashRecoveryJournal.Equal(prior, state.BaselineRamp) && !KnownLiveRamp(state, prior) &&
                         !(allowGameIdentityReset && state.IsModifiedByUs && IsLinearIdentityRamp(ref prior))))
                    {
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = "Current calibration changed; apply blocked";
                        return false;
                    }
                }
                if (approvedObserved.HasValue)
                {
                    if (verifyRecord != null) verifyRecord();
                    RAMP prior = LutMath.CreateEmptyRamp();
                    if (!backend.GetDeviceGammaRamp(hdc, ref prior) || !CrashRecoveryJournal.Equal(prior, approvedObserved.Value)) return false;
                    if (!VerifyWriteIdentity(state)) return false;
                }
                state.LastRequestedRamp = LutMath.CloneRamp(ref ramp);

                // Mark dirty at attempt point so we always remember to restore.
                if (!isRestoring)
                {
                    state.IsModifiedByUs = true;
                    state.PendingCustomAttempt = LutMath.CloneRamp(ref ramp);
                }

                state.LastNativeAttemptUtc = DateTime.UtcNow;
                if (!backend.SetDeviceGammaRamp(hdc, ref ramp))
                {
                    state.LastStatus = DisplayApplyStatus.Rejected;
                    state.LastStatusMessage = "SetDeviceGammaRamp rejected by display driver";
                    Program.Log(string.Format("SetDeviceGammaRamp failed for {0}", state.DeviceName));
                    return false;
                }

                // G1: Perform readback verification to detect silent driver rejection / clamping
                RAMP observed = LutMath.CreateEmptyRamp();
                if (backend.GetDeviceGammaRamp(hdc, ref observed))
                {
                    if (!VerifyWriteIdentity(state))
                    {
                        // Ownership changed during the native call. Never clear dirty on this readback.
                        return false;
                    }
                    state.LastObservedRamp = observed;
                    state.HasLastObserved = true;

                    int maxDelta = LutMath.GetMaxDelta(ref ramp, ref observed);
                    // With recovery active, deletion requires bit-exact baseline readback.
                    // Driver quantization is not authority to discard the original journal.
                    if (isRestoring && maxDelta != 0)
                    { state.LastStatus = DisplayApplyStatus.Unverified; state.LastStatusMessage = "Recovery requires exact baseline readback"; return false; }
                    if (maxDelta > MAX_VERIFIED_LUT_DELTA)
                    {
                        state.LastStatus = DisplayApplyStatus.Unverified;
                        state.LastStatusMessage = string.Format("Driver returned TRUE but readback delta is large ({0} > {1})", maxDelta, MAX_VERIFIED_LUT_DELTA);
                        Program.Log(string.Format("Warning: Readback delta large on {0}: maxDelta={1}", state.DeviceName, maxDelta));
                        // If restoring failed readback verification, do NOT mark restored!
                        return false;
                    }
                    else
                    {
                        state.LastStatus = isRestoring ? DisplayApplyStatus.Restored : DisplayApplyStatus.Applied;
                        state.LastStatusMessage = isRestoring ? 
                            string.Format("Hardware LUT Restored (verified, delta={0})", maxDelta) : 
                            string.Format("Hardware LUT Applied (verified, delta={0})", maxDelta);
                        if (isRestoring)
                        {
                            if (!approvedObserved.HasValue && RecoveryJournal != null && !RecoveryJournal.Finish(state))
                            { state.LastStatus = DisplayApplyStatus.Unverified; state.LastStatusMessage = Localization.Tr("RecoveryBlocked"); return false; }
                            state.IsModifiedByUs = false; // Successfully verified restored!
                            state.LastOwnedObserved = null;
                            state.PendingCustomAttempt = null;
                        }
                        else
                        {
                            if (RecoveryJournal != null && !RecoveryJournal.Observe(state, observed))
                            { state.LastStatus = DisplayApplyStatus.Unverified; state.LastStatusMessage = Localization.Tr("RecoveryBlocked"); return false; }
                            state.LastOwnedObserved = LutMath.CloneRamp(ref observed);
                            state.PendingCustomAttempt = null;
                            // Record the exact observed samples, even if the driver's accepted
                            // readback differs from the requested LUT within its tolerance.
                            state.LastBoostSample = new DisplayDiagnosticSample(state.DeviceName, state.BaselineOwnerHardwareId, state.IsPrimary)
                            {
                                IsHistorical = true, SampleUtc = DateTime.UtcNow, HdrStatus = DisplayHdrStatus.Sdr,
                                ReadStatus = DiagnosticReadStatus.Read, LastOperation = DisplayApplyStatus.Applied, Dirty = true,
                                LastWriteAtUtc = state.LastNativeAttemptUtc, LastWriteMilliseconds = timer.Elapsed.TotalMilliseconds,
                                Baseline = LutMath.CloneRamp(ref state.BaselineRamp), Requested = LutMath.CloneRamp(ref ramp), Observed = LutMath.CloneRamp(ref observed)
                            };
                        }
                        return isRestoring || canContinue == null || canContinue();
                    }
                }
                else
                {
                    // G1: Readback failed or driver does not support readback.
                    // SetDeviceGammaRamp TRUE is insufficient to claim verified restoration.
                    // Keep dirty flag, mark Unverified, and return false!
                    state.LastStatus = DisplayApplyStatus.Unverified;
                    state.LastStatusMessage = isRestoring ? 
                        "Driver Set succeeded, but readback confirmation failed (restore unverified)" : 
                        "Hardware LUT Applied (Readback unverified)";
                    // Do NOT clear IsModifiedByUs! It remains dirty!
                    return false;
                }
            }
            finally
            {
                backend.DeleteDisplayDC(hdc);
                state.LastWriteMilliseconds = Math.Max(1, timer.Elapsed.TotalMilliseconds);
            }
        }
    }
}
