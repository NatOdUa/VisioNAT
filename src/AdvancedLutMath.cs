using System;

namespace VisioNAT
{
    // Pure, hardware-free LUT curve building blocks (shadow boost, warmth, transitions).
    public static class AdvancedLutMath
    {
        public static double ShadowValue(double input, double strength, double cutoff)
        {
            CheckRange(input, 0, 1, "input");
            CheckRange(strength, 0, 1, "strength");
            CheckRange(cutoff, 0.25, 0.50, "cutoff");
            if (strength == 0 || input >= cutoff || input == 0) return input;
            double r = 1 - input / cutoff;
            // Derivative >= 1 - strength/3, so no reversals.
            return input + strength * input * r * r;
        }

        // Relative warmth, not an absolute calibrated CCT or clinical filter.
        // Never amplify red above the original; 6500 K is an exact identity.
        public static double[] WarmthGains(int kelvin)
        {
            if (kelvin < 4500 || kelvin > 6500) throw new ArgumentOutOfRangeException("kelvin");
            if (kelvin == 6500) return new double[] { 1, 1, 1 };
            double w = (6500.0 - kelvin) / 2000.0;
            return new double[] { 1, 1 - 0.15 * w, 1 - 0.35 * w };
        }

        public static double[] EffectiveChannelGains(int kelvin, int redGain, int greenGain, int blueGain)
        {
            if (redGain < 50 || redGain > 100) throw new ArgumentOutOfRangeException("redGain");
            if (greenGain < 50 || greenGain > 100) throw new ArgumentOutOfRangeException("greenGain");
            if (blueGain < 50 || blueGain > 100) throw new ArgumentOutOfRangeException("blueGain");
            double[] gains = WarmthGains(kelvin);
            gains[0] *= redGain / 100.0;
            gains[1] *= greenGain / 100.0;
            gains[2] *= blueGain / 100.0;
            return gains;
        }

        public static GammaEngine.RAMP BuildCorrection(double gamma, double brightness, double contrast,
            int curveMode, double shadowStrength, double shadowCutoff, int kelvin)
        {
            return BuildCorrection(gamma, brightness, contrast, curveMode, shadowStrength, shadowCutoff, kelvin, 100, 100, 100);
        }

        public static GammaEngine.RAMP BuildCorrection(double gamma, double brightness, double contrast,
            int curveMode, double shadowStrength, double shadowCutoff, int kelvin, int redGain, int greenGain, int blueGain)
        {
            CheckRange(gamma, 0.5, 3, "gamma");
            CheckRange(brightness, 0, 100, "brightness");
            CheckRange(contrast, 0, 100, "contrast");
            CheckRange(shadowStrength, 0, 1, "shadowStrength");
            CheckRange(shadowCutoff, 0.25, 0.50, "shadowCutoff");
            if (curveMode != 0 && curveMode != 1) throw new ArgumentOutOfRangeException("curveMode");
            double[] gains = EffectiveChannelGains(kelvin, redGain, greenGain, blueGain);
            // Keep legacy presets exactly compatible when the new options are off.
            if (shadowStrength == 0 && kelvin == 6500 && redGain == 100 && greenGain == 100 && blueGain == 100)
                return LutMath.BuildRamp(gamma, brightness, contrast, curveMode);
            var ramp = LutMath.CreateEmptyRamp();
            ushort prevR = 0, prevG = 0, prevB = 0;
            for (int i = 0; i < 256; i++)
            {
                double boostedInput = ShadowValue(i / 255.0, shadowStrength, shadowCutoff);
                double value = LutMath.Evaluate(boostedInput, gamma, brightness, contrast, curveMode);
                ramp.Red[i] = prevR = QuantizeMonotone(value * gains[0], prevR);
                ramp.Green[i] = prevG = QuantizeMonotone(value * gains[1], prevG);
                ramp.Blue[i] = prevB = QuantizeMonotone(value * gains[2], prevB);
            }
            return ramp;
        }

        // Compose in signal-code space: B_c(T_c(x)), never B of a previously boosted ramp.
        // An identity T preserves captured baseline samples exactly, including RGB differences.
        public static GammaEngine.RAMP ComposeCalibration(ref GammaEngine.RAMP baseline, ref GammaEngine.RAMP correction)
        {
            RequireMonotone(ref baseline, "baseline");
            RequireMonotone(ref correction, "correction");
            var result = LutMath.CreateEmptyRamp();
            for (int i = 0; i < 256; i++)
            {
                result.Red[i] = Sample(baseline.Red, correction.Red[i]);
                result.Green[i] = Sample(baseline.Green, correction.Green[i]);
                result.Blue[i] = Sample(baseline.Blue, correction.Blue[i]);
            }
            return result;
        }

        public static GammaEngine.RAMP Interpolate(ref GammaEngine.RAMP from, ref GammaEngine.RAMP to, double fraction)
        {
            CheckRange(fraction, 0, 1, "fraction");
            RequireMonotone(ref from, "from"); RequireMonotone(ref to, "to");
            var result = LutMath.CreateEmptyRamp();
            for (int i = 0; i < 256; i++)
            {
                result.Red[i] = Blend(from.Red[i], to.Red[i], fraction);
                result.Green[i] = Blend(from.Green[i], to.Green[i], fraction);
                result.Blue[i] = Blend(from.Blue[i], to.Blue[i], fraction);
            }
            return result;
        }

        // Estimate a safe upper bound on transition writes, INCLUDING the final target.
        // No actual timer or GDI call here. Slow hardware falls back to a single write.
        public static int TransitionWriteBudget(int durationMs, double measuredWriteMs)
        {
            if (durationMs < 0 || durationMs > 500) throw new ArgumentOutOfRangeException("durationMs");
            if (double.IsNaN(measuredWriteMs) || double.IsInfinity(measuredWriteMs) || measuredWriteMs < 0)
                throw new ArgumentOutOfRangeException("measuredWriteMs");
            if (durationMs == 0) return 1;
            double interval = Math.Max(40, measuredWriteMs * 1.5);
            return Math.Max(1, Math.Min(8, (int)Math.Floor(durationMs / interval)));
        }

        public static bool IsMonotone(ref GammaEngine.RAMP ramp)
        { return Monotone(ramp.Red) && Monotone(ramp.Green) && Monotone(ramp.Blue); }

        private static bool Monotone(ushort[] channel)
        {
            if (channel == null || channel.Length != 256) return false;
            for (int i = 1; i < 256; i++) if (channel[i] < channel[i - 1]) return false;
            return true;
        }
        private static void RequireMonotone(ref GammaEngine.RAMP ramp, string name)
        { if (!IsMonotone(ref ramp)) throw new ArgumentException("Invalid or nonmonotone LUT", name); }
        private static ushort Sample(ushort[] channel, ushort code)
        {
            int index = code / 257;
            int rem = code % 257;
            if (rem == 0 || index == 255) return channel[index];
            // Integer interpolation avoids rounding drift for identity correction.
            return (ushort)((channel[index] * (257 - rem) + channel[index + 1] * rem + 128) / 257);
        }
        private static ushort Blend(ushort a, ushort b, double t)
        { return (ushort)Math.Round(a * (1 - t) + b * t); }
        private static ushort QuantizeMonotone(double value, ushort prev)
        {
            int quantized = (int)Math.Round(Math.Max(0, Math.Min(1, value)) * 65535);
            return (ushort)Math.Max(quantized, prev);
        }
        private static void CheckRange(double value, double minimum, double maximum, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < minimum || value > maximum)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
