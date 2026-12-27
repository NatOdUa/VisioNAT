using System;
using System.Globalization;

namespace VisioNAT
{
    public sealed class AdvancedPresetOptions
    {
        public static readonly AdvancedPresetOptions Default = new AdvancedPresetOptions(0, 40, 6500, 0, false, 100, 100, 100);
        public readonly int ShadowStrength, ShadowCutoff, Kelvin, TransitionMs;
        public readonly bool PreserveCalibration;
        public readonly int RedGain, GreenGain, BlueGain;
        public AdvancedPresetOptions(int strength, int cutoff, int kelvin, int transitionMs, bool preserveCalibration)
            : this(strength, cutoff, kelvin, transitionMs, preserveCalibration, 100, 100, 100)
        {
        }
        public AdvancedPresetOptions(int strength, int cutoff, int kelvin, int transitionMs, bool preserveCalibration,
            int redGain, int greenGain, int blueGain)
        {
            ShadowStrength = Clamp(strength, 0, 100);
            ShadowCutoff = Clamp(cutoff, 25, 50);
            Kelvin = Clamp(kelvin, 4500, 6500);
            TransitionMs = Clamp(transitionMs, 0, 500);
            PreserveCalibration = preserveCalibration;
            RedGain = Clamp(redGain, 50, 100);
            GreenGain = Clamp(greenGain, 50, 100);
            BlueGain = Clamp(blueGain, 50, 100);
        }
        private static int Clamp(int x, int lo, int hi) { return Math.Max(lo, Math.Min(hi, x)); }
        public bool HasRgbBalance { get { return RedGain != 100 || GreenGain != 100 || BlueGain != 100; } }
        public bool HasColorEffect { get { return ShadowStrength != 0 || Kelvin != 6500 || PreserveCalibration || HasRgbBalance; } }
        public bool IsDefault { get { return !HasColorEffect && ShadowCutoff == 40 && TransitionMs == 0; } }
        // Order: shadow %, cutoff %, relative K, transition ms, preserve (0/1)[, red %, green %, blue %].
        // A legacy record has no suffix. v2.2-v2.4 has 5 fields. v2.5+ with RGB balance has 8 fields.
        internal static bool ValidFields(string[] fields, int offset)
        {
            if (fields == null || offset < 0) return false;
            int count = fields.Length - offset;
            if (count == 0) return true; // Legacy record
            if (count != 5 && count != 8) return false;
            int[] v = new int[count];
            for (int i = 0; i < count; i++)
                if (!int.TryParse(fields[offset + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return false;
            if (!(v[0] >= 0 && v[0] <= 100 && v[1] >= 25 && v[1] <= 50 && v[2] >= 4500 && v[2] <= 6500 &&
                v[3] >= 0 && v[3] <= 500 && (v[4] == 0 || v[4] == 1))) return false;
            if (count == 8)
                return v[5] >= 50 && v[5] <= 100 && v[6] >= 50 && v[6] <= 100 && v[7] >= 50 && v[7] <= 100;
            return true;
        }

        public static AdvancedPresetOptions FromFields(string[] fields, int offset)
        {
            if (fields == null || offset < 0) return Default;
            int count = fields.Length - offset;
            if (count != 5 && count != 8) return Default;
            int[] v = new int[count];
            for (int i = 0; i < count; i++)
                if (!int.TryParse(fields[offset + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return Default;
            if (v[0] < 0 || v[0] > 100 || v[1] < 25 || v[1] > 50 || v[2] < 4500 || v[2] > 6500 ||
                v[3] < 0 || v[3] > 500 || (v[4] != 0 && v[4] != 1)) return Default;
            if (count == 8)
            {
                if (v[5] < 50 || v[5] > 100 || v[6] < 50 || v[6] > 100 || v[7] < 50 || v[7] > 100) return Default;
                return new AdvancedPresetOptions(v[0], v[1], v[2], v[3], v[4] == 1, v[5], v[6], v[7]);
            }
            return new AdvancedPresetOptions(v[0], v[1], v[2], v[3], v[4] == 1);
        }
        public string Suffix(string separator)
        {
            if (IsDefault) return "";
            if (!HasRgbBalance)
                return separator + string.Join(separator, new string[] { ShadowStrength.ToString(CultureInfo.InvariantCulture),
                    ShadowCutoff.ToString(CultureInfo.InvariantCulture), Kelvin.ToString(CultureInfo.InvariantCulture),
                    TransitionMs.ToString(CultureInfo.InvariantCulture), PreserveCalibration ? "1" : "0" });
            return separator + string.Join(separator, new string[] { ShadowStrength.ToString(CultureInfo.InvariantCulture),
                ShadowCutoff.ToString(CultureInfo.InvariantCulture), Kelvin.ToString(CultureInfo.InvariantCulture),
                TransitionMs.ToString(CultureInfo.InvariantCulture), PreserveCalibration ? "1" : "0",
                RedGain.ToString(CultureInfo.InvariantCulture), GreenGain.ToString(CultureInfo.InvariantCulture),
                BlueGain.ToString(CultureInfo.InvariantCulture) });
        }
    }
}
