using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VisioNAT
{
    internal enum DiagnosticReadStatus { ReadFailed, IdentityUnknown, NotSdr, Read }

    // Detached, lane-owned snapshots; after completion the UI alone owns the result.
    // Never expose live DisplayState references or default zero arrays as observed LUTs.
    internal sealed class DisplayDiagnosticSample
    {
        internal readonly string DeviceName, HardwareId;
        internal readonly bool IsPrimary;
        internal DisplayDiagnosticSample(string device, string owner, bool primary)
        { DeviceName = device; HardwareId = owner; IsPrimary = primary; }
        internal bool IsHistorical;
        internal DisplayDiagnosticSample Historical;
        internal DateTime SampleUtc;
        internal DateTime? LastWriteAtUtc;
        internal double ReadMilliseconds;
        internal double? LastWriteMilliseconds;
        internal bool? Dirty;
        internal DisplayHdrStatus HdrStatus = DisplayHdrStatus.Unknown;
        internal DisplayApplyStatus LastOperation = DisplayApplyStatus.Uninitialized;
        internal DiagnosticReadStatus ReadStatus;
        internal GammaEngine.RAMP? Baseline, Requested, Observed;
        internal int? DeltaToBaseline { get { return Delta(Baseline, Observed); } }
        internal int? DeltaToRequested { get { return Delta(Requested, Observed); } }
        private static int? Delta(GammaEngine.RAMP? a, GammaEngine.RAMP? b)
        {
            if (!a.HasValue || !b.HasValue) return null;
            var x = a.Value; var y = b.Value;
            return LutMath.GetMaxDelta(ref x, ref y);
        }
        internal DisplayDiagnosticSample CloneHistorical()
        {
            return new DisplayDiagnosticSample(DeviceName, HardwareId, IsPrimary)
            {
                IsHistorical = IsHistorical, SampleUtc = SampleUtc, LastWriteAtUtc = LastWriteAtUtc,
                ReadMilliseconds = ReadMilliseconds, LastWriteMilliseconds = LastWriteMilliseconds,
                Dirty = Dirty, HdrStatus = HdrStatus, LastOperation = LastOperation, ReadStatus = ReadStatus,
                Baseline = Copy(Baseline), Requested = Copy(Requested), Observed = Copy(Observed)
            };
        }
        private static GammaEngine.RAMP? Copy(GammaEngine.RAMP? r)
        { if (!r.HasValue) return null; var v = r.Value; return LutMath.CloneRamp(ref v); }
        internal string ToCsv()
        {
            // Deliberately local, data-only export: no device instance IDs, paths or process names.
            var sb = new StringBuilder("index,baseline_r,baseline_g,baseline_b,requested_r,requested_g,requested_b,observed_r,observed_g,observed_b\r\n");
            for (int i = 0; i < 256; i++)
            {
                sb.Append(i.ToString(CultureInfo.InvariantCulture));
                Append(sb, Baseline, i); Append(sb, Requested, i); Append(sb, Observed, i);
                sb.Append("\r\n");
            }
            return sb.ToString();
        }
        private static void Append(StringBuilder sb, GammaEngine.RAMP? ramp, int i)
        {
            if (!ramp.HasValue || !HardwareDiagnosticsResult.ValidRamp(ramp.Value)) { sb.Append(",,,"); return; }
            var r = ramp.Value;
            sb.Append(',').Append(r.Red[i].ToString(CultureInfo.InvariantCulture));
            sb.Append(',').Append(r.Green[i].ToString(CultureInfo.InvariantCulture));
            sb.Append(',').Append(r.Blue[i].ToString(CultureInfo.InvariantCulture));
        }
        public override string ToString() { return DeviceName + (IsPrimary ? " *" : ""); }
    }

    internal sealed class HardwareDiagnosticsResult : ApplyResult
    {
        internal readonly List<DisplayDiagnosticSample> Displays = new List<DisplayDiagnosticSample>();
        internal int DisconnectedDirty;
        internal int PendingDirty;
        internal HardwareDiagnosticsResult() : base(true, "Diagnostic snapshot; not a hardware apply result") { }
        internal static bool ValidRamp(GammaEngine.RAMP r)
        { return r.Red != null && r.Red.Length == 256 && r.Green != null && r.Green.Length == 256 && r.Blue != null && r.Blue.Length == 256; }
    }
}
