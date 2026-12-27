using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VisioNAT
{
    // Portable record codec and conservative eligibility. The separate
    // CrashRecoveryJournal controls write-ahead persistence and explicit consent.
    // This codec itself has no hardware side effects.
    internal enum RecoveryDecision { Deferred, AlreadyBaseline, OfferExplicitRestore, CurrentRampChanged }

    internal sealed class RecoveryEvidence
    {
        internal readonly string Owner;
        internal readonly DateTime CapturedUtc;
        internal readonly GammaEngine.RAMP Baseline;
        internal readonly GammaEngine.RAMP PendingWrite;
        internal readonly GammaEngine.RAMP? PreviousObserved;
        internal RecoveryEvidence(string owner, DateTime utc, GammaEngine.RAMP baseline, GammaEngine.RAMP pending, GammaEngine.RAMP? previous)
        {
            if (string.IsNullOrWhiteSpace(owner) || owner.Length > 1024 || owner != owner.Trim() ||
                string.Equals(owner, "DEFAULT_DISPLAY1", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Unconfirmed owner");
            if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("UTC required");
            if (!HardwareDiagnosticsResult.ValidRamp(baseline) || !HardwareDiagnosticsResult.ValidRamp(pending) ||
                (previous.HasValue && !HardwareDiagnosticsResult.ValidRamp(previous.Value))) throw new ArgumentException("Invalid LUT");
            Owner = owner; CapturedUtc = utc;
            Baseline = LutMath.CloneRamp(ref baseline); PendingWrite = LutMath.CloneRamp(ref pending);
            if (previous.HasValue) { var p = previous.Value; PreviousObserved = LutMath.CloneRamp(ref p); }
        }
        internal RecoveryDecision Assess(string currentOwner, bool unique, DisplayHdrStatus hdr, GammaEngine.RAMP? readback)
        {
            if (!unique || hdr != DisplayHdrStatus.Sdr || !string.Equals(Owner, currentOwner, StringComparison.OrdinalIgnoreCase) ||
                !readback.HasValue || !HardwareDiagnosticsResult.ValidRamp(readback.Value)) return RecoveryDecision.Deferred;
            var observed = readback.Value; var baseline = Baseline; var pending = PendingWrite;
            if (LutMath.GetMaxDelta(ref observed, ref baseline) == 0) return RecoveryDecision.AlreadyBaseline;
            if (LutMath.GetMaxDelta(ref observed, ref pending) == 0) return RecoveryDecision.OfferExplicitRestore;
            if (PreviousObserved.HasValue)
            {
                var previous = PreviousObserved.Value;
                if (LutMath.GetMaxDelta(ref observed, ref previous) == 0) return RecoveryDecision.OfferExplicitRestore;
            }
            // Different current calibration may be legitimate OS / ICC / driver state.
            // Even an exact match is only evidence for manual consent, not authority.
            return RecoveryDecision.CurrentRampChanged;
        }
    }

    internal static class RecoveryEvidenceStore
    {
        private const int Magic = 0x4E565231; // NVR1 (binary, versioned)
        private const int Version = 1;
        private const int Limit = 16384;
        private const int DigestLength = 32;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        internal static byte[] Encode(RecoveryEvidence evidence)
        {
            if (evidence == null) throw new ArgumentNullException("evidence");
            using (var stream = new MemoryStream())
            {
                using (var w = new BinaryWriter(stream, StrictUtf8, true))
                {
                    w.Write(Magic); w.Write(Version); w.Write(evidence.CapturedUtc.Ticks);
                    byte[] owner = StrictUtf8.GetBytes(evidence.Owner);
                    w.Write(owner.Length); w.Write(owner);
                    WriteRamp(w, evidence.Baseline); WriteRamp(w, evidence.PendingWrite);
                    w.Write(evidence.PreviousObserved.HasValue);
                    if (evidence.PreviousObserved.HasValue) WriteRamp(w, evidence.PreviousObserved.Value);
                }
                byte[] data = stream.ToArray(); byte[] hash;
                using (var sha = SHA256.Create()) hash = sha.ComputeHash(data);
                stream.Write(hash, 0, hash.Length); return stream.ToArray();
            }
        }
        internal static bool TryDecode(byte[] bytes, out RecoveryEvidence result)
        {
            result = null;
            if (bytes == null || bytes.Length > Limit || bytes.Length < 3100) return false;
            int length = bytes.Length - DigestLength; byte[] hash;
            using (var sha = SHA256.Create()) hash = sha.ComputeHash(bytes, 0, length);
            for (int i = 0; i < DigestLength; i++) if (hash[i] != bytes[length + i]) return false;
            try
            {
                using (var stream = new MemoryStream(bytes, 0, length, false))
                using (var r = new BinaryReader(stream, StrictUtf8))
                {
                    if (r.ReadInt32() != Magic || r.ReadInt32() != Version) return false;
                    var utc = new DateTime(r.ReadInt64(), DateTimeKind.Utc);
                    int ownerLength = r.ReadInt32();
                    if (ownerLength < 1 || ownerLength > 4096 || ownerLength > stream.Length - stream.Position) return false;
                    byte[] owner = r.ReadBytes(ownerLength); if (owner.Length != ownerLength) return false;
                    var baseline = ReadRamp(r); var pending = ReadRamp(r);
                    byte flag = r.ReadByte(); if (flag > 1) return false;
                    GammaEngine.RAMP? previous = flag == 1 ? (GammaEngine.RAMP?)ReadRamp(r) : null;
                    if (stream.Position != stream.Length) return false;
                    result = new RecoveryEvidence(StrictUtf8.GetString(owner), utc, baseline, pending, previous);
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (ex is IOException || ex is ArgumentException || ex is OverflowException) return false;
                throw;
            }
        }
        private static void WriteRamp(BinaryWriter w, GammaEngine.RAMP r)
        {
            if (!HardwareDiagnosticsResult.ValidRamp(r)) throw new InvalidDataException("Invalid ramp");
            foreach (var channel in new ushort[][] { r.Red, r.Green, r.Blue })
                foreach (ushort v in channel) w.Write(v);
        }
        private static GammaEngine.RAMP ReadRamp(BinaryReader r)
        {
            var ramp = LutMath.CreateEmptyRamp();
            foreach (var channel in new ushort[][] { ramp.Red, ramp.Green, ramp.Blue })
                for (int i = 0; i < channel.Length; i++) channel[i] = r.ReadUInt16();
            return ramp;
        }
        // Single-lane writer only. Caller owns trusted private storage directory and
        // must preserve an existing journal on failures. No hardware side effects.
        internal static void SaveAtomic(string path, RecoveryEvidence evidence)
        {
            byte[] data = Encode(evidence);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (File.Exists(path))
                {
                    RecoveryEvidence existing;
                    if (!TryRead(path, out existing) || !string.Equals(existing.Owner, evidence.Owner, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Existing journal is corrupt or belongs to another monitor");
                    var oldBaseline = existing.Baseline; var newBaseline = evidence.Baseline;
                    if (existing.CapturedUtc != evidence.CapturedUtc || LutMath.GetMaxDelta(ref oldBaseline, ref newBaseline) != 0)
                        throw new IOException("Unresolved journal baseline cannot be replaced");
                }
                using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { fs.Write(data, 0, data.Length); fs.Flush(true); }
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        internal static bool TryRead(string path, out RecoveryEvidence evidence)
        {
            evidence = null;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length > Limit || fs.Length < 3100) return false;
                    byte[] bytes = new byte[(int)fs.Length]; int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int n = fs.Read(bytes, offset, bytes.Length - offset);
                        if (n == 0) return false; offset += n;
                    }
                    if (fs.ReadByte() != -1) return false;
                    return TryDecode(bytes, out evidence);
                }
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
