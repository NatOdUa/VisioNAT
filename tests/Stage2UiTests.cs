using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace VisioNAT.Tests
{
    internal static class Stage2UiTests
    {
        private static int passed, failed;
        private static void Check(bool condition, string label)
        { if (condition) { passed++; Console.WriteLine("[PASS] " + label); } else { failed++; Console.WriteLine("[FAIL] " + label); } }
        private static object Call(object instance, string method, params object[] args)
        { return instance.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(instance, args); }
        private static T Field<T>(object instance, string name)
        { return (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(instance); }

        private static void Preferences()
        {
            string dir=Path.Combine(Path.GetTempPath(),"visionat-stage2-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string file=Path.Combine(dir,"profiles.dev.ini.ui");
                Check(!UiPresentation.Read(file).Compact,"Missing preference keeps existing full UI default");
                var p=new UiPresentation { Compact=true, Width=438, Height=536 };
                Check(p.Save(file),"Compact preference atomic create");
                var r=UiPresentation.Read(file);
                Check(r.Compact && r.Width==438 && r.Height==536,"Compact preference round-trip");
                p.Compact=false; Check(p.Save(file) && !UiPresentation.Read(file).Compact,"Atomic replacement");
                File.WriteAllText(file,"VISIONAT-UI-1\ncompact\n99999\n0\n");
                Check(!UiPresentation.Read(file).Compact,"Invalid geometry falls back safely");
                File.WriteAllText(file,new string('x',129));
                Check(!UiPresentation.Read(file).Compact,"Oversize preference rejected");
                Check(!p.Save(Path.Combine(dir,"absent","ui")),"Write failure reported");
                var area=new Rectangle(-1920,0,1920,1040);
                var fit=UiPresentation.Fit(new Rectangle(8000,9000,2600,2000),area);
                Check(area.Contains(fit),"Off-screen oversized window fits negative-coordinate monitor");
            }
            finally { Directory.Delete(dir,true); }
        }

        private static void ThemesAndTranslations()
        {
            foreach (var t in ThemeManager.Themes)
            {
                foreach (var b in new[] { t.WindowBack,t.CardBack,t.StatusBack,t.HeaderBack,t.ControlBack })
                    Check(UiContrast.Ratio(t.TextMuted,b)>=4.5,t.Id+" muted contrast >=4.5");
                Check(UiContrast.Ratio(UiContrast.Readable(t.Accent,t.CardBack),t.CardBack)>=4.5,t.Id+" accent text contrast");
            }
            string initial=Localization.CurrentLanguage;
            string[] keys=("UiSimple UiFull UiControls UiSettings UiInfo UiInfoShort UiForeground UiRestore UiReset UiCopyDiagnostic UiCopyFailed " +
                "UiSupportVoluntary UiReview UiUnsaved UiPreferenceFailed UiWaiting").Split(' ');
            try
            {
                foreach (string lang in new[]{"EN","RU","UA","DE","FR","ES","PT","PL","IT","ZH","JA","KO"})
                {
                    Localization.CurrentLanguage=lang;
                    Check(keys.All(k=>Localization.Tr(k)!=k && Localization.Tr(k).Length>0),"Presentation strings "+lang);
                }
            }
            finally { Localization.CurrentLanguage=initial; }
        }

        private static void Shell()
        {
            var fake=new FakeDisplayBackend();
            GammaEngine.SetBackend(fake);
            using (var form=new MainForm(false,true))
            {
                // Export-matrix constructor disables hardware init, watcher, hotkeys,
                // network and preference writes. Do not Show() (it starts matrix export).
                var pm=form.GetProfileManagerForTesting();
                var original=form.GetEditorProfileForTesting();
                var preset=original.GetActivePreset();
                string selected=original.SelectedPresetName;
                int writes=fake.SetRampCount;
                byte[] before=File.Exists(Program.ConfigPath)?File.ReadAllBytes(Program.ConfigPath):null;
                var full=form.ClientSize;
                Call(form,"TogglePresentation");
                Check(Field<bool>(form,"compactMode"),"Simple view entered");
                if (Field<float>(form,"layoutScale") <= 1.01f && full.Width >= 540)
                    Check(form.ClientSize.Width<full.Width,"Simple view is narrower at 100% DPI");
                Check(object.ReferenceEquals(original,form.GetEditorProfileForTesting()) &&
                    object.ReferenceEquals(preset,form.GetEditorProfileForTesting().GetActivePreset()),"No parallel editor/preset state");
                var tracks=Field<DarkTrackBar[]>(form,"compactSliders");
                var gamma=Field<DarkTrackBar>(form,"tbGamma");
                int next=gamma.Value==gamma.Maximum?gamma.Value-1:gamma.Value+1;
                tracks[0].Value=next;
                Check(gamma.Value==next,"Compact slider updates canonical full control");
                gamma.Value=next==gamma.Minimum?next+1:next-1;
                Check(tracks[0].Value==gamma.Value,"Canonical slider updates compact control");
                int preview=gamma.Value;
                string prevLang=Localization.CurrentLanguage;
                Localization.CurrentLanguage="RU";
                Call(form,"UpdateLocalizedTexts");
                Check(Field<DarkTrackBar>(form,"tbGamma").Value==preview &&
                    Field<DarkTrackBar[]>(form,"compactSliders")[0].Value==preview,"Language rebuild preserves preview");
                var hdr=Field<DoubleBufferedPanel>(form,"pnlHeader");
                var closeBtn=Field<DarkButton>(form,"btnClose");
                var langBox=Field<DarkComboBox>(form,"cbLang");
                var modeBtn=Field<DarkButton>(form,"btnMode");
                Check(hdr.Width==form.ClientSize.Width && closeBtn.Right<=form.ClientSize.Width &&
                    langBox.Right<=form.ClientSize.Width && modeBtn.Right<=form.ClientSize.Width,
                    "Compact header and controls stay within window width after language rebuild");
                var minStatus=Field<DoubleBufferedPanel>(form,"pnlStatus");
                form.ClientSize=new Size(380,420);
                Call(form,"LayoutPresentationShell");
                var restore=Field<DarkButton>(form,"compactRestore");
                var master=Field<DarkButton>(form,"compactMaster");
                Check(restore.Parent==minStatus && master.Parent==minStatus &&
                    minStatus.ClientRectangle.Contains(restore.Bounds) && minStatus.ClientRectangle.Contains(master.Bounds) &&
                    minStatus.Bottom==form.ClientSize.Height,
                    "Master and Restore remain in fixed bottom strip at minimum size");
                Localization.CurrentLanguage=prevLang;
                Call(form,"UpdateLocalizedTexts");
                Call(form,"SwitchView",false);
                Call(form,"SetStatus","test restoration pending",Color.Orange);
                Call(form,"TogglePresentation");
                Check(!Field<bool>(form,"compactMode"),"Full view restored");
                hdr=Field<DoubleBufferedPanel>(form,"pnlHeader");
                closeBtn=Field<DarkButton>(form,"btnClose");
                langBox=Field<DarkComboBox>(form,"cbLang");
                modeBtn=Field<DarkButton>(form,"btnMode");
                Check(hdr.Width==form.ClientSize.Width && closeBtn.Right<=form.ClientSize.Width &&
                    langBox.Right<=form.ClientSize.Width && modeBtn.Right<=form.ClientSize.Width,
                    "Full header stays aligned after switching back from compact language rebuild");
                Check(form.GetStatusTextForTesting().Contains("test restoration pending"),"Mode switch preserves hardware warning");
                Check(form.GetEditorProfileForTesting().SelectedPresetName==selected,"Mode switch preserves selected preset");
                Check(fake.SetRampCount==writes,"Presentation/slider tests in offline mode never write hardware");
                byte[] after=File.Exists(Program.ConfigPath)?File.ReadAllBytes(Program.ConfigPath):null;
                Check((before==null && after==null)||(before!=null && after!=null && before.SequenceEqual(after)),
                    "View switch and slider preview never change configuration on disk");
                Check(pm.Games.Count>0,"Original profile collection retained");
                var buttons=Field<DarkButton[]>(form,"infoActions");
                if (!ProjectInfo.IsAllowedLink(ProjectInfo.Website))
                    Check(!buttons[0].Enabled && !buttons[1].Enabled && !buttons[2].Enabled &&
                        !buttons[3].Enabled && !buttons[4].Enabled && buttons[5].Enabled,
                        "Closed endpoints stay disabled; safe local diagnostic still usable");
                Application.RemoveMessageFilter(form);
                form.ExitApplication();
            }
        }

        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            try { Preferences(); ThemesAndTranslations(); Shell(); }
            catch(Exception ex) { failed++; Console.WriteLine("[FAIL] "+ex); }
            Console.WriteLine("Stage 2 UI: Passed="+passed+", Failed="+failed);
            return failed==0?0:1;
        }
    }
}
