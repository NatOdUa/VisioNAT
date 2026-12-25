using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace VisioNAT.Tests
{
    internal static class StageV23Tests
    {
        private static int passed, failed;

        private static void Check(bool ok, string label)
        {
            if (ok) { passed++; Console.WriteLine("[PASS] " + label); }
            else { failed++; Console.WriteLine("[FAIL] " + label); }
        }

        private static void TestSelfUpdater()
        {
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://github.com/NatOdUa/VisioNAT/releases/download/v2.3.0/VisioNAT-2.3.0-windows-setup.exe")),
                "SelfUpdater allows official GitHub setup URL");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://github.com/NatOdUa/VisioNAT/releases/download/v2.3.0/SHA256SUMS_v2.3.0.txt")),
                "SelfUpdater allows official GitHub checksum URL");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://objects.githubusercontent.com/github-production-release-asset-2e65be/abc")),
                "SelfUpdater allows objects.githubusercontent.com redirect");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://release-assets.githubusercontent.com/asset/123")),
                "SelfUpdater allows release-assets.githubusercontent.com redirect");

            string[] badUrls = {
                "http://github.com/NatOdUa/VisioNAT/releases/download/v2.3.0/a.exe",
                "https://evil.example/VisioNAT-2.3.0-windows-setup.exe",
                "https://github.com.evil.example/NatOdUa/VisioNAT/releases/download/v2.3.0/a.exe",
                "https://user@github.com/NatOdUa/VisioNAT/releases/download/v2.3.0/a.exe",
                "https://github.com:8443/NatOdUa/VisioNAT/releases/download/v2.3.0/a.exe",
                "https://github.com/OtherOwner/VisioNAT/releases/download/v2.3.0/a.exe"
            };
            foreach (string u in badUrls)
                Check(!SelfUpdater.IsAllowedDownloadUri(new Uri(u)), "SelfUpdater rejects " + u);

            string sampleHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
            string sums = sampleHash.ToUpperInvariant() + "  VisioNAT-2.3.0-windows-setup.exe\r\n" +
                          "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210  VisioNAT-2.3.0-windows-portable.zip\n";
            string parsed;
            Check(SelfUpdater.TryParseChecksum(sums, "VisioNAT-2.3.0-windows-setup.exe", out parsed) && parsed == sampleHash,
                "SelfUpdater parses uppercase SHA256SUMS line");
            Check(!SelfUpdater.TryParseChecksum("1234  VisioNAT-2.3.0-windows-setup.exe", "VisioNAT-2.3.0-windows-setup.exe", out parsed),
                "SelfUpdater rejects short hash");
            Check(!SelfUpdater.TryParseChecksum(sums, "missing.exe", out parsed),
                "SelfUpdater rejects missing filename");

            string script = SelfUpdater.BuildRollbackScript(1234, @"C:\Test\App", @"C:\Test\App\VisioNAT.exe",
                @"C:\Temp\VisioNAT-2.3.0-windows-setup.exe", true, true);
            Check(script.Contains(".prev") && script.Contains("Invoke-Rollback") && script.Contains("/VERYSILENT") && script.Contains("-minimized"),
                "SelfUpdater rollback script has .prev backup, rollback, silent install, and minimized relaunch");
            string portScript = SelfUpdater.BuildRollbackScript(1234, @"C:\Port\App", @"C:\Port\App\VisioNAT.exe",
                @"C:\Temp\VisioNAT-2.3.0-windows-portable.zip", false, false);
            Check(portScript.Contains("Expand-Archive") && !portScript.Contains("profiles.ini") && portScript.Contains("Invoke-Rollback"),
                "SelfUpdater portable script extracts safely without touching profiles.ini");
        }

        private static void TestNightScheduleAndAutoPause()
        {
            int mins;
            Check(NightSchedule.TryParseTimeOfDay("21:00", out mins) && mins == 1260, "Parse 21:00");
            Check(NightSchedule.TryParseTimeOfDay("07:30", out mins) && mins == 450, "Parse 07:30");
            Check(!NightSchedule.TryParseTimeOfDay("24:00", out mins), "Reject 24:00");
            Check(!NightSchedule.TryParseTimeOfDay("9:00", out mins), "Reject unpadded 9:00");
            Check(!NightSchedule.TryParseTimeOfDay("bad", out mins), "Reject invalid time");

            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 23, 30, 0), false, "21:00", "07:00", 5000, 20) == 6500,
                "Disabled schedule returns neutral 6500K");
            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 20, 50, 0), true, "21:00", "07:00", 5000, 20) == 6500,
                "Before overnight window returns 6500K");
            int midStart = NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 21, 10, 0), true, "21:00", "07:00", 5000, 20);
            Check(midStart == 5750, "Mid start ramp 21:10 == 5750K (got " + midStart + ")");
            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 23, 30, 0), true, "21:00", "07:00", 5000, 20) == 5000,
                "Inside overnight window returns target 5000K");
            int midEnd = NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 26, 6, 50, 0), true, "21:00", "07:00", 5000, 20);
            Check(midEnd == 5750, "Mid end ramp 06:50 == 5750K (got " + midEnd + ")");
            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 26, 7, 10, 0), true, "21:00", "07:00", 5000, 20) == 6500,
                "After overnight window returns 6500K");

            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 13, 0, 0), true, "12:00", "14:00", 5200, 10) == 5200,
                "Same-day window active at 13:00");
            Check(NightSchedule.ComputeEffectiveKelvin(new DateTime(2026, 12, 25, 15, 0, 0), true, "12:00", "14:00", 5200, 10) == 6500,
                "Same-day window inactive at 15:00");

            Check(NightSchedule.IsColorAccurateApp("Photoshop.exe"), "Matches Photoshop.exe");
            Check(NightSchedule.IsColorAccurateApp("Resolve.exe"), "Matches Resolve.exe");
            Check(NightSchedule.IsColorAccurateApp("blender.exe"), "Matches blender.exe");
            Check(NightSchedule.IsColorAccurateApp("krita.exe"), "Matches krita.exe");
            Check(!NightSchedule.IsColorAccurateApp("EscapeFromTarkov.exe"), "Does not match EscapeFromTarkov.exe");
            Check(!NightSchedule.IsColorAccurateApp("chrome.exe"), "Does not match chrome.exe");
        }

        private static void TestCliAndWatchdog()
        {
            int seconds;
            double g, b, c;
            Check(WatchdogRunner.ParseTryArguments(new string[] { "--try", "999", "--gamma", "1.6", "--brightness", "55", "--contrast", "60" },
                out seconds, out g, out b, out c) && seconds == 60 && Math.Abs(g - 1.6) < 0.001 && b == 55 && c == 60,
                "CLI --try clamps seconds to 60 and parses gamma/bright/contrast");
            Check(WatchdogRunner.ParseTryArguments(new string[] { "--try", "-5" }, out seconds, out g, out b, out c) && seconds == 1,
                "CLI --try clamps seconds minimum to 1");

            int code;
            Check(WatchdogRunner.TryHandleCli(new string[] { "--watchdog", "notanumber" }, out code) && code == 2,
                "CLI --watchdog rejects invalid PID cleanly");

            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\..\\rc_build\\VisioNAT.exe");
            if (!File.Exists(exe)) exe = Path.Combine(Environment.CurrentDirectory, "rc_build\\VisioNAT.exe");
            if (File.Exists(exe))
            {
                string tempWal = Path.Combine(Path.GetTempPath(), "VisioNAT_wd_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(tempWal);
                try
                {
                    Process dummy = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 20 127.0.0.1 >nul")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    Process wd = Process.Start(new ProcessStartInfo(exe, "--watchdog " + dummy.Id + " --recovery-dir \"" + tempWal + "\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    System.Threading.Thread.Sleep(350);
                    bool aliveWhileParentLives = !wd.HasExited;
                    dummy.Kill();
                    dummy.WaitForExit(3000);
                    bool exitedAfterKill = wd.WaitForExit(5000);
                    Check(aliveWhileParentLives && exitedAfterKill && wd.ExitCode == 0,
                        "Watchdog stays alive while parent runs and exits cleanly (rc=" + (exitedAfterKill ? wd.ExitCode.ToString() : "timeout") + ") after TerminateProcess");
                    dummy.Dispose();
                    wd.Dispose();

                    Process restoreProc = Process.Start(new ProcessStartInfo(exe, "--restore --recovery-dir \"" + tempWal + "\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    bool restoreDone = restoreProc.WaitForExit(5000);
                    Check(restoreDone && restoreProc.ExitCode == 0,
                        "CLI --restore exits cleanly on isolated temp WAL directory");
                    restoreProc.Dispose();
                }
                finally
                {
                    try { Directory.Delete(tempWal, true); } catch { }
                }
            }
            else
            {
                Console.WriteLine("[INFO] rc_build\\VisioNAT.exe not found yet; skipping subprocess watchdog spawn test.");
            }
        }

        private static void TestConfigAndThemeAndPresetCode()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "VisioNAT_v23_cfg_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            try
            {
                string path = Path.Combine(tmp, "profiles.ini");
                File.WriteAllText(path,
                    "[Settings]\nConfigVersion=2.2.0\nLanguage=EN\nTheme=tokyo_night\nMasterEnabled=false\n" +
                    "[Game:Desktop]\nId=__desktop__\nIsDesktop=true\nExe=*\nAuto=true\nSelectedPreset=Standard\nPreset:Standard=1.00,50,50,0\n",
                    Encoding.UTF8);
                ProfileManager pm = new ProfileManager(path);
                Check(!pm.ConfigWriteBlocked && pm.TrayQuickFlyout && pm.ColorAccurateAutoPause && !pm.NightScheduleEnabled,
                    "Legacy v2.2.0 INI loads strictly with v2.3.0 safe defaults");
                pm.TrayQuickFlyout = false;
                pm.ColorAccurateAutoPause = false;
                pm.NightScheduleEnabled = true;
                pm.NightScheduleStart = "22:00";
                pm.NightScheduleEnd = "06:00";
                pm.NightScheduleKelvin = 4800;
                Check(pm.Save(), "v2.3.0 ProfileManager saves cleanly");
                ProfileManager pm2 = new ProfileManager(path);
                Check(!pm2.ConfigWriteBlocked && pm2.ConfigVersion == "2.2.0" &&
                    !pm2.TrayQuickFlyout && !pm2.ColorAccurateAutoPause && pm2.NightScheduleEnabled &&
                    pm2.NightScheduleStart == "22:00" && pm2.NightScheduleEnd == "06:00" && pm2.NightScheduleKelvin == 4800,
                    "v2.3.0 settings round-trip strictly while keeping schema 2.2.0");
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }

            Check(ThemeManager.Themes.Count == 7, "ThemeManager now contains 7 themes (got " + ThemeManager.Themes.Count + ")");
            ThemeDefinition glass = ThemeManager.GetTheme("liquid_glass");
            Check(glass != null && glass.Id == "liquid_glass" && glass.IsGlass, "Liquid Glass theme exists with IsGlass=true");
            foreach (var bg in new[] { glass.WindowBack, glass.CardBack, glass.StatusBack, glass.HeaderBack, glass.ControlBack })
                Check(UiContrast.Ratio(glass.TextMuted, bg) >= 4.5, "liquid_glass muted contrast >= 4.5");

            // Verify exact website GCC:P: export strings parse cleanly with AdvancedPresetOptions
            string[] codes = {
                "GCC:P:WebPreset:1.68:50:50:1:55:40:6500:0:0",
                "GCC:P:WebPreset:1.24:50:50:0:22:40:5000:0:0",
                "GCC:P:WebPreset:1.00:50:50:0"
            };
            foreach (string code in codes)
            {
                string[] parts = code.Substring(6).Split(':');
                double g = double.Parse(parts[1], CultureInfo.InvariantCulture);
                double b = double.Parse(parts[2], CultureInfo.InvariantCulture);
                double c = double.Parse(parts[3], CultureInfo.InvariantCulture);
                int m = int.Parse(parts[4], CultureInfo.InvariantCulture);
                bool ok = ColorPreset.ValidParameters(g, b, c, m) && AdvancedPresetOptions.ValidFields(parts, 5);
                Check(ok, "Website GCC:P code parses validly: " + code);
            }

            string[] newKeys = {
                "ColorAccuratePause", "TrayQuickFlyoutOpt", "TrayPause1h", "TrayResumePause",
                "StatusPausedMins", "StatusColorAccuratePaused", "SecNightSchedule",
                "NightScheduleEnable", "NightScheduleStart", "NightScheduleEnd",
                "NightScheduleWarmth", "StatusNightSchedule", "FlyoutOpen", "FlyoutPause1h",
                "UpdateInstallNow", "UpdateDownloading", "UpdateVerifying",
                "UpdateApplying", "UpdateInstallFailed", "UpdateReleasesShort"
            };
            string[] langs = { "EN", "RU", "UA", "DE", "FR", "ES", "PT", "PL", "IT", "ZH", "JA", "KO" };
            int missing = 0;
            foreach (string l in langs)
            {
                Localization.CurrentLanguage = l;
                foreach (string k in newKeys)
                {
                    string v = Localization.Tr(k);
                    if (string.IsNullOrWhiteSpace(v) || v == k)
                    {
                        missing++;
                        Console.WriteLine("  Missing key: " + l + "/" + k);
                    }
                }
            }
            Localization.CurrentLanguage = "EN";
            Check(missing == 0, "All 20 new v2.3.0 localization keys present in all 12 languages (missing=" + missing + ")");
        }

        [STAThread]
        public static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
                TestSelfUpdater();
                TestNightScheduleAndAutoPause();
                TestConfigAndThemeAndPresetCode();
                TestCliAndWatchdog();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[FAIL] " + ex);
            }
            Console.WriteLine("Stage v2.3.0: Passed=" + passed + ", Failed=" + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
