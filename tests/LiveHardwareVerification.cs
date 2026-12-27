using System;
using System.Diagnostics;
using System.Threading;
using VisioNAT;

namespace VisioNAT.Tests
{
    // Explicit opt-in, same exclusion mutex as both app versions, no raw native writes.
    // Focus-loss below tests the session predicate (NOT an actual OS Alt+Tab).
    public static class LiveHardwareVerification
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args == null || Array.IndexOf(args, "--live-gdi") < 0)
            { Console.WriteLine("[SKIP] Explicit --live-gdi required; no hardware writes."); return 0; }
            bool owned;
            using (var mutex = new Mutex(true, "GameColorControl_Universal_Mutex_2026", out owned))
            {
                if (!owned) { Console.WriteLine("[FAIL] Close stable and DEV NatVision before running."); return 2; }
                try { return Run(); }
                finally { mutex.ReleaseMutex(); }
            }
        }
        private static void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            Console.WriteLine("[PASS] " + label);
        }
        private static void WaitState(HardwarePreviewSession session, HardwarePreviewState target, int ms)
        {
            var sw = Stopwatch.StartNew();
            while (session.State != target && session.State != HardwarePreviewState.Failed && sw.ElapsedMilliseconds < ms) Thread.Sleep(10);
            Require(session.State == target, "Session " + target + " in " + sw.ElapsedMilliseconds + "ms (" + session.Detail + ")");
        }
        private static DisplayDiagnosticSample Read(HardwareWorkQueue<ApplyResult> lane, string name, string owner)
        {
            // Completion is signalled only after sampler is off the hardware lane. The
            // result is a detached snapshot, not a live DisplayState/driver handle.
            var signal = new ManualResetEvent(false);
            HardwareDiagnosticsResult result = null;
            Exception error = null;
            bool accepted = lane.TryObserve(delegate(Func<bool> c) { return GammaEngine.ReadDiagnostics(c); }, delegate(HardwareWorkQueue<ApplyResult>.Completion c)
            { error = c.Error; result = c.Result as HardwareDiagnosticsResult; signal.Set(); });
            if (!accepted) { signal.Close(); throw new InvalidOperationException("Read rejected"); }
            // Do not dispose a wait handle if a timed-out native call can still signal it.
            if (!signal.WaitOne(5000)) throw new TimeoutException("Diagnostic read timed out");
            signal.Close();
            if (error != null || result == null || result.Partial) throw new InvalidOperationException("Diagnostic snapshot unavailable", error);
            foreach (var s in result.Displays)
                if ((name == null ? s.IsPrimary : string.Equals(s.DeviceName, name, StringComparison.OrdinalIgnoreCase)) &&
                    (owner == null || string.Equals(owner, s.HardwareId, StringComparison.OrdinalIgnoreCase)))
                {
                    if (s.ReadStatus != DiagnosticReadStatus.Read || s.HdrStatus != DisplayHdrStatus.Sdr || !s.Observed.HasValue)
                        throw new InvalidOperationException("No uniquely identified SDR readback");
                    return s;
                }
            throw new InvalidOperationException("Original physical display unavailable");
        }
        private static int Delta(GammaEngine.RAMP a, GammaEngine.RAMP b) { return LutMath.GetMaxDelta(ref a, ref b); }
        private static int Run()
        {
            GammaEngine.SetBackend(new Win32DisplayBackend());
            var lane = new HardwareWorkQueue<ApplyResult>(delegate(Exception ex) { Console.WriteLine("[ERR] " + ex); });
            DisplayDiagnosticSample initial = null;
            bool success = false;
            try
            {
                using (var session = new HardwarePreviewSession(lane, 3000))
                {
                    session.PrepareOrRetry(); WaitState(session, HardwarePreviewState.Ready, 5000);
                    initial = Read(lane, null, null);
                    Require(initial.Observed.HasValue, "Captured original SDR readback");
                    var baseline = initial.Observed.Value;
                    var options = new AdvancedPresetOptions(50, 35, 5500, 0, false);
                    int allowed = 1;
                    try
                    {
                        Func<bool> focus = delegate { return Interlocked.CompareExchange(ref allowed, 0, 0) == 1; };
                        for (int scenario = 0; scenario < 3; scenario++)
                        {
                            Interlocked.Exchange(ref allowed, 1);
                            Require(session.Start(initial.DeviceName, 1.25, 50, 50, 1, options, focus), "B queued");
                            WaitState(session, HardwarePreviewState.Active, 2000);
                            var b = Read(lane, initial.DeviceName, initial.HardwareId).Observed.Value;
                            Require(Delta(baseline, b) > 0, "B changes LUT");
                            if (scenario == 1) session.Cancel(); // programmatic A
                            if (scenario == 2) Interlocked.Exchange(ref allowed, 0); // simulated focus loss, thread-safe
                            WaitState(session, HardwarePreviewState.Ready, 5500);
                            var a = Read(lane, initial.DeviceName, initial.HardwareId).Observed.Value;
                            Require(Delta(baseline, a) == 0, scenario == 0 ? "Watchdog: exact baseline" : scenario == 1 ? "Programmatic A: exact baseline" : "Focus predicate loss: exact baseline");
                        }
                    }
                    finally { session.DetachForOwnerRestore(); }
                }
                success = true;
            }
            catch (Exception ex) { Console.WriteLine("[FAIL] " + ex); }
            finally
            {
                try
                {
                    lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline);
                    var done = lane.Join();
                    Require(done != null && done.Error == null && done.Result != null && done.Result.Success && !GammaEngine.IsAnyDisplayModified(), "Serialized guarded restore completed");
                    if (initial != null)
                    {
                        // The lane is stopped and the exclusive mutex is still held. Read only.
                        var result = GammaEngine.ReadDiagnostics(delegate { return true; });
                        DisplayDiagnosticSample last = result.Displays.Find(delegate(DisplayDiagnosticSample s)
                        { return string.Equals(initial.HardwareId, s.HardwareId, StringComparison.OrdinalIgnoreCase) && s.ReadStatus == DiagnosticReadStatus.Read; });
                        Require(last != null && last.Observed.HasValue && Delta(initial.Observed.Value, last.Observed.Value) == 0, "Final physical-owner readback matches original baseline");
                    }
                }
                catch (Exception ex) { success = false; Console.WriteLine("[FAIL] Cleanup not verified: " + ex + " — inspect monitor colors before restarting."); }
            }
            Console.WriteLine(success ? "PASS: live A/B session tests; OS focus switch must be tested separately" : "FAIL: live A/B session tests");
            return success ? 0 : 1;
        }
    }
}
