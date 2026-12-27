using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using System.Linq;

namespace VisioNAT.Tests
{
    internal static class StageFinalTests
    {
        private static int passed, failed;
        private static void Check(bool ok, string label)
        {
            if (ok) { passed++; Console.WriteLine("[PASS] " + label); }
            else { failed++; Console.WriteLine("[FAIL] " + label); }
        }
        static Control[] Children(Control owner)
        {
            return owner.Controls.Cast<Control>().SelectMany(c => new[] {c}.Concat(Children(c))).ToArray();
        }
        private static void Dialogs()
        {
            using (var input = new DarkInputDialog("Test", "Existing value", "fixture"))
            using (var support = new SupportDialog())
            using (var advanced = new AdvancedPresetDialog(new ColorPreset("fixture", 1, 50, 50),1,50,50,0))
            using (var recovery = new RecoveryDialog(null,null,null))
            using (var diagnostics = new HardwareDiagnosticsDialog(null))
            {
                foreach (var dialog in new DpiDialog[]{input,support,advanced,recovery,diagnostics})
                {
                    var refs = Children(dialog);
                    foreach (int dpi in new[]{96,120,144,192,96})
                    {
                        dialog.ApplyDialogDpi(dpi,null);
                        Check(dialog.DialogDpi == dpi && Screen.FromControl(dialog).WorkingArea.Contains(dialog.Bounds),
                            dialog.GetType().Name + " synthetic fit " + dpi);
                        Check(refs.SequenceEqual(Children(dialog)), dialog.GetType().Name + " retains controls " + dpi);
                    }
                }
                Check(input.InputText == "fixture", "input preserved");
                Check(input.AcceptButton != null && input.AcceptButton.DialogResult == DialogResult.OK &&
                    input.CancelButton != null && input.CancelButton.DialogResult == DialogResult.Cancel, "input Enter/Esc wiring");
            }
            foreach (int dpi in new[]{96,120,144,192,240})
                foreach (Rectangle area in new[]{new Rectangle(-1280,-300,1280,720),new Rectangle(0,0,300,240)})
                    Check(area.Contains(InGameOSD.NoticeBounds(area,dpi)), "OSD fits " + dpi + " " + area);
        }
        private static void Accessibility()
        {
            using (var form = new Form())
            using (var slider = new DarkTrackBar {AccessibleName="Gamma",Minimum=0,Maximum=250,Value=100})
            using (var check = new DarkCheckBox {Text="Fixture toggle"})
            using (var button = new DarkButton {Text="Fixture action",DialogResult=DialogResult.OK})
            {
                form.ShowInTaskbar = false;
                form.StartPosition=FormStartPosition.Manual; form.Location=new Point(-3000,-3000);
                form.Controls.Add(slider); form.Controls.Add(check); form.Controls.Add(button);
                form.Show(); Application.DoEvents();
                int clicks = 0; button.Click += delegate { clicks++; };
                AccessibleObject a = slider.AccessibilityObject, c = check.AccessibilityObject, b = button.AccessibilityObject;
                Check(a.Role==AccessibleRole.Slider && a.Name=="Gamma" && a.Value=="100","slider MSAA role/name/value");
                a.Value="150"; Check(slider.Value==150,"accessible value edit");
                slider.Enabled=false; a.Value="200"; Check(slider.Value==150,"disabled slider not modified");
                Check(c.Role==AccessibleRole.CheckButton && c.Name=="Fixture toggle","checkbox MSAA role/name");
                c.DoDefaultAction(); Check(check.Checked && (c.State & AccessibleStates.Checked)!=0,"accessible toggle and checked state");
                check.Enabled=false; c.DoDefaultAction(); Check(check.Checked,"disabled checkbox not toggled");
                button.Enabled=false; b.DoDefaultAction(); Check(clicks==0,"disabled button not invoked");
                button.Enabled=true; b.DoDefaultAction(); Check(clicks==1 && form.DialogResult==DialogResult.OK,"button accessibility and DialogResult");
                form.Close();
            }
        }
        private static void Network()
        {
            string[] allowed = {ProjectInfo.CandidateWebsite+"/",ProjectInfo.CandidateWebsite+"/ru/",ProjectInfo.CandidateWebsite+"/uk/support/",
                ProjectInfo.CandidateRepository,ProjectInfo.CandidateRepository+"/issues",
                ProjectInfo.CandidateRepository+"/releases",ProjectInfo.CandidateRepository+"/blob/main/docs/USER_GUIDE.ru.md",
                ProjectInfo.CandidateRepository+"/blob/main/SUPPORT.md",ProjectInfo.CandidateUpdateManifest};
            foreach(string url in allowed) Check(ProjectInfo.IsAllowedLink(url),"known route "+url);
            foreach(string url in new[]{"https://example.org/","https://github.com.evil/NatOdUa/VisioNAT","https://github.com@evil/NatOdUa/VisioNAT",
                "https://visionat.nat.od.ua.evil/","https://visionat.nat.od.ua/updates/../secret",
                ProjectInfo.CandidateRepository+"/blob/main/../SUPPORT.md",ProjectInfo.CandidateRepository+"/issues?next=evil",
                ProjectInfo.CandidateRepository+"/%69ssues",ProjectInfo.CandidateRepository+"/unexpected"})
                Check(!ProjectInfo.IsAllowedLink(url),"reject route "+url);
            using (var entered = new ManualResetEvent(false))
            using (var exited = new ManualResetEvent(false))
            {
                var session = new UpdateCheckSession(token => {entered.Set(); token.WaitHandle.WaitOne(2000);
                    if(token.IsCancellationRequested) exited.Set(); return new UpdateResult(UpdateKind.Newer,"2.9.9");});
                Check(session.TryStart(true,false) && entered.WaitOne(2000),"manual worker starts");
                session.Invalidate();
                Check(exited.WaitOne(2000),"opt-out cancels in-flight worker");
                Check(SpinWait.SpinUntil(()=>!session.Busy,2000) && session.Take()==null,"cancelled result discarded");
                session.Stop();
                Check(!session.TryStart(true,true),"stopped worker cannot restart");
            }
            Check(UpdateCheck.Fetch(new CancellationToken(true)).Kind == UpdateKind.Unavailable,"pre-cancelled fetch never requests network");
        }
        private static void Locales()
        {
            string[] polishKeys = {
                "AudioVolShort", "StatusRestoringCal", "StatusApplyingLut", "StatusActiveWinCancel",
                "StatusActiveWinPrompt", "StatusActiveWinExpired", "StatusScanningGames", "StatusPresetSaved",
                "StatusPresetCreated", "StatusPresetDeleted", "StatusBackupSaved", "StatusConfigImported",
                "StatusImportRestart", "StatusRestoringExit", "ErrInvalidPresetName", "ErrPresetExists",
                "ErrImportFailed", "ErrBackupFailed", "ErrHardwareStopped", "ErrFatalTitle", "ErrFatalBody",
                "OsdCalRestored", "OsdRestoreUnverified", "UiSupportOfflineBtn", "UiSupportCopyAddr",
                "UiSupportCopied", "UiSupportCryptoWarn"
            };
            foreach(string lang in new[]{"EN","RU","UA","DE","FR","ES","PT","PL","IT","ZH","JA","KO"})
            {
                Localization.CurrentLanguage=lang;
                Check(string.Format(Localization.Tr("ImportConfirmQuestion"),16).Contains("16"),"import count format "+lang);
                Check(Localization.Tr("ExitRestoreTimeout")!="ExitRestoreTimeout","exit warning "+lang);
                foreach (string pk in polishKeys)
                    Check(Localization.Tr(pk) != pk && !string.IsNullOrWhiteSpace(Localization.Tr(pk)), "polish key " + pk + " " + lang);
            }
            Localization.CurrentLanguage="EN";
            Check(SupportDestinations.All.Length == 14, "support destinations count == 14");
            Font f1 = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            int beforeCount = UiFontCache.CachedCount;
            Font f2 = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            Check(object.ReferenceEquals(f1, f2) && UiFontCache.CachedCount == beforeCount, "UiFontCache reuses identical font handle");
        }
        private static void SliderParserAndModes()
        {
            Check(DarkTrackBar.ParseGammaAccessibleValue("1", 30, 300) == 100, "gamma parse '1' == 100");
            Check(DarkTrackBar.ParseGammaAccessibleValue("1.00", 30, 300) == 100, "gamma parse '1.00' == 100");
            Check(DarkTrackBar.ParseGammaAccessibleValue("1.50", 30, 300) == 150, "gamma parse '1.50' == 150");
            Check(DarkTrackBar.ParseGammaAccessibleValue("1,50", 30, 300) == 150, "gamma parse '1,50' == 150");
            Check(DarkTrackBar.ParseGammaAccessibleValue("2", 30, 300) == 200, "gamma parse '2' == 200");
            Check(DarkTrackBar.ParseGammaAccessibleValue("NaN", 30, 300) == null, "gamma reject NaN");
            Check(DarkTrackBar.ParseGammaAccessibleValue("Infinity", 30, 300) == null, "gamma reject Infinity");
            Check(DarkTrackBar.ParseGammaAccessibleValue("-Infinity", 30, 300) == null, "gamma reject -Infinity");
            Check(DarkTrackBar.ParseGammaAccessibleValue("1e2", 30, 300) == null, "gamma reject scientific 1e2");
            Check(DarkTrackBar.ParseGammaAccessibleValue("1.2,3", 30, 300) == null, "gamma reject mixed separators");
            Check(DarkTrackBar.ParseGammaAccessibleValue("   ", 30, 300) == null, "gamma reject whitespace");
            Check(DarkTrackBar.ParseGammaAccessibleValue("-5", 30, 300) == null, "gamma reject out-of-range low");
            Check(DarkTrackBar.ParseGammaAccessibleValue("999", 30, 300) == null, "gamma reject out-of-range high");

            Check(DarkTrackBar.ParsePercentAccessibleValue("50%", 0, 100) == 50, "percent parse '50%' == 50");
            Check(DarkTrackBar.ParsePercentAccessibleValue("50", 0, 100) == 50, "percent parse '50' == 50");
            Check(DarkTrackBar.ParsePercentAccessibleValue("0%", 0, 100) == 0, "percent parse '0%' == 0");
            Check(DarkTrackBar.ParsePercentAccessibleValue("100%", 0, 100) == 100, "percent parse '100%' == 100");
            Check(DarkTrackBar.ParsePercentAccessibleValue("NaN", 0, 100) == null, "percent reject NaN");
            Check(DarkTrackBar.ParsePercentAccessibleValue("Infinity", 0, 100) == null, "percent reject Infinity");
            Check(DarkTrackBar.ParsePercentAccessibleValue("-Infinity", 0, 100) == null, "percent reject -Infinity");
            Check(DarkTrackBar.ParsePercentAccessibleValue("1e2%", 0, 100) == null, "percent reject scientific 1e2%");
            Check(DarkTrackBar.ParsePercentAccessibleValue("1.2,3%", 0, 100) == null, "percent reject mixed separators");
            Check(DarkTrackBar.ParsePercentAccessibleValue("   ", 0, 100) == null, "percent reject whitespace");
            Check(DarkTrackBar.ParsePercentAccessibleValue("105%", 0, 100) == null, "percent reject >100%");
            Check(DarkTrackBar.ParsePercentAccessibleValue("-1%", 0, 100) == null, "percent reject <0%");
            Check(DarkTrackBar.ParsePercentAccessibleValue("29%", 30, 100) == null, "opacity reject 29% (<30)");
            Check(DarkTrackBar.ParsePercentAccessibleValue("30%", 30, 100) == 30, "opacity accept 30%");
            Check(DarkTrackBar.ParsePercentAccessibleValue("100%", 30, 100) == 100, "opacity accept 100%");

            using (var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000) })
            {
                var fullGamma = new DarkTrackBar
                {
                    Minimum = 30, Maximum = 300, Value = 120, AccessibleName = "Gamma",
                    AccessibleValueFormatter = v => (v / 100.0).ToString("0.00", CultureInfo.InvariantCulture),
                    AccessibleValueParser = raw => DarkTrackBar.ParseGammaAccessibleValue(raw, 30, 300)
                };
                var compactGamma = new DarkTrackBar
                {
                    Minimum = 30, Maximum = 300, Value = 120, AccessibleName = "Gamma",
                    AccessibleValueFormatter = fullGamma.AccessibleValueFormatter,
                    AccessibleValueParser = fullGamma.AccessibleValueParser
                };
                var fullBright = new DarkTrackBar
                {
                    Minimum = 0, Maximum = 100, Value = 50, AccessibleName = "Brightness",
                    AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                    AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100)
                };
                var opacitySlider = new DarkTrackBar
                {
                    Minimum = 30, Maximum = 100, Value = 85, AccessibleName = "Window Opacity",
                    AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                    AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 30, 100)
                };
                compactGamma.ValueChanged += delegate { fullGamma.Value = compactGamma.Value; };
                form.Controls.AddRange(new Control[] { fullGamma, compactGamma, fullBright, opacitySlider });
                form.Show();
                AccessibleObject fg = fullGamma.AccessibilityObject, cg = compactGamma.AccessibilityObject, fb = fullBright.AccessibilityObject, op = opacitySlider.AccessibilityObject;
                Check(fg.Value == "1.20" && cg.Value == "1.20" && fb.Value == "50%" && op.Value == "85%", "initial formatted MSAA values");
                fg.Value = "1"; Check(fullGamma.Value == 100 && fg.Value == "1.00", "full gamma '1' -> 100 / '1.00'");
                cg.Value = "1.50"; Check(compactGamma.Value == 150 && fullGamma.Value == 150 && cg.Value == "1.50", "compact gamma '1.50' syncs full");
                fg.Value = "2"; Check(fullGamma.Value == 200 && fg.Value == "2.00", "full gamma '2' -> 200 / '2.00'");
                fg.Value = "NaN"; Check(fullGamma.Value == 200, "full gamma NaN leaves value unchanged");
                fg.Value = "Infinity"; Check(fullGamma.Value == 200, "full gamma Infinity leaves value unchanged");
                fg.Value = "1e2"; Check(fullGamma.Value == 200, "full gamma 1e2 leaves value unchanged");
                fullGamma.Enabled = false; fg.Value = "1.25"; Check(fullGamma.Value == 200, "disabled formatted gamma not modified");
                fb.Value = "75%"; Check(fullBright.Value == 75 && fb.Value == "75%", "percent '75%' -> 75");
                fb.Value = "40"; Check(fullBright.Value == 40 && fb.Value == "40%", "percent '40' -> 40%");
                fb.Value = "150%"; Check(fullBright.Value == 40, "percent '150%' leaves value unchanged");
                op.Value = "29%"; Check(opacitySlider.Value == 85 && op.Value == "85%", "opacity '29%' rejected (<30)");
                op.Value = "30%"; Check(opacitySlider.Value == 30 && op.Value == "30%", "opacity '30%' accepted");
                op.Value = "100%"; Check(opacitySlider.Value == 100 && op.Value == "100%", "opacity '100%' accepted");
                form.Close();
            }
        }
        [STAThread]
        public static int Main()
        {
            try { Application.EnableVisualStyles(); Locales(); Network(); Dialogs(); Accessibility(); SliderParserAndModes(); }
            catch (Exception ex) { failed++; Console.WriteLine("[FAIL] " + ex); }
            Console.WriteLine("Passed={0}, Failed={1}",passed,failed);
            return failed==0?0:1;
        }
    }
}
