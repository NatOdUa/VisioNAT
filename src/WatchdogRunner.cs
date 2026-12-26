using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace VisioNAT
{
    /// <summary>
    /// Lazy external watchdog process (--watchdog &lt;pid&gt;) and bounded CLI tools (--restore, --try &lt;sec&gt;).
    /// Sleeps on Win32 WaitForSingleObject(SYNCHRONIZE) with 0.0% idle CPU and zero polling loops.
    /// Strict C# 5 compatible.
    /// </summary>
    internal static class WatchdogRunner
    {
        private const uint SYNCHRONIZE = 0x00100000;
        private const uint INFINITE = 0xFFFFFFFF;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        internal static bool TryHandleCli(string[] args, out int exitCode)
        {
            exitCode = 0;
            if (args == null || args.Length == 0) return false;

            string cmd = args[0];
            if (string.Equals(cmd, "--watchdog", StringComparison.OrdinalIgnoreCase))
            {
                exitCode = RunWatchdog(args);
                return true;
            }
            if (string.Equals(cmd, "--restore", StringComparison.OrdinalIgnoreCase))
            {
                exitCode = RunRestore(args);
                return true;
            }
            if (string.Equals(cmd, "--try", StringComparison.OrdinalIgnoreCase))
            {
                exitCode = RunTry(args);
                return true;
            }
            if (string.Equals(cmd, "--apply-update", StringComparison.OrdinalIgnoreCase))
            {
                exitCode = SelfUpdater.RunApplyUpdateCli(args);
                return true;
            }
            return false;
        }

        internal static string DefaultRecoveryDir()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData)) return null;
            return BuildInfo.RecoveryPath(localAppData);
        }

        internal static string ParseOptionalFlag(string[] args, string flagName)
        {
            if (args == null) return null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flagName, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        internal static bool ParseTryArguments(string[] args, out int seconds, out double gamma, out double brightness, out double contrast)
        {
            seconds = 10;
            gamma = 1.35;
            brightness = 50.0;
            contrast = 50.0;
            if (args == null || args.Length == 0) return false;

            if (args.Length >= 2)
            {
                int parsedSec;
                if (int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedSec))
                    seconds = Math.Max(1, Math.Min(60, parsedSec));
                else if (!args[1].StartsWith("--", StringComparison.Ordinal))
                    return false;
            }

            string gStr = ParseOptionalFlag(args, "--gamma");
            if (!string.IsNullOrEmpty(gStr))
            {
                double g;
                if (double.TryParse(gStr, NumberStyles.Float, CultureInfo.InvariantCulture, out g) && ColorPreset.IsFinite(g))
                    gamma = Math.Max(ColorPreset.MinGamma, Math.Min(ColorPreset.MaxGamma, g));
            }
            string bStr = ParseOptionalFlag(args, "--brightness");
            if (!string.IsNullOrEmpty(bStr))
            {
                double b;
                if (double.TryParse(bStr, NumberStyles.Float, CultureInfo.InvariantCulture, out b) && ColorPreset.IsFinite(b))
                    brightness = Math.Max(0.0, Math.Min(100.0, b));
            }
            string cStr = ParseOptionalFlag(args, "--contrast");
            if (!string.IsNullOrEmpty(cStr))
            {
                double c;
                if (double.TryParse(cStr, NumberStyles.Float, CultureInfo.InvariantCulture, out c) && ColorPreset.IsFinite(c))
                    contrast = Math.Max(0.0, Math.Min(100.0, c));
            }
            return true;
        }

        private static int RunWatchdog(string[] args)
        {
            if (args.Length < 2) return 2;
            uint parentPid;
            if (!uint.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out parentPid) || parentPid == 0)
                return 2;

            string recoveryDir = ParseOptionalFlag(args, "--recovery-dir");
            if (string.IsNullOrWhiteSpace(recoveryDir))
                recoveryDir = DefaultRecoveryDir();

            IntPtr handle = OpenProcess(SYNCHRONIZE, false, parentPid);
            if (handle != IntPtr.Zero)
            {
                try
                {
                    WaitForSingleObject(handle, INFINITE);
                }
                finally
                {
                    CloseHandle(handle);
                }
            }

            if (string.IsNullOrWhiteSpace(recoveryDir)) return 1;
            try
            {
                CrashRecoveryJournal journal = new CrashRecoveryJournal(recoveryDir);
                if (!journal.HasPendingRecords()) return 0;
                GammaEngine.RecoveryJournal = journal;
                StartupRecoveryResult res = journal.AutoResolveStartup();
                if (res != null && (res.RestoredCount > 0 || res.ArchivedCount > 0))
                {
                    Program.Log(string.Format("Watchdog recovered PID {0}: restored={1}, archived={2}",
                        parentPid, res.RestoredCount, res.ArchivedCount));
                }
                return 0;
            }
            catch (Exception ex)
            {
                Program.Log("Watchdog error: " + ex.Message);
                return 1;
            }
        }

        private static int RunRestore(string[] args)
        {
            string recoveryDir = ParseOptionalFlag(args, "--recovery-dir");
            if (string.IsNullOrWhiteSpace(recoveryDir))
                recoveryDir = DefaultRecoveryDir();

            try
            {
                if (!string.IsNullOrWhiteSpace(recoveryDir))
                {
                    CrashRecoveryJournal journal = new CrashRecoveryJournal(recoveryDir);
                    GammaEngine.RecoveryJournal = journal;
                    StartupRecoveryResult res = journal.AutoResolveStartup();
                    if (res != null && (res.RestoredCount > 0 || res.ArchivedCount > 0))
                    {
                        Program.Log(string.Format("CLI --restore WAL: restored={0}, archived={1}",
                            res.RestoredCount, res.ArchivedCount));
                    }
                }
                GammaEngine.Initialize();
                ApplyResult restored = HardwareRuntime.Restore(delegate { return true; });
                Program.Log("CLI --restore finished: success=" + restored.Success + " (" + restored.SummaryMessage + ")");
                return restored.Success ? 0 : 1;
            }
            catch (Exception ex)
            {
                Program.Log("CLI --restore error: " + ex.Message);
                return 1;
            }
        }

        private static int RunTry(string[] args)
        {
            int seconds;
            double gamma, brightness, contrast;
            if (!ParseTryArguments(args, out seconds, out gamma, out brightness, out contrast))
                return 2;

            string recoveryDir = ParseOptionalFlag(args, "--recovery-dir");
            if (string.IsNullOrWhiteSpace(recoveryDir))
                recoveryDir = DefaultRecoveryDir();

            bool applyOk = false;
            bool restoreOk = false;
            try
            {
                if (!string.IsNullOrWhiteSpace(recoveryDir))
                    GammaEngine.RecoveryJournal = new CrashRecoveryJournal(recoveryDir);

                GammaEngine.Initialize();
                ApplyResult applied = HardwareRuntime.Apply(gamma, brightness, contrast, 0, null, delegate { return true; }, AdvancedPresetOptions.Default);
                applyOk = applied.Success;
                Program.Log(string.Format("CLI --try {0}s (gamma={1:0.00}): apply={2} ({3})",
                    seconds, gamma, applied.Success, applied.SummaryMessage));
                if (applied.Success)
                    Thread.Sleep(seconds * 1000);
            }
            catch (Exception ex)
            {
                Program.Log("CLI --try error: " + ex.Message);
            }
            finally
            {
                try
                {
                    ApplyResult restored = HardwareRuntime.Restore(delegate { return true; });
                    restoreOk = restored.Success;
                    Program.Log("CLI --try restore: success=" + restored.Success + " (" + restored.SummaryMessage + ")");
                }
                catch (Exception ex)
                {
                    Program.Log("CLI --try restore error: " + ex.Message);
                }
            }
            return (applyOk && restoreOk) ? 0 : 1;
        }
    }

    /// <summary>
    /// Lazily spawns the external watchdog child ONLY while hardware LUT boost is active,
    /// and cleanly terminates it when returning to neutral baseline (0 idle helper processes).
    /// </summary>
    internal sealed class LazyWatchdogController : IDisposable
    {
        private readonly object gate = new object();
        private Process watchdogProcess;
        private bool disposed;

        internal bool IsRunning
        {
            get
            {
                lock (gate)
                {
                    if (watchdogProcess == null) return false;
                    try { return !watchdogProcess.HasExited; }
                    catch { return false; }
                }
            }
        }

        internal void EnsureRunning(string recoveryDir)
        {
            if (string.IsNullOrWhiteSpace(recoveryDir)) return;
            lock (gate)
            {
                if (disposed) return;
                if (watchdogProcess != null)
                {
                    try
                    {
                        if (!watchdogProcess.HasExited) return;
                    }
                    catch { }
                    try { watchdogProcess.Dispose(); } catch { }
                    watchdogProcess = null;
                }

                try
                {
                    string exePath = Process.GetCurrentProcess().MainModule.FileName;
                    int ownPid = Process.GetCurrentProcess().Id;
                    string arguments = string.Format(CultureInfo.InvariantCulture,
                        "--watchdog {0} --recovery-dir \"{1}\"", ownPid, recoveryDir.TrimEnd('\\'));
                    ProcessStartInfo psi = new ProcessStartInfo(exePath, arguments)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    watchdogProcess = Process.Start(psi);
                    Program.Log("Watchdog spawned lazily for PID " + ownPid);
                }
                catch (Exception ex)
                {
                    Program.Log("Watchdog spawn skipped: " + ex.Message);
                    watchdogProcess = null;
                }
            }
        }

        internal void StopIfRunning()
        {
            lock (gate)
            {
                if (watchdogProcess == null) return;
                try
                {
                    if (!watchdogProcess.HasExited)
                    {
                        watchdogProcess.Kill();
                        watchdogProcess.WaitForExit(1000);
                    }
                }
                catch { }
                finally
                {
                    try { watchdogProcess.Dispose(); } catch { }
                    watchdogProcess = null;
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
            }
            StopIfRunning();
        }
    }
}
