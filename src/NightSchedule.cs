using System;
using System.Collections.Generic;
using System.Globalization;

namespace VisioNAT
{
    /// <summary>
    /// Time-based Night Shield Kelvin ramp (opt-in, zero network/geolocation)
    /// and built-in Color-Accurate Auto-Pause matcher for creative applications.
    /// Strict C# 5 compatible.
    /// </summary>
    internal static class NightSchedule
    {
        private static readonly HashSet<string> ColorAccurateApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "photoshop.exe",
            "lightroom.exe",
            "lightroomclassic.exe",
            "adobe premiere pro.exe",
            "afterfx.exe",
            "resolve.exe",
            "blender.exe",
            "illustrator.exe",
            "gimp.exe",
            "gimp-2.10.exe",
            "gimp-3.0.exe",
            "krita.exe",
            "affinityphoto2.exe",
            "affinitydesigner2.exe",
            "captureone.exe"
        };

        internal static bool TryParseTimeOfDay(string hhmm, out int totalMinutes)
        {
            totalMinutes = 0;
            if (string.IsNullOrEmpty(hhmm) || hhmm.Length != 5 || hhmm[2] != ':') return false;
            int h, m;
            if (!int.TryParse(hhmm.Substring(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out h)) return false;
            if (!int.TryParse(hhmm.Substring(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out m)) return false;
            if (h < 0 || h > 23 || m < 0 || m > 59) return false;
            totalMinutes = h * 60 + m;
            return true;
        }

        internal static int ComputeEffectiveKelvin(DateTime localNow, bool enabled, string startHHmm,
            string endHHmm, int targetKelvin, int rampMinutes)
        {
            if (!enabled) return 6500;
            int clampedTarget = Math.Max(4500, Math.Min(6500, targetKelvin));
            if (clampedTarget >= 6500) return 6500;

            int startMin, endMin;
            if (!TryParseTimeOfDay(startHHmm, out startMin) || !TryParseTimeOfDay(endHHmm, out endMin))
                return 6500;
            if (startMin == endMin) return 6500;

            int nowMin = localNow.Hour * 60 + localNow.Minute;
            int duration;
            int elapsed;
            if (startMin < endMin)
            {
                duration = endMin - startMin;
                if (nowMin < startMin || nowMin >= endMin) return 6500;
                elapsed = nowMin - startMin;
            }
            else
            {
                // Overnight window (e.g., 21:00 -> 07:00)
                duration = (1440 - startMin) + endMin;
                if (nowMin >= startMin)
                    elapsed = nowMin - startMin;
                else if (nowMin < endMin)
                    elapsed = (1440 - startMin) + nowMin;
                else
                    return 6500;
            }

            int effRamp = Math.Max(0, Math.Min(rampMinutes, duration / 2));
            if (effRamp == 0) return clampedTarget;

            double factor = 1.0;
            if (elapsed < effRamp)
                factor = elapsed / (double)effRamp;
            else if (duration - elapsed < effRamp)
                factor = (duration - elapsed) / (double)effRamp;

            int kelvin = (int)Math.Round(6500.0 - (6500.0 - clampedTarget) * factor);
            return Math.Max(clampedTarget, Math.Min(6500, kelvin));
        }

        internal static bool IsColorAccurateApp(string exeName)
        {
            if (string.IsNullOrWhiteSpace(exeName)) return false;
            return ColorAccurateApps.Contains(exeName.Trim());
        }
    }
}
