using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VisioNAT
{
    internal sealed class RecoveryItem
    {
        internal string Path, Device, Error;
        internal RecoveryEvidence Evidence;
        internal GammaEngine.RAMP? Observed;
        internal RecoveryDecision Decision;
        internal bool Archived;
        public override string ToString()
        {
            string label = string.IsNullOrEmpty(Device) ? Localization.Tr("RecoveryDisconnectedMonitor") : Device;
            if (Path != null && Path.Length > 16) label += " [" + System.IO.Path.GetFileName(Path).Substring(4, 8) + "]";
            return label + " | " + Localization.Tr(Error != null ? "RecoveryError" : Archived || Decision == RecoveryDecision.CurrentRampChanged ? "RecoveryChanged" :
                Decision == RecoveryDecision.OfferExplicitRestore ? "RecoveryOffer" : "RecoveryDeferred");
        }
    }
    internal sealed class RecoveryScan : ApplyResult
    {
        internal readonly List<RecoveryItem> Items = new List<RecoveryItem>();
        internal RecoveryScan() : base(true, "Recovery scan") { }
    }
    internal sealed class StartupRecoveryResult : ApplyResult
    {
        internal int RestoredCount;
        internal int ArchivedCount;
        internal StartupRecoveryResult() : base(true, "Startup recovery") { }
    }
    // Only the hardware lane uses this instance. Tests inject a private temporary store.
    // An existing record from another process lifetime is NEVER treated as a new baseline.
    internal sealed class CrashRecoveryJournal
    {
        private readonly string directory;
        private readonly Dictionary<string, RecoveryEvidence> active = new Dictionary<string, RecoveryEvidence>(StringComparer.OrdinalIgnoreCase);
        internal CrashRecoveryJournal(string directory) { this.directory = directory; }
        internal static bool Equal(GammaEngine.RAMP a, GammaEngine.RAMP b)
        { return HardwareDiagnosticsResult.ValidRamp(a) && HardwareDiagnosticsResult.ValidRamp(b) && LutMath.GetMaxDelta(ref a, ref b) == 0; }
        private string PathFor(string owner)
        {
            byte[] hash;
            using (var sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(owner.ToUpperInvariant()));
            return Path.Combine(directory, "rec_" + BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant() + ".bin");
        }
        private string[] Files()
        {
            Directory.CreateDirectory(directory);
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("Recovery directory is a reparse point");
            return Directory.GetFiles(directory, "rec_*.bin");
        }
        private static bool Same(RecoveryEvidence a, RecoveryEvidence b)
        {
            if (a == null || b == null) return false;
            byte[] x = RecoveryEvidenceStore.Encode(a), y = RecoveryEvidenceStore.Encode(b);
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }
        private bool Load(string path, out RecoveryEvidence value)
        {
            value = null;
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0 &&
                RecoveryEvidenceStore.TryRead(path, out value) && string.Equals(path, PathFor(value.Owner), StringComparison.OrdinalIgnoreCase);
        }
        private void RequireSame(string path, RecoveryEvidence expected)
        {
            RecoveryEvidence disk;
            if (!Load(path, out disk) || !Same(disk, expected)) throw new IOException("Recovery evidence changed or unreadable");
        }
        internal bool HasPendingRecords()
        {
            try
            {
                if (active.Count > 0) return true;
                return Files().Length > 0;
            }
            catch { return true; }
        }
        internal bool CanApply()
        {
            try
            {
                foreach (string path in Files())
                {
                    RecoveryEvidence disk, own;
                    if (!Load(path, out disk) || !active.TryGetValue(disk.Owner, out own) || !Same(disk, own)) return false;
                }
                foreach (var own in active.Values) RequireSame(PathFor(own.Owner), own);
                return true;
            }
            catch (Exception ex) { Program.Log("Recovery storage unavailable: " + ex.GetType().Name); return false; }
        }
        internal bool Prepare(DisplayState state, GammaEngine.RAMP target, GammaEngine.RAMP current, bool allowGameIdentityReset = false)
        {
            try
            {
                if (!CanApply()) return false;
                string owner = state.BaselineOwnerHardwareId;
                string path = PathFor(owner);
                RecoveryEvidence previous;
                if (active.TryGetValue(owner, out previous))
                {
                    RequireSame(path, previous);
                    if (!state.IsModifiedByUs)
                    {
                        // Cancelled after persistence but before the first native call.
                        // No hardware modification took place in this lifetime.
                        File.Delete(path); active.Remove(owner); previous = null;
                    }
                    else if (!Equal(previous.Baseline, state.BaselineRamp) ||
                        (previous.Assess(owner, true, DisplayHdrStatus.Sdr, current) != RecoveryDecision.OfferExplicitRestore &&
                         !Equal(current, previous.Baseline) &&
                         !(allowGameIdentityReset && GammaEngine.IsLinearIdentityRamp(ref current)))) return false;
                }
                if (previous == null && (state.IsModifiedByUs || !Equal(current, state.BaselineRamp))) return false;
                var next = new RecoveryEvidence(owner, previous == null ? DateTime.UtcNow : previous.CapturedUtc,
                    state.BaselineRamp, target, previous == null ? (GammaEngine.RAMP?)null : current);
                RecoveryEvidenceStore.SaveAtomic(path, next);
                active[owner] = next;
                return true;
            }
            catch (Exception ex) { Program.Log("Recovery prepare failed: " + ex.GetType().Name); return false; }
        }
        internal bool Observe(DisplayState state, GammaEngine.RAMP observed)
        {
            try
            {
                RecoveryEvidence previous;
                if (!active.TryGetValue(state.BaselineOwnerHardwareId, out previous)) return false;
                string path = PathFor(previous.Owner); RequireSame(path, previous);
                if (Equal(previous.PendingWrite, observed)) return true;
                var next = new RecoveryEvidence(previous.Owner, previous.CapturedUtc, previous.Baseline, previous.PendingWrite, observed);
                RecoveryEvidenceStore.SaveAtomic(path, next); active[previous.Owner] = next; return true;
            }
            catch (Exception ex) { Program.Log("Recovery readback persistence failed: " + ex.GetType().Name); return false; }
        }
        internal bool AuthorizeLiveRestore(DisplayState state, GammaEngine.RAMP current)
        {
            try
            {
                RecoveryEvidence evidence;
                if (!active.TryGetValue(state.BaselineOwnerHardwareId, out evidence) ||
                    !Equal(evidence.Baseline, state.BaselineRamp)) return false;
                RequireSame(PathFor(evidence.Owner), evidence);
                var decision = evidence.Assess(state.BaselineOwnerHardwareId, state.HasReliableHardwareId, state.HdrStatus, current);
                return decision == RecoveryDecision.AlreadyBaseline || decision == RecoveryDecision.OfferExplicitRestore;
            }
            catch (Exception ex) { Program.Log("Live restore evidence check failed: " + ex.GetType().Name); return false; }
        }

        internal bool Finish(DisplayState state)
        {
            try
            {
                RecoveryEvidence previous;
                if (!active.TryGetValue(state.BaselineOwnerHardwareId, out previous)) return true;
                string path = PathFor(previous.Owner); RequireSame(path, previous);
                File.Delete(path); active.Remove(previous.Owner); return true;
            }
            catch (Exception ex) { Program.Log("Recovery cleanup failed: " + ex.GetType().Name); return false; }
        }
        private static RecoveryItem Assess(string path, RecoveryEvidence evidence, HardwareDiagnosticsResult snapshot)
        {
            var item = new RecoveryItem { Path = path, Evidence = evidence, Decision = RecoveryDecision.Deferred };
            var matches = snapshot.Displays.FindAll(delegate(DisplayDiagnosticSample s) { return string.Equals(s.HardwareId, evidence.Owner, StringComparison.OrdinalIgnoreCase); });
            if (matches.Count != 1) return item;
            var m = matches[0]; item.Device = m.DeviceName; item.Observed = m.Observed;
            item.Decision = evidence.Assess(m.HardwareId, m.ReadStatus == DiagnosticReadStatus.Read, m.HdrStatus, m.Observed);
            return item;
        }
        internal RecoveryScan Scan(bool archiveChanged = true)
        {
            var scan = new RecoveryScan();
            try
            {
                string[] files = Files();
                if (files.Length == 0) return scan;
                var snapshot = GammaEngine.ReadDiagnostics(delegate { return true; });
                foreach (string path in files)
                {
                    RecoveryEvidence value;
                    if (!Load(path, out value)) { scan.Items.Add(new RecoveryItem { Path = path, Error = "Invalid recovery record" }); continue; }
                    if (active.ContainsKey(value.Owner))
                    { scan.Items.Add(new RecoveryItem { Path = path, Error = "Live ownership record; restore or restart first" }); continue; }
                    var item = Assess(path, value, snapshot);
                    if (item.Decision == RecoveryDecision.AlreadyBaseline) { RequireSame(path, value); File.Delete(path); continue; }
                    if (archiveChanged && item.Decision == RecoveryDecision.CurrentRampChanged)
                    { Archive(path, value); item.Archived = true; }
                    scan.Items.Add(item);
                }
            }
            catch (Exception ex) { scan.Success = false; scan.Items.Add(new RecoveryItem { Error = ex.GetType().Name }); }
            return scan;
        }
        private void Archive(string path, RecoveryEvidence evidence)
        { RequireSame(path, evidence); File.Move(path, path + "." + Guid.NewGuid().ToString("N") + ".kept"); }
        private void ArchivePath(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return;
            File.Move(path, path + "." + Guid.NewGuid().ToString("N") + ".kept");
        }
        internal StartupRecoveryResult AutoResolveStartup()
        {
            var result = new StartupRecoveryResult();
            var scan = Scan(archiveChanged: true);
            foreach (var item in scan.Items)
            {
                if (item.Archived) { result.ArchivedCount++; continue; }
                if (item.Error == null && item.Decision == RecoveryDecision.OfferExplicitRestore && item.Observed.HasValue)
                {
                    var r = Resolve(item, true);
                    if (r.Success) { result.RestoredCount++; continue; }
                }
                if (!string.IsNullOrEmpty(item.Path))
                {
                    try { ArchivePath(item.Path); result.ArchivedCount++; }
                    catch (Exception ex) { Program.Log("Recovery auto-archive failed: " + ex.GetType().Name); }
                }
            }
            return result;
        }
        internal ApplyResult Resolve(RecoveryItem chosen, bool restore)
        {
            try
            {
                if (chosen == null || chosen.Evidence == null || chosen.Archived || chosen.Error != null || active.ContainsKey(chosen.Evidence.Owner))
                    return new ApplyResult(false, "Recovery record is not actionable");
                RequireSame(chosen.Path, chosen.Evidence);
                if (!restore) { Archive(chosen.Path, chosen.Evidence); return new ApplyResult(true, "Kept current colors; no hardware write"); }
                if (chosen.Decision != RecoveryDecision.OfferExplicitRestore || !chosen.Observed.HasValue) return new ApplyResult(false, "No eligible recovery consent");
                var now = Assess(chosen.Path, chosen.Evidence, GammaEngine.ReadDiagnostics(delegate { return true; }));
                if (now.Decision == RecoveryDecision.AlreadyBaseline) { RequireSame(chosen.Path, chosen.Evidence); File.Delete(chosen.Path); return new ApplyResult(true, "Already baseline"); }
                if (now.Decision != RecoveryDecision.OfferExplicitRestore || !now.Observed.HasValue || !Equal(now.Observed.Value, chosen.Observed.Value))
                    return new ApplyResult(false, "Recovery eligibility changed; refresh and review");
                RequireSame(chosen.Path, chosen.Evidence);
                if (!GammaEngine.RestoreEvidence(now.Device, chosen.Evidence, now.Observed.Value,
                    delegate { RequireSame(chosen.Path, chosen.Evidence); })) return new ApplyResult(false, "Recovery unverified; record retained");
                RequireSame(chosen.Path, chosen.Evidence); File.Delete(chosen.Path);
                return new ApplyResult(true, "Recovery verified exactly");
            }
            catch (Exception ex) { Program.Log("Recovery resolution failed: " + ex.GetType().Name); return new ApplyResult(false, "Recovery failed; record retained"); }
        }
    }
}
