using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using VisioNAT;

namespace VisioNAT.Tests
{
    internal static class TestHotkeys
    {
        internal static HotkeyManager Create(IntPtr handle)
        {
            return new HotkeyManager(handle, delegate(IntPtr h,int id,uint mod,uint key) { return 0; },
                delegate(IntPtr h,int id) {});
        }
    }

    class SimulatedDisplay
    {
        public string DeviceName { get; set; }
        public bool IsPrimary { get; set; }
        public string HardwareId { get; set; }
        public IntPtr HDC { get; set; }
        public bool IsHdr { get; set; }
        public bool FailRead { get; set; }
        public bool FailWrite { get; set; }
        public bool MismatchReadback { get; set; }
        public GammaEngine.RAMP HardwareRamp;

        public SimulatedDisplay(string name, bool isPrimary, IntPtr hdc, string hardwareId = null)
        {
            DeviceName = name;
            IsPrimary = isPrimary;
            HardwareId = hardwareId != null ? hardwareId : ("HWID_" + name);
            HDC = hdc;
            IsHdr = false;
            FailRead = false;
            FailWrite = false;
            MismatchReadback = false;
            HardwareRamp = LutMath.BuildLinearRamp();
        }
    }

    class FakeDisplayBackend : IDisplayBackend
    {
        public Dictionary<string, SimulatedDisplay> Displays = new Dictionary<string, SimulatedDisplay>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<IntPtr, SimulatedDisplay> DcMap = new Dictionary<IntPtr, SimulatedDisplay>();

        public int CreateDCCount = 0;
        public int DeleteDCCount = 0;
        public int GetRampCount = 0;
        public int SetRampCount = 0;

        public FakeDisplayBackend()
        {
            AddDisplay(@"\\.\DISPLAY1", true, new IntPtr(0x1001), "HW_MONITOR_1");
            AddDisplay(@"\\.\DISPLAY2", false, new IntPtr(0x1002), "HW_MONITOR_2");
        }

        public void AddDisplay(string name, bool isPrimary, IntPtr hdc, string hardwareId = null)
        {
            var sim = new SimulatedDisplay(name, isPrimary, hdc, hardwareId);
            Displays[name] = sim;
            DcMap[hdc] = sim;
        }

        public List<DisplayDeviceInfo> EnumerateDisplays()
        {
            var list = new List<DisplayDeviceInfo>();
            foreach (var d in Displays.Values)
            {
                list.Add(new DisplayDeviceInfo(d.DeviceName, d.IsPrimary, d.HardwareId));
            }
            return list;
        }

        public IntPtr CreateDisplayDC(string deviceName)
        {
            CreateDCCount++;
            if (string.IsNullOrEmpty(deviceName)) deviceName = @"\\.\DISPLAY1";
            SimulatedDisplay d;
            if (Displays.TryGetValue(deviceName, out d))
            {
                return d.HDC;
            }
            return IntPtr.Zero;
        }

        public void DeleteDisplayDC(IntPtr hdc)
        {
            DeleteDCCount++;
        }

        public bool GetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
        {
            GetRampCount++;
            SimulatedDisplay d;
            if (!DcMap.TryGetValue(hdc, out d)) return false;
            if (d.FailRead) return false;

            if (d.MismatchReadback)
            {
                ramp = LutMath.BuildLinearRamp();
                for (int i = 0; i < 256; i++)
                {
                    ramp.Red[i] = (ushort)(65535 - ramp.Red[i]);
                }
                return true;
            }

            ramp = LutMath.CloneRamp(ref d.HardwareRamp);
            return true;
        }

        public bool SetDeviceGammaRamp(IntPtr hdc, ref GammaEngine.RAMP ramp)
        {
            SetRampCount++;
            SimulatedDisplay d;
            if (!DcMap.TryGetValue(hdc, out d)) return false;
            if (d.FailWrite) return false;

            d.HardwareRamp = LutMath.CloneRamp(ref ramp);
            return true;
        }

        public int QueryDisplayConfigHdr(string gdiDeviceName, out bool isHdr)
        {
            if (string.IsNullOrEmpty(gdiDeviceName)) gdiDeviceName = @"\\.\DISPLAY1";
            SimulatedDisplay d;
            if (Displays.TryGetValue(gdiDeviceName, out d))
            {
                isHdr = d.IsHdr;
                return 0;
            }
            isHdr = false;
            return -1;
        }
    }

    class TestRunner
    {
        static int passed = 0;
        static int failed = 0;

        static void AssertEqual(object expected, object actual, string testName)
        {
            if (object.Equals(expected, actual))
            {
                Console.WriteLine("[PASS] " + testName + " (expected: " + expected + ", got: " + actual + ")");
                passed++;
            }
            else
            {
                Console.WriteLine("[FAIL] " + testName + " (expected: " + expected + ", got: " + actual + ")");
                failed++;
            }
        }

        static void AssertTrue(bool condition, string testName)
        {
            if (condition)
            {
                Console.WriteLine("[PASS] " + testName);
                passed++;
            }
            else
            {
                Console.WriteLine("[FAIL] " + testName);
                failed++;
            }
        }

        static void AssertFalse(bool condition, string testName)
        {
            if (!condition)
            {
                Console.WriteLine("[PASS] " + testName);
                passed++;
            }
            else
            {
                Console.WriteLine("[FAIL] " + testName);
                failed++;
            }
        }

        internal static int Main(string[] args)
        {
            bool enableLiveGdi = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--live-gdi", StringComparison.OrdinalIgnoreCase))
                    {
                        enableLiveGdi = true;
                    }
                }
            }

            Console.WriteLine("=====================================================");
            Console.WriteLine("=== Running NatVision v2.1.2 Verification Tests   ===");
            Console.WriteLine("=====================================================");

            // -----------------------------------------------------------------
            // Test 1: Production DISPLAYCONFIG Struct ABI Sizes (Direct typeof)
            // -----------------------------------------------------------------
            AssertEqual(64, Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_MODE_INFO)), "Production DISPLAYCONFIG_MODE_INFO size must be exactly 64 bytes");
            AssertEqual(20, Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_DEVICE_INFO_HEADER)), "Production DISPLAYCONFIG_DEVICE_INFO_HEADER size must be 20 bytes");
            AssertEqual(32, Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO)), "Production DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO size must be 32 bytes");
            AssertEqual(84, Marshal.SizeOf(typeof(GammaEngine.DISPLAYCONFIG_SOURCE_DEVICE_NAME)), "Production DISPLAYCONFIG_SOURCE_DEVICE_NAME size must be 84 bytes");

            // -----------------------------------------------------------------
            // Test 2: LutMath Linear Ramp Endpoints and Midpoint
            // -----------------------------------------------------------------
            var linear = LutMath.BuildLinearRamp();
            AssertEqual(0, (int)linear.Red[0], "Linear ramp endpoint at 0 must be 0");
            AssertEqual(65535, (int)linear.Red[255], "Linear ramp endpoint at 255 must be 65535");
            AssertEqual(32896, (int)linear.Red[128], "Linear ramp midpoint at 128 must be 32896");

            // -----------------------------------------------------------------
            // Test 3: LutMath 0^0 Edge Condition (contrast = 0, input = 0)
            // -----------------------------------------------------------------
            double evalZero = LutMath.Evaluate(0.0, 1.0, 50.0, 0.0, 0);
            AssertTrue(!double.IsNaN(evalZero) && !double.IsInfinity(evalZero), "LutMath.Evaluate at input=0, contrast=0 must not be NaN/Infinity");

            // -----------------------------------------------------------------
            // Test 4: LutMath Continuous Endpoint Evaluation
            // -----------------------------------------------------------------
            double nearZeroLinear = LutMath.Evaluate(0.001, 1.0, 50.0, 0.0, 0);
            AssertTrue(Math.Abs(nearZeroLinear - 0.5) < 0.02, "Continuous linear tone curve at input=0.001 contrast=0 must transition smoothly near 0.5");
            double atZeroLinear = LutMath.Evaluate(0.0, 1.0, 50.0, 0.0, 0);
            AssertTrue(Math.Abs(atZeroLinear - 0.5) < 0.02, "Continuous linear tone curve at input=0.0 contrast=0 must be near 0.5 without discontinuity jump");

            // -----------------------------------------------------------------
            // Test 5: Monotonicity Under Boost Settings
            // -----------------------------------------------------------------
            var boostRamp = LutMath.BuildRamp(1.75, 54.0, 60.0, 1);
            bool isMonotonic = true;
            for (int i = 1; i < 256; i++)
            {
                if (boostRamp.Red[i] < boostRamp.Red[i - 1])
                {
                    isMonotonic = false;
                    break;
                }
            }
            AssertTrue(isMonotonic, "Boost ramp must be monotonic non-decreasing");

            // -----------------------------------------------------------------
            // Test 6: LutMath Green Channel Delta Bug Check (NV-06)
            // -----------------------------------------------------------------
            var rampA = LutMath.BuildLinearRamp();
            var rampB = LutMath.BuildLinearRamp();
            rampB.Green[100] = (ushort)(rampB.Green[100] + 500);
            int detectedGreenDelta = LutMath.GetMaxDelta(ref rampA, ref rampB);
            AssertEqual(500, detectedGreenDelta, "LutMath.GetMaxDelta must correctly detect green channel delta (not red)");

            // -----------------------------------------------------------------
            // Test 7: S-Curve Mode Parsing & Roundtrip Persistence (G4, P0-03)
            // -----------------------------------------------------------------
            string testScurveIni = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_scurve.ini");
            try
            {
                File.WriteAllText(testScurveIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\n\r\n" +
                    "[Game:Tarkov]\r\nExe=EscapeFromTarkov.exe\r\nAuto=True\r\nSelectedPreset=Night\r\n" +
                    "Preset:Night=1.75,54,60,1\r\n" +
                    "Preset:Day=1.10,50,50,0\r\n");

                ProfileManager pmScurve = new ProfileManager(testScurveIni);
                var tarkov = pmScurve.FindGameByName("Tarkov");
                AssertTrue(tarkov != null, "Game Tarkov must load");
                var nightPreset = tarkov.Presets.Find(delegate(ColorPreset p) { return p.Name == "Night"; });
                AssertTrue(nightPreset != null, "Night preset must exist");
                AssertEqual(1, nightPreset.CurveMode, "G4 FIX: S-Curve mode 1 must be parsed correctly (not defaulted to 0 Linear)");
                AssertEqual(1.75, nightPreset.Gamma, "Night preset gamma must be 1.75");
                AssertEqual(54.0, nightPreset.Brightness, "Night preset brightness must be 54.0");
                AssertEqual(60.0, nightPreset.Contrast, "Night preset contrast must be 60.0");

                // Save and reload to verify roundtrip
                pmScurve.Save();
                ProfileManager pmReload = new ProfileManager(testScurveIni);
                var tarkovReload = pmReload.FindGameByName("Tarkov");
                var nightReload = tarkovReload.Presets.Find(delegate(ColorPreset p) { return p.Name == "Night"; });
                AssertEqual(1, nightReload.CurveMode, "G4 FIX: S-Curve mode 1 must round-trip through Save() and Load() intact");
            }
            finally
            {
                try { if (File.Exists(testScurveIni)) File.Delete(testScurveIni); } catch { }
                try { if (File.Exists(testScurveIni + ".bak")) File.Delete(testScurveIni + ".bak"); } catch { }
            }

            // -----------------------------------------------------------------
            // Test 8: Backup Recovery on Missing or Corrupt Primary (G4)
            // -----------------------------------------------------------------
            string testBakIni = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_bak.ini");
            try
            {
                // Create valid file and backup
                File.WriteAllText(testBakIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\n\r\n" +
                    "[Game:Rust]\r\nExe=RustClient.exe\r\nAuto=True\r\nSelectedPreset=Night\r\nPreset:Night=1.70,50,50,1\r\n");
                ProfileManager pmInit = new ProfileManager(testBakIni);
                pmInit.Save(); // Generates .bak

                // Corrupt primary
                File.WriteAllText(testBakIni, "GARBAGE NO HEADERS [[[");
                ProfileManager pmCorrupt = new ProfileManager(testBakIni);
                AssertTrue(pmCorrupt.FindGameByName("Rust") != null, "G4 FIX: Corrupt primary must recover games from .bak");

                // Missing primary
                File.Delete(testBakIni);
                ProfileManager pmMissing = new ProfileManager(testBakIni);
                AssertTrue(pmMissing.FindGameByName("Rust") != null, "G4 FIX: Missing primary must recover games from .bak");
            }
            finally
            {
                try { if (File.Exists(testBakIni)) File.Delete(testBakIni); } catch { }
                try { if (File.Exists(testBakIni + ".bak")) File.Delete(testBakIni + ".bak"); } catch { }
            }

            // -----------------------------------------------------------------
            // Test 9: Desktop Profile Protection & Deletion Denial (G5, P1-01)
            // -----------------------------------------------------------------
            string testDeskIni = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_desk.ini");
            try
            {
                ProfileManager pmDesk = new ProfileManager(testDeskIni);
                var deskProfile = pmDesk.GetDesktopProfile();
                AssertTrue(deskProfile != null, "Desktop profile must always exist");
                AssertTrue(deskProfile.IsDesktop, "Desktop profile IsDesktop flag must be true");

                bool deleteResult = pmDesk.DeleteProfile(deskProfile);
                AssertEqual(false, deleteResult, "G5 FIX: ProfileManager.DeleteProfile must refuse to delete Desktop profile");
                AssertTrue(pmDesk.GetDesktopProfile() != null, "Desktop profile must still be present in Games list");
            }
            finally
            {
                try { if (File.Exists(testDeskIni)) File.Delete(testDeskIni); } catch { }
                try { if (File.Exists(testDeskIni + ".bak")) File.Delete(testDeskIni + ".bak"); } catch { }
            }

            // -----------------------------------------------------------------
            // Test 10: Dynamic Localization Parity & Honest Language Claims (G6)
            // -----------------------------------------------------------------
            AssertEqual(12, Localization.AllDictionaries.Count, "Exactly 12 localized language dictionaries must be registered");
            var enDict = Localization.AllDictionaries["EN"];
            var enKeys = new HashSet<string>(enDict.Keys);

            string[] langs = new string[] { "EN", "RU", "UA", "DE", "FR", "ES", "PT", "PL", "IT", "ZH", "JA", "KO" };
            bool all100Parity = true;
            bool noBanClaims = true;

            foreach (string lang in langs)
            {
                AssertTrue(Localization.AllDictionaries.ContainsKey(lang), "Language dictionary for '" + lang + "' must exist");
                var dict = Localization.AllDictionaries[lang];

                // Dynamic set equality
                var langKeys = new HashSet<string>(dict.Keys);
                bool setEquals = enKeys.SetEquals(langKeys);
                if (!setEquals)
                {
                    var missing = enKeys.Except(langKeys).ToList();
                    var extra = langKeys.Except(enKeys).ToList();
                    Console.WriteLine(string.Format("[FAIL] Key set difference in {0}: missing [{1}], extra [{2}]", 
                        lang, string.Join(",", missing.ToArray()), string.Join(",", extra.ToArray())));
                    all100Parity = false;
                    failed++;
                }

                // Verify SupportDesc has NO anti-cheat ban immunity claims
                string sup = dict["SupportDesc"];
                if (sup.IndexOf("анти", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("безопасный от банов", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("безпечний від банів", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("indétectable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("seguro contra antitrampas", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("imune a banimentos", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("bezpieczny od banów", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("siguro dagli anti-cheat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("免疫反作弊", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("BANの心配はありません", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sup.IndexOf("안티치트에 안전", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Console.WriteLine("[FAIL] SupportDesc in language " + lang + " still claims ban immunity: " + sup);
                    noBanClaims = false;
                    failed++;
                }
            }
            AssertTrue(all100Parity, "G6: All 12 languages must have exact dynamic key set equality");
            AssertTrue(noBanClaims, "G6: All 12 languages must have ZERO anti-cheat or ban immunity claims");

            // -----------------------------------------------------------------
            // Test 11: Multi-Monitor Fake Backend & Verified Restore Readback (G1)
            // -----------------------------------------------------------------
            var fakeBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(fakeBackend);

            // Establish known valid non-linear baseline for DISPLAY1 and DISPLAY2
            var base1 = LutMath.BuildRamp(1.05, 50, 50, 0);
            var base2 = LutMath.BuildRamp(1.02, 50, 50, 0);
            fakeBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref base1);
            fakeBackend.Displays[@"\\.\DISPLAY2"].HardwareRamp = LutMath.CloneRamp(ref base2);

            GammaEngine.RefreshDisplays();

            var st1 = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            var st2 = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(st1 != null && st1.HasBaseline, "DISPLAY1 baseline captured");
            AssertTrue(st2 != null && st2.HasBaseline, "DISPLAY2 baseline captured");

            // Apply custom boost to DISPLAY1
            var applyRes = GammaEngine.ApplyRamp(1.80, 55, 60, 1, @"\\.\DISPLAY1");
            AssertTrue(applyRes.Success, "ApplyRamp to DISPLAY1 must succeed");
            AssertTrue(st1.IsModifiedByUs, "DISPLAY1 IsModifiedByUs must be true after modification");
            AssertEqual(false, st2.IsModifiedByUs, "DISPLAY2 must not be modified when target is DISPLAY1");

            // Scenario 1: Restore Set succeeds, but GetDeviceGammaRamp fails (readback unverified)
            fakeBackend.Displays[@"\\.\DISPLAY1"].FailRead = true;
            bool restoreFailRead = GammaEngine.RestoreAllDisplays();
            AssertEqual(false, restoreFailRead, "G1: Restore must fail if readback confirmation fails");
            AssertTrue(st1.IsModifiedByUs, "G1: IsModifiedByUs MUST REMAIN TRUE when readback confirmation fails");
            AssertEqual(DisplayApplyStatus.Unverified, st1.LastStatus, "G1: Status must be Unverified when readback confirmation fails");

            // Scenario 2: Restore Set succeeds, but readback delta > 4096 (driver clamping / mismatch)
            fakeBackend.Displays[@"\\.\DISPLAY1"].FailRead = false;
            fakeBackend.Displays[@"\\.\DISPLAY1"].MismatchReadback = true;
            bool restoreMismatch = GammaEngine.RestoreAllDisplays();
            AssertEqual(false, restoreMismatch, "G1: Restore must fail if readback delta exceeds MAX_VERIFIED_LUT_DELTA");
            AssertTrue(st1.IsModifiedByUs, "G1: IsModifiedByUs MUST REMAIN TRUE when readback delta is large");
            AssertEqual(DisplayApplyStatus.Unverified, st1.LastStatus, "G1: Status must be Unverified when delta exceeds tolerance");

            // Scenario 3: Clean verified restore (delta <= 4096)
            fakeBackend.Displays[@"\\.\DISPLAY1"].MismatchReadback = false;
            bool restoreClean = GammaEngine.RestoreAllDisplays();
            AssertTrue(restoreClean, "G1: Restore must succeed when readback verification passes");
            AssertEqual(false, st1.IsModifiedByUs, "G1: IsModifiedByUs MUST BE CLEARED only on verified restore");
            AssertEqual(DisplayApplyStatus.Restored, st1.LastStatus, "G1: Status must be Restored");

            // Verify actual restored hardware bytes match baseline
            int deltaAfterRestore = LutMath.GetMaxDelta(ref base1, ref fakeBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
            AssertEqual(0, deltaAfterRestore, "G1: Hardware ramp on DISPLAY1 must match baseline bytes exactly");

            // -----------------------------------------------------------------
            // Test 12: HDR Gate on Apply and Restore (G3)
            // -----------------------------------------------------------------
            fakeBackend.Displays[@"\\.\DISPLAY1"].IsHdr = true;
            GammaEngine.RefreshDisplays();
            AssertEqual(DisplayHdrStatus.HdrOrAdvancedColor, st1.HdrStatus, "DISPLAY1 must be recognized as HDR");

            var hdrApplyRes = GammaEngine.ApplyRamp(1.75, 50, 50, 1, @"\\.\DISPLAY1");
            AssertEqual(false, hdrApplyRes.Success, "G3: ApplyRamp must be blocked on HDR display");
            AssertEqual(DisplayApplyStatus.HdrBypassed, st1.LastStatus, "G3: Status must be HdrBypassed");

            // -----------------------------------------------------------------
            // Test 13: Single Runtime Authority & Decoupled Controller (G2)
            // -----------------------------------------------------------------
            // Create test profiles
            var gameA = new GameProfile("Game A", "gameA.exe");
            gameA.Presets.Add(new ColorPreset("Preset A1", 1.20, 50, 50, 0));
            gameA.Presets.Add(new ColorPreset("Preset A2", 1.80, 55, 60, 1));
            gameA.SelectedPresetName = "Preset A1";

            var gameB = new GameProfile("Game B", "gameB.exe");
            gameB.Presets.Add(new ColorPreset("Preset B1", 1.10, 50, 50, 0));
            gameB.Presets.Add(new ColorPreset("Preset B2", 1.50, 50, 50, 0));
            gameB.SelectedPresetName = "Preset B1";

            // Verify NextPreset behavior on target profile
            ColorPreset nextOnA = gameA.GetNextPreset();
            AssertEqual("Preset A2", nextOnA.Name, "GetNextPreset on Game A must advance to Preset A2");
            AssertEqual("Preset A2", gameA.SelectedPresetName, "Game A SelectedPresetName must update to Preset A2");
            AssertEqual("Preset B1", gameB.SelectedPresetName, "Game B SelectedPresetName must remain untouched at Preset B1");

            // -----------------------------------------------------------------
            // Test 14: Comprehensive G2 / G5 MainForm Runtime Controller Test
            // -----------------------------------------------------------------
            try
            {
                var formBackend = new FakeDisplayBackend();
                GammaEngine.SetBackend(formBackend);
                GammaEngine.RefreshDisplays();

                using (MainForm form = new MainForm(true, false, null, TestHotkeys.Create))
                {
                    var pm = form.GetProfileManagerForTesting();
                    pm.DisplayTargetMode = 0;
                    pm.AllowDesktopBoost = false;
                    pm.Games.RemoveAll(delegate(GameProfile g) { return g.Name == "Game Alpha" || g.Name == "Game Beta"; });

                    var gAlpha = new GameProfile("Game Alpha", "alpha.exe");
                    gAlpha.Presets.Add(new ColorPreset("AlphaDay", 1.10, 50, 50, 0));
                    gAlpha.Presets.Add(new ColorPreset("AlphaNight", 1.75, 54, 60, 1));
                    gAlpha.SelectedPresetName = "AlphaNight";
                    pm.Games.Add(gAlpha);

                    var gBeta = new GameProfile("Game Beta", "beta.exe");
                    gBeta.Presets.Add(new ColorPreset("BetaStandard", 1.20, 50, 50, 0));
                    gBeta.Presets.Add(new ColorPreset("BetaBright", 1.40, 50, 50, 0));
                    gBeta.SelectedPresetName = "BetaStandard";
                    pm.Games.Add(gBeta);

                    var gDesktop = pm.GetDesktopProfile();

                    AssertTrue(gAlpha != null && gBeta != null && gDesktop != null, "All test profiles loaded into form");

                    // 1. Decoupled Authority: Game Alpha is in focus, Game Beta is in editor
                    form.SetStateForTesting(gBeta, gAlpha, true);
                    var gw = form.GetGameWatcherForTesting();
                    gw.ActiveGame = gAlpha;
                    gw.IsGameInFocus = true;
                    gw.ActiveGameMonitorDevice = @"\\.\DISPLAY1";

                    formBackend.SetRampCount = 0;
                    form.ReconcileHardware("TestActiveFocus");

                    // Hardware write should apply Game Alpha (1.75), NOT Game Beta (1.20)!
                    AssertTrue(formBackend.SetRampCount > 0, "Hardware ramp must be applied when game is in focus");
                    var alphaExpectedRamp = LutMath.BuildRamp(1.75, 54, 60, 1);
                    int deltaToAlpha = LutMath.GetMaxDelta(ref alphaExpectedRamp, ref formBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
                    AssertTrue(deltaToAlpha <= 4096, "ReconcileHardware must apply Game Alpha ramp (not editor Game Beta)");

                    // 2. Next preset hotkey: acts on runtime target (Game Alpha), NOT editor (Game Beta)
                    form.HandleHotkeyForTesting(HotkeyManager.HK_NEXT_PRESET);
                    AssertEqual("AlphaDay", gAlpha.SelectedPresetName, "Hotkey NEXT_PRESET must advance active game Alpha (AlphaNight -> AlphaDay)");
                    AssertEqual("BetaStandard", gBeta.SelectedPresetName, "Editor profile Beta must remain UNTOUCHED at BetaStandard");

                    // 3. Hotkey Gamma adjustment: modifies Game Alpha, NOT Game Beta
                    double initialAlphaGamma = gAlpha.GetActivePreset().Gamma;
                    double initialBetaGamma = gBeta.GetActivePreset().Gamma;
                    form.HandleHotkeyForTesting(HotkeyManager.HK_GAMMA_INC);
                    AssertEqual(Math.Round(initialAlphaGamma + pm.GammaStep, 2), gAlpha.GetActivePreset().Gamma, "Hotkey GAMMA_INC must adjust active game Alpha gamma");
                    AssertEqual(initialBetaGamma, gBeta.GetActivePreset().Gamma, "Editor profile Beta gamma must remain UNTOUCHED");

                    // 4. Master Toggle: OFF restores, ON reapplies active game Alpha
                    form.HandleHotkeyForTesting(HotkeyManager.HK_TOGGLE); // Toggle OFF
                    AssertEqual(false, form.GetMasterToggleForTesting(), "Master toggle must now be OFF");
                    AssertEqual(false, formBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp.Red[100] == alphaExpectedRamp.Red[100], "Master OFF must restore display ramp");

                    form.HandleHotkeyForTesting(HotkeyManager.HK_TOGGLE); // Toggle ON
                    AssertEqual(true, form.GetMasterToggleForTesting(), "Master toggle must now be ON");
                    var alphaDayRamp = LutMath.BuildRamp(gAlpha.GetActivePreset().Gamma, 50, 50, 0);
                    int deltaAfterToggleOn = LutMath.GetMaxDelta(ref alphaDayRamp, ref formBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
                    AssertTrue(deltaAfterToggleOn <= 4096, "Master ON must re-apply active game Alpha ramp (NOT Game Beta)");

                    // 5. Game Screen Auto mode: unresolved monitor device must FAIL CLOSED (restore baseline, 0 custom boost writes)
                    gw.ActiveGameMonitorDevice = ""; // Unresolved
                    formBackend.SetRampCount = 0;
                    form.ReconcileHardware("TestUnresolvedMonitor");
                    AssertTrue(!GammaEngine.IsAnyDisplayModified(), "G2 FIX: Game Screen Auto with unresolved monitor must restore safe baseline (IsAnyDisplayModified false)");
                    var baseRampLost = LutMath.BuildLinearRamp();
                    int deltaLost = LutMath.GetMaxDelta(ref baseRampLost, ref formBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
                    AssertTrue(deltaLost <= 4096, "G2 FIX: Display1 hardware ramp must be returned to baseline colors when monitor is unresolved");

                    // 6. Leaving game / desktop safe policy:
                    gw.IsGameInFocus = false;
                    gw.ActiveGame = null;
                    form.ReconcileHardware("TestDesktopSafe");
                    // AllowDesktopBoost is False, so hardware is restored to safe baseline
                    var baseRamp = LutMath.BuildLinearRamp();
                    int deltaDesktop = LutMath.GetMaxDelta(ref baseRamp, ref formBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
                    AssertTrue(deltaDesktop <= 4096, "Leaving game with AllowDesktopBoost=False must restore safe baseline");

                    // 7. Desktop profile deletion blocked in UI
                    form.SetStateForTesting(gDesktop, null, true);
                    AssertEqual(false, form.GetBtnDeleteGameForTesting().Enabled, "G5 FIX: btnDeleteGame must be disabled when Desktop profile is selected");
                }
            }
            finally
            {
            }

            // -----------------------------------------------------------------
            // Test 15: Fresh Baseline Capture & Ownership Cycle (P0)
            // -----------------------------------------------------------------
            var cycleBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(cycleBackend);
            var initialLut = LutMath.BuildRamp(1.05, 50, 50, 0);
            cycleBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref initialLut);
            GammaEngine.RefreshDisplays();

            var cycleState = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertTrue(cycleState != null && cycleState.HasBaseline, "DISPLAY1 baseline captured initially");
            int initialDelta = LutMath.GetMaxDelta(ref initialLut, ref cycleState.BaselineRamp);
            AssertEqual(0, initialDelta, "Captured baseline must match initial hardware LUT");

            // Apply boost ramp (IsModifiedByUs becomes true)
            GammaEngine.ApplyRamp(1.90, 60, 60, 1, @"\\.\DISPLAY1");
            AssertTrue(cycleState.IsModifiedByUs, "DISPLAY1 is now modified by us");

            // While modified, an external refresh or baseline attempt MUST NOT overwrite baseline with boosted LUT!
            GammaEngine.RefreshDisplays();
            int deltaWhileModified = LutMath.GetMaxDelta(ref initialLut, ref cycleState.BaselineRamp);
            AssertEqual(0, deltaWhileModified, "Safety: Baseline must NOT be overwritten while IsModifiedByUs is true");

            // Restore display (IsModifiedByUs becomes false)
            GammaEngine.RestoreAllDisplays();
            AssertEqual(false, cycleState.IsModifiedByUs, "DISPLAY1 is restored and no longer modified by us");

            // User changes display calibration while NatVision is idle (e.g. loads new ICC profile)
            var newIccLut = LutMath.BuildRamp(1.15, 48, 52, 0);
            cycleBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref newIccLut);

            // Next time we boost (new LUT ownership cycle), baseline must refresh to new ICC profile
            GammaEngine.ApplyRamp(1.80, 50, 50, 0, @"\\.\DISPLAY1");
            int newBaselineDelta = LutMath.GetMaxDelta(ref newIccLut, ref cycleState.BaselineRamp);
            AssertEqual(0, newBaselineDelta, "P0 FIX: Fresh baseline must be captured on new ownership cycle reflecting ICC change");
            GammaEngine.RestoreAllDisplays();

            // -----------------------------------------------------------------
            // Test 16: Active HDR/SDR Query Before Every Write/Restore (P0)
            // -----------------------------------------------------------------
            var hdrQueryBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(hdrQueryBackend);
            GammaEngine.RefreshDisplays();
            var hdrState = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertEqual(DisplayHdrStatus.Sdr, hdrState.HdrStatus, "DISPLAY1 starts as SDR");

            // User switches HDR on in Windows settings without restarting NatVision
            hdrQueryBackend.Displays[@"\\.\DISPLAY1"].IsHdr = true;

            // ApplyRamp should actively query HDR and immediately gate the write!
            var hdrQueryRes = GammaEngine.ApplyRamp(1.70, 50, 50, 0, @"\\.\DISPLAY1");
            AssertEqual(false, hdrQueryRes.Success, "P0 FIX: ApplyRamp must actively query and block write when HDR turns ON");
            AssertEqual(DisplayHdrStatus.HdrOrAdvancedColor, hdrState.HdrStatus, "HdrStatus must be updated to HdrOrAdvancedColor");
            AssertEqual(DisplayApplyStatus.HdrBypassed, hdrState.LastStatus, "Status must be HdrBypassed");

            // -----------------------------------------------------------------
            // Test 17: Hotkeys Outside Games Do Not Mutate Game Profiles (P0)
            // -----------------------------------------------------------------
            using (MainForm form = new MainForm(true, false, null, TestHotkeys.Create))
            {
                var pm = form.GetProfileManagerForTesting();
                pm.AllowDesktopBoost = false;
                var gGame = new GameProfile("Isolated Game", "game.exe");
                gGame.Presets.Add(new ColorPreset("P1", 1.20, 50, 50, 0));
                gGame.Presets.Add(new ColorPreset("P2", 1.60, 50, 50, 1));
                gGame.SelectedPresetName = "P1";
                pm.Games.Add(gGame);

                form.SetStateForTesting(gGame, null, false);
                var gw = form.GetGameWatcherForTesting();
                gw.IsGameInFocus = false;
                gw.ActiveGame = null;

                // When outside games, pressing hotkey must NOT mutate gGame preset or gamma
                form.HandleHotkeyForTesting(HotkeyManager.HK_NEXT_PRESET);
                AssertEqual("P1", gGame.SelectedPresetName, "P0 FIX: Hotkey outside games must NOT switch preset of inactive game");

                form.HandleHotkeyForTesting(HotkeyManager.HK_GAMMA_INC);
                AssertEqual(1.20, gGame.GetActivePreset().Gamma, "P0 FIX: Hotkey outside games must NOT adjust gamma of inactive game");
            }

            // -----------------------------------------------------------------
            // Test 18: Primary Integrity & Backup Recovery Rules (P1)
            // -----------------------------------------------------------------
            string testTruncIni = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_trunc.ini");
            try
            {
                // Create good file with 2 games
                File.WriteAllText(testTruncIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\n\r\n" +
                    "[Game:Tarkov]\r\nExe=EscapeFromTarkov.exe\r\nAuto=True\r\nSelectedPreset=Night\r\nPreset:Night=1.75,54,60,1\r\n\r\n" +
                    "[Game:Apex]\r\nExe=r5apex.exe\r\nAuto=True\r\nSelectedPreset=Standard\r\nPreset:Standard=1.30,50,50,0\r\n");
                ProfileManager pmFull = new ProfileManager(testTruncIni);
                pmFull.Save(); // Writes .bak with 2 games

                // Case 1: Primary intentionally has fewer games (e.g. user deleted Apex)
                File.WriteAllText(testTruncIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\n\r\n" +
                    "[Game:Tarkov]\r\nExe=EscapeFromTarkov.exe\r\nAuto=True\r\nSelectedPreset=Night\r\nPreset:Night=1.75,54,60,1\r\n");

                ProfileManager pmIntentionalDelete = new ProfileManager(testTruncIni);
                AssertTrue(pmIntentionalDelete.FindGameByName("Tarkov") != null, "Valid primary with fewer games must load Tarkov");
                AssertTrue(pmIntentionalDelete.FindGameByName("Apex") == null, "P1 FIX: Valid primary with fewer games must NOT be overwritten by .bak (intentional delete respected)");

                // Case 2: Primary is genuinely corrupt / missing presets
                File.WriteAllText(testTruncIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\n\r\n" +
                    "[Game:Tarkov]\r\nExe=EscapeFromTarkov.exe\r\nAuto=True\r\nSelectedPreset=Night\r\n"); // No presets!
                ProfileManager pmCorruptPresets = new ProfileManager(testTruncIni);
                AssertTrue(pmCorruptPresets.FindGameByName("Apex") != null, "P1 FIX: Primary with broken/missing presets must recover from .bak");

                // Case 3: Primary missing
                File.Delete(testTruncIni);
                ProfileManager pmMissing = new ProfileManager(testTruncIni);
                AssertTrue(pmMissing.FindGameByName("Apex") != null, "P1 FIX: Missing primary must recover from .bak");
            }
            finally
            {
                try { if (File.Exists(testTruncIni)) File.Delete(testTruncIni); } catch { }
                try { if (File.Exists(testTruncIni + ".bak")) File.Delete(testTruncIni + ".bak"); } catch { }
            }

            // -----------------------------------------------------------------
            // Test 19: Disconnected Display State Preservation & Physical Device Mapping (P0)
            // -----------------------------------------------------------------
            var topoBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(topoBackend);
            GammaEngine.RefreshDisplays();

            // Establish baseline on DISPLAY2 and apply boost
            var stDisp2 = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(stDisp2 != null, "DISPLAY2 is initially present");
            GammaEngine.ApplyRamp(1.70, 50, 50, 0, @"\\.\DISPLAY2");
            AssertTrue(stDisp2.IsModifiedByUs, "DISPLAY2 is modified by us");
            AssertTrue(GammaEngine.IsAnyDisplayModified(), "IsAnyDisplayModified is true");

            // Disconnect DISPLAY2 while dirty
            topoBackend.Displays.Remove(@"\\.\DISPLAY2");
            GammaEngine.RefreshDisplays();
            AssertTrue(GammaEngine.GetDisplayState(@"\\.\DISPLAY2") == null, "DISPLAY2 is no longer in active displayStates");
            AssertTrue(GammaEngine.IsAnyDisplayModified(), "P0 FIX: Disconnected modified display MUST NOT lose dirty flag (IsAnyDisplayModified remains true)");

            // Reconnect the SAME physical display (same HWID)
            topoBackend.AddDisplay(@"\\.\DISPLAY2", false, new IntPtr(0x1002), "HW_MONITOR_2");
            GammaEngine.RefreshDisplays();
            var reconnectedSt = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(reconnectedSt != null && reconnectedSt.IsModifiedByUs, "P0 FIX: Reconnected display resumes preserved dirty state and baseline");

            // Cleanly restore it
            GammaEngine.RestoreAllDisplays();
            AssertEqual(false, reconnectedSt.IsModifiedByUs, "DISPLAY2 restored to baseline");

            // Disconnect DISPLAY2 again (clean) and connect a DIFFERENT physical monitor with same GDI name
            topoBackend.Displays.Remove(@"\\.\DISPLAY2");
            GammaEngine.RefreshDisplays();
            topoBackend.AddDisplay(@"\\.\DISPLAY2", false, new IntPtr(0x1003), "NEW_PHYSICAL_PANEL_999");
            var customNewBase = LutMath.BuildRamp(1.12, 49, 51, 0);
            topoBackend.Displays[@"\\.\DISPLAY2"].HardwareRamp = LutMath.CloneRamp(ref customNewBase);
            GammaEngine.RefreshDisplays();

            var newPanelState = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(newPanelState != null, "New panel recognized on DISPLAY2");
            int newPanelBaseDelta = LutMath.GetMaxDelta(ref customNewBase, ref newPanelState.BaselineRamp);
            AssertEqual(0, newPanelBaseDelta, "P0 FIX: New physical device on same GDI name must NOT reuse old device baseline; fresh baseline captured");

            // Sub-test: Reconnect with empty/unreliable HardwareId (cannot be reliably identified)
            topoBackend.Displays.Remove(@"\\.\DISPLAY2");
            GammaEngine.RefreshDisplays();
            topoBackend.AddDisplay(@"\\.\DISPLAY2", false, new IntPtr(0x1004), ""); // Empty ID!
            GammaEngine.RefreshDisplays();
            var emptyIdState = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(emptyIdState != null, "Empty HWID display recognized on DISPLAY2");
            AssertFalse(emptyIdState.IsModifiedByUs, "P0 FIX: Reconnected display with empty HWID must NOT restore old dirty state");

            // Sub-test: Duplicate HardwareId detected across displays
            topoBackend.Displays.Remove(@"\\.\DISPLAY2");
            GammaEngine.RefreshDisplays();
            topoBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "AMBIGUOUS_DUP_ID";
            topoBackend.AddDisplay(@"\\.\DISPLAY2", false, new IntPtr(0x1005), "AMBIGUOUS_DUP_ID");
            GammaEngine.RefreshDisplays();
            var dupDisp1 = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            var dupDisp2 = GammaEngine.GetDisplayState(@"\\.\DISPLAY2");
            AssertTrue(string.IsNullOrEmpty(dupDisp1.HardwareId), "P0 FIX: Duplicate HardwareId on DISPLAY1 treated as ambiguous (cleared)");
            AssertTrue(string.IsNullOrEmpty(dupDisp2.HardwareId), "P0 FIX: Duplicate HardwareId on DISPLAY2 treated as ambiguous (cleared)");

            // -----------------------------------------------------------------
            // Test 20: Isolated Config Parsing & Conflict Protection (.bak vs Primary) (P1)
            // -----------------------------------------------------------------
            string testIsoIni = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_iso.ini");
            string bakIni = testIsoIni + ".bak";
            try
            {
                File.WriteAllText(testIsoIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=EN\r\nTheme=Steam Dark\r\nAllowDesktopBoost=False\r\n\r\n" +
                    "[Game:Test]\r\nExe=test.exe\r\nAuto=True\r\nPreset:Std=1.0,50,50,0\r\n");

                ProfileManager pmIso = new ProfileManager(testIsoIni);
                AssertEqual("EN", pmIso.Language, "pmIso initial Language is EN");
                AssertEqual(false, pmIso.AllowDesktopBoost, "pmIso initial AllowDesktopBoost is False");

                // Create a conflicting .bak file with different settings (simulating older/conflicting .bak)
                File.WriteAllText(bakIni,
                    "[Settings]\r\nConfigVersion=2.1.2\r\nLanguage=DE\r\nTheme=Light\r\nAllowDesktopBoost=True\r\n\r\n" +
                    "[Game:TestBak]\r\nExe=testbak.exe\r\nAuto=True\r\nPreset:Std=1.0,50,50,0\r\n");

                // Parse the conflicting .bak file during Load(): it MUST NOT mutate pmIso's settings when primary is valid!
                pmIso.Load(); // Re-loads primary testIsoIni and inspects bakIni
                AssertEqual("EN", pmIso.Language, "P1 FIX: Parsing conflicting .bak must NOT mutate active Language when primary is valid");
                AssertEqual(false, pmIso.AllowDesktopBoost, "P1 FIX: Parsing conflicting .bak must NOT mutate active AllowDesktopBoost");
                AssertTrue(pmIso.FindGameByName("Test") != null, "P1 FIX: Valid primary game must be preserved");
                AssertTrue(pmIso.FindGameByName("TestBak") == null, "P1 FIX: Valid primary must not be contaminated with games from conflicting .bak");

                try { if (File.Exists(bakIni)) File.Delete(bakIni); } catch { }
            }
            finally
            {
                try { if (File.Exists(bakIni)) File.Delete(bakIni); } catch { }
                try { if (File.Exists(testIsoIni)) File.Delete(testIsoIni); } catch { }
            }

            // -----------------------------------------------------------------
            // Test 21: Exit Cancellation Safety & Watcher/Hotkey Preservation (P1)
            // -----------------------------------------------------------------
            using (MainForm form = new MainForm(true, false, null, TestHotkeys.Create))
            {
                var gw = form.GetGameWatcherForTesting();
                var hm = form.GetHotkeyManagerForTesting();
                AssertTrue(gw != null, "GameWatcher exists on MainForm");
                AssertFalse(gw.IsDisposed, "GameWatcher starts active and not disposed");
                AssertTrue(hm != null && hm.IsRegistered, "HotkeyManager starts with registered hotkeys");

                // Simulate cancel exit event:
                var cancelArgs = new FormClosingEventArgs(CloseReason.UserClosing, false);
                form.TriggerFormClosingForTesting(cancelArgs);
                AssertTrue(cancelArgs.Cancel, "UserClosing cancels form closing");
                AssertFalse(gw.IsDisposed, "P1 FIX: Canceled closing must preserve GameWatcher alive (IsDisposed == false)");
                AssertTrue(hm.IsRegistered, "P1 FIX: Canceled closing must preserve hotkeys registered");
            }

            // -----------------------------------------------------------------
            // Test 22: Truthful Multi-Monitor Restoration Aggregation (P1)
            // -----------------------------------------------------------------
            var multiLutBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(multiLutBackend);
            GammaEngine.RefreshDisplays();

            // Both displays start SDR and unmodified
            AssertTrue(GammaEngine.AreAllDisplaysRestored(), "AreAllDisplaysRestored is true initially");

            // Modify DISPLAY2
            GammaEngine.ApplyRamp(1.80, 50, 50, 1, @"\\.\DISPLAY2");
            AssertEqual(false, GammaEngine.AreAllDisplaysRestored(), "P1 FIX: AreAllDisplaysRestored must be false when DISPLAY2 is modified");

            // Attempt restore with DISPLAY2 failing readback
            multiLutBackend.Displays[@"\\.\DISPLAY2"].FailRead = true;
            GammaEngine.RestoreAllDisplays();
            AssertEqual(false, GammaEngine.AreAllDisplaysRestored(), "P1 FIX: AreAllDisplaysRestored must be false when DISPLAY2 restore fails readback");

            // Clean restore of DISPLAY2
            multiLutBackend.Displays[@"\\.\DISPLAY2"].FailRead = false;
            GammaEngine.RestoreAllDisplays();
            AssertTrue(GammaEngine.AreAllDisplaysRestored(), "P1 FIX: AreAllDisplaysRestored becomes true only when ALL displays are restored");

            // Restore Win32 backend
            GammaEngine.SetBackend(new Win32DisplayBackend());

            // -----------------------------------------------------------------
            // Test 23: Strict Hardware Safety Regressions (P0/P1 Auditor Gate)
            // -----------------------------------------------------------------
            var regBackend = new FakeDisplayBackend();
            GammaEngine.SetBackend(regBackend);
            GammaEngine.RefreshDisplays();

            // Regression A: apply -> потеря ID -> restore deferred (0 writes, dirty=true) -> возвращение исходного ID -> verified restore
            var regSt1 = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertTrue(regSt1 != null && regSt1.HasBaseline, "Regression A: DISPLAY1 baseline captured initially");
            GammaEngine.RAMP regInitialLut = LutMath.CloneRamp(ref regSt1.BaselineRamp);

            GammaEngine.ApplyRamp(1.85, 50, 50, 1, @"\\.\DISPLAY1");
            AssertTrue(regSt1.IsModifiedByUs, "Regression A: DISPLAY1 modified by us");
            AssertTrue(GammaEngine.IsAnyDisplayModified(), "Regression A: IsAnyDisplayModified is true after apply");

            // Driver temporary glitch / monitor loses ID:
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "";
            GammaEngine.RefreshDisplays();

            AssertTrue(GammaEngine.IsAnyDisplayModified(), "Regression A: Display MUST NOT lose dirty flag when ID is lost");
            AssertTrue(regSt1.IsModifiedByUs, "Regression A: IsModifiedByUs must remain true when ID is lost");
            AssertFalse(regSt1.HasReliableHardwareId, "Regression A: HasReliableHardwareId is false when ID is lost");
            int deltaBoostToBase = LutMath.GetMaxDelta(ref regInitialLut, ref regSt1.BaselineRamp);
            AssertEqual(0, deltaBoostToBase, "Regression A: Boost ramp was NOT captured as baseline when ID is lost");

            // Restore attempt while ID is lost: MUST BE DEFERRED (0 writes, dirty remains true!)
            int writesBeforeDeferred = regBackend.SetRampCount;
            bool restoreDeferredResult = GammaEngine.RestoreAllDisplays();
            AssertFalse(restoreDeferredResult, "Regression A: Restore must defer when monitor ID is unconfirmed");
            AssertEqual(writesBeforeDeferred, regBackend.SetRampCount, "Regression A: ZERO hardware writes while monitor ID is unconfirmed");
            AssertTrue(regSt1.IsModifiedByUs, "Regression A: IsModifiedByUs remains true while restore is deferred");
            AssertTrue(GammaEngine.IsAnyDisplayModified(), "Regression A: IsAnyDisplayModified remains true while restore is deferred");

            // Original verified ID returns:
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "HW_MONITOR_1";
            GammaEngine.RefreshDisplays();
            AssertTrue(regSt1.HasReliableHardwareId, "Regression A: HasReliableHardwareId restored when original ID returns");

            // Verified Restore now succeeds!
            bool restoreSuccess = GammaEngine.RestoreAllDisplays();
            AssertTrue(restoreSuccess, "Regression A: RestoreAllDisplays succeeds when original ID returns");
            AssertEqual(false, regSt1.IsModifiedByUs, "Regression A: IsModifiedByUs cleared on verified restore");
            AssertEqual(false, GammaEngine.IsAnyDisplayModified(), "Regression A: IsAnyDisplayModified false after verified restore");
            int regFinalDeltaA = LutMath.GetMaxDelta(ref regInitialLut, ref regBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
            AssertEqual(0, regFinalDeltaA, "Regression A: Hardware ramp bit-exactly restored to original desktop baseline");

            // Regression A2 (Auditor Point 5): Monitor A dirty -> ID lost -> Monitor B on same DISPLAY1 -> Baseline A NEVER written to B
            GammaEngine.ApplyRamp(1.70, 50, 50, 0, @"\\.\DISPLAY1");
            AssertTrue(regSt1.IsModifiedByUs, "Regression A2: Monitor A modified on DISPLAY1");

            var panelABoost = LutMath.CloneRamp(ref regBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
            // Monitor A loses ID
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "";
            GammaEngine.RefreshDisplays();

            // Different physical Monitor B connected on DISPLAY1 with its own unique baseline
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "HW_MONITOR_B_PANEL";
            var panelBBase = LutMath.BuildRamp(1.05, 52, 48, 0);
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref panelBBase);
            GammaEngine.RefreshDisplays();

            var regStB = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertTrue(regStB != null, "Regression A2: Monitor B recognized on DISPLAY1");
            AssertFalse(regStB.IsModifiedByUs, "Regression A2: Monitor B starts clean (not modified by us)");
            int deltaBBase = LutMath.GetMaxDelta(ref panelBBase, ref regStB.BaselineRamp);
            AssertEqual(0, deltaBBase, "Regression A2: Monitor B captured its OWN baseline");
            AssertTrue(GammaEngine.IsAnyDisplayModified(), "Regression A2: Monitor A dirty state preserved in disconnected states");

            // Attempt restore: Monitor A's baseline MUST NEVER be written to Monitor B!
            int writesBeforeRestoreB = regBackend.SetRampCount;
            GammaEngine.RestoreAllDisplays();
            AssertEqual(writesBeforeRestoreB, regBackend.SetRampCount, "Regression A2: ZERO hardware writes to Monitor B during RestoreAllDisplays");
            int deltaAfterRestoreB = LutMath.GetMaxDelta(ref panelBBase, ref regBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp);
            AssertEqual(0, deltaAfterRestoreB, "Regression A2: Monitor B hardware ramp remains 100% untouched at panel B baseline (Baseline A NEVER written to B)");

            // Model actual Monitor A returning with its own LUT, not B's calibration.
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareRamp = LutMath.CloneRamp(ref panelABoost);
            // Reconnect Monitor A: resumes preserved dirty state and restores cleanly
            regBackend.Displays[@"\\.\DISPLAY1"].HardwareId = "HW_MONITOR_1";
            GammaEngine.RefreshDisplays();
            var regStAReconnected = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertTrue(regStAReconnected != null && regStAReconnected.IsModifiedByUs, "Regression A2: Monitor A resumed preserved dirty state on reconnect");
            GammaEngine.RestoreAllDisplays();
            AssertEqual(false, GammaEngine.IsAnyDisplayModified(), "Regression A2: Cleanly restored once original owner returned");

            // Regression A3: dirty A disconnects, returns without ID, then its ID becomes known.
            var panelA = regBackend.Displays[@"\\.\DISPLAY1"];
            var originalA3 = LutMath.CloneRamp(ref panelA.HardwareRamp);
            GammaEngine.ApplyRamp(1.85, 50, 50, 1, @"\\.\DISPLAY1");
            regBackend.Displays.Remove(@"\\.\DISPLAY1");
            GammaEngine.RefreshDisplays();
            panelA.HardwareId = "";
            regBackend.Displays[@"\\.\DISPLAY1"] = panelA; // Keep hardware ramp, including our boost.
            GammaEngine.RefreshDisplays();
            int writesA3 = regBackend.SetRampCount;
            AssertFalse(GammaEngine.RestoreAllDisplays(), "Regression A3: restore deferred for unidentified reconnect");
            AssertEqual(writesA3, regBackend.SetRampCount, "Regression A3: zero writes until identity returns");
            panelA.HardwareId = "HW_MONITOR_1";
            GammaEngine.RefreshDisplays();
            var resumedA3 = GammaEngine.GetDisplayState(@"\\.\DISPLAY1");
            AssertTrue(resumedA3.IsModifiedByUs, "Regression A3: returning owner takes precedence over placeholder");
            AssertEqual(0, LutMath.GetMaxDelta(ref originalA3, ref resumedA3.BaselineRamp), "Regression A3: original baseline retained");
            AssertTrue(GammaEngine.RestoreAllDisplays(), "Regression A3: deferred owner restored");
            AssertEqual(0, LutMath.GetMaxDelta(ref originalA3, ref panelA.HardwareRamp), "Regression A3: original hardware ramp restored");
            AssertFalse(GammaEngine.IsAnyDisplayModified(), "Regression A3: no orphan dirty state");

            // Regression A4: two simultaneously renumbered displays retain their own baselines.
            var panelB = regBackend.Displays[@"\\.\DISPLAY2"];
            var originalA4 = LutMath.CloneRamp(ref panelA.HardwareRamp);
            var originalB4 = LutMath.BuildRamp(1.12, 49, 51, 0);
            panelB.HardwareRamp = LutMath.CloneRamp(ref originalB4);
            GammaEngine.ApplyRamp(1.85, 50, 50, 1);
            panelA.DeviceName = @"\\.\DISPLAY2";
            panelB.DeviceName = @"\\.\DISPLAY1";
            regBackend.Displays[@"\\.\DISPLAY1"] = panelB;
            regBackend.Displays[@"\\.\DISPLAY2"] = panelA;
            GammaEngine.RefreshDisplays();
            AssertTrue(GammaEngine.GetDisplayState(@"\\.\DISPLAY1").IsModifiedByUs, "Regression A4: B retains dirty state after swap");
            AssertTrue(GammaEngine.GetDisplayState(@"\\.\DISPLAY2").IsModifiedByUs, "Regression A4: A retains dirty state after swap");
            AssertTrue(GammaEngine.RestoreAllDisplays(), "Regression A4: both owners restored after swap");
            AssertEqual(0, LutMath.GetMaxDelta(ref originalA4, ref panelA.HardwareRamp), "Regression A4: A gets only its own baseline");
            AssertEqual(0, LutMath.GetMaxDelta(ref originalB4, ref panelB.HardwareRamp), "Regression A4: B gets only its own baseline");
            AssertFalse(GammaEngine.IsAnyDisplayModified(), "Regression A4: no orphan dirty state after swap");
            panelA.DeviceName = @"\\.\DISPLAY1";
            panelB.DeviceName = @"\\.\DISPLAY2";
            regBackend.Displays[@"\\.\DISPLAY1"] = panelA;
            regBackend.Displays[@"\\.\DISPLAY2"] = panelB;
            GammaEngine.RefreshDisplays();

            // Regression B: Пустой ID -> 0 записей (отказ в записи гаммы)
            regBackend.Displays[@"\\.\DISPLAY2"].HardwareId = "";
            GammaEngine.RefreshDisplays();
            int setRampsBeforeB = regBackend.SetRampCount;
            var resB = GammaEngine.ApplyRamp(1.75, 50, 50, 0, @"\\.\DISPLAY2");
            AssertFalse(resB.Success, "Regression B: ApplyRamp must fail when HardwareId is empty");
            AssertEqual(setRampsBeforeB, regBackend.SetRampCount, "Regression B: ZERO hardware writes on empty HardwareId");
            AssertFalse(GammaEngine.GetDisplayState(@"\\.\DISPLAY2").IsModifiedByUs, "Regression B: IsModifiedByUs must remain false");

            // Regression C: Ошибка захвата baseline -> 0 записей
            regBackend.Displays[@"\\.\DISPLAY2"].HardwareId = "HWID_VALID_TEST";
            regBackend.Displays[@"\\.\DISPLAY2"].FailRead = true;
            GammaEngine.RefreshDisplays();
            int setRampsBeforeC = regBackend.SetRampCount;
            var resC = GammaEngine.ApplyRamp(1.75, 50, 50, 0, @"\\.\DISPLAY2");
            AssertFalse(resC.Success, "Regression C: ApplyRamp must fail when baseline capture fails");
            AssertEqual(setRampsBeforeC, regBackend.SetRampCount, "Regression C: ZERO hardware writes when baseline capture fails");
            regBackend.Displays[@"\\.\DISPLAY2"].FailRead = false;

            // Regression D: HDR -> 0 записей
            regBackend.Displays[@"\\.\DISPLAY2"].IsHdr = true;
            GammaEngine.RefreshDisplays();
            int setRampsBeforeD = regBackend.SetRampCount;
            var resD = GammaEngine.ApplyRamp(1.75, 50, 50, 0, @"\\.\DISPLAY2");
            AssertFalse(resD.Success, "Regression D: ApplyRamp must fail when display is HDR");
            AssertEqual(DisplayApplyStatus.HdrBypassed, resD.PerDisplayStatus[@"\\.\DISPLAY2"], "Regression D: Status must be HdrBypassed");
            AssertEqual(setRampsBeforeD, regBackend.SetRampCount, "Regression D: ZERO hardware writes on HDR display");

            // Restore Win32 backend
            GammaEngine.SetBackend(new Win32DisplayBackend());

            // -----------------------------------------------------------------
            // Test 24: Live Hardware GDI Direct Ramp Verification (--live-gdi opt-in)
            // -----------------------------------------------------------------
            if (!enableLiveGdi)
            {
                Console.WriteLine("[SKIP] Test 24: Live Hardware GDI Direct Ramp Verification (opt-in via --live-gdi)");
            }
            else
            {
                Console.WriteLine("\n--- Executing Opt-In Live Hardware GDI Test (--live-gdi) ---");
                IntPtr liveHdc = IntPtr.Zero;
                var liveBackend = new Win32DisplayBackend();
                GammaEngine.RAMP liveInitialBaseline = new GammaEngine.RAMP();
                bool liveBaselineCaptured = false;

                try
                {
                    var displays = liveBackend.EnumerateDisplays();
                    AssertTrue(displays != null && displays.Count > 0, "Live GDI: At least one active display enumerated");
                    if (displays == null || displays.Count == 0)
                    {
                        Console.WriteLine("[FAIL] Live GDI: No active displays found. Aborting hardware test.");
                        failed++;
                        return 1;
                    }

                    string primaryDev = displays[0].DeviceName;
                    bool isHdr = false;
                    int hdrQueryRet = liveBackend.QueryDisplayConfigHdr(primaryDev, out isHdr);
                    AssertEqual(0, hdrQueryRet, "Live GDI: QueryDisplayConfigHdr succeeded on primary display");
                    if (hdrQueryRet != 0)
                    {
                        Console.WriteLine("[FAIL] Live GDI: QueryDisplayConfigHdr failed with error " + hdrQueryRet + ". Aborting hardware test.");
                        failed++;
                        return 1;
                    }

                    AssertFalse(isHdr, "Live GDI: Primary display must be in SDR mode for hardware GDI ramps");
                    if (isHdr)
                    {
                        Console.WriteLine("[FAIL] Live GDI: Primary display is in HDR mode. Aborting hardware write for safety.");
                        failed++;
                        return 1;
                    }

                    liveHdc = liveBackend.CreateDisplayDC(primaryDev);
                    AssertTrue(liveHdc != IntPtr.Zero, "Live GDI: Successfully created device context for " + primaryDev);
                    if (liveHdc == IntPtr.Zero)
                    {
                        Console.WriteLine("[FAIL] Live GDI: CreateDisplayDC returned null. Aborting hardware test.");
                        failed++;
                        return 1;
                    }

                    liveBaselineCaptured = liveBackend.GetDeviceGammaRamp(liveHdc, ref liveInitialBaseline);
                    AssertTrue(liveBaselineCaptured, "Live GDI: Initial baseline ramp captured from hardware");
                    if (!liveBaselineCaptured)
                    {
                        Console.WriteLine("[FAIL] Live GDI: Cannot capture initial hardware baseline. Aborting hardware write.");
                        failed++;
                        return 1;
                    }

                    // ONLY reached if all safety preconditions (SDR mode, valid DC, valid baseline) are 100% verified!
                    // Step 1: Direct Boost Ramp Write
                    var liveBoostRamp = LutMath.BuildRamp(1.25, 55, 55, 1);
                    bool writeBoostOk = liveBackend.SetDeviceGammaRamp(liveHdc, ref liveBoostRamp);
                    AssertTrue(writeBoostOk, "Live GDI: Direct hardware boost ramp applied successfully");

                    GammaEngine.RAMP readBackBoost = new GammaEngine.RAMP();
                    bool readBoostOk = liveBackend.GetDeviceGammaRamp(liveHdc, ref readBackBoost);
                    AssertTrue(readBoostOk, "Live GDI: Readback of boosted ramp succeeded");
                    int boostDelta = LutMath.GetMaxDelta(ref liveInitialBaseline, ref readBackBoost);
                    AssertTrue(boostDelta > 0, "Live GDI: Readback confirms hardware LUT changed from baseline");

                    // Step 2: Direct Reset to Baseline Ramp Write
                    bool restoreBaseOk = liveBackend.SetDeviceGammaRamp(liveHdc, ref liveInitialBaseline);
                    AssertTrue(restoreBaseOk, "Live GDI: Hardware reset to baseline succeeded");

                    GammaEngine.RAMP readBackRestored = new GammaEngine.RAMP();
                    bool readRestoreOk = liveBackend.GetDeviceGammaRamp(liveHdc, ref readBackRestored);
                    AssertTrue(readRestoreOk, "Live GDI: Readback of restored baseline succeeded");
                    int restoreDelta = LutMath.GetMaxDelta(ref liveInitialBaseline, ref readBackRestored);
                    AssertEqual(0, restoreDelta, "Live GDI: Readback confirms 100% bit-exact restoration to initial baseline");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[FAIL] Live GDI hardware test encountered unhandled exception: " + ex.Message);
                    failed++;
                }
                finally
                {
                    // CRITICAL SAFETY: Always guarantee attempt to restore baseline calibration and release DC
                    if (liveHdc != IntPtr.Zero)
                    {
                        if (liveBaselineCaptured)
                        {
                            bool finalRestoreOk = liveBackend.SetDeviceGammaRamp(liveHdc, ref liveInitialBaseline);
                            if (!finalRestoreOk)
                            {
                                Console.WriteLine("[FAIL] Live GDI: finally block failed to restore hardware baseline ramp!");
                                failed++;
                            }
                            else
                            {
                                GammaEngine.RAMP readBackFinal = new GammaEngine.RAMP();
                                if (liveBackend.GetDeviceGammaRamp(liveHdc, ref readBackFinal))
                                {
                                    int finalDelta = LutMath.GetMaxDelta(ref liveInitialBaseline, ref readBackFinal);
                                    if (finalDelta != 0)
                                    {
                                        Console.WriteLine("[FAIL] Live GDI: finally block verification failed, delta=" + finalDelta);
                                        failed++;
                                    }
                                    else
                                    {
                                        Console.WriteLine("[PASS] Live GDI: finally block verified bit-exact baseline restoration on exit");
                                        passed++;
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("[FAIL] Live GDI: finally block failed to read back baseline for verification");
                                    failed++;
                                }
                            }
                        }
                        try
                        {
                            liveBackend.DeleteDisplayDC(liveHdc);
                        }
                        catch (Exception dcEx)
                        {
                            Console.WriteLine("[FAIL] Live GDI: Failed to delete DC in finally: " + dcEx.Message);
                            failed++;
                        }
                        liveHdc = IntPtr.Zero;
                    }
                }
            }

            Console.WriteLine("\n=====================================================");
            Console.WriteLine("Test Results: Passed=" + passed + ", Failed=" + failed);
            Console.WriteLine("=====================================================");
            return failed == 0 ? 0 : 1;
        }
    }
}