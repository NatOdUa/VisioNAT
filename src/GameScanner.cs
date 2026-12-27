using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace VisioNAT
{
    public static class GameScanner
    {
        private class KnownGameRule
        {
            public string Name { get; set; }
            public string ExeTargets { get; set; }
            public string[] SearchSubstrings { get; set; }
            public double DayGamma { get; set; }
            public double NightGamma { get; set; }
            public int DayCurve { get; set; }
            public int NightCurve { get; set; }

            public KnownGameRule(string name, string targets, string[] searchKeys, double dayG = 1.10, double nightG = 1.75, int dayC = 0, int nightC = 1)
            {
                this.Name = name;
                this.ExeTargets = targets;
                this.SearchSubstrings = searchKeys;
                this.DayGamma = dayG;
                this.NightGamma = nightG;
                this.DayCurve = dayC;
                this.NightCurve = nightC;
            }
        }

        private static readonly List<KnownGameRule> KnownDarkGames = new List<KnownGameRule>
        {
            new KnownGameRule("Escape from Tarkov", "EscapeFromTarkov.exe;EscapeFromTarkov_BE.exe;TarkovArena.exe",
                new string[] { "escapefromtarkov.exe", "tarkovarena.exe", "eft" }, 1.10, 1.75),

            new KnownGameRule("Bodycam", "Bodycam.exe;Bodycam-Win64-Shipping.exe",
                new string[] { "bodycam.exe", "bodycam" }, 1.10, 1.80),

            new KnownGameRule("PUBG: BATTLEGROUNDS", "TslGame.exe;TslGame_BE.exe",
                new string[] { "tslgame.exe", "pubg" }, 1.10, 1.50),

            new KnownGameRule("ARC Raiders", "PioneerGame.exe;PioneerGame-Win64-Shipping.exe",
                new string[] { "pioneergame.exe", "arc raiders" }, 1.10, 1.70),

            new KnownGameRule("R.E.P.O.", "REPO.exe",
                new string[] { "repo.exe", "r.e.p.o." }, 1.10, 1.75),

            new KnownGameRule("DayZ Standalone", "DayZ_x64.exe;DayZ.exe",
                new string[] { "dayz_x64.exe", "dayz.exe" }, 1.05, 1.80),

            new KnownGameRule("Rust", "RustClient.exe;Rust.exe",
                new string[] { "rustclient.exe", "rust.exe" }, 1.05, 1.70),

            new KnownGameRule("Hunt: Showdown 1896", "HuntGame.exe",
                new string[] { "huntgame.exe", "hunt showdown" }, 1.05, 1.65),

            new KnownGameRule("Counter-Strike 2", "cs2.exe",
                new string[] { "cs2.exe", "counter-strike 2" }, 1.10, 1.40),

            new KnownGameRule("S.T.A.L.K.E.R. 2", "Stalker2.exe;Stalker2-Win64-Shipping.exe",
                new string[] { "stalker2.exe", "heart of chornobyl" }, 1.05, 1.65),

            new KnownGameRule("Gray Zone Warfare", "GZWClient-Win64-Shipping.exe;GZWClient.exe",
                new string[] { "gzwclient", "gray zone warfare" }, 1.10, 1.60),

            new KnownGameRule("Dark and Darker", "DungeonCrawler.exe",
                new string[] { "dungeoncrawler.exe", "dark and darker" }, 1.05, 1.70),

            new KnownGameRule("The Cycle: Frontier", "Prospect-Win64-Shipping.exe",
                new string[] { "prospect-win64-shipping.exe" }, 1.10, 1.60),

            new KnownGameRule("Tom Clancy's Rainbow Six Siege", "RainbowSix.exe;RainbowSix_Vulkan.exe",
                new string[] { "rainbowsix.exe" }, 1.10, 1.40),

            new KnownGameRule("Apex Legends", "r5apex.exe",
                new string[] { "r5apex.exe" }, 1.10, 1.35),

            new KnownGameRule("The Binding of Isaac: Rebirth", "isaac-ng.exe",
                new string[] { "isaac-ng.exe", "isaac" }, 1.10, 1.75),

            new KnownGameRule("Dota 2", "dota2.exe",
                new string[] { "dota2.exe", "dota" }, 1.10, 1.75),

            new KnownGameRule("Dead by Daylight", "DeadByDaylight-Win64-Shipping.exe",
                new string[] { "deadbydaylight" }, 1.05, 1.70)
        };

        private static bool IsExcludedToolName(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string n = name.ToLowerInvariant();
            return n.Contains("steamworks common redistributables") ||
                n.Contains("redistributable") ||
                n == "steamvr" || n.StartsWith("steamvr ") ||
                n.StartsWith("proton ") || n == "proton" ||
                n.Contains("wallpaper engine") ||
                n.Contains("lossless scaling") ||
                n.Contains("steam linux runtime") ||
                n.Contains("soundtrack") ||
                n.Contains("dedicated server") ||
                n.EndsWith(" sdk") ||
                n.Contains("benchmark");
        }

        private static bool IsExcludedExeName(string exe)
        {
            if (string.IsNullOrEmpty(exe)) return true;
            string lower = Path.GetFileName(exe).ToLowerInvariant();
            return lower.Contains("crash") || lower.Contains("unins") || lower.Contains("setup") ||
                lower.Contains("update") || lower.Contains("redist") || lower.Contains("dxsetup") ||
                lower.Contains("dotnetfx") || lower.Contains("vcredist") || lower.Contains("vconsole2") ||
                lower.Contains("cefclient") || lower.Contains("launcher") || lower.Contains("helper") ||
                lower.Contains("uploader") || lower.Contains("modloader") || lower.Contains("moduploader") ||
                lower.Contains("anticheat") || lower.Contains("beservice") || lower.Contains("eac") ||
                lower.Contains("report") || lower.StartsWith("steamvr_");
        }

        private static bool IsExcludedExeList(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) return true;
            string[] parts = exePath.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return true;
            foreach (string part in parts)
                if (!IsExcludedExeName(part.Trim())) return false;
            return true;
        }

        public static List<GameProfile> ScanAll()
        {
            var found = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);

            Action<GameProfile> addIfNew = delegate(GameProfile gp)
            {
                if (gp == null || string.IsNullOrEmpty(gp.Name)) return;
                if (IsExcludedToolName(gp.Name) || IsExcludedExeList(gp.ExePath)) return;
                if (!found.ContainsKey(gp.Name))
                {
                    found[gp.Name] = gp;
                }
            };

            ScanSteamGames(addIfNew);
            ScanEpicGames(addIfNew);
            ScanBattlestateGames(addIfNew);
            ScanDesktopShortcuts(addIfNew);

            return new List<GameProfile>(found.Values);
        }

        public static void ScanAllAsync(Action<List<GameProfile>> onCompleted)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<GameProfile> results;
                try
                {
                    results = ScanAll();
                }
                catch (Exception ex)
                {
                    Program.Log("ScanAllAsync error: " + ex.Message);
                    results = new List<GameProfile>();
                }
                if (onCompleted != null)
                {
                    onCompleted(results);
                }
            });
        }

        public static int ScanAndAddToProfiles(ProfileManager pm)
        {
            if (pm == null) return 0;
            var existingExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var existing in pm.Games)
            {
                if (existing == null || existing.IsDesktop || string.IsNullOrEmpty(existing.ExePath)) continue;
                foreach (string raw in existing.ExePath.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string fn = Path.GetFileName(raw.Trim());
                    if (!string.IsNullOrEmpty(fn)) existingExes.Add(fn);
                }
            }

            var scanned = ScanAll();
            int addedCount = 0;

            foreach (var g in scanned)
            {
                if (pm.FindGameByName(g.Name) != null) continue;
                bool dupExe = false;
                if (!string.IsNullOrEmpty(g.ExePath))
                {
                    foreach (string raw in g.ExePath.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string fn = Path.GetFileName(raw.Trim());
                        if (!string.IsNullOrEmpty(fn) && existingExes.Contains(fn))
                        {
                            dupExe = true;
                            break;
                        }
                    }
                }
                if (dupExe) continue;
                pm.Games.Add(g);
                if (!string.IsNullOrEmpty(g.ExePath))
                {
                    foreach (string raw in g.ExePath.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string fn = Path.GetFileName(raw.Trim());
                        if (!string.IsNullOrEmpty(fn)) existingExes.Add(fn);
                    }
                }
                addedCount++;
            }

            return addedCount;
        }

        private static void ScanSteamGames(Action<GameProfile> onFound)
        {
            try
            {
                string steamPath = null;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null) steamPath = k.GetValue("SteamPath") as string;
                }
                if (string.IsNullOrEmpty(steamPath))
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                    {
                        if (k != null) steamPath = k.GetValue("InstallPath") as string;
                    }
                }
                if (string.IsNullOrEmpty(steamPath) || !Directory.Exists(steamPath)) return;

                var libraryFolders = new List<string> { Path.Combine(steamPath, "steamapps") };
                string vdfPath = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdfPath))
                {
                    string vdfContent = File.ReadAllText(vdfPath);
                    var matches = Regex.Matches(vdfContent, @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                    foreach (Match m in matches)
                    {
                        string p = m.Groups[1].Value.Replace(@"\\", @"\");
                        string sa = Path.Combine(p, "steamapps");
                        if (Directory.Exists(sa) && !libraryFolders.Contains(sa))
                        {
                            libraryFolders.Add(sa);
                        }
                    }
                }

                foreach (var lib in libraryFolders)
                {
                    if (!Directory.Exists(lib)) continue;
                    var acfFiles = Directory.GetFiles(lib, "appmanifest_*.acf");
                    foreach (var acf in acfFiles)
                    {
                        try
                        {
                            string acfText = File.ReadAllText(acf);
                            var nameMatch = Regex.Match(acfText, @"""name""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                            var dirMatch = Regex.Match(acfText, @"""installdir""\s+""([^""]+)""", RegexOptions.IgnoreCase);

                            if (nameMatch.Success && dirMatch.Success)
                            {
                                string gName = nameMatch.Groups[1].Value;
                                string installDir = Path.Combine(lib, "common", dirMatch.Groups[1].Value);

                                if (Directory.Exists(installDir))
                                {
                                    bool matchedRule = false;
                                    foreach (var rule in KnownDarkGames)
                                    {
                                        if (gName.IndexOf(rule.Name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                            rule.Name.IndexOf(gName, StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            var gp = new GameProfile(rule.Name, rule.ExeTargets);
                                            gp.Presets.Add(new ColorPreset("Day", rule.DayGamma, 50, 50, rule.DayCurve));
                                            gp.Presets.Add(new ColorPreset("Night", rule.NightGamma, 54, 60, rule.NightCurve));
                                            gp.SelectedPresetName = "Night";
                                            onFound(gp);
                                            matchedRule = true;
                                            break;
                                        }
                                    }

                                    if (!matchedRule)
                                    {
                                        string exe = FindMainExecutableInFolder(installDir);
                                        if (!string.IsNullOrEmpty(exe))
                                        {
                                            var gp = new GameProfile(gName, exe);
                                            gp.Presets.Add(new ColorPreset("Day", 1.10, 50, 50, 0));
                                            gp.Presets.Add(new ColorPreset("Night", 1.60, 52, 58, 1));
                                            gp.SelectedPresetName = "Night";
                                            onFound(gp);
                                        }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static void ScanEpicGames(Action<GameProfile> onFound)
        {
            try
            {
                string manifestsDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    @"Epic\EpicGamesLauncher\Data\Manifests");

                if (!Directory.Exists(manifestsDir)) return;

                var itemFiles = Directory.GetFiles(manifestsDir, "*.item");
                foreach (var item in itemFiles)
                {
                    try
                    {
                        string json = File.ReadAllText(item);
                        var nameMatch = Regex.Match(json, @"""DisplayName""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase);
                        var exeMatch = Regex.Match(json, @"""LaunchExecutable""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase);
                        var locMatch = Regex.Match(json, @"""InstallLocation""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase);

                        if (nameMatch.Success && exeMatch.Success)
                        {
                            string gName = nameMatch.Groups[1].Value;
                            string exeName = exeMatch.Groups[1].Value.Replace(@"\\", @"\");
                            string fullExe = null;

                            if (locMatch.Success)
                            {
                                string installDir = locMatch.Groups[1].Value.Replace(@"\\", @"\");
                                if (!Directory.Exists(installDir)) continue;
                                fullExe = ExecutableMatcher.AbsoluteExe(Path.Combine(installDir, exeName));
                            }

                            bool matchedRule = false;
                            foreach (var rule in KnownDarkGames)
                            {
                                if (gName.IndexOf(rule.Name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    rule.Name.IndexOf(gName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    rule.ExeTargets.IndexOf(exeName, StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    var gp = new GameProfile(rule.Name, rule.ExeTargets);
                                    gp.Presets.Add(new ColorPreset("Day", rule.DayGamma, 50, 50, rule.DayCurve));
                                    gp.Presets.Add(new ColorPreset("Night", rule.NightGamma, 54, 60, rule.NightCurve));
                                    gp.SelectedPresetName = "Night";
                                    onFound(gp);
                                    matchedRule = true;
                                    break;
                                }
                            }

                            if (!matchedRule)
                            {
                                if (fullExe == null || !File.Exists(fullExe)) continue;
                                var gp = new GameProfile(gName, fullExe);
                                gp.Presets.Add(new ColorPreset("Day", 1.10, 50, 50, 0));
                                gp.Presets.Add(new ColorPreset("Night", 1.60, 52, 58, 1));
                                gp.SelectedPresetName = "Night";
                                onFound(gp);
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void ScanBattlestateGames(Action<GameProfile> onFound)
        {
            try
            {
                string bsgDir = @"C:\Battlestate Games";
                if (Directory.Exists(bsgDir))
                {
                    string eftExe = Path.Combine(bsgDir, @"BsgLauncher\BsgLauncher.exe");
                    string eftLive = Path.Combine(bsgDir, @"EFT\EscapeFromTarkov.exe");
                    string arenaLive = Path.Combine(bsgDir, @"EFT: Arena\TarkovArena.exe");

                    if (File.Exists(eftLive) || File.Exists(arenaLive) || File.Exists(eftExe))
                    {
                        var gp = new GameProfile("Escape from Tarkov", "EscapeFromTarkov.exe;EscapeFromTarkov_BE.exe;TarkovArena.exe");
                        gp.Presets.Add(new ColorPreset("Day (1.10)", 1.10, 50, 50, 0));
                        gp.Presets.Add(new ColorPreset("Night (1.75)", 1.75, 54, 60, 1));
                        gp.SelectedPresetName = "Night (1.75)";
                        onFound(gp);
                    }
                }
            }
            catch { }
        }

        private static void ScanDesktopShortcuts(Action<GameProfile> onFound)
        {
            try
            {
                var desktopDirs = new List<string>
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
                };

                foreach (var dir in desktopDirs)
                {
                    if (!Directory.Exists(dir)) continue;

                    string[] shortcuts = Directory.GetFiles(dir, "*.lnk");
                    foreach (var lnk in shortcuts)
                    {
                        try
                        {
                            string targetPath = ResolveShortcutTarget(lnk);
                            if (string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath)) continue;

                            string targetExe = Path.GetFileName(targetPath);
                            string shortcutTitle = Path.GetFileNameWithoutExtension(lnk);

                            bool matchedRule = false;
                            foreach (var rule in KnownDarkGames)
                            {
                                foreach (var key in rule.SearchSubstrings)
                                {
                                    if (string.Equals(key, targetExe, StringComparison.OrdinalIgnoreCase) ||
                                        shortcutTitle.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        var gp = new GameProfile(rule.Name, rule.ExeTargets);
                                        gp.Presets.Add(new ColorPreset("Day", rule.DayGamma, 50, 50, rule.DayCurve));
                                        gp.Presets.Add(new ColorPreset("Night", rule.NightGamma, 54, 60, rule.NightCurve));
                                        gp.SelectedPresetName = "Night";
                                        onFound(gp);
                                        matchedRule = true;
                                        break;
                                    }
                                }
                                if (matchedRule) break;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static string ResolveShortcutTarget(string shortcutPath)
        {
            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return null;
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                if (shortcut == null) return null;
                string target = shortcut.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, shortcut, null) as string;
                return target;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (shortcut != null) { try { Marshal.ReleaseComObject(shortcut); } catch { } }
                if (shell != null) { try { Marshal.ReleaseComObject(shell); } catch { } }
            }
        }

        private static void SafeEnumerateExeFiles(string dir, List<string> results, int currentDepth, int maxDepth)
        {
            if (currentDepth > maxDepth || results.Count > 100) return;

            try
            {
                string[] files = Directory.GetFiles(dir, "*.exe");
                results.AddRange(files);

                string[] subDirs = Directory.GetDirectories(dir);
                foreach (string sub in subDirs)
                {
                    try
                    {
                        var di = new DirectoryInfo(sub);
                        // Skip reparse points, junctions and hidden system folders
                        if ((di.Attributes & FileAttributes.ReparsePoint) != 0 ||
                            (di.Attributes & FileAttributes.Hidden) != 0)
                        {
                            continue;
                        }

                        SafeEnumerateExeFiles(sub, results, currentDepth + 1, maxDepth);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static string FindMainExecutableInFolder(string rootDir)
        {
            try
            {
                var files = new List<string>();
                SafeEnumerateExeFiles(rootDir, files, 0, 3);

                string bestExe = null;
                long bestSize = -1;
                string folderName = new DirectoryInfo(rootDir).Name.ToLowerInvariant();

                foreach (var f in files)
                {
                    string fn = Path.GetFileName(f);
                    string lower = fn.ToLowerInvariant();

                    if (IsExcludedExeName(fn))
                    {
                        continue;
                    }

                    try
                    {
                        var fi = new FileInfo(f);
                        long score = fi.Length;
                        if (lower.Contains(folderName) || folderName.Contains(Path.GetFileNameWithoutExtension(lower)))
                        {
                            score *= 2; // Priority to folder-matching binary
                        }

                        if (score > bestSize)
                        {
                            bestSize = score;
                            bestExe = f;
                        }
                    }
                    catch { }
                }

                return bestExe;
            }
            catch
            {
                return null;
            }
        }
    }
}
