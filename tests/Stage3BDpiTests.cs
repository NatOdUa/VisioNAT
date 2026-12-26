using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace VisioNAT.Tests
{
    internal static class Stage3BDpiTests
    {
        private static int passed, failed;
        private static void Check(bool value, string message)
        {
            if (value) { passed++; Console.WriteLine("[PASS] " + message); }
            else { failed++; Console.WriteLine("[FAIL] " + message); }
        }
        private static object Call(MainForm f, string name, params object[] args)
        { return typeof(MainForm).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f, args); }
        private static T Field<T>(MainForm f, string name)
        { return (T)typeof(MainForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f); }
        private static bool SameFile(string path, byte[] old)
        { return old == null ? !File.Exists(path) : File.Exists(path) && old.SequenceEqual(File.ReadAllBytes(path)); }
        private static byte[] Bytes(string path)
        { return File.Exists(path) ? File.ReadAllBytes(path) : null; }

        private static void MathAndPolicy()
        {
            Check(DpiGeometry.Pixels(380, 96)==380 && DpiGeometry.Pixels(380,120)==475 &&
                DpiGeometry.Pixels(380,144)==570 && DpiGeometry.Pixels(380,192)==760, "DPI conversion 100/125/150/200%");
            foreach (int dpi in new[] {96,120,144,192,240,288})
                Check(DpiGeometry.Logical(DpiGeometry.Pixels(420,dpi),dpi)==420, "No size inflation at " + dpi);
            Check(DpiGeometry.ClampDpi(0)==96 && DpiGeometry.ClampDpi(9999)==480, "Bounded input DPI");
            Check(!DpiGeometry.RequestPerMonitor(null) && !DpiGeometry.RequestPerMonitor(new[] {"-minimized"}), "Default never opts in to PMv2");
#if NATVISION_DEV
            Check(DpiGeometry.RequestPerMonitor(new[]{"--dpi-pmv2"}), "DEV opt-in");
#else
            Check(!DpiGeometry.RequestPerMonitor(new[]{"--dpi-pmv2"}), "PROD cannot opt in via CLI");
#endif
        }

        private static void AssertGameActions(MainForm form, int dpi)
        {
            var card = Field<ModernCardPanel>(form, "pnlGameCard");
            var actions = new[] { Field<DarkButton>(form, "btnScanGames"), Field<DarkButton>(form, "btnBrowseGame"),
                Field<DarkButton>(form, "btnAddCurrentGame"), Field<DarkButton>(form, "btnDeleteGame") };
            bool valid = actions.All(b=> card.ClientRectangle.Contains(b.Bounds));
            for (int a=0; a<actions.Length; a++)
                for (int b=a+1; b<actions.Length; b++)
                    valid &= !actions[a].Bounds.IntersectsWith(actions[b].Bounds);
            var caption = Field<Label>(form, "lblExeInfo");
            valid &= card.ClientRectangle.Contains(caption.Bounds) && actions.All(b=>!b.Bounds.IntersectsWith(caption.Bounds));
            Check(valid, "DE game actions wrap, no overlap with path at dpi="+dpi);
            Check(actions.Take(3).All(b=>b.Width>=TextRenderer.MeasureText(b.Text,b.Font).Width), "DE game captions fit at dpi="+dpi);
        }

        private static void SyntheticReflow()
        {
            var fake = new FakeDisplayBackend();
            GammaEngine.SetBackend(fake);
            using (var form = new MainForm(false, true))
            {
                // Offline export ctor: never Show(), invoke only geometry. Distinct test EXE directory.
                Localization.CurrentLanguage = "DE";
                Call(form,"UpdateLocalizedTexts");
                var profile = form.GetEditorProfileForTesting();
                var preset = profile.GetActivePreset();
                var gamma = Field<DarkTrackBar>(form,"tbGamma");
                int preview = gamma.Value==gamma.Maximum ? gamma.Value-1 : gamma.Value+1;
                gamma.Value = preview;
                int writes = fake.SetRampCount;
                byte[] ini = Bytes(Program.ConfigPath), ui = Bytes(Program.ConfigPath+".ui");
                Size logical = Field<Size>(form,"fullClientSize");
                foreach(int dpi in new[]{96,120,144,192,96})
                {
                    var area = Screen.FromControl(form).WorkingArea;
                    var desired = new Rectangle(area.Location,new Size(
                        Math.Min(DpiGeometry.Pixels(580,dpi),area.Width),
                        Math.Min(DpiGeometry.Pixels(680,dpi),area.Height)));
                    Call(form,"ReflowForDpi",dpi,desired);
                    Call(form,"SwitchView",false);
                    Check(Field<int>(form,"layoutDpi")==dpi,"Synthetic DPI state "+dpi);
                    Check(Field<Control>(form,"pnlHeader").Height==DpiGeometry.Pixels(80,dpi),"Header uses logical units "+dpi);
                    Check(Field<DarkTrackBar>(form,"tbGamma").Height==DpiGeometry.Pixels(24,dpi),"Full slider geometry "+dpi);
                    Check(Field<DarkTrackBar>(form,"tbGamma").LayoutDpi==dpi,"Slider paint/input scale matches "+dpi);
                    Check(Field<DarkComboBox>(form,"cbGames").ItemHeight==DpiGeometry.Pixels(22,dpi),"Dropdown item height "+dpi);
                    AssertGameActions(form,dpi);
                    Check(Field<DarkTrackBar>(form,"tbGamma").Value==preview &&
                        object.ReferenceEquals(profile,form.GetEditorProfileForTesting()) &&
                        object.ReferenceEquals(preset,profile.GetActivePreset()),"Preview and preset reference retained "+dpi);
                    Check(Field<Size>(form,"fullClientSize")==logical,"DPI event never rewrites preferred size "+dpi);
                }
                Call(form,"TogglePresentation");
                foreach(int dpi in new[]{120,144,96})
                {
                    Rectangle area=Screen.FromControl(form).WorkingArea;
                    Call(form,"ReflowForDpi",dpi,new Rectangle(area.Location,new Size(
                        Math.Min(DpiGeometry.Pixels(420,dpi),area.Width),
                        Math.Min(DpiGeometry.Pixels(536,dpi),area.Height))));
                    var footer=Field<Control>(form,"pnlStatus");
                    var restore=Field<DarkButton>(form,"compactRestore");
                    var master=Field<DarkButton>(form,"compactMaster");
                    Check(Field<bool>(form,"compactMode") && restore.Parent==footer && master.Parent==footer &&
                        footer.ClientRectangle.Contains(restore.Bounds) && footer.ClientRectangle.Contains(master.Bounds),
                        "Compact mode and safety actions retained "+dpi);
                }
                Check(fake.SetRampCount==writes,"All synthetic reflows produce zero hardware writes");
                Check(SameFile(Program.ConfigPath,ini) && SameFile(Program.ConfigPath+".ui",ui),"INI and UI sidecar unchanged");
                Application.RemoveMessageFilter(form);
                form.ExitApplication();
            }
        }

        private sealed class HandleProbeForm : MainForm
        {
            internal HandleProbeForm(Func<IntPtr,HotkeyManager> factory) : base(false,false,null,factory) { }
            internal void RecreateNow() { RecreateHandle(); }
        }

        private static void ActualMainFormHandle()
        {
            // Actual MainForm lifecycle, mock registrar, fake display backend, isolated fixture.
            // No RegisterHotKey call or native LUT write is performed.
            GammaEngine.SetBackend(new FakeDisplayBackend());
            var config = new ProfileManager(Program.ConfigPath);
            config.MasterEnabled = false;
            if (!config.Save()) throw new IOException("Could not prepare isolated test config");
            HotkeyManager manager = null;
            int registered=0, removed=0;
            using (var form = new HandleProbeForm(h =>
            {
                manager = new HotkeyManager(h, (hwnd,id,mod,key)=>{ registered++; return 0; },
                    (hwnd,id)=>{ removed++; });
                return manager;
            }))
            {
                Check(manager != null && manager.RegisteredCount==8, "Actual MainForm registers eight mocked hotkeys");
                for (int i=0;i<3;i++)
                {
                    int beforeRegister=registered, beforeRemove=removed;
                    form.RecreateNow();
                    Check(manager.RegisteredCount==8 && registered-beforeRegister==8 && removed-beforeRemove==8,
                        "Actual MainForm recreates HWND and unregisters/re-registers exactly once "+(i+1));
                }
                Application.RemoveMessageFilter(form);
                form.ExitApplication();
            }
        }

        [STAThread]
        private static int Main()
        {
            try
            {
                DpiGeometry.Configure(null);
                Application.EnableVisualStyles();
                MathAndPolicy();
                SyntheticReflow();
                ActualMainFormHandle();
            }
            catch(Exception ex) { failed++; Console.WriteLine("[FAIL] "+ex); }
            Console.WriteLine("Stage 3B DPI: Passed="+passed+", Failed="+failed);
            return failed==0?0:1;
        }
    }
}
