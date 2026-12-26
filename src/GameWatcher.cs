using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace VisioNAT
{
    /// <summary>
    /// Event-driven background watcher that detects active foreground game window using Win32 SetWinEventHook.
    /// Operates without DLL injection, without polling loops, achieving true 0% idle CPU overhead
    /// and immediate focus reconciliation on Alt-Tab.
    /// </summary>
    public class GameWatcher : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint flags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hWnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;

        private IntPtr hHook = IntPtr.Zero;
        private WinEventDelegate winEventProc; // Rooted delegate to prevent GC collection
        private Timer fallbackTimer; // Safety watchdog for edge cases
        private ProfileManager profileManager;
        private uint ownPid;

        private IntPtr lastHwnd = IntPtr.Zero;
        private string lastProcessName = "";
        private uint lastPid;
        private GameProfile lastMatched;
        private bool desktopNotified;
        private string lastDesktopMonitor;
        private bool isDisposed = false;
        public bool IsDisposed { get { return isDisposed; } }

        public bool IsGameInFocus { get; internal set; }
        public GameProfile ActiveGame { get; internal set; }
        public IntPtr ActiveGameWindowHandle { get; internal set; }
        public string ActiveGameMonitorDevice { get; internal set; }
        public string ForegroundProcessName { get; internal set; }

        public event Action<GameProfile, ColorPreset> GameFocused;
        public event Action DesktopFocused;

        public bool Enabled
        {
            get { return hHook != IntPtr.Zero || (fallbackTimer != null && fallbackTimer.Enabled); }
            set
            {
                if (value) Start();
                else Stop();
            }
        }

        public GameWatcher(ProfileManager pm)
        {
            this.profileManager = pm;
            this.IsGameInFocus = false;
            this.ActiveGame = null;
            this.winEventProc = new WinEventDelegate(OnWinEvent);
            this.ownPid = (uint)Process.GetCurrentProcess().Id;
        }

        public void Start()
        {
            Stop();

            if (!profileManager.AutoDetectGames) return;

            try
            {
                hHook = SetWinEventHook(
                    EVENT_SYSTEM_FOREGROUND,
                    EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero,
                    winEventProc,
                    0,
                    0,
                    WINEVENT_OUTOFCONTEXT);

                if (hHook == IntPtr.Zero)
                {
                    Program.Log("Warning: SetWinEventHook returned null. Activating fallback polling timer (1000ms).");
                    StartFallbackTimer();
                }
                else
                {
                    Program.Log("SetWinEventHook successfully registered for EVENT_SYSTEM_FOREGROUND.");
                }
            }
            catch (Exception ex)
            {
                Program.Log("SetWinEventHook exception: " + ex.Message + ". Activating fallback timer.");
                StartFallbackTimer();
            }

            CheckNow();
        }

        private void StartFallbackTimer()
        {
            if (fallbackTimer == null)
            {
                fallbackTimer = new Timer();
                fallbackTimer.Interval = 1000;
                fallbackTimer.Tick += delegate { CheckNow(); };
            }
            fallbackTimer.Start();
        }

        public void Stop()
        {
            if (hHook != IntPtr.Zero)
            {
                try { UnhookWinEvent(hHook); } catch { }
                hHook = IntPtr.Zero;
            }

            if (fallbackTimer != null)
            {
                fallbackTimer.Stop();
            }

            IsGameInFocus = false;
            ActiveGame = null;
            ActiveGameWindowHandle = IntPtr.Zero;
            ActiveGameMonitorDevice = null;
            ForegroundProcessName = "";
            lastHwnd = IntPtr.Zero;
            lastProcessName = "";
            lastPid = 0; lastMatched = null;
            desktopNotified = false; lastDesktopMonitor = null;
        }

        public void CheckNow()
        {
            IntPtr fg = GetForegroundWindow();
            ReconcileFocus(fg);
        }

        private void OnWinEvent(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hWnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime)
        {
            if (eventType == EVENT_SYSTEM_FOREGROUND)
            {
                IntPtr currentFg = GetForegroundWindow();
                ReconcileFocus(currentFg != IntPtr.Zero ? currentFg : hWnd);
            }
        }

        public void ReconcileFocus(IntPtr hWnd)
        {
            if (isDisposed) return;
            if (!profileManager.AutoDetectGames) return;
            uint pid = 0;
            if (hWnd != IntPtr.Zero) GetWindowThreadProcessId(hWnd, out pid);
            string full = pid != 0 && pid != ownPid ? GetProcessImagePath(pid) : null;
            string currentProc = full != null ? Path.GetFileName(full) : GetProcessName(pid);
            if (pid == 0 || pid == ownPid || String.IsNullOrEmpty(currentProc) || IsOwnAlias(currentProc))
            {
                bool hadGame = IsGameInFocus;
                IsGameInFocus = false; ActiveGame = null;
                ActiveGameWindowHandle = IntPtr.Zero; ActiveGameMonitorDevice = null;
                ForegroundProcessName = "";
                lastHwnd = IntPtr.Zero; lastPid = 0; lastProcessName = ""; lastMatched = null;
                if (hadGame && DesktopFocused != null) DesktopFocused();
                return;
            }

            ForegroundProcessName = currentProc;
            string currentMonitor = GammaEngine.GetMonitorDeviceFromWindow(hWnd);
            GameProfile matchedGame = ExecutableMatcher.Match(profileManager.Games, full, currentProc, false);
            if (matchedGame != null && !matchedGame.AutoApply) matchedGame = null;
            string identity = full ?? currentProc;
            if (hWnd == lastHwnd && pid == lastPid && matchedGame == lastMatched &&
                String.Equals(identity, lastProcessName, StringComparison.OrdinalIgnoreCase) &&
                String.Equals(currentMonitor, ActiveGameMonitorDevice, StringComparison.OrdinalIgnoreCase))
                return;
            lastHwnd = hWnd; lastPid = pid; lastProcessName = identity; lastMatched = matchedGame;

            if (matchedGame != null && matchedGame.AutoApply)
            {
                IsGameInFocus = true;
                ActiveGame = matchedGame;
                ActiveGameWindowHandle = hWnd;
                ActiveGameMonitorDevice = currentMonitor;
                desktopNotified = false;
                lastDesktopMonitor = null;

                ColorPreset preset = matchedGame.GetActivePreset();
                Program.Log(string.Format("Foreground event: Matched game '{0}' ({1}) on monitor {2}", matchedGame.Name, currentProc, ActiveGameMonitorDevice));
                if (GameFocused != null) GameFocused(matchedGame, preset);
            }
            else
            {
                // Active window is NOT a registered game (Desktop, Browser, Discord, Explorer, etc.)
                bool hadGame = IsGameInFocus;
                IsGameInFocus = false;
                ActiveGame = null;
                ActiveGameWindowHandle = hWnd;
                ActiveGameMonitorDevice = currentMonitor;

                if (hadGame)
                {
                    Program.Log(string.Format("Foreground event: Focus lost from game to '{0}'. Transitioning to desktop state.", currentProc));
                }

                // Notify only on transition from a game, first desktop check, or monitor change
                if (DesktopFocused != null && (hadGame || !desktopNotified || !String.Equals(currentMonitor, lastDesktopMonitor, StringComparison.OrdinalIgnoreCase)))
                {
                    desktopNotified = true;
                    lastDesktopMonitor = currentMonitor;
                    DesktopFocused();
                }
            }
        }

        internal static bool IsOwnAlias(string name)
        {
            return String.Equals(name,"GameColorControl.exe",StringComparison.OrdinalIgnoreCase) ||
                String.Equals(name,"NatVision.exe",StringComparison.OrdinalIgnoreCase) ||
                String.Equals(name,"VisioNAT.exe",StringComparison.OrdinalIgnoreCase) ||
                String.Equals(name,"VisioNAT_DEV.exe",StringComparison.OrdinalIgnoreCase);
        }

        private static string GetProcessImagePath(uint pid)
        {
            if (pid == 0) return null;
            IntPtr process = IntPtr.Zero;
            try
            {
                process = OpenProcess(0x1000, false, pid);
                if (process == IntPtr.Zero) return null;
                var sb = new StringBuilder(32768);
                uint size = (uint)sb.Capacity;
                return QueryFullProcessImageName(process, 0, sb, ref size) ?
                    ExecutableMatcher.AbsoluteExe(sb.ToString()) : null;
            }
            catch { return null; }
            finally { if (process != IntPtr.Zero) CloseHandle(process); }
        }

        private static string GetProcessName(uint pid)
        {
            if (pid == 0) return null;
            try { using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName + ".exe"; }
            catch { return null; }
        }

        public string GetProcessImagePathFromHwnd(IntPtr hWnd)
        {
            uint pid = 0;
            if (hWnd != IntPtr.Zero) GetWindowThreadProcessId(hWnd, out pid);
            return GetProcessImagePath(pid);
        }

        public string GetProcessFileNameFromHwnd(IntPtr hWnd)
        {
            uint pid = 0;
            if (hWnd != IntPtr.Zero) GetWindowThreadProcessId(hWnd, out pid);
            string path = GetProcessImagePath(pid);
            return path != null ? Path.GetFileName(path) : GetProcessName(pid) ?? "";
        }

        public string GetForegroundProcessFileName()
        {
            return GetProcessFileNameFromHwnd(GetForegroundWindow());
        }

        public void Dispose()
        {
            isDisposed = true;
            Stop();
            GameFocused = null;
            DesktopFocused = null;
            if (fallbackTimer != null)
            {
                fallbackTimer.Dispose();
                fallbackTimer = null;
            }
        }
    }
}
