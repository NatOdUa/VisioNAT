using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;

namespace VisioNAT
{
    // The compatibility mutex still excludes overlapping LUT writers.
    // This message is only a request to reveal the existing UI, never apply a preset.
    internal static class InstanceActivation
    {
        internal const int Acknowledged = 0x564E21;
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wp, IntPtr lp, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [StructLayout(LayoutKind.Sequential)]
        private struct FlashInfo
        {
            public uint Size;
            public IntPtr Window;
            public uint Flags, Count, Timeout;
        }
        [DllImport("user32.dll")]
        private static extern bool FlashWindowEx(ref FlashInfo info);

        internal static bool TryReveal(int message)
        {
            if (message == 0) return false;
            var clock = Stopwatch.StartNew();
            const int budget = 2500;
            while (clock.ElapsedMilliseconds < budget)
            {
                var candidates = new HashSet<uint>();
                uint ownPid;
                using (Process own = Process.GetCurrentProcess()) ownPid = (uint)own.Id;
                foreach (Process proc in Process.GetProcesses())
                {
                    using (proc)
                    {
                        try
                        {
                            if ((uint)proc.Id != ownPid && GameWatcher.IsOwnAlias(proc.ProcessName + ".exe"))
                                candidates.Add((uint)proc.Id);
                        }
                        catch { }
                    }
                }
                bool success = false;
                EnumWindows(delegate(IntPtr hwnd, IntPtr ignored)
                {
                    int remaining = budget - (int)clock.ElapsedMilliseconds;
                    if (remaining <= 0) return false;
                    uint pid;
                    GetWindowThreadProcessId(hwnd,out pid);
                    if (!candidates.Contains(pid)) return true;
                    IntPtr result;
                    // SMTO_BLOCK | SMTO_ABORTIFHUNG | SMTO_ERRORONEXIT.
                    if (SendMessageTimeout(hwnd,(uint)message,IntPtr.Zero,IntPtr.Zero,0x23,
                        (uint)Math.Min(remaining,200),out result) != IntPtr.Zero &&
                        result.ToInt64() == Acknowledged)
                    { success = true; return false; }
                    return true;
                },IntPtr.Zero);
                if (success) return true;
                if (clock.ElapsedMilliseconds < budget) Thread.Sleep(100);
            }
            return false;
        }

        internal static void SignalIfBackground(IntPtr hwnd)
        {
            if (GetForegroundWindow() == hwnd) return;
            var f = new FlashInfo { Size=(uint)Marshal.SizeOf(typeof(FlashInfo)), Window=hwnd, Flags=2, Count=3, Timeout=0 };
            FlashWindowEx(ref f);
        }
    }
}
