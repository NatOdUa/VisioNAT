using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace VisioNAT
{
    static class Program
    {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern int RegisterWindowMessage(string lpString);

        public static readonly int WM_SHOWME = RegisterWindowMessage("NATVISION_RESTORE_WINDOW_MSG_2026");


        private static Mutex appMutex;
        private static HardwareWorkQueue<ApplyResult> hardwareQueue;
        private static readonly object logGate = new object();
        private static string cachedStorageDir;
        internal static string StorageDirectory
        {
            get
            {
                if (cachedStorageDir != null) return cachedStorageDir;
                string resolved = ResolveStorageDirectory();
                cachedStorageDir = resolved;
                return resolved;
            }
        }
        private static string ResolveStorageDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                if (File.Exists(Path.Combine(baseDir, BuildInfo.ConfigFileName)))
                    return baseDir;
                string probe = Path.Combine(baseDir, ".visio_write_probe_" + Guid.NewGuid().ToString("N"));
                using (FileStream fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.WriteByte(0);
                }
                File.Delete(probe);
                return baseDir;
            }
            catch
            {
                try
                {
                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    if (!string.IsNullOrWhiteSpace(localAppData))
                    {
                        string fallback = Path.Combine(localAppData, "VisioNAT");
                        Directory.CreateDirectory(fallback);
                        return fallback;
                    }
                }
                catch { }
                return baseDir;
            }
        }
        internal static string ConfigPath
        {
            get
            {
                return Path.Combine(StorageDirectory, BuildInfo.ConfigFileName);
            }
        }

        public static void Log(string msg)
        {
            lock (logGate)
            try
            {
                string path = Path.Combine(StorageDirectory, BuildInfo.LogFileName);
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 512 * 1024)
                {
                    try
                    {
                        string bak = path + ".old";
                        File.Copy(path, bak, true);
                        File.Delete(path);
                    }
                    catch { }
                }
                File.AppendAllText(path, string.Format("[{0:yyyy-MM-dd HH:mm:ss.fff}] [PID:{1}] {2}\r\n",
                    DateTime.Now, Process.GetCurrentProcess().Id, msg));
            }
            catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Log("=== " + BuildInfo.DisplayName + " Process Started ===");
            Log("Arguments: " + (args != null && args.Length > 0 ? string.Join(" ", args) : "<none>"));
            Log("BaseDirectory: " + AppDomain.CurrentDomain.BaseDirectory);

            // Configure process awareness before any WinForms HWND or GDI measurement.
            DpiGeometry.Configure(args);

            int cliExit;
            if (WatchdogRunner.TryHandleCli(args, out cliExit))
            {
                Environment.ExitCode = cliExit;
                return;
            }
            SelfUpdater.CleanupStaleTempDirs();

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            bool createdNew;
            try { appMutex = new Mutex(true, BuildInfo.MutexName, out createdNew); }
            catch (Exception ex)
            {
                Log("Cannot claim compatibility mutex: " + ex.Message);
                MessageBox.Show(Localization.Tr("S3InstanceUnavailable"), "VisioNAT", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Environment.ExitCode = 1;
                return;
            }
            Log("Mutex acquired: createdNew = " + createdNew);

            if (!createdNew)
            {
                bool acknowledged = false;
                try { acknowledged = InstanceActivation.TryReveal(WM_SHOWME); }
                catch (Exception ex) { Log("Instance activation: " + ex.Message); }
                Log("Existing instance UI acknowledged: " + acknowledged);
                appMutex.Dispose();
                if (!acknowledged)
                {
                    MessageBox.Show(Localization.Tr("S3InstanceUnavailable"), "VisioNAT", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Environment.ExitCode = 1;
                }
                return;
            }

            try
            {
                // DEV and future production stores are deliberately distinct. Never use the stable INI or journal.
                string recoveryRoot = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(recoveryRoot)) throw new IOException("Local application data unavailable");
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(BuildInfo.RecoveryPath(recoveryRoot));
                hardwareQueue = new HardwareWorkQueue<ApplyResult>(delegate(Exception ex) { Log("Hardware worker: " + ex); });
                AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                {
                    Log("CRITICAL: AppDomain UnhandledException: " + e.ExceptionObject);
                    try
                    {
                        hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                        if (hardwareQueue.JoinForShutdown() == null)
                            Log("Fatal shutdown: native call did not finish; recovery evidence retained");
                    }
                    catch (Exception ex) { Log("Fatal restore: " + ex); }
                };
                Application.ThreadException += (sender, e) =>
                {
                    Log("CRITICAL: Application ThreadException: " + e.Exception);
                    // Reject all subsequent boost requests. Terminal restore is serialized
                    // with any in-flight native write. User must restart after fatal error.
                    hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                    MessageBox.Show(Localization.Tr("ErrHardwareStopped"),
                        "VisioNAT", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Environment.ExitCode = 1;
                    Application.Exit();
                };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                bool startMinimized = false;
                bool exportMatrix = false;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "-minimized", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(a, "/minimized", StringComparison.OrdinalIgnoreCase))
                        {
                            startMinimized = true;
                        }
                        else if (string.Equals(a, "--export-matrix", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(a, "-export-matrix", StringComparison.OrdinalIgnoreCase))
                        {
                            exportMatrix = true;
                        }
                    }
                }
                Log("startMinimized = " + startMinimized + ", exportMatrix = " + exportMatrix);

                Log("Instantiating MainForm...");
                MainForm mainForm = new MainForm(startMinimized, exportMatrix, hardwareQueue);
                Log("MainForm instantiated. Running Application.Run()...");
                Application.Run(mainForm);
                Log("Application.Run exited cleanly.");
            }
            catch (Exception ex)
            {
                Log("CRITICAL EXCEPTION in Main(): " + ex.ToString());
                Environment.ExitCode = 1;
                if (hardwareQueue != null) hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                MessageBox.Show(string.Format(Localization.Tr("ErrFatalBody"), ex.Message), Localization.Tr("ErrFatalTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                bool timedOut = false;
                try
                {
                    if (hardwareQueue != null)
                    {
                        hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                        var done = hardwareQueue.JoinForShutdown();
                        timedOut = done == null;
                        if (done == null || done.Error != null || done.Result == null || !done.Result.Success)
                            Log("Final hardware restoration not verified");
                    }
                }
                catch (Exception ex) { Log("Final restore failed: " + ex); }
                // After timeout, keep the single-instance mutex owned until
                // process/thread exit. A background native call might still be active.
                Log(timedOut ? "Shutdown timed out; mutex retained until process exit" : "VisioNAT process ending. Mutex released.");
                if (appMutex != null && !timedOut)
                {
                    try { appMutex.ReleaseMutex(); } catch (ApplicationException) { }
                    appMutex.Dispose();
                }
            }
        }
    }
}
