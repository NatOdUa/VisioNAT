using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Linq;

namespace VisioNAT.Tests
{
    internal static class V220ReleaseTests
    {
        private static int failures, passes;
        private static void Check(bool ok, string label)
        { Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + label); if (ok) passes++; else failures++; }
        private static bool Same(byte[] a, byte[] b) { return a.SequenceEqual(b); }
        private static string Describe(ProfileManager p)
        {
            return string.Join("\n", p.Games.Select(g => string.Join("|", new string[] {
                g.Id, g.Name, g.ExePath, g.IsDesktop.ToString(), g.AutoApply.ToString(), g.SelectedPresetName,
                string.Join(";", g.Presets.Select(x => x.Name + ":" + x.Gamma.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ":" +
                    x.Brightness.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ":" +
                    x.Contrast.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ":" + x.CurveMode + x.Advanced.Suffix(":"))) })) );
        }
        private static void Migration(string fixture, string oldVersion, string tmp)
        {
            string src = Path.Combine(fixture, "legacy_" + (oldVersion == "2.0" ? "20" : "212") + ".ini");
            var original = File.ReadAllBytes(src);
            string path = Path.Combine(tmp, "config-" + oldVersion + ".ini"); File.WriteAllBytes(path, original);
            var p = new ProfileManager(path);
            Check(p.ConfigVersion == oldVersion && Same(original, File.ReadAllBytes(path)), oldVersion + " opens without rewriting source");
            Check(p.Games.Count == 16 && p.Games.Sum(x => x.Presets.Count) == 35 && p.Games.All(g => g.Presets.All(x => x.Advanced.IsDefault)), oldVersion + " all 16 profiles / 35 presets and neutral advanced options");
            var desktop = p.GetDesktopProfile();
            Check(desktop != null && desktop.IsDesktop && desktop.Id == GameProfile.DesktopProfileId && !p.AllowDesktopBoost, oldVersion + " desktop protected, desktop boost disabled");
            var text = Describe(p); var lang = p.Language; var theme = p.Theme; var hk = p.Hotkeys.Toggle; var osd = p.ShowInGameOSD;
            Check(p.Save() && p.ConfigVersion == BuildInfo.ConfigVersion && File.ReadAllText(path).Contains("ConfigVersion=2.2.0"), oldVersion + " writes v2.2.0 marker after successful save");
            var backup = path + ".pre-v220";
            Check(File.Exists(backup) && Same(original, File.ReadAllBytes(backup)), oldVersion + " independent migration backup exact");
            var q = new ProfileManager(path);
            Check(Describe(q) == text && q.Language == lang && q.Theme == theme && q.Hotkeys.Toggle == hk && q.ShowInGameOSD == osd, oldVersion + " config roundtrip retains profiles, selected presets and settings");
            q.GetDesktopProfile().GetActivePreset().Advanced = new AdvancedPresetOptions(30, 40, 5500, 150, true);
            Check(q.Save() && Same(original, File.ReadAllBytes(backup)) && Same(original, File.ReadAllBytes(src)), oldVersion + " repeated save does not alter original fixture or backup");
            var r = new ProfileManager(path);
            Check(r.GetDesktopProfile().GetActivePreset().Advanced.Kelvin == 5500, oldVersion + " new settings roundtrip");
        }
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length != 1) { Console.WriteLine("Usage: V220ReleaseTests.exe <fixtures-dir>"); return 2; }
            string tmp = Path.Combine(Path.GetTempPath(), "NatVision-RC-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp);
            try
            {
                var a = Assembly.GetExecutingAssembly();
                Check(a.GetName().Version.ToString() == "2.4.1.0" && FileVersionInfo.GetVersionInfo(a.Location).FileVersion == "2.4.1.0", " assembly and file version");
                var info = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(a, typeof(AssemblyInformationalVersionAttribute));
                Check(info != null && info.InformationalVersion == BuildInfo.InformationalVersion, " informational version");
#if NATVISION_DEV
                Check(BuildInfo.ConfigFileName == "profiles.dev.ini" && BuildInfo.LogFileName == "app.dev.log" && Path.GetFileName(BuildInfo.RecoveryPath(tmp)) == "recovery-dev" && BuildInfo.DisplayName.EndsWith(" DEV"), " DEV isolated paths and title");
#else
                Check(BuildInfo.ConfigFileName == "profiles.ini" && BuildInfo.LogFileName == "app.log" && Path.GetFileName(BuildInfo.RecoveryPath(tmp)) == "recovery" && !BuildInfo.DisplayName.Contains("DEV"), " production paths and title");
#endif
                Check(BuildInfo.MutexName == "GameColorControl_Universal_Mutex_2026", " shared single-instance lock preserved");
                Migration(args[0], "2.0", tmp); Migration(args[0], "2.1.2", tmp);
            }
            catch (Exception ex) { Check(false, ex.ToString()); }
            finally { Directory.Delete(tmp, true); }
            Console.WriteLine("RC Results: Passed=" + passes + ", Failed=" + failures); return failures == 0 ? 0 : 1;
        }
    }
}
