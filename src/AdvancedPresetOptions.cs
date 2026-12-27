using System;
using System.Globalization;

namespace VisioNAT
{
    public sealed class AdvancedPresetOptions
    {
        public static readonly AdvancedPresetOptions Default = new AdvancedPresetOptions(0, 40, 6500, 0, false);
        public readonly int ShadowStrength, ShadowCutoff, Kelvin, TransitionMs;
        public readonly bool PreserveCalibration;
        public AdvancedPresetOptions(int strength, int cutoff, int kelvin, int transitionMs, bool preserveCalibration)
        {
            ShadowStrength = Clamp(strength, 0, 100);
            ShadowCutoff = Clamp(cutoff, 25, 50);
            Kelvin = Clamp(kelvin, 4500, 6500);
            TransitionMs = Clamp(transitionMs, 0, 500);
            PreserveCalibration = preserveCalibration;
        }
        private static int Clamp(int x, int lo, int hi) { return Math.Max(lo, Math.Min(hi, x)); }
        public bool HasColorEffect { get { return ShadowStrength != 0 || Kelvin != 6500 || PreserveCalibration; } }
        public bool IsDefault { get { return !HasColorEffect && ShadowCutoff == 40 && TransitionMs == 0; } }
        // Order: shadow %, cutoff %, relative K, transition ms, preserve (0/1).
        // A legacy record has no suffix. Partial/malformed extensions are ignored as a unit.
        internal static bool ValidFields(string[] fields, int offset)
        {
            if (fields == null || offset < 0) return false;
            if (fields.Length == offset) return true; // Legacy record
            if (fields.Length - offset != 5) return false;
            int[] v = new int[5];
            for (int i = 0; i < v.Length; i++)
                if (!int.TryParse(fields[offset + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return false;
            return v[0] >= 0 && v[0] <= 100 && v[1] >= 25 && v[1] <= 50 && v[2] >= 4500 && v[2] <= 6500 &&
                v[3] >= 0 && v[3] <= 500 && (v[4] == 0 || v[4] == 1);
        }

        public static AdvancedPresetOptions FromFields(string[] fields, int offset)
        {
            if (fields == null || offset < 0 || fields.Length - offset != 5) return Default;
            int[] v = new int[5];
            for (int i = 0; i < v.Length; i++)
                if (!int.TryParse(fields[offset + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return Default;
            if (v[0] < 0 || v[0] > 100 || v[1] < 25 || v[1] > 50 || v[2] < 4500 || v[2] > 6500 ||
                v[3] < 0 || v[3] > 500 || (v[4] != 0 && v[4] != 1)) return Default;
            return new AdvancedPresetOptions(v[0], v[1], v[2], v[3], v[4] == 1);
        }
        public string Suffix(string separator)
        {
            if (IsDefault) return "";
            return separator + string.Join(separator, new string[] { ShadowStrength.ToString(CultureInfo.InvariantCulture),
                ShadowCutoff.ToString(CultureInfo.InvariantCulture), Kelvin.ToString(CultureInfo.InvariantCulture),
                TransitionMs.ToString(CultureInfo.InvariantCulture), PreserveCalibration ? "1" : "0" });
        }
    }
}
