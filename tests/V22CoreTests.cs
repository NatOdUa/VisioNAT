using System;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using VisioNAT;

namespace VisioNAT.Tests
{
    // Separate process from the accepted test runner: no real GDI writes, all
    // native operations come from FakeDisplayBackend or BlockingBackend.
    internal static class V22CoreTests
    {
        private static int failures, passed;
        private static void Check(bool ok, string msg)
        {
            Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + msg);
            if (ok) passed++; else failures++;
        }
        private static void Require(bool ok, string msg)
        {
            if (!ok) throw new InvalidOperationException(msg);
        }
        private static void Wait(WaitHandle e, string label)
        { Require(e.WaitOne(10000), "Timed out: " + label); }
        private static int Delta(GammaEngine.RAMP a, GammaEngine.RAMP b)
        { return LutMath.GetMaxDelta(ref a, ref b); }

        private static void QueueOrdering()
        {
            var events = new List<string>();
            var entered = new ManualResetEvent(false);
            var release = new ManualResetEvent(false);
            var finished = new ManualResetEvent(false);
            var q = new HardwareWorkQueue<int>(null);
            bool oldCancelled = false;
            long newest = -1;
            try
            {
                q.Submit(false, delegate(Func<bool> current)
                {
                    events.Add("active"); entered.Set(); Wait(release, "release active");
                    oldCancelled = !current(); return 1;
                }, null);
                Wait(entered, "first work starts");
                for (int i = 0; i < 1000; i++)
                    q.Submit(false, delegate(Func<bool> current) { events.Add("unexpected"); return 0; }, null);
                q.Submit(true, delegate(Func<bool> current) { events.Add("restore"); return 2; }, null);
                newest = q.Submit(false, delegate(Func<bool> current) { events.Add("latest"); return 3; },
                    delegate(HardwareWorkQueue<int>.Completion c) { finished.Set(); });
                release.Set(); Wait(finished, "latest completion");
                Check(oldCancelled, "Queue: superseded running command sees cancellation");
                Check(string.Join(",", events.ToArray()) == "active,restore,latest", "Queue: 1000 updates coalesced; restore precedes latest apply");
                Check(q.IsCurrent(newest), "Queue: final generation current before shutdown");
            }
            finally
            {
                release.Set();
                q.SealAndRestore(delegate(Func<bool> current) { events.Add("terminal"); return 4; });
                Check(q.Submit(false, delegate(Func<bool> current) { return 99; }, null) == -1, "Queue: sealed rejects new apply");
                var t = q.Join();
                Check(t != null && t.Error == null && t.Result == 4, "Queue: terminal restore completes and joins");
                entered.Close(); release.Close(); finished.Close();
            }
        }

        private static void QueueErrors()
        {
            var first = new ManualResetEvent(false);
            var next = new ManualResetEvent(false);
            var q = new HardwareWorkQueue<int>(null);
            Exception observed = null;
            int value = 0;
            try
            {
                q.Submit(false, delegate(Func<bool> current) { throw new InvalidOperationException("injected"); },
                    delegate(HardwareWorkQueue<int>.Completion c) { observed = c.Error; first.Set(); });
                Wait(first, "error callback");
                q.Submit(true, delegate(Func<bool> current) { return 7; },
                    delegate(HardwareWorkQueue<int>.Completion c) { value = c.Result; next.Set(); });
                Wait(next, "following restore");
                Check(observed is InvalidOperationException, "Queue: error reaches completion");
                Check(value == 7, "Queue: exception does not kill subsequent restore");
            }
            finally
            {
                q.SealAndRestore(delegate(Func<bool> current) { return 0; }); q.Join();
                first.Close(); next.Close();
            }
        }

        private sealed class BlockingBackend : IDisplayBackend
        {
            internal readonly FakeDisplayBackend Inner = new FakeDisplayBackend();
            internal readonly ManualResetEvent Entered = new ManualResetEvent(false);
            internal readonly ManualResetEvent Release = new ManualResetEvent(false);
            private int calls;
            internal readonly List<int> WriterThreads = new List<int>();
            public List<DisplayDeviceInfo> EnumerateDisplays() { return Inner.EnumerateDisplays(); }
            public IntPtr CreateDisplayDC(string name) { return Inner.CreateDisplayDC(name); }
            public void DeleteDisplayDC(IntPtr dc) { Inner.DeleteDisplayDC(dc); }
            public bool GetDeviceGammaRamp(IntPtr dc, ref GammaEngine.RAMP ramp) { return Inner.GetDeviceGammaRamp(dc, ref ramp); }
            public int QueryDisplayConfigHdr(string name, out bool hdr) { return Inner.QueryDisplayConfigHdr(name, out hdr); }
            public bool SetDeviceGammaRamp(IntPtr dc, ref GammaEngine.RAMP ramp)
            {
                WriterThreads.Add(Thread.CurrentThread.ManagedThreadId);
                if (Interlocked.Increment(ref calls) == 1) { Entered.Set(); Wait(Release, "driver released"); }
                return Inner.SetDeviceGammaRamp(dc, ref ramp);
            }
        }

        private static void NativeLaneRegression()
        {
            var backend = new BlockingBackend();
            GammaEngine.SetBackend(backend);
            var a = LutMath.BuildRamp(1.05, 50, 50, 0);
            var b = LutMath.BuildRamp(0.95, 50, 50, 0);
            backend.Inner.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref a);
            backend.Inner.Displays[@"\\.\DISPLAY2"].HardwareRamp = LutMath.CloneRamp(ref b);
            var done = new ManualResetEvent(false);
            var q = new HardwareWorkQueue<ApplyResult>(null);
            bool restored = false;
            try
            {
                // Cancellation before touching a device must be a zero-write operation.
                var x = LutMath.BuildRamp(1.75, 50, 50, 1);
                Check(!GammaEngine.ApplyCustomRamp(ref x, null, delegate { return false; }).Success && backend.Inner.SetRampCount == 0,
                      "Engine: cancelled command makes zero writes");
                q.Submit(false, delegate(Func<bool> current) { return HardwareRuntime.Apply(1.75, 50, 50, 1, null, current); }, null);
                Wait(backend.Entered, "native write entered");
                // UI would submit these without waiting on the worker. The final barrier
                // supersedes all queued boosts even though one native call is in flight.
                for (int i = 0; i < 100; i++)
                    q.Submit(false, delegate(Func<bool> current) { return HardwareRuntime.Apply(1.9, 50, 50, 0, null, current); }, null);
                q.Submit(true, HardwareRuntime.Restore, delegate(HardwareWorkQueue<ApplyResult>.Completion c)
                { restored = c.Error == null && c.Result != null && c.Result.Success; done.Set(); });
                backend.Release.Set(); Wait(done, "restore barrier");
                Check(restored, "Engine: restore after in-flight native call verified");
                Check(backend.Inner.SetRampCount == 2, "Engine: one in-flight boost plus one restore; no stale second-display or pending boost writes");
                Check(Delta(a, backend.Inner.Displays[@"\\.\DISPLAY1"].HardwareRamp) == 0 &&
                    Delta(b, backend.Inner.Displays[@"\\.\DISPLAY2"].HardwareRamp) == 0, "Engine: each display retains its own baseline");
                Check(!GammaEngine.IsAnyDisplayModified(), "Engine: no dirty owners after confirmed restoration");
                Check(backend.WriterThreads.Count == 2 && backend.WriterThreads[0] == backend.WriterThreads[1] &&
                    backend.WriterThreads[0] != Thread.CurrentThread.ManagedThreadId, "Engine: all writes on one non-caller thread");
            }
            finally
            {
                backend.Release.Set(); q.SealAndRestore(HardwareRuntime.Restore); q.Join();
                backend.Entered.Close(); backend.Release.Close(); done.Close();
            }
        }

        private static void PumpUntil(Func<bool> done, string label)
        {
            var timer = Stopwatch.StartNew();
            while (!done() && timer.ElapsedMilliseconds < 10000)
            { Application.DoEvents(); Thread.Sleep(10); }
            Require(done(), "UI timeout: " + label);
        }

        private static void AsyncFormLifecycle()
        {
            var fake = new FakeDisplayBackend();
            // Use unique IDs so no cached fake display identity is carried between tests.
            fake.Displays[@"\\.\DISPLAY1"].HardwareId = "V22_UI_A";
            fake.Displays[@"\\.\DISPLAY2"].HardwareId = "V22_UI_B";
            GammaEngine.SetBackend(fake);
            var q = new HardwareWorkQueue<ApplyResult>(null);
            MainForm form = null;
            try
            {
                form = new MainForm(true, false, q, TestHotkeys.Create);
                var pm = form.GetProfileManagerForTesting();
                var watcher = form.GetGameWatcherForTesting();
                var hk = form.GetHotkeyManagerForTesting();
                Check(hk.IsRegistered, "UI lane: hotkeys registered with injected fake backend");
                pm.AutoDetectGames = false;
                watcher.Stop();
                pm.AllowDesktopBoost = true;
                pm.DisplayTargetMode = 1;
                var desktop = pm.GetDesktopProfile();
                desktop.GetActivePreset().Gamma = 1.35;
                form.SetStateForTesting(desktop, null, true);
                form.ReconcileHardware("V22FakeDesktop");
                PumpUntil(delegate { return GammaEngine.IsAnyDisplayModified(); }, "desktop apply");
                form.HandleHotkeyForTesting(HotkeyManager.HK_TOGGLE);
                PumpUntil(delegate { return !GammaEngine.IsAnyDisplayModified(); }, "master off restore");
                Check(!GammaEngine.IsAnyDisplayModified(), "UI lane: async master OFF restores both fake displays");
                var tbGammaField = typeof(MainForm).GetField("tbGamma", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var tbGammaCtrl = (DarkTrackBar)tbGammaField.GetValue(form);
                tbGammaCtrl.Value = 172;
                form.HandleHotkeyForTesting(HotkeyManager.HK_TOGGLE);
                PumpUntil(delegate { return GammaEngine.IsAnyDisplayModified(); }, "master on apply unsaved slider");
                var expectedDirtyRamp = LutMath.BuildRamp(1.72, 50, 50, 0);
                Check(LutMath.AreRampsEqual(ref fake.Displays[@"\\.\DISPLAY1"].HardwareRamp, ref expectedDirtyRamp, 2),
                    "UI lane: toggling Master ON immediately applies unsaved editor slider values");
                tbGammaCtrl.Value = 135;
                PumpUntil(delegate { var r135 = LutMath.BuildRamp(1.35, 50, 50, 0); return LutMath.AreRampsEqual(ref fake.Displays[@"\\.\DISPLAY1"].HardwareRamp, ref r135, 2); }, "restore slider to 1.35");
                fake.Displays[@"\\.\DISPLAY1"].FailWrite = true;
                fake.Displays[@"\\.\DISPLAY2"].FailWrite = true;
                int confirmations = 0;
                form.ConfirmExitForTesting = delegate { confirmations++; return false; };
                form.ExitApplication();
                PumpUntil(delegate { return confirmations == 1 && !form.IsClosingPendingForTesting; }, "cancel exit");
                Check(!form.IsDisposed && !watcher.IsDisposed && form.GetHotkeyManagerForTesting() == hk && hk.IsRegistered,
                    "UI lane: cancelled exit keeps watcher/hotkey manager alive");
                Check(GammaEngine.IsAnyDisplayModified(), "UI lane: failed restore preserves dirty state after canceled close");
                fake.Displays[@"\\.\DISPLAY1"].FailWrite = false;
                fake.Displays[@"\\.\DISPLAY2"].FailWrite = false;
                form.HandleHotkeyForTesting(HotkeyManager.HK_TOGGLE);
                PumpUntil(delegate { return !GammaEngine.IsAnyDisplayModified(); }, "hotkey after canceled exit");
                Check(!form.GetMasterToggleForTesting(), "UI lane: master hotkey still reconciles after canceled exit");
                form.ExitApplication();
                PumpUntil(delegate { return form.IsDisposed; }, "confirmed close");
                Check(confirmations == 1 && !GammaEngine.IsAnyDisplayModified(), "UI lane: successful retry closes without second warning");
            }
            finally
            {
                fake.Displays[@"\\.\DISPLAY1"].FailWrite = false;
                fake.Displays[@"\\.\DISPLAY2"].FailWrite = false;
                q.SealAndRestore(HardwareRuntime.Restore); q.Join();
                if (form != null && !form.IsDisposed)
                {
                    form.GetHotkeyManagerForTesting().UnregisterAll();
                    form.GetGameWatcherForTesting().Dispose();
                    Application.RemoveMessageFilter(form);
                    form.Dispose();
                }
            }
        }

        private static void InteractiveExitTimeoutScenario(bool forceExit)
        {
            var fake = new FakeDisplayBackend();
            fake.Displays[@"\\.\DISPLAY1"].HardwareId = "STAGE1_EXIT_A_" + forceExit;
            fake.Displays[@"\\.\DISPLAY2"].HardwareId = "STAGE1_EXIT_B_" + forceExit;
            GammaEngine.SetBackend(fake);
            var q = new HardwareWorkQueue<ApplyResult>(null);
            var entered = new ManualResetEvent(false);
            var release = new ManualResetEvent(false);
            MainForm form = null;
            try
            {
                form = new MainForm(true, false, q, TestHotkeys.Create);
                form.GetGameWatcherForTesting().Stop();
                form.GetProfileManagerForTesting().AutoDetectGames = false;
                q.Submit(false, delegate(Func<bool> current)
                {
                    entered.Set(); release.WaitOne(); return new ApplyResult(true, "Delayed native fixture");
                }, null);
                Wait(entered, "native fixture entered");
                int prompts = 0;
                form.ConfirmExitTimeoutForTesting = delegate
                {
                    prompts++;
                    if (!forceExit) release.Set();
                    return forceExit;
                };
                form.ExitApplication();
                PumpUntil(delegate { return form.IsDisposed; }, "interactive exit after hardware timeout");
                if (forceExit)
                    Check(prompts == 1 && q.IsSealed && q.JoinForShutdown() == null,
                        "A06 slow interactive close prompts, seals queue, bounds final wait");
                else
                    Check(prompts == 1 && !q.IsSealed && !GammaEngine.IsAnyDisplayModified(),
                        "A06 wait choice closes on later verified restoration without force sealing");
            }
            finally
            {
                release.Set(); q.SealAndRestore(HardwareRuntime.Restore); q.Join();
                if (form != null && !form.IsDisposed)
                {
                    form.GetHotkeyManagerForTesting().UnregisterAll();
                    form.GetGameWatcherForTesting().Dispose();
                    Application.RemoveMessageFilter(form); form.Dispose();
                }
                entered.Dispose(); release.Dispose();
            }
        }

        private static void InteractiveExitTimeout()
        {
            InteractiveExitTimeoutScenario(false);
            InteractiveExitTimeoutScenario(true);
        }

        private static void Mathematics()
        {
            var neutral = LutMath.BuildLinearRamp();
            var baseline = LutMath.BuildLinearRamp();
            for (int i = 0; i < 256; i++)
            {
                baseline.Red[i] = (ushort)Math.Round(Math.Pow(i / 255.0, 1.1) * 63000);
                baseline.Green[i] = (ushort)Math.Round(Math.Pow(i / 255.0, 1.2) * 61000);
                baseline.Blue[i] = (ushort)Math.Round(Math.Pow(i / 255.0, 0.9) * 59000);
            }
            var composed = AdvancedLutMath.ComposeCalibration(ref baseline, ref neutral);
            Check(Delta(composed, baseline) == 0, "Math: calibration-neutral identity preserves asymmetric RGB exactly");
            bool legacy = true, valid = true;
            foreach (double g in new double[] { 0.5, 1, 1.75, 3 })
                foreach (double br in new double[] { 0, 50, 100 })
                    foreach (double c in new double[] { 0, 50, 100 })
                        for (int mode = 0; mode <= 1; mode++)
                        {
                            var old = LutMath.BuildRamp(g, br, c, mode);
                            var current = AdvancedLutMath.BuildCorrection(g, br, c, mode, 0, .45, 6500);
                            legacy &= Delta(old, current) == 0;
                            var boost = AdvancedLutMath.BuildCorrection(g, br, c, mode, 1, .45, 4500);
                            valid &= AdvancedLutMath.IsMonotone(ref boost);
                        }
            Check(legacy, "Math: legacy presets byte-identical when enhancements off (72 combinations)");
            Check(valid, "Math: enhanced LUT monotonic across legacy parameter extremes");
            bool shadows = true;
            foreach (double cutoff in new double[] { .25, .35, .50 })
                foreach (double strength in new double[] { 0, .5, 1 })
                {
                    double previous = -1;
                    for (int i = 0; i <= 4096; i++)
                    {
                        double v = i / 4096.0, y = AdvancedLutMath.ShadowValue(v, strength, cutoff);
                        shadows &= y >= previous && y >= v && y <= 1 && (v < cutoff || y == v);
                        previous = y;
                    }
                }
            Check(shadows, "Math: monotone shadow-only boost; unchanged above cutoff");
            var target = AdvancedLutMath.BuildCorrection(1.2, 50, 50, 0, .6, .45, 4500);
            var composed1 = AdvancedLutMath.ComposeCalibration(ref baseline, ref target);
            var composed2 = AdvancedLutMath.ComposeCalibration(ref baseline, ref target);
            Check(Delta(composed1, composed2) == 0 && Delta(composed1, target) != 0, "Math: deterministic non-cumulative per-display composition");
            var first = AdvancedLutMath.Interpolate(ref baseline, ref target, 0);
            var middle = AdvancedLutMath.Interpolate(ref baseline, ref target, .5);
            var last = AdvancedLutMath.Interpolate(ref baseline, ref target, 1);
            Check(Delta(first, baseline) == 0 && Delta(last, target) == 0 && AdvancedLutMath.IsMonotone(ref middle), "Math: interpolation endpoints exact, midway LUT monotone");
            var warm = AdvancedLutMath.WarmthGains(4500);
            var cool = AdvancedLutMath.WarmthGains(6500);
            Check(warm[0] == 1 && warm[1] < 1 && warm[2] < warm[1] && cool[0] == 1 && cool[1] == 1 && cool[2] == 1,
                "Math: warmth neutral at 6500, reduces blue without red amplification");
            Check(AdvancedLutMath.TransitionWriteBudget(0, 0) == 1 && AdvancedLutMath.TransitionWriteBudget(300, 200) == 1 &&
                AdvancedLutMath.TransitionWriteBudget(500, 0) == 8, "Math: adaptive write budget bounded, slow hardware uses single write");
            bool rejected = false;
            try { AdvancedLutMath.ShadowValue(double.NaN, 1, .4); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "Math: rejects nonfinite input");
        }

        private static void AdvancedConfigRoundTrip()
        {
            string dir = Path.Combine(Path.GetTempPath(), "NatVision-V22-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "profiles.dev.ini");
            try
            {
                File.WriteAllText(path, "[Game:TestV22]\nExe=notepad.exe\nSelectedPreset=Legacy\nPreset:Legacy=1.25,50,60,1\n");
                var manager = new ProfileManager(path); manager.Load();
                var game = manager.Games.Find(delegate(GameProfile g) { return g.Name == "TestV22"; });
                Require(game != null, "test profile loads");
                var legacy = game.GetActivePreset();
                Check(legacy.Advanced.IsDefault && legacy.CurveMode == 1, "Advanced config: legacy S-curve loads with neutral defaults");
                var advanced = new AdvancedPresetOptions(75, 35, 5100, 300, true);
                game.Presets.Add(new ColorPreset("Advanced", 1.35, 52, 60, 1) { Advanced = advanced });
                manager.Save();
                var saved = File.ReadAllText(path);
                Check(saved.Contains("Preset:Legacy=1.25,50,60,1") && !saved.Contains("Preset:Legacy=1.25,50,60,1,"), "Advanced config: legacy record is not expanded");
                Check(saved.Contains("Preset:Advanced=1.35,52,60,1,75,35,5100,300,1"), "Advanced config: invariant extended record");
                var reload = new ProfileManager(path); reload.Load();
                var reloadedGame = reload.Games.Find(delegate(GameProfile g) { return g.Name == "TestV22"; });
                Require(reloadedGame != null, "reloaded profile exists");
                var reloaded = reloadedGame.Presets.Find(delegate(ColorPreset p) { return p.Name == "Advanced"; });
                Check(reloaded != null && reloaded.Advanced.Suffix(",") == advanced.Suffix(",") && reloaded.CurveMode == 1, "Advanced config: all options survive INI roundtrip");
                string share = "GCC:P:Test:1.25:50:60:1" + advanced.Suffix(":");
                Check(AdvancedPresetOptions.FromFields(share.Split(':'), 7).Suffix(",") == advanced.Suffix(","), "Advanced config: share suffix roundtrip");
                Check(AdvancedPresetOptions.FromFields("1,2,3".Split(','), 0).IsDefault &&
                    AdvancedPresetOptions.FromFields("90,35,99999,100,1".Split(','), 0).IsDefault &&
                    AdvancedPresetOptions.FromFields("90,35,5000,100,2".Split(','), 0).IsDefault,
                    "Advanced config: truncated, invalid and out-of-range extension fails to neutral defaults");
                using (var dialog = new AdvancedPresetDialog(reloaded, 1.35, 52, 60, 1))
                    Check(dialog.Options.Suffix(",") == advanced.Suffix(","), "Advanced editor: control initialization matches saved preset");
                // The graph represents the nominal correction, not an observed physical LUT.
                using (var graph = new LutCurveViewer())
                {
                    graph.SetParameters(1, 50, 50, 0, advanced);
                    Check(Math.Abs(graph.CalculateLutValue(.1) - AdvancedLutMath.ShadowValue(.1, .75, .35)) < 1e-8,
                        "Advanced graph: matches the shadow math before monitor calibration");
                }
            }
            finally { Directory.Delete(dir, true); }
        }

        private sealed class TransitionBackend : IDisplayBackend
        {
            internal readonly FakeDisplayBackend Inner = new FakeDisplayBackend();
            internal readonly List<GammaEngine.RAMP> Writes = new List<GammaEngine.RAMP>();
            internal readonly List<IntPtr> Targets = new List<IntPtr>();
            internal Action AfterWrite;
            internal Action AfterRead;
            public List<DisplayDeviceInfo> EnumerateDisplays() { return Inner.EnumerateDisplays(); }
            public IntPtr CreateDisplayDC(string name) { return Inner.CreateDisplayDC(name); }
            public void DeleteDisplayDC(IntPtr dc) { Inner.DeleteDisplayDC(dc); }
            public bool GetDeviceGammaRamp(IntPtr dc, ref GammaEngine.RAMP ramp) { bool ok = Inner.GetDeviceGammaRamp(dc, ref ramp); if (AfterRead != null) AfterRead(); return ok; }
            public int QueryDisplayConfigHdr(string name, out bool hdr) { return Inner.QueryDisplayConfigHdr(name, out hdr); }
            public bool SetDeviceGammaRamp(IntPtr dc, ref GammaEngine.RAMP ramp)
            {
                Writes.Add(LutMath.CloneRamp(ref ramp)); Targets.Add(dc);
                bool ok = Inner.SetDeviceGammaRamp(dc, ref ramp);
                if (AfterWrite != null) AfterWrite();
                return ok;
            }
        }

        private static void AdvancedHardwareTransitions()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var backend = new TransitionBackend();
            backend.Inner.Displays[d1].HardwareId = "V22_ADV_A";
            backend.Inner.Displays[d2].HardwareId = "V22_ADV_B";
            var a = LutMath.BuildRamp(1.07, 50, 50, 0);
            var b = LutMath.BuildRamp(.93, 50, 50, 0);
            backend.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref a);
            backend.Inner.Displays[d2].HardwareRamp = LutMath.CloneRamp(ref b);
            var opts = new AdvancedPresetOptions(65, 45, 5500, 0, true);
            var smooth = new AdvancedPresetOptions(65, 45, 5500, 500, true);
            var desired = AdvancedLutMath.BuildCorrection(1.35, 50, 50, 0, .65, .45, 5500);
            var expectedA = AdvancedLutMath.ComposeCalibration(ref a, ref desired);
            var expectedB = AdvancedLutMath.ComposeCalibration(ref b, ref desired);
            GammaEngine.SetBackend(backend);
            try
            {
                Check(HardwareRuntime.Apply(1.35, 50, 50, 0, null, delegate { return true; }, opts).Success,
                    "Advanced path: two-display composition applies");
                Check(Delta(expectedA, backend.Inner.Displays[d1].HardwareRamp) == 0 && Delta(expectedB, backend.Inner.Displays[d2].HardwareRamp) == 0,
                    "Advanced path: each monitor uses its own baseline");
                HardwareRuntime.Apply(1.35, 50, 50, 0, null, delegate { return true; }, opts);
                Check(Delta(expectedA, backend.Inner.Displays[d1].HardwareRamp) == 0 && Delta(expectedB, backend.Inner.Displays[d2].HardwareRamp) == 0,
                    "Advanced path: repeated application does not accumulate correction");
                Require(GammaEngine.RestoreAllDisplays(), "restore both composed displays");
                Check(Delta(a, backend.Inner.Displays[d1].HardwareRamp) == 0 && Delta(b, backend.Inner.Displays[d2].HardwareRamp) == 0,
                    "Advanced path: baseline preserved exactly after both restores");

                // Deterministic fake timing; driver-based budget starts with measured/known latency.
                GammaEngine.GetDisplayState(d1).LastWriteMilliseconds = 1;
                backend.Writes.Clear(); backend.Targets.Clear();
                Check(HardwareRuntime.Apply(1.35, 50, 50, 0, d1, delegate { return true; }, smooth).Success,
                    "Smooth: complete transition succeeds");
                Check(backend.Writes.Count >= 2 && backend.Writes.Count <= 8 && Delta(expectedA, backend.Writes[backend.Writes.Count - 1]) == 0,
                    "Smooth: bounded steps and exact final target");
                bool monotone = true;
                foreach (var x in backend.Writes) { var copy = x; monotone &= AdvancedLutMath.IsMonotone(ref copy); }
                Check(monotone && Delta(a, backend.Inner.Displays[d1].HardwareRamp) != 0, "Smooth: all intermediate ramps monotone");
                int beforeRestore = backend.Writes.Count;
                Require(GammaEngine.RestoreAllDisplays(), "instant restore");
                Check(backend.Writes.Count == beforeRestore + 1 && Delta(a, backend.Inner.Displays[d1].HardwareRamp) == 0,
                    "Smooth: restore writes baseline once, never animates");

                bool current = true;
                backend.Writes.Clear(); backend.AfterWrite = delegate { current = false; };
                Check(!HardwareRuntime.Apply(1.35, 50, 50, 0, d1, delegate { return current; }, smooth).Success && backend.Writes.Count == 1,
                    "Smooth: cancellation after first write produces no subsequent writes");
                backend.AfterWrite = null;
                Require(GammaEngine.RestoreAllDisplays(), "restore after cancellation");
                Check(Delta(a, backend.Inner.Displays[d1].HardwareRamp) == 0, "Smooth: cancelled transition retains original baseline");

                backend.Writes.Clear(); backend.AfterWrite = delegate { backend.Inner.Displays[d1].IsHdr = true; };
                Check(!HardwareRuntime.Apply(1.35, 50, 50, 0, d1, delegate { return true; }, smooth).Success && backend.Writes.Count == 1,
                    "Smooth: HDR switch immediately stops further transition writes");
                backend.AfterWrite = null; backend.Inner.Displays[d1].IsHdr = false;
                Require(GammaEngine.RestoreAllDisplays(), "restore after HDR leaves");

                backend.Writes.Clear(); backend.AfterWrite = delegate { backend.Inner.Displays[d1].HardwareId = ""; };
                Check(!HardwareRuntime.Apply(1.35, 50, 50, 0, d1, delegate { return true; }, smooth).Success && backend.Writes.Count == 1,
                    "Smooth: identity loss stops further writes");
                backend.AfterWrite = null;
                int count = backend.Writes.Count;
                Check(!GammaEngine.RestoreAllDisplays() && backend.Writes.Count == count && GammaEngine.IsAnyDisplayModified(),
                    "Smooth: deferred restore after identity loss retains dirty owner");
                backend.Inner.Displays[d1].HardwareId = "V22_ADV_A";
                Require(GammaEngine.RestoreAllDisplays(), "restore after identity returns");
                Check(Delta(a, backend.Inner.Displays[d1].HardwareRamp) == 0 && !GammaEngine.IsAnyDisplayModified(),
                    "Smooth: returning owner restores exactly");

                Require(HardwareRuntime.Apply(1.35, 50, 50, 0, d2, delegate { return true; }, opts).Success, "apply old target");
                backend.Writes.Clear(); backend.Targets.Clear();
                Require(HardwareRuntime.Apply(1.35, 50, 50, 0, d1, delegate { return true; }, smooth).Success, "switch target");
                Check(backend.Targets[0] == backend.Inner.Displays[d2].HDC && Delta(backend.Writes[0], b) == 0,
                    "Smooth: previous monitor restored BEFORE new target transitions");
            }
            finally
            {
                backend.AfterWrite = null;
                backend.Inner.Displays[d1].IsHdr = false;
                backend.Inner.Displays[d1].HardwareId = "V22_ADV_A";
                Check(GammaEngine.RestoreAllDisplays(), "Advanced tests: cleanup verified");
            }
        }

        private static void SmoothQueueBarrier()
        {
            const string name = @"\\.\DISPLAY1";
            var backend = new BlockingBackend();
            backend.Inner.Displays[name].HardwareId = "V22_SMOOTH_QUEUE_A";
            backend.Inner.Displays[@"\\.\DISPLAY2"].HardwareId = "V22_SMOOTH_QUEUE_B";
            GammaEngine.SetBackend(backend);
            var baseline = LutMath.CloneRamp(ref backend.Inner.Displays[name].HardwareRamp);
            var options = new AdvancedPresetOptions(60, 40, 5600, 500, true);
            var done = new ManualResetEvent(false);
            var queue = new HardwareWorkQueue<ApplyResult>(null);
            bool restored = false;
            try
            {
                queue.Submit(false, delegate(Func<bool> current) { return HardwareRuntime.Apply(1.35, 50, 50, 0, name, current, options); }, null);
                Wait(backend.Entered, "first transition write entered driver");
                queue.Submit(true, HardwareRuntime.Restore, delegate(HardwareWorkQueue<ApplyResult>.Completion result)
                { restored = result.Error == null && result.Result != null && result.Result.Success; done.Set(); });
                backend.Release.Set(); Wait(done, "restore after smooth cancellation");
                Check(restored && backend.Inner.SetRampCount == 2 && Delta(baseline, backend.Inner.Displays[name].HardwareRamp) == 0,
                    "Smooth queue: one in-flight transition write then one restore; no stale animation writes");
            }
            finally
            {
                backend.Release.Set(); queue.SealAndRestore(HardwareRuntime.Restore); queue.Join();
                backend.Entered.Close(); backend.Release.Close(); done.Close();
            }
        }

        // These tests use an isolated fake backend and the real preview controller/queue.
        // No WinForms message pump is involved: expiry must work even if UI stalls.
        private static void WaitPreview(HardwarePreviewSession session, HardwarePreviewState state, string label)
        {
            var t = Stopwatch.StartNew();
            while (session.State != state && t.ElapsedMilliseconds < 5000) Thread.Sleep(5);
            Require(session.State == state, label + ": expected " + state + ", got " + session.State + " (" + session.Detail + ")");
        }

        private static void HardwarePreviewLifecycle()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var fake = new FakeDisplayBackend();
            fake.Displays[d1].HardwareId = "V22_PREVIEW_A";
            fake.Displays[d2].HardwareId = "V22_PREVIEW_B";
            var a = LutMath.BuildRamp(1.06, 50, 50, 0);
            var b = LutMath.BuildRamp(.93, 50, 50, 0);
            fake.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref a);
            fake.Displays[d2].HardwareRamp = LutMath.CloneRamp(ref b);
            GammaEngine.SetBackend(fake);
            var lane = new HardwareWorkQueue<ApplyResult>(null);
            var session = new HardwarePreviewSession(lane, 1500);
            int allowed = 1;
            Func<bool> focused = delegate { return Interlocked.CompareExchange(ref allowed, 0, 0) == 1; };
            var options = new AdvancedPresetOptions(55, 40, 5500, 500, true);
            try
            {
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "prepare A");
                Check(fake.SetRampCount == 0, "Preview: opening a clean editor does not write calibration");
                Check(!session.Start(null, 1.45, 50, 50, 0, options, focused), "Preview: unresolved target rejected");
                Require(session.Start(d1, 1.45, 50, 50, 0, options, focused), "start B");
                WaitPreview(session, HardwarePreviewState.Active, "apply B");
                Check(fake.SetRampCount == 1 && Delta(a, fake.Displays[d1].HardwareRamp) > 0,
                    "Preview: one immediate B write, no Smooth Apply animation");
                Check(Delta(b, fake.Displays[d2].HardwareRamp) == 0, "Preview: non-target display untouched");
                Check(!session.Start(d1, 1.6, 50, 50, 0, options, focused), "Preview: repeated B cannot extend lease");
                WaitPreview(session, HardwarePreviewState.Ready, "watchdog automatic rollback (no UI pump)");
                Check(fake.SetRampCount == 2 && Delta(a, fake.Displays[d1].HardwareRamp) == 0 && !GammaEngine.IsAnyDisplayModified(),
                    "Preview: watchdog restores exact baseline on expiry without UI pump");
                Require(session.Start(d1, 1.45, 50, 50, 0, options, focused), "restart B");
                WaitPreview(session, HardwarePreviewState.Active, "B before lost focus");
                Interlocked.Exchange(ref allowed, 0);
                WaitPreview(session, HardwarePreviewState.Ready, "native guard lost focus");
                Check(Delta(a, fake.Displays[d1].HardwareRamp) == 0, "Preview: lost foreground restores A without waiting for WinForms events");
                Check(!session.Start(d1, 1.45, 50, 50, 0, options, focused), "Preview: unfocused B rejected");
                Interlocked.Exchange(ref allowed, 1);
                Require(session.Start(d1, 1.45, 50, 50, 0, options, focused), "B before explicit A");
                WaitPreview(session, HardwarePreviewState.Active, "B before A click");
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "explicit A");
                Check(Delta(a, fake.Displays[d1].HardwareRamp) == 0, "Preview: explicit A restores original colors");
            }
            finally { session.Dispose(); lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline); lane.Join(); }
        }

        private static void PreviewExpiryWhileNativeBlocked()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var backend = new BlockingBackend();
            backend.Inner.Displays[d1].HardwareId = "V22_PREVIEW_BLOCK_A";
            backend.Inner.Displays[d2].HardwareId = "V22_PREVIEW_BLOCK_B";
            var baseline = LutMath.CloneRamp(ref backend.Inner.Displays[d1].HardwareRamp);
            GammaEngine.SetBackend(backend);
            var lane = new HardwareWorkQueue<ApplyResult>(null);
            var session = new HardwarePreviewSession(lane, 1000);
            try
            {
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "blocked-driver prepare");
                Require(session.Start(d1, 1.45, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "blocked start");
                Wait(backend.Entered, "B entered native call");
                WaitPreview(session, HardwarePreviewState.Restoring, "deadline expired during native call");
                Check(backend.Inner.SetRampCount == 0, "Preview: expiry queues rollback while native call is still blocked");
                backend.Release.Set(); WaitPreview(session, HardwarePreviewState.Ready, "rollback after native completion");
                Check(backend.Inner.SetRampCount == 2 && Delta(baseline, backend.Inner.Displays[d1].HardwareRamp) == 0,
                    "Preview: in-flight write followed by one restore, no stale apply");
            }
            finally
            {
                backend.Release.Set(); session.Dispose(); lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline); lane.Join();
                backend.Entered.Close(); backend.Release.Close();
            }
        }

        private static void PreviewFailureAndOwnerPin()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var fake = new FakeDisplayBackend();
            fake.Displays[d1].HardwareId = "V22_PREVIEW_FAIL_A";
            fake.Displays[d2].HardwareId = "V22_PREVIEW_FAIL_B";
            var baseline = LutMath.CloneRamp(ref fake.Displays[d1].HardwareRamp);
            GammaEngine.SetBackend(fake);
            var lane = new HardwareWorkQueue<ApplyResult>(null);
            var session = new HardwarePreviewSession(lane, 8000);
            try
            {
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "failure setup");
                fake.Displays[d1].IsHdr = true;
                Require(session.Start(d1, 1.4, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "HDR preview submitted");
                WaitPreview(session, HardwarePreviewState.Ready, "HDR blocked and restored");
                Check(fake.SetRampCount == 0 && !string.IsNullOrEmpty(session.Detail), "Preview: HDR rejected with zero writes and error detail");
                fake.Displays[d1].IsHdr = false;
                Require(session.Start(d1, 1.4, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "failure B start");
                WaitPreview(session, HardwarePreviewState.Active, "failure B active");
                fake.Displays[d1].FailWrite = true;
                session.Cancel(); WaitPreview(session, HardwarePreviewState.Failed, "failed restore status");
                Check(GammaEngine.IsAnyDisplayModified(), "Preview: failed rollback keeps dirty owner");
                Check(!session.Start(d1, 1.7, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "Preview: no new B until restore verified");
                fake.Displays[d1].FailWrite = false;
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "restore retry");
                Check(!GammaEngine.IsAnyDisplayModified() && Delta(baseline, fake.Displays[d1].HardwareRamp) == 0,
                    "Preview: explicit A retry restores baseline");
                // Simulate replacement AFTER the owner pin but BEFORE apply refresh.
                string owner = GammaEngine.GetPreviewOwner(d1);
                Require(owner == "V22_PREVIEW_FAIL_A", "owner pinned");
                int writes = fake.SetRampCount;
                fake.Displays[d1].HardwareId = "V22_REPLACEMENT_B";
                var ramp = LutMath.BuildRamp(1.6, 50, 50, 0);
                Check(!GammaEngine.ApplyCustomRamp(ref ramp, d1, delegate { return true; }, AdvancedPresetOptions.Default, owner).Success &&
                    fake.SetRampCount == writes, "Preview: physical monitor replacement after pin cannot receive B");
            }
            finally
            {
                fake.Displays[d1].FailWrite = false; fake.Displays[d1].IsHdr = false;
                session.Dispose(); lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline); lane.Join();
            }
        }

        private static void PreviewDeadlineBeforeQueueStarts()
        {
            const string d1 = @"\\.\DISPLAY1";
            var fake = new FakeDisplayBackend();
            fake.Displays[d1].HardwareId = "V22_PREVIEW_QUEUED_A";
            fake.Displays[@"\\.\DISPLAY2"].HardwareId = "V22_PREVIEW_QUEUED_B";
            GammaEngine.SetBackend(fake);
            var lane = new HardwareWorkQueue<ApplyResult>(null);
            var session = new HardwarePreviewSession(lane, 200);
            var entered = new ManualResetEvent(false); var release = new ManualResetEvent(false);
            try
            {
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "queue setup A");
                lane.Submit(false, delegate(Func<bool> current) { entered.Set(); Wait(release, "release queued blocker"); return new ApplyResult(true, "blocker"); }, null);
                Wait(entered, "queue blocker running");
                Require(session.Start(d1, 1.4, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "queue B accepted");
                WaitPreview(session, HardwarePreviewState.Restoring, "expired before dequeue");
                release.Set(); WaitPreview(session, HardwarePreviewState.Ready, "queued rollback complete");
                Check(fake.SetRampCount == 0, "Preview: expired pending B performs zero writes");
            }
            finally { release.Set(); session.Dispose(); lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline); lane.Join(); entered.Close(); release.Close(); }
        }

        private static void PreviewDetachAndResume()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var backend = new BlockingBackend();
            backend.Inner.Displays[d1].HardwareId = "V22_PREVIEW_CLOSE_A";
            backend.Inner.Displays[d2].HardwareId = "V22_PREVIEW_CLOSE_B";
            var a = LutMath.CloneRamp(ref backend.Inner.Displays[d1].HardwareRamp);
            var b = LutMath.CloneRamp(ref backend.Inner.Displays[d2].HardwareRamp);
            GammaEngine.SetBackend(backend);
            var lane = new HardwareWorkQueue<ApplyResult>(null);
            var session = new HardwarePreviewSession(lane, 1200);
            var done = new ManualResetEvent(false);
            try
            {
                session.PrepareOrRetry(); WaitPreview(session, HardwarePreviewState.Ready, "close prepare");
                Require(session.Start(d1, 1.4, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "close B");
                Wait(backend.Entered, "close while driver busy");
                // Same order as MainForm: detach the watchdog, then submit final restore.
                session.DetachForOwnerRestore();
                Require(!session.Start(d1, 1.7, 50, 50, 0, AdvancedPresetOptions.Default, delegate { return true; }), "detached session rejected");
                bool restored = false, resumed = false;
                lane.Submit(true, HardwarePreviewSession.RestoreBaseline, delegate(HardwareWorkQueue<ApplyResult>.Completion result)
                {
                    restored = result.Error == null && result.Result != null && result.Result.Success;
                    if (!restored) { done.Set(); return; }
                    lane.Submit(false, delegate(Func<bool> current) { return HardwareRuntime.Apply(1.3, 50, 50, 0, d2, current); },
                        delegate(HardwareWorkQueue<ApplyResult>.Completion normal) { resumed = normal.Error == null && normal.Result != null && normal.Result.Success; done.Set(); });
                });
                backend.Release.Set(); Wait(done, "final restore and resumed ordinary policy");
                Thread.Sleep(1350); // past original lease deadline; no stale watchdog can restore over resumed policy
                Check(restored && resumed && backend.Inner.SetRampCount == 3 && Delta(a, backend.Inner.Displays[d1].HardwareRamp) == 0 && Delta(b, backend.Inner.Displays[d2].HardwareRamp) > 0,
                    "Preview: close restores before ordinary apply; old watchdog cannot supersede new policy");
                Check(session.State == HardwarePreviewState.Closed, "Preview: closed session ignores late completion");
            }
            finally
            {
                backend.Release.Set(); session.Dispose(); lane.SealAndRestore(HardwarePreviewSession.RestoreBaseline); lane.Join();
                backend.Entered.Close(); backend.Release.Close(); done.Close();
            }
        }

        private static void ReadOnlyQueueOrdering()
        {
            var events = new List<string>();
            var entered = new ManualResetEvent(false); var release = new ManualResetEvent(false); var finished = new ManualResetEvent(false);
            var q = new HardwareWorkQueue<int>(null);
            try
            {
                long active = q.Submit(false, delegate(Func<bool> current) { entered.Set(); Wait(release, "observation queue release"); events.Add("active"); return 1; }, null);
                Wait(entered, "active before diagnostic request");
                Check(q.TryObserve(delegate(Func<bool> current) { events.Add("observe"); return 4; }, delegate(HardwareWorkQueue<int>.Completion c) { finished.Set(); }), "Diagnostics: accepts one pending observation");
                Check(q.IsCurrent(active), "Diagnostics: observation does not invalidate active apply generation");
                Check(!q.TryObserve(delegate(Func<bool> current) { return 9; }, null), "Diagnostics: observation backlog bounded");
                q.Submit(true, delegate(Func<bool> c) { events.Add("restore"); return 2; }, null);
                q.Submit(false, delegate(Func<bool> c) { events.Add("latest"); return 3; }, null);
                release.Set(); Wait(finished, "observation completed after restore and latest");
                Check(string.Join(",", events.ToArray()) == "active,restore,latest,observe", "Diagnostics: pending restores and applies run before read-only observation");
            }
            finally { release.Set(); q.SealAndRestore(delegate(Func<bool> c) { return 0; }); q.Join(); entered.Close(); release.Close(); finished.Close(); }
            Check(!q.TryObserve(delegate(Func<bool> c) { return 0; }, null), "Diagnostics: sealed queue rejects new observation");
        }

        private static void DiagnosticSnapshotIsolation()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var b = new TransitionBackend();
            b.Inner.Displays[d1].HardwareId = "CP04_DIAG_A"; b.Inner.Displays[d2].HardwareId = "CP04_DIAG_B";
            var a = LutMath.BuildRamp(1.08, 50, 50, 0);
            b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref a);
            GammaEngine.SetBackend(b);
            try
            {
                Require(HardwareRuntime.Apply(1.45, 50, 50, 1, d1, delegate { return true; }).Success, "diagnostic setup apply");
                int writes = b.Inner.SetRampCount;
                var before = GammaEngine.GetDisplayState(d1);
                var request = LutMath.CloneRamp(ref before.LastRequestedRamp);
                var snapshot = GammaEngine.ReadDiagnostics(delegate { return true; });
                var sa = snapshot.Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d1; });
                Require(sa != null && sa.Observed.HasValue && sa.Baseline.HasValue && sa.Requested.HasValue, "diagnostic ramp snapshot available");
                Check(sa.ReadStatus == DiagnosticReadStatus.Read && Delta(sa.Baseline.Value, a) == 0 && sa.DeltaToRequested == 0 && sa.DeltaToBaseline > 0, "Diagnostics: actual readback, original baseline and requested curve are distinct");
                Check(sa.LastWriteAtUtc.HasValue && sa.LastWriteMilliseconds.HasValue && sa.Dirty == true && snapshot.PendingDirty == 1, "Diagnostics: timestamp, duration and ownership recorded");
                Check(b.Inner.SetRampCount == writes && before.IsModifiedByUs && Delta(before.BaselineRamp, a) == 0, "Diagnostics: zero writes and original dirty baseline unchanged");
                var newRamp = LutMath.BuildRamp(1.15, 50, 50, 0);
                b.Inner.Displays[d1].HardwareRamp = newRamp;
                var next = GammaEngine.ReadDiagnostics(delegate { return true; });
                var sb = next.Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d1; });
                Check(sb.Observed.HasValue && Delta(sb.Observed.Value, newRamp) == 0 && sb.DeltaToRequested > 0, "Diagnostics: fresh driver read notices external change; not cached requested curve");
                Check(Delta(sa.Requested.Value, request) == 0 && Delta(sa.Observed.Value, request) == 0, "Diagnostics: earlier snapshot detached from later reads");
                string csv = sb.ToCsv();
                Check(csv.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Length == 257 && !csv.Contains("CP04_DIAG_A"), "Diagnostics: CSV contains 256 data rows and no physical ID");
                b.Inner.Displays[d1].FailRead = true;
                var failed = GammaEngine.ReadDiagnostics(delegate { return true; }).Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d1; });
                Check(!failed.Observed.HasValue && failed.ReadStatus == DiagnosticReadStatus.ReadFailed && !failed.DeltaToRequested.HasValue, "Diagnostics: failed read never rendered as a zero LUT or success");
                b.Inner.Displays[d1].FailRead = false;
                b.Inner.Displays[d2].IsHdr = true;
                var hdr = GammaEngine.ReadDiagnostics(delegate { return true; }).Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d2; });
                Check(hdr.ReadStatus == DiagnosticReadStatus.NotSdr && !hdr.Observed.HasValue, "Diagnostics: HDR not reported as verified SDR LUT");
                b.Inner.Displays[d2].IsHdr = false;
                b.Inner.Displays[d2].HardwareId = "CP04_DIAG_A";
                var duplicate = GammaEngine.ReadDiagnostics(delegate { return true; });
                Check(duplicate.Displays.TrueForAll(delegate(DisplayDiagnosticSample s) { return s.ReadStatus == DiagnosticReadStatus.IdentityUnknown && !s.Observed.HasValue; }), "Diagnostics: ambiguous owners never yield claimed real LUT");
                b.Inner.Displays[d2].HardwareId = "CP04_DIAG_B";
                b.AfterRead = delegate { b.Inner.Displays[d1].HardwareId = "CP04_DIAG_REPLACEMENT"; };
                var replaced = GammaEngine.ReadDiagnostics(delegate { return true; }).Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d1; });
                Check(replaced.ReadStatus == DiagnosticReadStatus.IdentityUnknown && !replaced.Observed.HasValue, "Diagnostics: owner change during read discards sample");
                b.AfterRead = null; b.Inner.Displays[d1].HardwareId = "CP04_DIAG_A";
                Check(b.Inner.SetRampCount == writes, "Diagnostics: all diagnostic failure paths performed zero writes");
                Check(!GammaEngine.RestoreAllDisplays() && b.Inner.SetRampCount == writes &&
                    Delta(b.Inner.Displays[d1].HardwareRamp, newRamp) == 0, "Diagnostics: foreign LUT is never restored over");
                // Simulate the known owned LUT returning before a permitted restore.
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref request);
                Require(GammaEngine.RestoreAllDisplays(), "diagnostic fixture restore");
                var afterRestore = GammaEngine.ReadDiagnostics(delegate { return true; }).Displays.Find(delegate(DisplayDiagnosticSample s) { return s.DeviceName == d1; });
                Check(afterRestore.Observed.HasValue && Delta(afterRestore.Observed.Value, a) == 0 && afterRestore.Dirty == false,
                    "Diagnostics: current read after restore is baseline, not cached boost");
                Check(afterRestore.Historical != null && afterRestore.Historical.IsHistorical && afterRestore.Historical.Observed.HasValue && Delta(afterRestore.Historical.Observed.Value, request) == 0,
                    "Diagnostics: verified historical boost survives desktop restore and is explicitly historical");

            }
            finally { b.AfterRead = null; b.Inner.Displays[d1].HardwareId = "CP04_DIAG_A"; b.Inner.Displays[d2].HardwareId = "CP04_DIAG_B"; b.Inner.Displays[d1].FailRead = false; b.Inner.Displays[d2].IsHdr = false; GammaEngine.RestoreAllDisplays(); }
        }

        private static void RecoveryEvidenceRoundTrip()
        {
            var a = LutMath.BuildRamp(1.09, 50, 50, 0);
            var b = LutMath.BuildRamp(1.45, 50, 50, 1);
            var c = LutMath.BuildRamp(1.17, 50, 50, 0);
            var different = LutMath.BuildRamp(1.85, 50, 50, 0);
            DateTime utc = DateTime.UtcNow;
            var evidence = new RecoveryEvidence("CP04_OWNER_A", utc, a, b, c);
            byte[] bytes = RecoveryEvidenceStore.Encode(evidence);
            RecoveryEvidence parsed;
            Check(RecoveryEvidenceStore.TryDecode(bytes, out parsed) && parsed.Owner == evidence.Owner && parsed.CapturedUtc == utc && Delta(parsed.Baseline, a) == 0 && Delta(parsed.PendingWrite, b) == 0 && Delta(parsed.PreviousObserved.Value, c) == 0, "Recovery evidence: bit-exact versioned record roundtrip");
            Check(evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Sdr, a) == RecoveryDecision.AlreadyBaseline, "Recovery evidence: baseline already present, no write needed");
            Check(evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Sdr, b) == RecoveryDecision.OfferExplicitRestore && evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Sdr, c) == RecoveryDecision.OfferExplicitRestore, "Recovery evidence: only known candidates can offer manual restore");
            Check(evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Sdr, different) == RecoveryDecision.CurrentRampChanged, "Recovery evidence: do not overwrite different current calibration");
            Check(evidence.Assess("OTHER", true, DisplayHdrStatus.Sdr, b) == RecoveryDecision.Deferred && evidence.Assess(evidence.Owner, false, DisplayHdrStatus.Sdr, b) == RecoveryDecision.Deferred && evidence.Assess(evidence.Owner, true, DisplayHdrStatus.HdrOrAdvancedColor, b) == RecoveryDecision.Deferred && evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Unknown, b) == RecoveryDecision.Deferred && evidence.Assess(evidence.Owner, true, DisplayHdrStatus.Sdr, null) == RecoveryDecision.Deferred, "Recovery evidence: identity/SDR/read failure defers");
            byte[] corrupt = (byte[])bytes.Clone(); corrupt[40] ^= 1;
            Check(!RecoveryEvidenceStore.TryDecode(corrupt, out parsed) && !RecoveryEvidenceStore.TryDecode(new byte[120], out parsed) && !RecoveryEvidenceStore.TryDecode(new byte[17000], out parsed), "Recovery evidence: corruption and malformed size rejected");
            string dir = Path.Combine(Path.GetTempPath(), "NatVision-CP04-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try
            {
                string file = Path.Combine(dir, "owner.bin");
                RecoveryEvidenceStore.SaveAtomic(file, evidence);
                RecoveryEvidenceStore.SaveAtomic(file, new RecoveryEvidence(evidence.Owner, utc, a, c, b));
                Check(RecoveryEvidenceStore.TryRead(file, out parsed) && Delta(parsed.PendingWrite, c) == 0, "Recovery evidence: atomic replacement preserves original baseline");
                bool refused = false; try { RecoveryEvidenceStore.SaveAtomic(file, new RecoveryEvidence(evidence.Owner, utc, different, c, b)); } catch (IOException) { refused = true; }
                Check(refused && RecoveryEvidenceStore.TryRead(file, out parsed) && Delta(parsed.Baseline, a) == 0, "Recovery evidence: unresolved baseline cannot be replaced");
                File.WriteAllBytes(file, corrupt); refused = false;
                try { RecoveryEvidenceStore.SaveAtomic(file, evidence); } catch (IOException) { refused = true; }
                Check(refused && !RecoveryEvidenceStore.TryRead(file, out parsed), "Recovery evidence: corrupt existing journal not silently overwritten");
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void CrashRecoveryLifecycle()
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            string dir = Path.Combine(Path.GetTempPath(), "NatVision-CP05-" + Guid.NewGuid().ToString("N"));
            var b = new TransitionBackend();
            b.Inner.Displays[d1].HardwareId = "CP05_LIVE_A";
            b.Inner.Displays[d2].HardwareId = "CP05_LIVE_B";
            var baseline = LutMath.BuildRamp(1.07, 50, 50, 0);
            var boost = LutMath.BuildRamp(1.45, 50, 50, 1);
            var other = LutMath.BuildRamp(.89, 50, 50, 0);
            b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref baseline);
            GammaEngine.SetBackend(b);
            GammaEngine.RecoveryJournal = new CrashRecoveryJournal(dir);
            try
            {
                int seen = 0; bool durable = true;
                b.AfterWrite = delegate
                {
                    seen++;
                    RecoveryEvidence ev;
                    var paths = Directory.GetFiles(dir, "rec_*.bin");
                    durable &= paths.Length == 1 && RecoveryEvidenceStore.TryRead(paths[0], out ev) &&
                        Delta(ev.Baseline, baseline) == 0 && Delta(ev.PendingWrite, b.Writes[b.Writes.Count - 1]) == 0;
                };
                var opts = new AdvancedPresetOptions(30, 40, 5500, 300, true);
                Require(HardwareRuntime.Apply(1.45, 50, 50, 1, d1, delegate { return true; }, opts).Success, "journaled smooth apply");
                Check(seen > 0 && durable, "Recovery live: every native transition step has its exact pending LUT already persisted");
                b.AfterWrite = null;
                var first = Directory.GetFiles(dir, "rec_*.bin");
                Check(first.Length == 1 && GammaEngine.RecoveryJournal.CanApply(), "Recovery live: one owned record; subsequent applies allowed");
                Require(HardwareRuntime.Apply(1.25, 52, 50, 0, d1, delegate { return true; }).Success, "second journal apply");
                RecoveryEvidence proof;
                Check(RecoveryEvidenceStore.TryRead(first[0], out proof) && Delta(proof.Baseline, baseline) == 0, "Recovery live: later writes preserve the original calibration");
                var restarted = new CrashRecoveryJournal(dir);
                int writes = b.Inner.SetRampCount;
                var scan = restarted.Scan();
                Check(!restarted.CanApply() && scan.Items.Count == 1 && scan.Items[0].Decision == RecoveryDecision.OfferExplicitRestore && b.Inner.SetRampCount == writes, "Recovery startup: stale journal blocks boost and scan performs zero writes");
                Require(GammaEngine.RestoreAllDisplays(), "live cleanup before simulated restart");
                Check(Directory.GetFiles(dir, "rec_*.bin").Length == 0 && Delta(baseline, b.Inner.Displays[d1].HardwareRamp) == 0, "Recovery live: exact restore removes record");

                // New physical owner and persisted record simulate an earlier dead process;
                // no old in-memory dirty state is present for this owner.
                string owner = "CP05_CRASH_A";
                b.Inner.Displays[d1].HardwareId = owner;
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref baseline);
                GammaEngine.RefreshDisplays();
                var dead = new CrashRecoveryJournal(dir);
                var state = GammaEngine.GetDisplayState(d1);
                Require(dead.Prepare(state, boost, baseline), "simulate durable pre-write journal");
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(dir);
                writes = b.Inner.SetRampCount;
                Check(GammaEngine.RecoveryJournal.Scan().Items.Count == 0 && Directory.GetFiles(dir, "rec_*.bin").Length == 0 && b.Inner.SetRampCount == writes,
                    "Recovery startup: crash before native write is already baseline; no write");
                dead = new CrashRecoveryJournal(dir);
                Require(dead.Prepare(state, boost, baseline), "simulate second crash");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref boost);
                var recovery = new CrashRecoveryJournal(dir); GammaEngine.RecoveryJournal = recovery;
                scan = recovery.Scan(); Require(scan.Items.Count == 1, "pending restart item");
                var item = scan.Items[0]; writes = b.Inner.SetRampCount;
                Check(!HardwareRuntime.Apply(1.7, 50, 50, 0, d2, delegate { return true; }).Success && b.Inner.SetRampCount == writes, "Recovery startup: unresolved evidence globally blocks new applies, including another display");
                b.Inner.Displays[d1].IsHdr = true;
                Check(recovery.Scan().Items[0].Decision == RecoveryDecision.Deferred && !recovery.Resolve(item, true).Success && b.Inner.SetRampCount == writes, "Recovery consent: HDR change defers with zero writes");
                b.Inner.Displays[d1].IsHdr = false;
                b.Inner.Displays[d1].HardwareId = "CP05_REPLACEMENT";
                Check(recovery.Scan().Items[0].Decision == RecoveryDecision.Deferred && !recovery.Resolve(item, true).Success && b.Inner.SetRampCount == writes, "Recovery consent: replacement display never written");
                b.Inner.Displays[d1].HardwareId = owner;
                b.Inner.Displays[d1].FailWrite = true;
                Check(!recovery.Resolve(item, true).Success && Directory.GetFiles(dir, "rec_*.bin").Length == 1, "Recovery consent: driver rejection retains journal");
                b.Inner.Displays[d1].FailWrite = false;
                Require(recovery.Resolve(item, true).Success, "explicit recovery of actual pending LUT");
                Check(Delta(baseline, b.Inner.Displays[d1].HardwareRamp) == 0 && Directory.GetFiles(dir, "rec_*.bin").Length == 0 && recovery.CanApply(), "Recovery consent: exact restore clears evidence and unblocks normal apply");
                GammaEngine.RefreshDisplays(); state = GammaEngine.GetDisplayState(d1);
                dead = new CrashRecoveryJournal(dir); Require(dead.Prepare(state, boost, baseline), "simulate external change");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref boost);
                recovery = new CrashRecoveryJournal(dir); GammaEngine.RecoveryJournal = recovery;
                item = recovery.Scan().Items[0]; writes = b.Inner.SetRampCount;
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref other);
                Check(!recovery.Resolve(item, true).Success && b.Inner.SetRampCount == writes, "Recovery consent: exact LUT changed after selection; zero writes");
                scan = recovery.Scan();
                Check(scan.Items[0].Archived && Directory.GetFiles(dir, "rec_*.bin").Length == 0 && b.Inner.SetRampCount == writes, "Recovery startup: unrelated LUT archived without overwriting colors");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref baseline);
                GammaEngine.RefreshDisplays(); state = GammaEngine.GetDisplayState(d1);
                dead = new CrashRecoveryJournal(dir); Require(dead.Prepare(state, boost, baseline), "simulate keep choice");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref boost);
                recovery = new CrashRecoveryJournal(dir); GammaEngine.RecoveryJournal = recovery;
                item = recovery.Scan().Items[0]; writes = b.Inner.SetRampCount;
                Check(recovery.Resolve(item, false).Success && b.Inner.SetRampCount == writes && Delta(boost, b.Inner.Displays[d1].HardwareRamp) == 0, "Recovery consent: keep archives record and performs zero writes");
                string invalid = Path.Combine(dir, "rec_corrupt.bin"); File.WriteAllBytes(invalid, new byte[3]);
                Check(!recovery.CanApply() && !HardwareRuntime.Apply(1.7, 50, 50, 0, d2, delegate { return true; }).Success && b.Inner.SetRampCount == writes, "Recovery storage: corrupt record fails closed");
                File.Delete(invalid);
                string notDirectory = Path.Combine(dir, "not-directory"); File.WriteAllText(notDirectory, "x");
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(notDirectory);
                Check(!HardwareRuntime.Apply(1.7, 50, 50, 0, d1, delegate { return true; }).Success && b.Inner.SetRampCount == writes, "Recovery storage: failed persistence blocks hardware modification");
                // Silent automatic startup recovery: stuck SDR display restored, disconnected display archived.
                string autoDir = Path.Combine(dir, "auto_startup");
                Directory.CreateDirectory(autoDir);
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(autoDir);
                b.Inner.Displays[d1].HardwareId = owner;
                b.Inner.Displays[d1].IsHdr = false;
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref baseline);
                GammaEngine.RefreshDisplays(); state = GammaEngine.GetDisplayState(d1);
                var autoDead = new CrashRecoveryJournal(autoDir);
                Require(autoDead.Prepare(state, boost, baseline), "auto recovery: simulate crash");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref boost);
                var autoJournal = new CrashRecoveryJournal(autoDir);
                GammaEngine.RecoveryJournal = autoJournal;
                var autoRes = autoJournal.AutoResolveStartup();
                Check(autoRes.Success && autoRes.RestoredCount == 1 && !autoJournal.HasPendingRecords() && autoJournal.CanApply() &&
                    Delta(baseline, b.Inner.Displays[d1].HardwareRamp) == 0, "AutoResolveStartup silently restores stuck SDR display to baseline");
                // Disconnected/deferred record is silently archived without hardware write
                autoDead = new CrashRecoveryJournal(autoDir);
                Require(autoDead.Prepare(state, boost, baseline), "auto recovery: simulate deferred crash");
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref boost);
                b.Inner.Displays[d1].HardwareId = "OTHER_MONITOR";
                autoJournal = new CrashRecoveryJournal(autoDir);
                GammaEngine.RecoveryJournal = autoJournal;
                int writesBeforeDeferred = b.Inner.SetRampCount;
                var defRes = autoJournal.AutoResolveStartup();
                Check(defRes.Success && defRes.ArchivedCount == 1 && !autoJournal.HasPendingRecords() && autoJournal.CanApply() &&
                    b.Inner.SetRampCount == writesBeforeDeferred, "AutoResolveStartup silently archives deferred record with zero writes");
                b.Inner.Displays[d1].HardwareId = owner;
                b.Inner.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref baseline);
            }
            finally
            {
                b.AfterWrite = null; GammaEngine.RestoreAllDisplays(); GammaEngine.RecoveryJournal = null;
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [STAThread]
        internal static int Main(string[] args)
        {
            // Same mutex as stable and DEV. Never run even fake UI tests beside either.
            bool owned;
            using (var mutex = new Mutex(true, "GameColorControl_Universal_Mutex_2026", out owned))
            {
                if (!owned) { Console.WriteLine("[FAIL] Close stable/DEV NatVision before testing."); return 2; }
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    foreach (Action test in new Action[] { QueueOrdering, QueueErrors, NativeLaneRegression, Mathematics, AdvancedConfigRoundTrip, AdvancedHardwareTransitions, SmoothQueueBarrier, HardwarePreviewLifecycle, PreviewExpiryWhileNativeBlocked, PreviewFailureAndOwnerPin, PreviewDeadlineBeforeQueueStarts, PreviewDetachAndResume, ReadOnlyQueueOrdering, DiagnosticSnapshotIsolation, RecoveryEvidenceRoundTrip, CrashRecoveryLifecycle, AsyncFormLifecycle, InteractiveExitTimeout })
                    {
                        try { test(); }
                        catch (Exception ex) { Check(false, test.Method.Name + ": " + ex); }
                    }
                    Console.WriteLine("V22 Core Results: Passed=" + passed + ", Failed=" + failures);
                    return failures == 0 ? 0 : 1;
                }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
