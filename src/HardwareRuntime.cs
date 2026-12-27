using System;

namespace VisioNAT
{
    // All runtime hardware entry points are marshalled onto this lane by MainForm/Program.
    // Unit tests may explicitly use the synchronous legacy constructor with a fake backend.
    internal sealed class HardwareRestoreResult : ApplyResult
    {
        public readonly bool HasDirtyDisplays;
        public HardwareRestoreResult(bool success, bool dirty, string message) : base(success, message)
        { HasDirtyDisplays = dirty; }
    }

    internal static class HardwareRuntime
    {
        internal static ApplyResult Restore(Func<bool> unused)
        {
            bool ok = GammaEngine.RestoreAllDisplays();
            bool verified = ok && GammaEngine.AreAllDisplaysRestored();
            var result = new HardwareRestoreResult(verified, GammaEngine.IsAnyDisplayModified(),
                verified ? "Calibration restored" : "Restoration pending or unverified");
            foreach (var pair in GammaEngine.GetAllDisplayStates())
                result.PerDisplayStatus[pair.Key] = pair.Value.LastStatus;
            return result;
        }

        internal static ApplyResult Apply(double gamma, double brightness, double contrast, int mode,
                                          string target, Func<bool> canContinue, AdvancedPresetOptions options = null, string expectedHardwareId = null,
                                          bool allowGameIdentityReset = false)
        {
            if (!canContinue()) return new ApplyResult(false, "Superseded");
            if (!ColorPreset.ValidParameters(gamma, brightness, contrast, mode))
                return new ApplyResult(false, "Invalid color parameters; no hardware write");
            options = options ?? AdvancedPresetOptions.Default;
            // Legacy path bit-identical when new color features are off.
            var ramp = options.ShadowStrength == 0 && options.Kelvin == 6500 && !options.HasRgbBalance
                ? LutMath.BuildRamp(gamma, brightness, contrast, mode)
                : AdvancedLutMath.BuildCorrection(gamma, brightness, contrast, mode,
                    options.ShadowStrength / 100.0, options.ShadowCutoff / 100.0, options.Kelvin,
                    options.RedGain, options.GreenGain, options.BlueGain);
            return GammaEngine.ApplyCustomRamp(ref ramp, target, canContinue, options, expectedHardwareId, allowGameIdentityReset);
        }
    }
}
