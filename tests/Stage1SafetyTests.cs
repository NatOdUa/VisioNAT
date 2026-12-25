using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using VisioNAT;

namespace VisioNAT.Tests
{
    // Fake hardware only. No calls to a real display backend.
    internal static class Stage1SafetyTests
    {
        static int passed, failed;
        static void Check(bool ok, string name)
        {
            Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name);
            if (ok) passed++; else failed++;
        }
        static void Require(bool ok, string name)
        {
            Check(ok, name);
            if (!ok) throw new InvalidOperationException(name);
        }
        static int Delta(GammaEngine.RAMP a, GammaEngine.RAMP b)
        { return LutMath.GetMaxDelta(ref a, ref b); }
        static void Hardware(string root)
        {
            const string d1 = @"\\.\DISPLAY1", d2 = @"\\.\DISPLAY2";
            var b = new FakeDisplayBackend();
            var a = LutMath.BuildRamp(1.06, 49, 50, 0);
            var c = LutMath.BuildRamp(1.12, 50, 51, 0);
            b.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref a);
            b.Displays[d2].HardwareRamp = LutMath.CloneRamp(ref c);
            GammaEngine.SetBackend(b);
            string dir = Path.Combine(root, "wal");
            GammaEngine.RecoveryJournal = new CrashRecoveryJournal(dir);
            try
            {
                Require(GammaEngine.ApplyRamp(1.50, 50, 50, 0, d1).Success, "A01 setup: owned write");
                var owned = LutMath.CloneRamp(ref b.Displays[d1].HardwareRamp);
                var foreign = LutMath.BuildRamp(1.25, 52, 50, 0);
                b.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref foreign);
                int writes = b.SetRampCount;
                Check(!GammaEngine.RestoreAllDisplays() && b.SetRampCount == writes &&
                    Delta(foreign, b.Displays[d1].HardwareRamp) == 0, "A01 foreign LUT unchanged");
                Check(Directory.GetFiles(dir, "rec_*.bin").Length == 1 && GammaEngine.IsAnyDisplayModified(), "A01 unresolved evidence retained");
                Check(!GammaEngine.ApplyRamp(1.60, 50, 50, 0, d2).Success && b.SetRampCount == writes &&
                    Delta(c, b.Displays[d2].HardwareRamp) == 0, "A05 blocked switch after foreign LUT");
                Check(!GammaEngine.ApplyRamp(1.6, 50, 50, 0, null).Success && b.SetRampCount == writes &&
                    Delta(c, b.Displays[d2].HardwareRamp) == 0, "A05 group apply cannot modify another monitor with foreign LUT pending");
                b.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref owned);
                Require(GammaEngine.RestoreAllDisplays(), "A01 exact owned LUT restored");
                Check(Delta(a, b.Displays[d1].HardwareRamp) == 0 &&
                    Directory.GetFiles(dir, "rec_*.bin").Length == 0, "A01 exact baseline proven and WAL cleared");

                Require(GammaEngine.ApplyRamp(1.50, 50, 50, 0, d1).Success, "A01 setup: already-baseline");
                b.Displays[d1].HardwareRamp = LutMath.CloneRamp(ref a);
                writes = b.SetRampCount;
                Check(GammaEngine.RestoreAllDisplays() && b.SetRampCount == writes &&
                    Directory.GetFiles(dir, "rec_*.bin").Length == 0, "A01 already restored: no write");

                Require(GammaEngine.ApplyRamp(1.55, 50, 50, 0, d1).Success, "A05 setup: rollback failure");
                b.Displays[d1].FailWrite = true;
                Check(!GammaEngine.ApplyRamp(1.60, 50, 50, 0, d2).Success &&
                    Delta(c, b.Displays[d2].HardwareRamp) == 0, "A05 rollback failure prevents new target write");
                b.Displays[d1].FailWrite = false;
                Require(GammaEngine.RestoreAllDisplays(), "A05 recovery fixture cleanup");

                writes = b.SetRampCount;
                Check(!GammaEngine.ApplyRamp(double.NaN, 50, 50, 0, d1).Success, "A03 NaN rejected");
                Check(!GammaEngine.ApplyRamp(1.4, double.PositiveInfinity, 50, 0, d1).Success, "A03 infinity rejected");
                Check(!GammaEngine.ApplyRamp(3.0, 50, 50, 0, d1).Success, "A13 gamma above 2.50 rejected");
                Check(!GammaEngine.ApplyRamp(1.4, 50, 50, 99, d1).Success, "A03 invalid curve rejected");
                var flat = LutMath.BuildLinearRamp();
                for (int i = 0; i < 256; i++) flat.Red[i] = flat.Green[i] = flat.Blue[i] = 0;
                Check(!GammaEngine.ApplyCustomRamp(ref flat, d1).Success && b.SetRampCount == writes, "A03 flat LUT and invalid parameter paths perform zero writes");

                bool hdr;
                Check(Win32DisplayBackend.ClassifySingleTarget(d1, new[] { d1, d2 }, new bool?[] { false, true }, out hdr) == 0 && !hdr, "A02 separate SDR/HDR target");
                Check(Win32DisplayBackend.ClassifySingleTarget(d1, new[] { d1, d1 }, new bool?[] { false, true }, out hdr) != 0, "A02 mixed HDR clone rejected");
                Check(Win32DisplayBackend.ClassifySingleTarget(d1, new[] { d1, d1 }, new bool?[] { false, false }, out hdr) != 0, "A02 SDR clone rejected");
                Check(Win32DisplayBackend.ClassifySingleTarget(d1, new[] { d1 }, new bool?[] { null }, out hdr) != 0, "A02 unknown advanced color rejected");
                Check(Win32DisplayBackend.ClassifySingleTarget(d1, new[] { d1, "" }, new bool?[] { false, false }, out hdr) != 0, "A02 unresolved source fails closed");
            }
            finally { b.Displays[d1].FailWrite = false; GammaEngine.RestoreAllDisplays(); GammaEngine.RecoveryJournal = null; }
        }

        static string Config(string value)
        {
            return "[Settings]\r\nConfigVersion=2.2.0\r\nLanguage=EN\r\n[Game:Fixture]\r\nExe=fixture.exe\r\nSelectedPreset=Day\r\nPreset:Day=" + value + "\r\n";
        }
        static void ConfigSafety(string root)
        {
            string fresh = Path.Combine(root, "fresh.ini");
            ProfileManager freshPm = new ProfileManager(fresh);
            Check(freshPm.MasterEnabled && !freshPm.ConfigWriteBlocked, "First run starts with Master ON");
            freshPm.MasterEnabled = false;
            Require(freshPm.Save(), "Persist Master OFF after first run");
            Check(!new ProfileManager(fresh).MasterEnabled, "Master OFF stays persisted on next launch");
            string dest = Path.Combine(root, "profiles.ini"), src = Path.Combine(root, "import.ini");
            File.WriteAllText(dest, Config("1.20,50,50,0"));
            byte[] original = File.ReadAllBytes(dest);
            ProfileManager pm = new ProfileManager(dest);
            Check(!pm.MasterEnabled && !pm.ConfigWriteBlocked, "A14 legacy without master starts OFF");
            ProfileManager candidate; string error;
            foreach (string value in new[] { "NaN,50,50,0", "1.0,Infinity,50,0", "3.0,50,50,0", "1.0,50,50", "1.0,50,50,8" })
            {
                File.WriteAllText(src, Config(value));
                Check(!ProfileManager.TryCreateImportCandidate(src, dest, out candidate, out error) &&
                    original.SequenceEqual(File.ReadAllBytes(dest)), "A03/A09 reject " + value + " without write");
            }
            File.WriteAllText(src, Config("1.30,50,50,0").Replace("2.2.0", "99.0.0"));
            Check(!ProfileManager.TryCreateImportCandidate(src, dest, out candidate, out error), "A09 future version rejected");
            File.WriteAllText(src, Config("1.30,50,50,0") + "Preset:Day=1.20,50,50,0\r\n");
            Check(!ProfileManager.TryCreateImportCandidate(src, dest, out candidate, out error), "A09 duplicate preset rejected");
            File.WriteAllText(src, Config("1.30,50,50,0"));
            Require(ProfileManager.TryCreateImportCandidate(src, dest, out candidate, out error) &&
                original.SequenceEqual(File.ReadAllBytes(dest)), "A09 detached candidate does not touch primary");
            Require(candidate.SaveImported(), "A09 atomic import");
            Check(Directory.GetFiles(root, "profiles.ini.pre-import.*").Any(p => original.SequenceEqual(File.ReadAllBytes(p))), "A09 original bytes preserved");
            byte[] previous = File.ReadAllBytes(dest);
            candidate.MasterEnabled = true;
            Require(candidate.Save(), "A10 save ON");
            Check(previous.SequenceEqual(File.ReadAllBytes(dest + ".bak")), "A10 .bak equals preceding primary");
            previous = File.ReadAllBytes(dest);
            candidate.MasterEnabled = false;
            Require(candidate.Save(), "A14 save OFF");
            Check(previous.SequenceEqual(File.ReadAllBytes(dest + ".bak")) &&
                !new ProfileManager(dest).MasterEnabled, "A10/A14 previous saved state backed up, OFF persisted");
            previous = File.ReadAllBytes(dest);
            using (var locked = new FileStream(dest, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                candidate.MasterEnabled = true;
                Check(!candidate.Save(), "A11 failure propagated for locked primary");
            }
            Check(previous.SequenceEqual(File.ReadAllBytes(dest)), "A11 failed save leaves primary intact");
            string future = Path.Combine(root, "future.ini");
            File.WriteAllText(future, Config("1.20,50,50,0").Replace("2.2.0", "99.0.0"));
            previous = File.ReadAllBytes(future);
            var newer = new ProfileManager(future);
            Check(newer.ConfigWriteBlocked && !newer.MasterEnabled && !newer.Save() &&
                previous.SequenceEqual(File.ReadAllBytes(future)), "A09 unknown version stays untouched");
        }
        static void LegacyMigration(string root)
        {
            string original = Path.Combine(root, "legacy_review.ini"), dest = Path.Combine(root, "migrated.ini");
            string legacy = Config("2.85,50,50,0").Replace("Language=EN", "Language=EN\r\nExtendedMode=True") +
                "[Achievements]\r\nOldCounter=7\r\n";
            File.WriteAllText(original, legacy);
            byte[] old = File.ReadAllBytes(original);
            var loaded = new ProfileManager(original);
            Check(loaded.ConfigWriteBlocked && !loaded.MasterEnabled && !loaded.Save() &&
                old.SequenceEqual(File.ReadAllBytes(original)), "A12 startup requires review, never rewrites known legacy fields");
            Check(loaded.FindGameByName("Fixture").GetActivePreset().Gamma == 2.50, "A13 reviewed preview clamps formerly supported range");
            ProfileManager candidate; string error;
            Check(!ProfileManager.TryCreateImportCandidate(original, dest, out candidate, out error),
                "A12 strict import does not silently migrate");
            Require(ProfileManager.TryCreateImportCandidate(original, dest, out candidate, out error, true),
                "A12 explicit known-legacy import candidate");
            Check(candidate.ImportMigrationSummary.Contains("Achievements") && candidate.ImportMigrationSummary.Contains("ExtendedMode") &&
                candidate.ImportMigrationSummary.Contains("2.50") && !File.Exists(dest), "A12 review warning before commit");
            Require(candidate.SaveImported(), "A12 explicit migration saves valid configuration");
            var reloaded = new ProfileManager(dest);
            Check(!reloaded.ConfigWriteBlocked && !reloaded.MasterEnabled &&
                reloaded.FindGameByName("Fixture").GetActivePreset().Gamma == 2.50, "A12 migrated configuration accepted, Master OFF");
            Check(Directory.GetFiles(root, "migrated.ini.migration-source.*").Any(f => old.SequenceEqual(File.ReadAllBytes(f))) &&
                old.SequenceEqual(File.ReadAllBytes(original)), "A12 immutable original source bytes archived");
            string unknown = Path.Combine(root, "unknown.ini");
            File.WriteAllText(unknown, Config("1.25,50,50,0") + "[NotKnown]\r\nVal=42\r\n");
            byte[] unknownBytes = File.ReadAllBytes(unknown);
            var blocked = new ProfileManager(unknown);
            Check(blocked.ConfigWriteBlocked && !blocked.Save() && unknownBytes.SequenceEqual(File.ReadAllBytes(unknown)),
                "A12 unknown metadata cannot be silently discarded by autosave");
            Check(!ProfileManager.TryCreateImportCandidate(unknown, dest, out candidate, out error, true), "A12 arbitrary unknown sections not treated as legacy");
            string future = Path.Combine(root, "future_late.ini");
            File.WriteAllText(future, "[Game:Fixture]\r\nPreset:Day=NaN,50,50,0\r\n[Settings]\r\nConfigVersion=99.0.0\r\n");
            File.WriteAllText(future + ".bak", Config("1.2,50,50,0"));
            byte[] futureBytes = File.ReadAllBytes(future);
            var newer = new ProfileManager(future);
            Check(newer.ConfigWriteBlocked && !newer.Save() && futureBytes.SequenceEqual(File.ReadAllBytes(future)), "A12 future schema detected even after malformed preset, backup not substituted");
        }

        static void Shutdown()
        {
            using (var started = new ManualResetEvent(false))
            using (var release = new ManualResetEvent(false))
            {
                var q = new HardwareWorkQueue<int>(null);
                try
                {
                    q.Submit(false, delegate(Func<bool> canContinue) { started.Set(); release.WaitOne(); return 1; }, null);
                    Require(started.WaitOne(2000), "A06 blocked native work simulated");
                    q.SealAndRestore(delegate(Func<bool> canContinue) { return 2; });
                    var watch = Stopwatch.StartNew();
                    Check(q.JoinForShutdown() == null && watch.ElapsedMilliseconds < 5000, "A06 bounded shutdown wait and no claimed restore");
                    Check(q.Submit(false, delegate(Func<bool> c) { return 3; }, null) == -1, "A06 sealed lane refuses apply");
                }
                finally { release.Set(); q.SealAndRestore(delegate(Func<bool> c) { return 2; }); var result = q.Join(); Check(result != null && result.Result == 2, "A06 terminal restore runs after active work"); }
            }
        }
        [STAThread]
        internal static int Main(string[] args)
        {
            bool owned;
            using (var mutex = new Mutex(true, "GameColorControl_Universal_Mutex_2026", out owned))
            {
                if (!owned) { Console.WriteLine("[BLOCKED] Close running VisioNAT first"); return 2; }
                string root = Path.Combine(Path.GetTempPath(), "VisioNATStage1-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(root);
                try
                {
                    foreach (Action test in new Action[] { delegate { Hardware(root); }, delegate { ConfigSafety(root); }, delegate { LegacyMigration(root); }, Shutdown })
                        try { test(); } catch (Exception ex) { Check(false, ex.ToString()); }
                    Console.WriteLine("Stage 1: Passed=" + passed + ", Failed=" + failed);
                    return failed == 0 ? 0 : 1;
                }
                finally { try { Directory.Delete(root, true); } catch { } mutex.ReleaseMutex(); }
            }
        }
    }
}
