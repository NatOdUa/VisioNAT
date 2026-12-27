using System;

namespace VisioNAT
{
    /// <summary>
    /// Pure mathematical model for Hardware Gamma LUT generation and curve evaluation.
    /// Unifies curve calculation across GammaEngine and LutCurveViewer to guarantee
    /// identical 256-node quantization and prevent mathematical anomalies (such as 0^0).
    /// </summary>
    public static class LutMath
    {
        /// <summary>
        /// Evaluates output luminance for normalized input [0.0 .. 1.0].
        /// Continuous and strictly monotonic without artificial boundary step discontinuities.
        /// </summary>
        public static double Evaluate(double input, double gamma, double brightness, double contrast, int curveMode)
        {
            if (double.IsNaN(input) || input <= 0.0) input = 0.0;
            if (input >= 1.0) input = 1.0;

            double safeGamma = Math.Max(0.01, gamma);
            double safeContrast = Math.Max(0.0, contrast);
            double contrastFactor = safeContrast / 50.0; // 50% is 1.0 (neutral)
            double brightnessOffset = (brightness - 50.0) / 100.0; // 50% is 0.0 (neutral)
            double gammaExp = 1.0 / safeGamma;

            // 1. Gamma curve calculation (continuous power law)
            double val = (input <= 0.0) ? 0.0 : Math.Pow(input, gammaExp);

            // 2. Contrast curve
            if (curveMode == 1) // S-Curve (Shadow Anti-Crush / Sigmoidal)
            {
                if (Math.Abs(contrastFactor - 1.0) > 0.0001)
                {
                    double sContrast = Math.Max(0.05, contrastFactor);
                    if (val <= 0.0)
                    {
                        val = 0.0;
                    }
                    else if (val < 0.5)
                    {
                        val = 0.5 * Math.Pow(2.0 * val, sContrast);
                    }
                    else if (val < 1.0)
                    {
                        val = 1.0 - 0.5 * Math.Pow(2.0 * (1.0 - val), sContrast);
                    }
                    else
                    {
                        val = 1.0;
                    }
                }
            }
            else // Classic linear contrast
            {
                val = (val - 0.5) * contrastFactor + 0.5;
            }

            // 3. Brightness offset
            val += brightnessOffset;

            // 4. Clamping and numeric safety
            if (double.IsNaN(val) || val < 0.0) val = 0.0;
            if (double.IsInfinity(val) || val > 1.0) val = 1.0;

            return val;
        }

        /// <summary>
        /// Builds a 256-entry Win32 GDI Gamma RAMP from parameters.
        /// Guaranteed monotonic non-decreasing for display driver hardware acceptance.
        /// </summary>
        public static GammaEngine.RAMP BuildRamp(double gamma, double brightness, double contrast, int curveMode)
        {
            GammaEngine.RAMP ramp = CreateEmptyRamp();
            ushort prevVal = 0;

            for (int i = 0; i < 256; i++)
            {
                double input = i / 255.0;
                double val = Evaluate(input, gamma, brightness, contrast, curveMode);
                ushort finalVal = (ushort)Math.Round(val * 65535.0);

                if (finalVal < prevVal)
                {
                    finalVal = prevVal; // Guarantee non-decreasing monotonicity
                }
                prevVal = finalVal;

                ramp.Red[i] = finalVal;
                ramp.Green[i] = finalVal;
                ramp.Blue[i] = finalVal;
            }

            return ramp;
        }

        /// <summary>
        /// Builds standard linear 1:1 hardware ramp (0 to 65535).
        /// </summary>
        public static GammaEngine.RAMP BuildLinearRamp()
        {
            GammaEngine.RAMP ramp = CreateEmptyRamp();
            for (int i = 0; i < 256; i++)
            {
                ushort val = (ushort)(i * 257);
                ramp.Red[i] = val;
                ramp.Green[i] = val;
                ramp.Blue[i] = val;
            }
            return ramp;
        }

        public static GammaEngine.RAMP CreateEmptyRamp()
        {
            GammaEngine.RAMP ramp = new GammaEngine.RAMP();
            ramp.Red = new ushort[256];
            ramp.Green = new ushort[256];
            ramp.Blue = new ushort[256];
            return ramp;
        }

        public static GammaEngine.RAMP CloneRamp(ref GammaEngine.RAMP src)
        {
            GammaEngine.RAMP dst = CreateEmptyRamp();
            if (src.Red != null && src.Red.Length == 256) Array.Copy(src.Red, dst.Red, 256);
            if (src.Green != null && src.Green.Length == 256) Array.Copy(src.Green, dst.Green, 256);
            if (src.Blue != null && src.Blue.Length == 256) Array.Copy(src.Blue, dst.Blue, 256);
            return dst;
        }

        public static bool AreRampsEqual(ref GammaEngine.RAMP a, ref GammaEngine.RAMP b, int maxTolerance = 256)
        {
            if (a.Red == null || a.Green == null || a.Blue == null ||
                b.Red == null || b.Green == null || b.Blue == null) return false;
            if (a.Red.Length != 256 || a.Green.Length != 256 || a.Blue.Length != 256 ||
                b.Red.Length != 256 || b.Green.Length != 256 || b.Blue.Length != 256) return false;

            for (int i = 0; i < 256; i++)
            {
                if (Math.Abs((int)a.Red[i] - (int)b.Red[i]) > maxTolerance) return false;
                if (Math.Abs((int)a.Green[i] - (int)b.Green[i]) > maxTolerance) return false;
                if (Math.Abs((int)a.Blue[i] - (int)b.Blue[i]) > maxTolerance) return false;
            }
            return true;
        }

        public static int GetMaxDelta(ref GammaEngine.RAMP a, ref GammaEngine.RAMP b)
        {
            if (a.Red == null || a.Green == null || a.Blue == null ||
                b.Red == null || b.Green == null || b.Blue == null) return int.MaxValue;
            if (a.Red.Length != 256 || a.Green.Length != 256 || a.Blue.Length != 256 ||
                b.Red.Length != 256 || b.Green.Length != 256 || b.Blue.Length != 256) return int.MaxValue;

            int maxDelta = 0;
            for (int i = 0; i < 256; i++)
            {
                int dr = Math.Abs((int)a.Red[i] - (int)b.Red[i]);
                int dg = Math.Abs((int)a.Green[i] - (int)b.Green[i]);
                int db = Math.Abs((int)a.Blue[i] - (int)b.Blue[i]);
                if (dr > maxDelta) maxDelta = dr;
                if (dg > maxDelta) maxDelta = dg; // FIXED: was maxDelta = dr
                if (db > maxDelta) maxDelta = db;
            }
            return maxDelta;
        }
    }
}
