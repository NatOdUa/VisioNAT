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

        private static uint ComputeCrc32(byte[] data)
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = ((c & 1) != 0) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                table[i] = c;
            }
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++) crc = table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            return ~crc;
        }

        private static byte[] DeflateRaw(byte[] raw)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                using (System.IO.Compression.DeflateStream ds = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionMode.Compress, true))
                {
                    ds.Write(raw, 0, raw.Length);
                }
                return ms.ToArray();
            }
        }

        private static void WriteTestZip(string zipPath, string[] names, byte[][] payloads, bool corruptFirstCrc)
        {
            using (FileStream fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                uint[] localOffsets = new uint[names.Length];
                uint[] crcs = new uint[names.Length];
                byte[][] compressed = new byte[names.Length][];
                for (int i = 0; i < names.Length; i++)
                {
                    localOffsets[i] = (uint)fs.Position;
                    crcs[i] = ComputeCrc32(payloads[i]);
                    if (corruptFirstCrc && i == 0) crcs[i] ^= 0xDEADBEEFu;
                    compressed[i] = DeflateRaw(payloads[i]);
                    byte[] nameBytes = Encoding.UTF8.GetBytes(names[i]);
                    bw.Write(0x04034B50u);
                    bw.Write((ushort)20); bw.Write((ushort)0); bw.Write((ushort)8);
                    bw.Write((ushort)0); bw.Write((ushort)0);
                    bw.Write(crcs[i]);
                    bw.Write((uint)compressed[i].Length);
                    bw.Write((uint)payloads[i].Length);
                    bw.Write((ushort)nameBytes.Length);
                    bw.Write((ushort)0);
                    bw.Write(nameBytes);
                    bw.Write(compressed[i]);
                }
                uint cdStart = (uint)fs.Position;
                for (int i = 0; i < names.Length; i++)
                {
                    byte[] nameBytes = Encoding.UTF8.GetBytes(names[i]);
                    bw.Write(0x02014B50u);
                    bw.Write((ushort)20); bw.Write((ushort)20); bw.Write((ushort)0); bw.Write((ushort)8);
                    bw.Write((ushort)0); bw.Write((ushort)0);
                    bw.Write(crcs[i]);
                    bw.Write((uint)compressed[i].Length);
                    bw.Write((uint)payloads[i].Length);
                    bw.Write((ushort)nameBytes.Length);
                    bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)0);
                    bw.Write((ushort)0); bw.Write((uint)0);
                    bw.Write(localOffsets[i]);
                    bw.Write(nameBytes);
                }
                uint cdSize = (uint)fs.Position - cdStart;
                bw.Write(0x06054B50u);
                bw.Write((ushort)0); bw.Write((ushort)0);
                bw.Write((ushort)names.Length); bw.Write((ushort)names.Length);
                bw.Write(cdSize); bw.Write(cdStart);
                bw.Write((ushort)0);
            }
        }

        private static void TestSelfUpdater()
        {
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://github.com/NatOdUa/VisioNAT/releases/download/v2.3.1/VisioNAT-2.3.1-windows-setup.exe")),
                "SelfUpdater allows official GitHub setup URL");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://github.com/NatOdUa/VisioNAT/releases/download/v2.3.1/SHA256SUMS_v2.3.1.txt")),
                "SelfUpdater allows official GitHub checksum URL");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://objects.githubusercontent.com/github-production-release-asset-2e65be/abc")),
                "SelfUpdater allows objects.githubusercontent.com redirect");
            Check(SelfUpdater.IsAllowedDownloadUri(new Uri("https://release-assets.githubusercontent.com/asset/123")),
                "SelfUpdater allows release-assets.githubusercontent.com redirect");

            string[] badUrls = {
                "http://github.com/NatOdUa/VisioNAT/releases/download/v2.3.1/a.exe",
                "https://evil.example/VisioNAT-2.3.1-windows-setup.exe",
                "https://github.com.evil.example/NatOdUa/VisioNAT/releases/download/v2.3.1/a.exe",
                "https://user@github.com/NatOdUa/VisioNAT/releases/download/v2.3.1/a.exe",
                "https://github.com:8443/NatOdUa/VisioNAT/releases/download/v2.3.1/a.exe",
                "https://github.com/OtherOwner/VisioNAT/releases/download/v2.3.1/a.exe"
            };
            foreach (string u in badUrls)
                Check(!SelfUpdater.IsAllowedDownloadUri(new Uri(u)), "SelfUpdater rejects " + u);

            string sampleHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
            string sums = sampleHash.ToUpperInvariant() + "  VisioNAT-2.3.1-windows-setup.exe\r\n" +
                          "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210  VisioNAT-2.3.1-windows-portable.zip\n";
            string parsed;
            Check(SelfUpdater.TryParseChecksum(sums, "VisioNAT-2.3.1-windows-setup.exe", out parsed) && parsed == sampleHash,
                "SelfUpdater parses uppercase SHA256SUMS line");
            Check(!SelfUpdater.TryParseChecksum("1234  VisioNAT-2.3.1-windows-setup.exe", "VisioNAT-2.3.1-windows-setup.exe", out parsed),
                "SelfUpdater rejects short hash");
            Check(!SelfUpdater.TryParseChecksum(sums, "missing.exe", out parsed),
                "SelfUpdater rejects missing filename");

            string updArgs = SelfUpdater.BuildNativeUpdaterArgs(1234, @"C:\Test\App", @"C:\Test\App\VisioNAT.exe",
                @"C:\Temp\VisioNAT-2.3.1-windows-setup.exe", true, true, 3500);
            Check(updArgs.Contains("--apply-update") && updArgs.Contains("--mode installed") && updArgs.Contains("--minimized"),
                "SelfUpdater native updater args include --apply-update, mode, and minimized flag");

            string tmp = Path.Combine(Path.GetTempPath(), "VisioNAT_zip_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            try
            {
                byte[] fakeExe = new byte[8192];
                fakeExe[0] = 0x4D; fakeExe[1] = 0x5A;
                for (int i = 2; i < fakeExe.Length; i++) fakeExe[i] = (byte)(i % 251);
                byte[] fakeIcon = new byte[] { 0, 0, 1, 0, 1, 0, 16, 16 };
                byte[] evilIni = Encoding.UTF8.GetBytes("[Settings]\nMasterEnabled=false\n");
                string goodZip = Path.Combine(tmp, "good.zip");
                WriteTestZip(goodZip, new string[] { "VisioNAT.exe", "app_icon.ico", "profiles.ini", "../evil.txt" },
                    new byte[][] { fakeExe, fakeIcon, evilIni, evilIni }, false);

                string stageGood = Path.Combine(tmp, "stage_good");
                SelfUpdater.ExtractPortableZip(goodZip, stageGood);
                Check(File.Exists(Path.Combine(stageGood, "VisioNAT.exe")) &&
                      File.Exists(Path.Combine(stageGood, "app_icon.ico")) &&
                      !File.Exists(Path.Combine(stageGood, "profiles.ini")) &&
                      !File.Exists(Path.Combine(tmp, "evil.txt")) &&
                      File.ReadAllBytes(Path.Combine(stageGood, "VisioNAT.exe")).SequenceEqual(fakeExe),
                    "ExtractPortableZip extracts allowlisted files only and ignores profiles.ini / zip-slip");

                string badCrcZip = Path.Combine(tmp, "badcrc.zip");
                WriteTestZip(badCrcZip, new string[] { "VisioNAT.exe" }, new byte[][] { fakeExe }, true);
                bool crcRejected = false;
                try { SelfUpdater.ExtractPortableZip(badCrcZip, Path.Combine(tmp, "stage_bad")); }
                catch (InvalidDataException) { crcRejected = true; }
                Check(crcRejected, "ExtractPortableZip rejects corrupted CRC-32");
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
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

                    // Real subprocess E2E test of native --apply-update rollback on premature ExitCode=0
                    string updBox = Path.Combine(tempWal, "upd_app");
                    string updTemp = Path.Combine(tempWal, "upd_tmp");
                    Directory.CreateDirectory(updBox);
                    Directory.CreateDirectory(updTemp);
                    string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
                    string oldStubSrc = Path.Combine(sysDir, "HOSTNAME.EXE");
                    string badNewSrc = Path.Combine(sysDir, "whoami.exe");
                    if (File.Exists(oldStubSrc) && File.Exists(badNewSrc))
                    {
                        string targetExe = Path.Combine(updBox, "VisioNAT.exe");
                        File.Copy(oldStubSrc, targetExe, true);
                        string iniPath = Path.Combine(updBox, "profiles.ini");
                        string iniContent = "[Settings]\nMasterEnabled=true\n";
                        File.WriteAllText(iniPath, iniContent, Encoding.UTF8);
                        string expectedOldHash = SelfUpdater.ComputeFileSha256(targetExe);

                        string badZip = Path.Combine(updTemp, "VisioNAT-2.3.1-windows-portable.zip");
                        WriteTestZip(badZip, new string[] { "VisioNAT.exe", "profiles.ini" },
                            new byte[][] { File.ReadAllBytes(badNewSrc), Encoding.UTF8.GetBytes("[Settings]\nMasterEnabled=false\n") }, false);

                        string updaterArgs = SelfUpdater.BuildNativeUpdaterArgs(0, updBox, targetExe, badZip, false, false, 1500);
                        Process updProc = Process.Start(new ProcessStartInfo(exe, updaterArgs)
                        {
                            UseShellExecute = false,
                            CreateNoWindow = true
                        });
                        bool updDone = updProc.WaitForExit(15000);
                        int updRc = updDone ? updProc.ExitCode : -1;
                        updProc.Dispose();

                        string actualAfterHash = SelfUpdater.ComputeFileSha256(targetExe);
                        string iniAfter = File.ReadAllText(iniPath, Encoding.UTF8);
                        Check(updDone && updRc == 2 && actualAfterHash == expectedOldHash && iniAfter == iniContent,
                            "Native --apply-update rolls back .prev on premature ExitCode=0 and preserves profiles.ini (rc=" + updRc + ")");
                    }
                    else
                    {
                        Check(false, "System stubs missing for --apply-update rollback test");
                    }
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
                Check(!pm.ConfigWriteBlocked && pm.TrayQuickFlyout && !pm.HardwareBrightnessEnabled && !pm.AudioFeedbackEnabled && pm.ColorAccurateAutoPause && !pm.NightScheduleEnabled,
                    "Legacy v2.2.0 INI loads strictly with v2.5.0 safe defaults (Audio OFF, DDC/CI OFF)");
                ProfileManager pmFresh = new ProfileManager(Path.Combine(tmp, "nonexistent_fresh.ini"));
                string sysLang = Localization.DetectSystemLanguage();
                Check(pmFresh.Theme == "tokyo_night" && pmFresh.Language == sysLang && !pmFresh.AudioFeedbackEnabled && !pmFresh.HardwareBrightnessEnabled,
                    "Fresh install defaults: theme=tokyo_night, lang=" + sysLang + ", Audio=OFF, DDC/CI=OFF");

                // Broken/unbound profile detection
                GameProfile desk = new GameProfile("[ Desktop ]", "*", true);
                GameProfile bare = new GameProfile("Tarkov Bare", "EscapeFromTarkov.exe;TarkovArena.exe");
                GameProfile empty = new GameProfile("Unbound", "");
                GameProfile missingProfile = new GameProfile("Broken", @"Z:\definitely_missing_dir_xyz\game.exe");
                string existingFile = Path.Combine(tmp, "exists.exe");
                File.WriteAllBytes(existingFile, new byte[] { 0x4D, 0x5A });
                GameProfile exists = new GameProfile("Valid", existingFile);
                Check(!ProfileManager.IsProfileTargetMissing(desk) &&
                      !ProfileManager.IsProfileTargetMissing(bare) &&
                      ProfileManager.IsProfileTargetMissing(empty) &&
                      ProfileManager.IsProfileTargetMissing(missingProfile) &&
                      !ProfileManager.IsProfileTargetMissing(exists),
                    "IsProfileTargetMissing flags empty & missing full paths without flagging desktop/bare exe/existing");
                pm.TrayQuickFlyout = false;
                pm.HardwareBrightnessEnabled = true;
                pm.AudioFeedbackEnabled = true;
                pm.ColorAccurateAutoPause = false;
                pm.NightScheduleEnabled = true;
                pm.NightScheduleStart = "22:00";
                pm.NightScheduleEnd = "06:00";
                pm.NightScheduleKelvin = 4800;
                Check(pm.Save(), "v2.4.1 ProfileManager saves cleanly");
                ProfileManager pm2 = new ProfileManager(path);
                Check(!pm2.ConfigWriteBlocked && pm2.ConfigVersion == "2.2.0" &&
                    !pm2.TrayQuickFlyout && pm2.HardwareBrightnessEnabled && pm2.AudioFeedbackEnabled &&
                    !pm2.ColorAccurateAutoPause && pm2.NightScheduleEnabled &&
                    pm2.NightScheduleStart == "22:00" && pm2.NightScheduleEnd == "06:00" && pm2.NightScheduleKelvin == 4800,
                    "v2.4.1 settings round-trip strictly while keeping schema 2.2.0");

                // Verify legacy integer-percentage gamma migration (e.g. 140 -> 1.40, 185 -> 1.85, 102 -> 1.02, 290 -> 2.50 clamp)
                string legacyPath = Path.Combine(tmp, "legacy_pct.ini");
                File.WriteAllText(legacyPath,
                    "[Settings]\nConfigVersion=2.1.2\nLanguage=RU\n" +
                    "[Game:Tarkov EFT]\nExe=E:\\Tarkov\\EscapeFromTarkov.exe\nAuto=True\nSelectedPreset=Night\n" +
                    "Preset:Day=129,50,50,0\nPreset:Night=140,52,54,1\nPreset:Interchange=185,55,58,1\nPreset:Extreme=290,50,50,0\nPreset:Sobaka=102,50,50,0\n",
                    Encoding.UTF8);
                ProfileManager pmLegacy;
                string impErr;
                bool impOk = ProfileManager.TryCreateImportCandidate(legacyPath, Path.Combine(tmp, "dst.ini"), out pmLegacy, out impErr, true);
                GameProfile tGame = impOk ? pmLegacy.FindGameByName("Tarkov EFT") : null;
                Check(impOk && tGame != null &&
                    Math.Abs(tGame.Presets.First(p => p.Name == "Day").Gamma - 1.29) < 0.001 &&
                    Math.Abs(tGame.Presets.First(p => p.Name == "Night").Gamma - 1.40) < 0.001 &&
                    Math.Abs(tGame.Presets.First(p => p.Name == "Interchange").Gamma - 1.85) < 0.001 &&
                    Math.Abs(tGame.Presets.First(p => p.Name == "Extreme").Gamma - 2.50) < 0.001 &&
                    Math.Abs(tGame.Presets.First(p => p.Name == "Sobaka").Gamma - 1.02) < 0.001,
                    "Legacy percentage gammas (129/140/185/290/102) migrate cleanly to 1.29/1.40/1.85/2.50/1.02");

                // Verify GameScanner deduplication check for existing executable basenames
                ProfileManager pmDup = new ProfileManager(path);
                pmDup.Games.Add(new GameProfile("Tarkov EFT", @"E:\Tarkov\EscapeFromTarkov.exe"));
                int beforeCount = pmDup.Games.Count;
                GameScanner.ScanAndAddToProfiles(pmDup);
                int eftMatches = pmDup.Games.Count(g => !string.IsNullOrEmpty(g.ExePath) && g.ExePath.IndexOf("EscapeFromTarkov.exe", StringComparison.OrdinalIgnoreCase) >= 0);
                Check(pmDup.Games.Count >= beforeCount && eftMatches == 1,
                    "GameScanner does not duplicate EscapeFromTarkov.exe when Tarkov EFT profile already exists (matches=" + eftMatches + ")");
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
                "UpdateApplying", "UpdateInstallFailed", "UpdateReleasesShort",
                "BtnWinDisplaySettings", "StatusHdrAcmBlocked", "FlyoutHwBrightness",
                "FlyoutMonitorContrast", "HardwareBacklightOpt",
                "ProfileTargetMissing", "ProfileTargetUnbound", "FlyoutDdcWheelHint"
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
            Check(missing == 0, "All 23 v2.3/v2.4 localization keys present in all 12 languages (missing=" + missing + ")");
        }

        private sealed class FakeBacklightBackend : IBacklightBackend
        {
            public bool Supported;
            public int Value;
            public int ContrastValue = 65;
            public string Source = "DDC/CI";
            public int WriteCount;
            public int LastWritten = -1;
            public int LastContrastWritten = -1;

            public bool TryRead(out int percent, out string source)
            {
                if (!Supported) { percent = 0; source = ""; return false; }
                percent = Value;
                source = Source;
                return true;
            }

            public bool TryWrite(int percent)
            {
                if (!Supported) return false;
                System.Threading.Interlocked.Increment(ref WriteCount);
                LastWritten = percent;
                Value = percent;
                return true;
            }

            public bool TryReadContrast(out int percent)
            {
                if (!Supported) { percent = 0; return false; }
                percent = ContrastValue;
                return true;
            }

            public bool TryWriteContrast(int percent)
            {
                if (!Supported) return false;
                LastContrastWritten = percent;
                ContrastValue = percent;
                return true;
            }
        }

        private static void TestMonitorBacklightController()
        {
            FakeBacklightBackend unsupported = new FakeBacklightBackend { Supported = false };
            using (MonitorBacklightController ctrl = new MonitorBacklightController(unsupported))
            {
                int pct;
                string src;
                Check(!ctrl.TryReadCurrent(out pct, out src), "MonitorBacklight returns false when unsupported");
                Check(!ctrl.TryReadCurrentContrast(out pct), "MonitorBacklight contrast returns false when unsupported");
            }

            FakeBacklightBackend fake = new FakeBacklightBackend { Supported = true, Value = 42, ContrastValue = 65, Source = "DDC/CI" };
            using (MonitorBacklightController ctrl = new MonitorBacklightController(fake))
            {
                int pct;
                string src;
                Check(ctrl.TryReadCurrent(out pct, out src) && pct == 42 && src == "DDC/CI",
                    "MonitorBacklight reads hardware brightness and source");
                Check(ctrl.TryReadCurrentContrast(out pct) && pct == 65,
                    "MonitorBacklight reads hardware contrast");
                ctrl.SetBrightnessAsync(150);
                bool done = System.Threading.SpinWait.SpinUntil(delegate { return fake.LastWritten == 100; }, 3000);
                Check(done && fake.Value == 100 && ctrl.LastKnownPercent == 100,
                    "MonitorBacklight clamps high value to 100 and writes asynchronously");
                ctrl.SetBrightnessAsync(-10);
                done = System.Threading.SpinWait.SpinUntil(delegate { return fake.LastWritten == 0; }, 3000);
                Check(done && fake.Value == 0 && ctrl.LastKnownPercent == 0,
                    "MonitorBacklight clamps low value to 0 and writes asynchronously");
                ctrl.SetContrastAsync(120);
                done = System.Threading.SpinWait.SpinUntil(delegate { return fake.LastContrastWritten == 100; }, 3000);
                Check(done && fake.ContrastValue == 100 && ctrl.LastKnownContrast == 100,
                    "MonitorBacklight clamps contrast to 100 and writes asynchronously");
            }
        }

        private static void TestTrayFlyoutWithBacklight()
        {
            Localization.CurrentLanguage = "RU";
            ThemeManager.SetCurrentTheme("liquid_glass");
            GameProfile demo = new GameProfile("Demo", @"C:\Games\demo.exe");
            demo.Presets.Add(new ColorPreset("Standard", 1.0, 50, 50, 0));
            demo.SelectedPresetName = "Standard";
            using (TrayFlyoutForm f = new TrayFlyoutForm(null, null, null, null, null, null, null, null))
            {
                f.SyncState(demo, true, 0, 125, null, null, null);
                int hNoBl = f.ClientSize.Height;
                f.SyncState(demo, true, 0, 125, 65, "DDC/CI", null);
                int hWithBl = f.ClientSize.Height;
                f.SyncState(demo, true, 0, 125, 65, "DDC/CI", 70);
                int hWithBoth = f.ClientSize.Height;
                int bHit = -1, cHit = -1;
                using (TrayFlyoutForm fw = new TrayFlyoutForm(null, null, null, null, null, null, v => bHit = v, v => cHit = v))
                {
                    fw.SyncState(demo, true, 0, 125, 50, "DDC/CI", 60);
                    fw.ApplyHardwareWheelDelta(120, false);
                    fw.ApplyHardwareWheelDelta(-120, true);
                    Check(bHit == 55 && cHit == 55,
                        "TrayFlyoutForm wheel adjusts brightness (50->55) and Ctrl+wheel adjusts contrast (60->55)");
                }
                Check(hWithBl > hNoBl && hWithBoth > hWithBl && hNoBl >= 240 && hWithBl >= 290 && hWithBoth >= 340,
                    "TrayFlyoutForm expands cleanly for DDC/CI brightness + contrast (" + hNoBl + " -> " + hWithBl + " -> " + hWithBoth + ")");
            }
            Localization.CurrentLanguage = "EN";
        }

        private sealed class FakeResumeBackend : IDisplayBackend
        {
            public GammaEngine.RAMP CurrentRamp = LutMath.BuildLinearRamp();
            public string DeviceName = @"\\.\DISPLAY1";
            public string HardwareId = "TEST_RESUME_HWID_1";
            public bool SetCalled;

            public System.Collections.Generic.List<DisplayDeviceInfo> EnumerateDisplays()
            {
                return new System.Collections.Generic.List<DisplayDeviceInfo> { new DisplayDeviceInfo(DeviceName, true, HardwareId) };
            }
            public IntPtr CreateDisplayDC(string deviceName) { return new IntPtr(1); }
            public void DeleteDisplayDC(IntPtr hdc) { }
            public bool GetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
            {
                ramp = LutMath.CloneRamp(ref CurrentRamp);
                return true;
            }
            public bool SetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
            {
                SetCalled = true;
                CurrentRamp = LutMath.CloneRamp(ref ramp);
                return true;
            }
            public int QueryDisplayConfigHdr(string gdiDeviceName, out bool isHdr) { isHdr = false; return 0; }
        }

        private static void TestPowerAndSessionResume()
        {
            IDisplayBackend prevBackend = GammaEngine.GetBackend();
            CrashRecoveryJournal prevJournal = GammaEngine.RecoveryJournal;
            string tmp = Path.Combine(Path.GetTempPath(), "VisioNAT_resume_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmp);
            try
            {
                FakeResumeBackend fake = new FakeResumeBackend();
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(tmp);
                GammaEngine.SetBackend(fake);
                GammaEngine.Initialize();

                // Apply a boost
                ApplyResult applied = GammaEngine.ApplyRamp(1.6, 50, 50, 0, fake.DeviceName);
                Check(applied.Success && GammaEngine.HasAnyModifiedDisplay(), "Resume test: initial boost applied and marked modified");

                // Case 1: Foreign calibration (neither baseline nor linear) MUST NOT be cleared
                GammaEngine.RAMP foreign = LutMath.BuildRamp(0.7, 50, 50, 0);
                fake.CurrentRamp = foreign;
                int clearedForeign = GammaEngine.OnOsPowerOrSessionResume();
                Check(clearedForeign == 0 && GammaEngine.HasAnyModifiedDisplay(),
                    "Resume test: foreign custom ramp is NOT clobbered/cleared");

                // Case 2: Windows DWM resets ramp to linear 1.0 during sleep/Win+L -> MUST clear ownership so re-apply succeeds
                fake.CurrentRamp = LutMath.BuildLinearRamp();
                int clearedReset = GammaEngine.OnOsPowerOrSessionResume();
                Check(clearedReset == 1 && !GammaEngine.HasAnyModifiedDisplay(),
                    "Resume test: OS linear reset clears stale ownership cleanly");
                ApplyResult reapplied = GammaEngine.ApplyRamp(1.6, 50, 50, 0, fake.DeviceName);
                Check(reapplied.Success, "Resume test: re-apply after Sleep/Win+L succeeds");
                GammaEngine.RestoreAllDisplays();
            }
            finally
            {
                GammaEngine.SetBackend(prevBackend);
                GammaEngine.RecoveryJournal = prevJournal;
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        private sealed class FakeMultiMonitorBacklight : IMultiMonitorBacklightBackend
        {
            public readonly System.Collections.Generic.Dictionary<string, int> Brightness = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public readonly System.Collections.Generic.Dictionary<string, int> Contrast = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            public int WriteCount;

            public bool TryRead(out int percent, out string source) { return TryReadForDevice(@"\\.\DISPLAY1", out percent, out source); }
            public bool TryWrite(int percent) { return TryWriteForDevice(@"\\.\DISPLAY1", percent); }
            public bool TryReadContrast(out int percent) { return TryReadContrastForDevice(@"\\.\DISPLAY1", out percent); }
            public bool TryWriteContrast(int percent) { return TryWriteContrastForDevice(@"\\.\DISPLAY1", percent); }

            public bool TryReadForDevice(string deviceName, out int percent, out string source)
            {
                source = "DDC/CI";
                if (Brightness.TryGetValue(deviceName ?? "", out percent)) return true;
                percent = 0; source = ""; return false;
            }
            public bool TryWriteForDevice(string deviceName, int percent)
            {
                System.Threading.Interlocked.Increment(ref WriteCount);
                Brightness[deviceName ?? ""] = percent;
                return true;
            }
            public bool TryReadContrastForDevice(string deviceName, out int percent)
            {
                if (Contrast.TryGetValue(deviceName ?? "", out percent)) return true;
                percent = 0; return false;
            }
            public bool TryWriteContrastForDevice(string deviceName, int percent)
            {
                Contrast[deviceName ?? ""] = percent;
                return true;
            }
        }

        private static void TestV25Features()
        {
            // 1. AdvancedPresetOptions +0 / +5 / +8 backward compatibility
            Check(AdvancedPresetOptions.ValidFields(new string[] { "a", "b" }, 2), "v2.5: legacy +0 fields valid");
            Check(AdvancedPresetOptions.ValidFields(new string[] { "a", "30", "40", "5500", "100", "1" }, 1), "v2.5: v2.2 +5 fields valid");
            Check(AdvancedPresetOptions.ValidFields(new string[] { "a", "35", "40", "6500", "0", "0", "100", "94", "98" }, 1), "v2.5: +8 RGB fields valid");
            Check(!AdvancedPresetOptions.ValidFields(new string[] { "a", "35", "40", "6500", "0", "0", "40", "94", "98" }, 1), "v2.5: rejects R gain < 50");
            Check(!AdvancedPresetOptions.ValidFields(new string[] { "a", "35", "40", "6500", "0", "0", "100", "94" }, 1), "v2.5: rejects partial +7 fields");

            var noRgb = new AdvancedPresetOptions(35, 40, 6500, 0, false, 100, 100, 100);
            Check(noRgb.Suffix(":").Split(':').Length == 6, "v2.5: omits RGB tail when 100/100/100");
            var withRgb = new AdvancedPresetOptions(35, 40, 6500, 0, false, 100, 94, 98);
            string suf = withRgb.Suffix(":");
            string[] parsedParts = ("P" + suf).Split(':');
            AdvancedPresetOptions rt = AdvancedPresetOptions.FromFields(parsedParts, 1);
            Check(rt.ShadowStrength == 35 && rt.RedGain == 100 && rt.GreenGain == 94 && rt.BlueGain == 98,
                "v2.5: +8 RGB suffix round-trips cleanly");

            // 2. RGB balance LUT monotonicity & scaling
            GammaEngine.RAMP rgbRamp = AdvancedLutMath.BuildCorrection(1.30, 50, 56, 1, 0.35, 0.40, 6500, 100, 94, 98);
            Check(AdvancedLutMath.IsMonotone(ref rgbRamp) && rgbRamp.Green[255] < rgbRamp.Red[255] && rgbRamp.Blue[255] < rgbRamp.Red[255],
                "v2.5: RGB balance LUT is monotone and scales G/B below R");

            // 3. ProfileManager RampGuardEnabled & PinnedDisplayDevice persistence
            string cfgTmp = Path.Combine(Path.GetTempPath(), "VisioNAT_v25_cfg_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".ini");
            try
            {
                ProfileManager pm = new ProfileManager(cfgTmp);
                Check(pm.RampGuardEnabled && pm.DisplayTargetMode == 0, "v2.5: defaults RampGuardEnabled=true, DisplayTargetMode=0");
                pm.RampGuardEnabled = false;
                pm.DisplayTargetMode = 2;
                pm.PinnedDisplayDevice = @"\\.\DISPLAY2";
                Check(pm.Save(), "v2.5: save config with DisplayTargetMode=2");
                ProfileManager pm2 = new ProfileManager(cfgTmp);
                Check(!pm2.RampGuardEnabled && pm2.DisplayTargetMode == 2 && pm2.PinnedDisplayDevice == @"\\.\DISPLAY2",
                    "v2.5: reload preserves RampGuardEnabled and PinnedDisplayDevice");
            }
            finally { try { File.Delete(cfgTmp); } catch { } try { File.Delete(cfgTmp + ".bak"); } catch { } }

            // 4. ICC baseline + fullscreen linear identity reset + RampGuard re-assert
            IDisplayBackend prevBackend = GammaEngine.GetBackend();
            CrashRecoveryJournal prevJournal = GammaEngine.RecoveryJournal;
            string walTmp = Path.Combine(Path.GetTempPath(), "VisioNAT_v25_wal_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(walTmp);
            try
            {
                FakeResumeBackend fake = new FakeResumeBackend();
                fake.HardwareId = "TEST_V25_ICC_HWID_1";
                GammaEngine.RAMP iccBaseline = LutMath.BuildRamp(1.08, 50, 50, 0);
                fake.CurrentRamp = LutMath.CloneRamp(ref iccBaseline);
                GammaEngine.RecoveryJournal = new CrashRecoveryJournal(walTmp);
                GammaEngine.SetBackend(fake);
                GammaEngine.Initialize();

                ApplyResult applied = GammaEngine.ApplyRamp(1.5, 50, 54, 1, fake.DeviceName);
                Check(applied.Success, "v2.5: initial apply over ICC baseline succeeds");

                bool foreign;
                Check(!GammaEngine.CheckNeedsReassert(fake.DeviceName, out foreign) && !foreign,
                    "v2.5: RampGuard silent when own ramp is intact");

                // Simulate fullscreen game wiping driver LUT to linear 1.00 (different from ICC baseline!)
                fake.CurrentRamp = LutMath.BuildLinearRamp();
                Check(GammaEngine.CheckNeedsReassert(fake.DeviceName, out foreign) && !foreign,
                    "v2.5: RampGuard detects fullscreen reset to linear 1.00 over ICC baseline");

                // Re-apply with allowGameIdentityReset=true must succeed AND keep original ICC baseline!
                GammaEngine.RAMP targetRamp = LutMath.BuildRamp(1.5, 50, 54, 1);
                ApplyResult reasserted = GammaEngine.ApplyCustomRamp(ref targetRamp, fake.DeviceName, null, AdvancedPresetOptions.Default, null, true);
                Check(reasserted.Success, "v2.5: RampGuard re-assert over linear identity succeeds");

                Check(GammaEngine.RestoreAllDisplays() && LutMath.GetMaxDelta(ref fake.CurrentRamp, ref iccBaseline) == 0,
                    "v2.5: restore returns exact original ICC baseline after RampGuard re-assert");

                // Re-apply, then simulate a third-party curve (e.g. Night Light / DisplayCAL)
                applied = GammaEngine.ApplyRamp(1.5, 50, 54, 1, fake.DeviceName);
                fake.CurrentRamp = LutMath.BuildRamp(0.72, 50, 50, 0);
                Check(!GammaEngine.CheckNeedsReassert(fake.DeviceName, out foreign) && foreign,
                    "v2.5: RampGuard refuses to overwrite third-party non-linear curve");
                fake.CurrentRamp = LutMath.CloneRamp(ref iccBaseline);
                GammaEngine.OnOsPowerOrSessionResume();
            }
            finally
            {
                GammaEngine.SetBackend(prevBackend);
                GammaEngine.RecoveryJournal = prevJournal;
                try { Directory.Delete(walTmp, true); } catch { }
            }

            // 5. Multi-monitor async DDC/CI controller
            FakeMultiMonitorBacklight mm = new FakeMultiMonitorBacklight();
            mm.Brightness[@"\\.\DISPLAY1"] = 40;
            mm.Contrast[@"\\.\DISPLAY1"] = 50;
            mm.Brightness[@"\\.\DISPLAY2"] = 85;
            mm.Contrast[@"\\.\DISPLAY2"] = 65;
            using (MonitorBacklightController ctrl = new MonitorBacklightController(mm))
            {
                var done = new System.Threading.ManualResetEventSlim(false);
                MonitorBacklightSnapshot snap2 = null;
                ctrl.ReadMonitorAsync(@"\\.\DISPLAY2", delegate(int tok, MonitorBacklightSnapshot s) { snap2 = s; done.Set(); });
                Check(done.Wait(3000) && snap2 != null && snap2.BrightnessPercent == 85 && snap2.ContrastPercent == 65,
                    "v2.5: MonitorBacklightController reads second display asynchronously");
                ctrl.SetBrightnessAsync(@"\\.\DISPLAY2", 72);
                ctrl.SetContrastAsync(@"\\.\DISPLAY2", 58);
                System.Threading.Thread.Sleep(250);
                Check(mm.Brightness[@"\\.\DISPLAY2"] == 72 && mm.Contrast[@"\\.\DISPLAY2"] == 58 && mm.Brightness[@"\\.\DISPLAY1"] == 40,
                    "v2.5: MonitorBacklightController writes target display without touching primary");
            }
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
                TestMonitorBacklightController();
                TestTrayFlyoutWithBacklight();
                TestPowerAndSessionResume();
                TestV25Features();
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
