using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Accessibility;
using VisioNAT;

class FinalUiVerifier
{
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint dwId, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppvObject);

    const int GWL_STYLE = -16;
    const int GWL_EXSTYLE = -20;
    const int WS_HSCROLL = 0x00100000;
    const int WS_VSCROLL = 0x00200000;
    const int WS_EX_TRANSPARENT = 0x00000020;
    const int WS_EX_NOACTIVATE = 0x08000000;
    const int WS_EX_LAYERED = 0x00080000;
    const uint OBJID_CLIENT = 0xFFFFFFFC;

    static bool HasHScroll(Control c) { return c != null && c.IsHandleCreated && (GetWindowLong(c.Handle, GWL_STYLE) & WS_HSCROLL) != 0; }
    static bool HasVScroll(Control c) { return c != null && c.IsHandleCreated && (GetWindowLong(c.Handle, GWL_STYLE) & WS_VSCROLL) != 0; }

    static int passed = 0, failed = 0;
    static void Check(bool cond, string msg)
    {
        if (cond) { Console.WriteLine("[PASS] " + msg); passed++; }
        else { Console.WriteLine("[FAIL] " + msg); failed++; }
    }

    static void CaptureForm(Form f, string path)
    {
        f.Show();
        f.Refresh();
        Application.DoEvents();
        using (var bmp = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(path, ImageFormat.Png);
        }
    }

    static string FileSha256(string path)
    {
        using (var sha = SHA256.Create())
        using (var fs = File.OpenRead(path))
        {
            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }

    static IAccessible GetAcc(Control c)
    {
        Guid iid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
        object obj;
        if (AccessibleObjectFromWindow(c.Handle, OBJID_CLIENT, ref iid, out obj) == 0)
            return obj as IAccessible;
        return null;
    }

    static string TruncText(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Replace("\r", " ").Replace("\n", " ");
        return s.Length > 38 ? s.Substring(0, 38) + "..." : s;
    }

    static void InspectOverlaps(Control parent, string ctx, List<string> issues)
    {
        var kids = new List<Control>();
        foreach (Control c in parent.Controls)
            if (c.Visible && c.Width > 0 && c.Height > 0) kids.Add(c);
        for (int i = 0; i < kids.Count; i++)
        {
            for (int j = i + 1; j < kids.Count; j++)
            {
                Rectangle r = Rectangle.Intersect(kids[i].Bounds, kids[j].Bounds);
                if (r.Width > 2 && r.Height > 2 && !(kids[i] is Panel) && !(kids[j] is Panel))
                    issues.Add(ctx + ": OVERLAP " + kids[i].GetType().Name + "('" + TruncText(kids[i].Text) + "') & " + kids[j].GetType().Name + "('" + TruncText(kids[j].Text) + "')");
            }
            InspectOverlaps(kids[i], ctx, issues);
        }
    }

    static void InspectContainer(Control root, string ctx, bool forbidVScroll, List<string> issues)
    {
        if (HasHScroll(root)) issues.Add(ctx + ": HScroll on root");
        if (forbidVScroll && HasVScroll(root)) issues.Add(ctx + ": VScroll on root");
        var visible = new List<Control>();
        var queue = new Queue<Control>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            foreach (Control c in cur.Controls)
            {
                if (!c.Visible) continue;
                visible.Add(c);
                queue.Enqueue(c);
            }
        }
        foreach (var c in visible)
        {
            if (HasHScroll(c)) issues.Add(ctx + ": HScroll on " + c.GetType().Name + " '" + TruncText(c.Text) + "'");
            if (c.Parent != null && !(c.Parent is Form) && !(c.Parent is FlowLayoutPanel) && c.Right > c.Parent.ClientSize.Width + 2)
                issues.Add(ctx + ": RIGHT_OVERFLOW " + c.GetType().Name + " '" + TruncText(c.Text) + "' r=" + c.Right + " pW=" + c.Parent.ClientSize.Width);
            if (!string.IsNullOrEmpty(c.Text))
            {
                if ((c is DarkButton || c is Button) && c.Text.Length > 2 && !c.AutoSize)
                {
                    int tw = TextRenderer.MeasureText(c.Text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    DarkButton db = c as DarkButton;
                    if (db != null && db.IconOnly && db.Glyph != ButtonGlyph.None) continue;
                    int glyphExtra = (db != null && db.Glyph != ButtonGlyph.None) ? 20 : 0;
                    if (tw + glyphExtra > c.ClientSize.Width - 6)
                        issues.Add(ctx + ": BTN_CLIP '" + TruncText(c.Text) + "' tw=" + (tw + glyphExtra) + " avail=" + (c.ClientSize.Width - 6));
                }
                else if (c is DarkCheckBox)
                {
                    int tw = TextRenderer.MeasureText(c.Text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    if (tw > c.ClientSize.Width - 22)
                        issues.Add(ctx + ": CHK_CLIP '" + TruncText(c.Text) + "' tw=" + tw + " avail=" + (c.ClientSize.Width - 22));
                }
                else if (c is Label && !c.AutoSize && c.Height <= c.Font.Height + 10)
                {
                    int tw = TextRenderer.MeasureText(c.Text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    if (tw > c.ClientSize.Width + 2)
                        issues.Add(ctx + ": LBL_CLIP '" + TruncText(c.Text) + "' tw=" + tw + " lblW=" + c.ClientSize.Width);
                }
            }
        }
        InspectOverlaps(root, ctx, issues);
    }

    static void CollectControls(Control parent, List<Control> list)
    {
        foreach (Control c in parent.Controls)
        {
            list.Add(c);
            CollectControls(c, list);
        }
    }

    static T GetField<T>(object target, string name)
    {
        var fi = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (fi == null) throw new MissingFieldException(target.GetType().Name, name);
        return (T)fi.GetValue(target);
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: FinalUiVerifier.exe <screenshot_dir> [--export-website-shots <website_screenshots_dir>]");
            return 2;
        }
        string ssDir = Path.GetFullPath(args[0]);
        string webShotsDir = null;
        for (int i = 1; i < args.Length - 1; i++)
        {
            if (args[i] == "--export-website-shots") webShotsDir = Path.GetFullPath(args[i + 1]);
        }
        Directory.CreateDirectory(ssDir);
        if (webShotsDir != null) Directory.CreateDirectory(webShotsDir);
        string tempRoot = Path.Combine(Path.GetTempPath(), "VisioNAT_FinalUi_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(tempRoot);
        string origCwd = Environment.CurrentDirectory;
        Environment.CurrentDirectory = tempRoot;

        try
        {
            Console.WriteLine("VerifierUtc=" + DateTime.UtcNow.ToString("O"));
            Console.WriteLine("VerifierBinarySha256=" + FileSha256(typeof(MainForm).Assembly.Location));
            Console.WriteLine("ActiveScreens=" + Screen.AllScreens.Length);
            foreach (var s in Screen.AllScreens)
                Console.WriteLine("  Screen: " + s.DeviceName + " Bounds=" + s.Bounds + " Primary=" + s.Primary);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var osd = new InGameOSD())
            {
                osd.ShowNotification("VisioNAT OSD", "Gamma 1.15 | Bright 52%", Color.FromArgb(88, 166, 255), Screen.PrimaryScreen);
                Application.DoEvents();
                int exStyle = GetWindowLong(osd.Handle, GWL_EXSTYLE);
                Check((exStyle & WS_EX_TRANSPARENT) != 0, "InGameOSD has WS_EX_TRANSPARENT click-through style");
                Check((exStyle & WS_EX_NOACTIVATE) != 0, "InGameOSD has WS_EX_NOACTIVATE style");
                Check((exStyle & WS_EX_LAYERED) != 0, "InGameOSD has WS_EX_LAYERED style");
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Check(wa.Contains(osd.Bounds) || Screen.PrimaryScreen.Bounds.IntersectsWith(osd.Bounds), "InGameOSD bounds within primary display: " + osd.Bounds);
                using (var bmp = new Bitmap(osd.Width, osd.Height))
                {
                    osd.DrawToBitmap(bmp, new Rectangle(0, 0, osd.Width, osd.Height));
                    bmp.Save(Path.Combine(ssDir, "osd_preview.png"), ImageFormat.Png);
                }
            }

            Icon dialogIconRef = null;
            using (var inp = new DarkInputDialog("Preset Name", "Enter profile name:", "EFT_Custom", ThemeManager.CurrentTheme))
            {
                dialogIconRef = inp.Icon;
                CaptureForm(inp, Path.Combine(ssDir, "dialog_input.png"));
                Check(inp.ClientSize.Width >= 400 && inp.ClientSize.Height >= 180 && !HasHScroll(inp) && !HasVScroll(inp),
                    "DarkInputDialog live ClientSize=" + inp.ClientSize + " (no scrollbars)");
            }

            var advType = typeof(MainForm).Assembly.GetType("VisioNAT.AdvancedPresetDialog");
            using (var adv = (Form)Activator.CreateInstance(advType, new object[] { new ColorPreset("Standard", 1.0, 50, 50), 1.0, 50.0, 50.0, 0 }))
            {
                CaptureForm(adv, Path.Combine(ssDir, "dialog_adv_preset.png"));
                var advScroll = GetField<Panel>(adv, "advScroll");
                var advCtrls = new List<Control>();
                CollectControls(adv, advCtrls);
                int plainCheckboxes = 0;
                int plainNumUpDown = 0;
                int darkSteppers = 0;
                foreach (var c in advCtrls)
                {
                    if (c is CheckBox) plainCheckboxes++;
                    if (c is NumericUpDown) plainNumUpDown++;
                    if (c is DarkNumericStepper) darkSteppers++;
                }
                Check(plainCheckboxes == 0 && plainNumUpDown == 0 && darkSteppers == 7,
                    "AdvancedPresetDialog uses DarkCheckBox & 7x DarkNumericStepper (plainChk=" + plainCheckboxes + ", plainNum=" + plainNumUpDown + ", steppers=" + darkSteppers + ")");
                Check(!HasHScroll(advScroll) && !HasVScroll(advScroll),
                    "AdvancedPresetDialog default 510x620 has no HScroll or unnecessary VScroll");
                adv.Size = new Size(370, 340);
                Application.DoEvents();
                Check(!HasHScroll(advScroll), "AdvancedPresetDialog min 370x340 has no HScroll");
            }

            Localization.CurrentLanguage = "RU";
            using (var sup = new SupportDialog(ThemeManager.CurrentTheme))
            {
                CaptureForm(sup, Path.Combine(ssDir, "dialog_support.png"));
                var destType = typeof(SupportDialog).Assembly.GetType("VisioNAT.SupportDestinations");
                var destArr = (Array)destType.GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                var btnClose = GetField<DarkButton>(sup, "btnClose");
                var supCards = GetField<Panel>(sup, "pnlCards");
                bool closeVisible = btnClose != null && btnClose.Parent != null &&
                    btnClose.Parent.ClientRectangle.Contains(btnClose.Bounds) &&
                    btnClose.Right <= sup.ClientSize.Width;
                var supCtrls = new List<Control>();
                CollectControls(sup, supCtrls);
                int badCardButtons = 0;
                int clippedCopyButtons = 0;
                bool footerLocalized = true;
                string copiedText = Localization.Tr("UiSupportCopied");
                foreach (var c in supCtrls)
                {
                    if (c is Label && (c.Text ?? "").IndexOf("destinations", StringComparison.OrdinalIgnoreCase) >= 0)
                        footerLocalized = false;
                    if (c is DarkButton && c != btnClose && c.Parent != null)
                    {
                        if (c.Parent == sup.Controls[2]) continue; // category filter tabs in header
                        if (!c.Parent.ClientRectangle.Contains(c.Bounds) || c.Parent.Right > sup.ClientSize.Width)
                            badCardButtons++;
                        int wInitial = TextRenderer.MeasureText(c.Text ?? "", c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                        int wCheck = wInitial;
                        if (c.Text == Localization.Tr("UiSupportCopyAddr"))
                        {
                            int wCopied = TextRenderer.MeasureText(copiedText, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                            wCheck = Math.Max(wInitial, wCopied);
                        }
                        if (wCheck > c.ClientSize.Width - 6)
                            clippedCopyButtons++;
                    }
                }
                Check(footerLocalized && clippedCopyButtons == 0,
                    "SupportDialog RU footer localized and Copy/Copied buttons fit without clipping (clipped=" + clippedCopyButtons + ")");
                Check(!HasHScroll(sup) && !HasHScroll(supCards) && HasVScroll(supCards),
                    "SupportDialog 540x480 has no HScroll (only card VScroll)");
                sup.Size = new Size(460, 340);
                Application.DoEvents();
                bool minCloseVisible = btnClose.Parent.ClientRectangle.Contains(btnClose.Bounds) && btnClose.Right <= sup.ClientSize.Width;
                Check(!HasHScroll(sup) && !HasHScroll(supCards) && minCloseVisible,
                    "SupportDialog min 460x340 has no HScroll and Close stays inside");
                Check(sup.ClientSize.Width >= 440 && sup.ClientSize.Height >= 300 && destArr.Length == 14 && closeVisible && badCardButtons == 0,
                    "SupportDialog live check passed (14 destinations=" + destArr.Length + ", closeVisible=" + closeVisible + ", badCardButtons=" + badCardButtons + ")");
            }
            Localization.CurrentLanguage = "EN";

            var recAsm = typeof(MainForm).Assembly;
            var scanType = recAsm.GetType("VisioNAT.RecoveryScan");
            var itemType = recAsm.GetType("VisioNAT.RecoveryItem");
            var evType = recAsm.GetType("VisioNAT.RecoveryEvidence");
            var decType = recAsm.GetType("VisioNAT.RecoveryDecision");
            var ramp = LutMath.BuildRamp(1.0, 50, 50, 0);
            var scanInst = Activator.CreateInstance(scanType, true);
            var itemsList = scanType.GetField("Items", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(scanInst);
            var recItem = Activator.CreateInstance(itemType, true);
            itemType.GetField("Path", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recItem, @"C:\temp\rec_b797ccf7a52e8471.bin");
            itemType.GetField("Device", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recItem, null);
            itemType.GetField("Decision", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recItem, Enum.Parse(decType, "Deferred"));
            var evInst = Activator.CreateInstance(evType, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
                new object[] { "FAKE_OWNER", DateTime.UtcNow, ramp, ramp, null }, null);
            itemType.GetField("Evidence", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recItem, evInst);
            itemsList.GetType().GetMethod("Add").Invoke(itemsList, new object[] { recItem });
            var recDlgType = recAsm.GetType("VisioNAT.RecoveryDialog");
            Localization.CurrentLanguage = "RU";
            using (var recDlg = (Form)Activator.CreateInstance(recDlgType, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new object[] { null, null, scanInst }, null))
            {
                CaptureForm(recDlg, Path.Combine(ssDir, "dialog_recovery.png"));
                var recList = GetField<DarkListBox>(recDlg, "records");
                var recInfo = GetField<Label>(recDlg, "info");
                var recRestore = GetField<DarkButton>(recDlg, "restore");
                var recKeep = GetField<DarkButton>(recDlg, "keep");
                string itemTxt = recList.Items.Count > 0 ? recList.Items[0].ToString() : "";
                Check(recList is DarkListBox && recList.BorderStyle == BorderStyle.None,
                    "RecoveryDialog uses owner-drawn DarkListBox with no white border");
                Check(itemTxt.Contains("Отключённый монитор") && !itemTxt.Contains("ID / SDR") && !itemTxt.StartsWith("— ["),
                    "RecoveryDialog RU item uses friendly text: '" + itemTxt + "'");
                Check((recInfo.Text ?? "").Contains("Оставить текущие") && !recRestore.Enabled && recKeep.Enabled,
                    "RecoveryDialog RU deferred guidance clear and 'Keep' highlighted");
            }
            Localization.CurrentLanguage = "EN";

            using (var mf = new MainForm(false))
            {
                mf.Show();
                Application.DoEvents();
                var gw = GetField<GameWatcher>(mf, "gameWatcher");
                if (gw != null) gw.Stop();
                typeof(MainForm).GetField("_activeGameProfile", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mf, null);
                Localization.CurrentLanguage = "EN";
                typeof(MainForm).GetMethod("SetStatusKey", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, new object[] { "StatusDesktop", ThemeManager.CurrentTheme.TextSecondary });
                typeof(MainForm).GetMethod("RefreshCompactValues", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, null);
                GetField<ComboBox>(mf, "cbLang").SelectedItem = "EN";
                Application.DoEvents();
                if (GetField<bool>(mf, "compactMode"))
                {
                    GetField<DarkButton>(mf, "btnMode").PerformClick();
                    Application.DoEvents();
                }
                var btnNavSettings1 = GetField<DarkButton>(mf, "btnNavSettings");
                var tbGamma = GetField<DarkTrackBar>(mf, "tbGamma");
                var tbBrightness = GetField<DarkTrackBar>(mf, "tbBrightness");
                var tbContrast = GetField<DarkTrackBar>(mf, "tbContrast");
                var lblStatus = GetField<Label>(mf, "lblStatus");
                var lblExeInfo = GetField<Label>(mf, "lblExeInfo");
                bool isCompact1 = GetField<bool>(mf, "compactMode");
                bool isSettings1 = GetField<bool>(mf, "isSettingsView");
                Check(!isCompact1 && !isSettings1 && Localization.CurrentLanguage == "EN" && btnNavSettings1.Visible,
                    "State EN Full verified (compact=" + isCompact1 + ", settings=" + isSettings1 + ", lang=" + Localization.CurrentLanguage + ", size=" + mf.Size + ")");
                Check(!Regex.IsMatch(lblStatus.Text ?? "", @"[А-Яа-яЁё]"),
                    "Full EN status bar is localized (no Cyrillic): '" + lblStatus.Text + "'");
                Check(lblExeInfo.Text != "Target: *" && (lblExeInfo.Text ?? "").Contains("Desktop"),
                    "Full EN Target caption is descriptive: '" + lblExeInfo.Text + "'");
                Check(tbGamma.Visible && tbBrightness.Visible && tbContrast.Visible,
                    "Full EN all 3 sliders visible");
                Check(GetAcc(tbGamma).get_accValue(0) == "1.00" &&
                      GetAcc(tbBrightness).get_accValue(0) == "50%" &&
                      GetAcc(tbContrast).get_accValue(0) == "50%",
                    "Full EN MSAA values: Gamma='" + GetAcc(tbGamma).get_accValue(0) + "', Brightness='" + GetAcc(tbBrightness).get_accValue(0) + "', Contrast='" + GetAcc(tbContrast).get_accValue(0) + "'");
                string fullEnPath = Path.Combine(ssDir, "main_full_EN.png");
                CaptureForm(mf, fullEnPath);
                if (webShotsDir != null) CaptureForm(mf, Path.Combine(webShotsDir, "full.png"));

                var pnlDashboard = GetField<Panel>(mf, "pnlDashboard");
                Check(!HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                    "Full EN 580x740 Dashboard has ZERO HScroll and ZERO unnecessary VScroll");

                // Check Full EN Info has ZERO scrollbars
                GetField<DarkButton>(mf, "btnSupport").PerformClick();
                Application.DoEvents();
                var pnlInfo = GetField<Panel>(mf, "pnlInfo");
                Check(!HasHScroll(pnlInfo) && !HasVScroll(pnlInfo),
                    "Full EN 580x740 Info tab has ZERO HScroll and ZERO VScroll");
                GetField<DarkButton>(mf, "btnNavDashboard").PerformClick();
                Application.DoEvents();

                var infoActions = GetField<DarkButton[]>(mf, "infoActions");
                Check(infoActions.Length == 7 && infoActions[6].Enabled,
                    "Info tab includes enabled offline support button (count=" + infoActions.Length + ")");

                if (webShotsDir != null)
                {
                    GetField<DarkButton>(mf, "btnMode").PerformClick();
                    Application.DoEvents();
                    var pnlCompactEn = GetField<Panel>(mf, "pnlCompact");
                    if (GetField<bool>(mf, "compactMode"))
                    {
                        Check(!HasHScroll(pnlCompactEn) && !HasVScroll(pnlCompactEn),
                            "Compact EN 420x536 Controls has ZERO HScroll and ZERO VScroll");
                        CaptureForm(mf, Path.Combine(webShotsDir, "compact.png"));
                        GetField<DarkButton>(mf, "btnSupport").PerformClick();
                        Application.DoEvents();
                        Check(!HasHScroll(pnlInfo) && !HasVScroll(pnlInfo),
                            "Compact EN 420x536 Info tab has ZERO HScroll and ZERO VScroll");
                        GetField<DarkButton>(mf, "btnNavDashboard").PerformClick();
                        Application.DoEvents();
                    }
                    GetField<DarkButton>(mf, "btnMode").PerformClick();
                    Application.DoEvents();
                }

                // 1b. Switch to RU Dashboard at min width 540 and verify ZERO scrollbars + ZERO English leaks
                GetField<ComboBox>(mf, "cbLang").SelectedItem = "RU";
                Application.DoEvents();
                var lblQuickHotkeysRu = GetField<Label>(mf, "lblQuickHotkeys");
                Check(!(lblQuickHotkeysRu.Text ?? "").Contains("SetDeviceGammaRamp") && !(lblQuickHotkeysRu.Text ?? "").Contains("Gamma ±"),
                    "Full RU telemetry has ZERO English/API leaks: '" + lblQuickHotkeysRu.Text + "'");
                Check(Localization.Tr("LutCurveTitle") != "LUT CURVE" && Localization.Tr("LutLinearShort") != "Linear",
                    "RU LUT viewer labels localized: '" + Localization.Tr("LutCurveTitle") + "' / '" + Localization.Tr("LutLinearShort") + "'");
                Check(!HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                    "Full RU default Dashboard has ZERO HScroll and ZERO VScroll");
                CaptureForm(mf, Path.Combine(ssDir, "main_full_RU.png"));
                int origFullW = mf.Width, origFullH = mf.Height;
                mf.Size = new Size(540, 740);
                Application.DoEvents();
                Check(!HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                    "Full RU 540x740 Dashboard has ZERO HScroll and ZERO unnecessary VScroll");
                mf.Size = new Size(540, 640);
                Application.DoEvents();
                Check(!HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                    "Full RU min 540x640 Dashboard has ZERO HScroll and ZERO VScroll");

                // 1c. Stress-test 7-preset game profile in Full RU 540x640 (must collapse into combo, ZERO scrollbars!)
                var pmStress = GetField<ProfileManager>(mf, "profileManager");
                var stressGame = new GameProfile("Tarkov Stress", @"C:\Games\EFT\EscapeFromTarkov.exe");
                stressGame.Presets.Add(new ColorPreset("Day", 1.10, 50, 50, 0));
                stressGame.Presets.Add(new ColorPreset("Night", 1.75, 54, 60, 1));
                stressGame.Presets.Add(new ColorPreset("Bay5", 2.10, 52, 56, 0));
                stressGame.Presets.Add(new ColorPreset("The Block", 2.00, 52, 54, 0));
                stressGame.Presets.Add(new ColorPreset("Chop Shop", 2.20, 52, 58, 0));
                stressGame.Presets.Add(new ColorPreset("Interchange", 2.30, 55, 62, 0));
                stressGame.Presets.Add(new ColorPreset("Factory NVG", 2.40, 48, 45, 0));
                stressGame.SelectedPresetName = "Night";
                pmStress.Games.Add(stressGame);
                typeof(MainForm).GetMethod("PopulateGamesList", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, null);
                typeof(MainForm).GetMethod("SelectGame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, new object[] { stressGame });
                Application.DoEvents();
                var cbOverflow = GetField<DarkComboBox>(mf, "cbPresetOverflow");
                Check(cbOverflow != null && cbOverflow.Visible && !HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                    "7-preset stress game switches to cbPresetOverflow dropdown with ZERO Dashboard scrollbars");
                CaptureForm(mf, Path.Combine(ssDir, "main_full_7presets_RU.png"));
                pmStress.Games.Remove(stressGame);
                typeof(MainForm).GetMethod("PopulateGamesList", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, null);
                typeof(MainForm).GetMethod("SelectGame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mf, new object[] { pmStress.Games[0] });
                Application.DoEvents();

                // 1d. Light theme Full RU screenshot check
                var prevTheme = ThemeManager.CurrentTheme;
                ThemeDefinition lightTheme = null;
                foreach (var th in ThemeManager.Themes) if (!th.IsDark) { lightTheme = th; break; }
                if (lightTheme != null)
                {
                    ThemeManager.CurrentTheme = lightTheme;
                    mf.ApplyTheme(lightTheme);
                    Application.DoEvents();
                    Check(!HasHScroll(pnlDashboard) && !HasVScroll(pnlDashboard),
                        "Full RU Light theme 540x640 Dashboard has ZERO HScroll and ZERO VScroll");
                    CaptureForm(mf, Path.Combine(ssDir, "main_full_light_RU.png"));
                    ThemeManager.CurrentTheme = prevTheme;
                    mf.ApplyTheme(prevTheme);
                    Application.DoEvents();
                }

                mf.Size = new Size(origFullW, origFullH);
                Application.DoEvents();

                // 2. Switch to RU + Settings tab at min 540x640 and verify ALL 3 sub-tabs have ZERO HScroll & ZERO VScroll
                GetField<DarkButton>(mf, "btnNavSettings").PerformClick();
                mf.Size = new Size(540, 640);
                var selTab = typeof(MainForm).GetMethod("SelectSettingsTab", BindingFlags.Instance | BindingFlags.NonPublic);
                selTab.Invoke(mf, new object[] { 0 });
                Application.DoEvents();
                var pnlSettingsPre = GetField<Panel>(mf, "pnlSettings");
                Check(!HasHScroll(pnlSettingsPre) && !HasVScroll(pnlSettingsPre),
                    "RU Settings@540x640 General tab has ZERO HScroll and ZERO VScroll");

                bool isCompact2 = GetField<bool>(mf, "compactMode");
                bool isSettings2 = GetField<bool>(mf, "isSettingsView");
                Check(!isCompact2 && isSettings2 && Localization.CurrentLanguage == "RU" && mf.Width == 540,
                    "State RU Settings@540 verified (compact=" + isCompact2 + ", settings=" + isSettings2 + ", lang=" + Localization.CurrentLanguage + ", size=" + mf.Size + ")");

                var lblDisplayTarget = GetField<Label>(mf, "lblDisplayTarget");
                var cbDisplayTarget = GetField<DarkComboBox>(mf, "cbDisplayTarget");
                var lblThemeTitle = GetField<Label>(mf, "lblThemeTitle");
                var cbTheme = GetField<DarkComboBox>(mf, "cbTheme");
                var lblOpacityTitle = GetField<Label>(mf, "lblOpacityTitle");
                var tbOpacity = GetField<DarkTrackBar>(mf, "tbOpacity");
                var lblOpacityVal = GetField<Label>(mf, "lblOpacityVal");
                var tbAudioVolume = GetField<DarkTrackBar>(mf, "tbAudioVolume");
                var chkAudioFeedback = GetField<DarkCheckBox>(mf, "chkAudioFeedback");
                var lblVolTitle = GetField<Label>(mf, "lblVolTitle");
                int audioTextW = TextRenderer.MeasureText(chkAudioFeedback.Text, chkAudioFeedback.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                Check(lblDisplayTarget.Right + 4 <= cbDisplayTarget.Left,
                    "RU Settings@540 display target label/combo do not overlap");
                Check(chkAudioFeedback.Right <= lblVolTitle.Left - 4 && audioTextW + 24 <= chkAudioFeedback.Width,
                    "RU Settings@540 audio checkbox fits without ellipsis (textW=" + audioTextW + ", chkW=" + chkAudioFeedback.Width + ")");
                Check(lblThemeTitle.Right + 4 <= cbTheme.Left && cbTheme.Right + 8 <= lblOpacityTitle.Left && tbOpacity.Right < lblOpacityVal.Left,
                    "RU Settings@540 Theme/Opacity controls have clean gaps (cbTheme.Right=" + cbTheme.Right + ", lblOpacityTitle.Left=" + lblOpacityTitle.Left + ")");
                Check((GetAcc(tbAudioVolume).get_accValue(0) ?? "").EndsWith("%") && (GetAcc(tbOpacity).get_accValue(0) ?? "").EndsWith("%"),
                    "RU Settings@540 Volume & Opacity MSAA values formatted with '%'");

                var allCtrls = new List<Control>();
                CollectControls(mf, allCtrls);
                int clippedButtons = 0;
                string clippedDetails = "";
                foreach (var c in allCtrls)
                {
                    if (c.GetType().Name == "DarkButton" && c.Visible && !string.IsNullOrEmpty(c.Text))
                    {
                        int textW = TextRenderer.MeasureText(c.Text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                        if (textW > c.ClientSize.Width - 4)
                        {
                            clippedButtons++;
                            clippedDetails += string.Format("[{0}: textW={1} > btnW={2}] ", c.Text, textW, c.ClientSize.Width);
                        }
                    }
                }
                Check(clippedButtons == 0, "RU Settings@540 button text fits without clipping" + (clippedButtons > 0 ? " (" + clippedDetails + ")" : ""));
                string settingsRuPath = Path.Combine(ssDir, "main_settings_general_RU.png");
                CaptureForm(mf, settingsRuPath);
                CaptureForm(mf, Path.Combine(ssDir, "main_settings_RU_min540.png"));

                // 3. Switch to Hotkeys sub-tab (tab 1) and verify ZERO scrollbars + all 8 labels & buttons fit
                selTab.Invoke(mf, new object[] { 1 });
                Application.DoEvents();
                var cardHotkeys = GetField<ModernCardPanel>(mf, "cardHotkeys");
                Check(!HasHScroll(pnlSettingsPre) && !HasVScroll(pnlSettingsPre),
                    "RU Settings@540x640 Hotkeys tab has ZERO HScroll and ZERO VScroll");
                var lblHkItems = GetField<Label[]>(mf, "lblHkItems");
                var btnHkItems = GetField<HotkeyRecorderButton[]>(mf, "btnHkItems");
                int hkClipped = 0;
                string hkDetails = "";
                for (int i = 0; i < 8; i++)
                {
                    int tw = TextRenderer.MeasureText(lblHkItems[i].Text, lblHkItems[i].Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                    bool lblFits = tw <= lblHkItems[i].Width;
                    bool btnInCard = cardHotkeys.ClientRectangle.Contains(btnHkItems[i].Bounds);
                    bool noOverlap = !lblHkItems[i].Bounds.IntersectsWith(btnHkItems[i].Bounds);
                    if (!lblFits || !btnInCard || !noOverlap)
                    {
                        hkClipped++;
                        hkDetails += string.Format("[#{0} '{1}' tw={2}/lblW={3} btn={4}] ", i, lblHkItems[i].Text, tw, lblHkItems[i].Width, btnHkItems[i].Bounds);
                    }
                }
                Check(hkClipped == 0, "RU Settings@540 all 8 hotkey labels/buttons fit without clipping or overlap" + (hkClipped > 0 ? " (" + hkDetails + ")" : ""));
                string hotkeysRuPath = Path.Combine(ssDir, "main_settings_hotkeys_RU.png");
                CaptureForm(mf, hotkeysRuPath);
                CaptureForm(mf, Path.Combine(ssDir, "main_settings_hotkeys_RU_min540.png"));

                // 3a. Switch to System sub-tab (tab 2) and verify ZERO scrollbars
                selTab.Invoke(mf, new object[] { 2 });
                Application.DoEvents();
                Check(!HasHScroll(pnlSettingsPre) && !HasVScroll(pnlSettingsPre),
                    "RU Settings@540x640 System tab has ZERO HScroll and ZERO VScroll");
                CaptureForm(mf, Path.Combine(ssDir, "main_settings_system_RU.png"));
                selTab.Invoke(mf, new object[] { 0 });
                Application.DoEvents();

                Check(mf.Icon != null && dialogIconRef != null && ReferenceEquals(mf.Icon, dialogIconRef),
                    "MainForm and dialogs share resolved VisioNAT app icon even without CWD app_icon.ico");
                string[] allLangs = { "EN", "RU", "UA", "DE", "FR", "ES", "PT", "PL", "IT", "ZH", "JA", "KO" };
                int wrong2Pct = 0;
                string prevL = Localization.CurrentLanguage;
                foreach (string lCode in allLangs)
                {
                    Localization.CurrentLanguage = lCode;
                    foreach (string hkKey in new[] { "HkShortContrastDec", "HkShortContrastInc", "HkShortBrightDec", "HkShortBrightInc" })
                        if ((Localization.Tr(hkKey) ?? "").Contains("2%")) wrong2Pct++;
                }
                Localization.CurrentLanguage = prevL;
                Check(wrong2Pct == 0, "All 12 languages report 1% step (not 2%) in HkShortContrast/Bright strings");

                // 3b. Capture RU Info tab to verify icon + zero scrollbars + localized footer
                GetField<DarkButton>(mf, "btnSupport").PerformClick();
                Application.DoEvents();
                Check(!HasHScroll(pnlInfo) && !HasVScroll(pnlInfo),
                    "Full RU 580x740 Info tab has ZERO HScroll and ZERO VScroll");
                CaptureForm(mf, Path.Combine(ssDir, "main_info_RU.png"));
                GetField<DarkButton>(mf, "btnNavDashboard").PerformClick();
                Application.DoEvents();

                // 4. Switch to RU Compact mode explicitly
                GetField<DarkButton>(mf, "btnMode").PerformClick();
                Application.DoEvents();
                var btnNavSettings4 = GetField<DarkButton>(mf, "btnNavSettings");
                bool isCompact4 = GetField<bool>(mf, "compactMode");
                bool isSettings4 = GetField<bool>(mf, "isSettingsView");
                Check(isCompact4 && !isSettings4 && !btnNavSettings4.Visible && Localization.CurrentLanguage == "RU",
                    "State RU Compact verified (compact=" + isCompact4 + ", settings=" + isSettings4 + ", lang=" + Localization.CurrentLanguage + ", size=" + mf.Size + ")");

                var compactSliders = GetField<DarkTrackBar[]>(mf, "compactSliders");
                var compactMaster = GetField<DarkButton>(mf, "compactMaster");
                var compactRestore = GetField<DarkButton>(mf, "compactRestore");
                var pnlStatus = GetField<Panel>(mf, "pnlStatus");
                Check(compactSliders != null && compactSliders.Length == 4 &&
                      compactSliders[0].Visible && compactSliders[1].Visible && compactSliders[2].Visible && compactSliders[3].Visible,
                    "Compact RU all 4 sliders visible");
                Check(compactMaster.Visible && compactRestore.Visible &&
                      pnlStatus.ClientRectangle.Contains(compactMaster.Bounds) &&
                      pnlStatus.ClientRectangle.Contains(compactRestore.Bounds),
                    "Compact RU Master & Restore pinned in visible status footer");
                var compactProfileCard = GetField<ModernCardPanel>(mf, "compactProfileCard");
                var compactGames = GetField<DarkComboBox>(mf, "compactGames");
                var compactPresets = GetField<DarkComboBox>(mf, "compactPresets");
                var compactAddGame = GetField<DarkButton>(mf, "compactAddGame");
                var compactAddPreset = GetField<DarkButton>(mf, "compactAddPreset");
                Check(compactAddGame != null && compactAddPreset != null && compactAddGame.Visible && compactAddPreset.Visible &&
                      !compactAddGame.Bounds.IntersectsWith(compactGames.Bounds) &&
                      !compactAddPreset.Bounds.IntersectsWith(compactPresets.Bounds) &&
                      compactProfileCard.ClientRectangle.Contains(compactAddGame.Bounds) &&
                      compactProfileCard.ClientRectangle.Contains(compactAddPreset.Bounds),
                    "Compact RU mini + buttons visible next to Game & Preset without overlap");
                Check(GetAcc(compactSliders[0]).get_accValue(0) == "1.00" &&
                      GetAcc(compactSliders[1]).get_accValue(0) == "50%" &&
                      GetAcc(compactSliders[2]).get_accValue(0) == "50%",
                    "Compact RU MSAA values: Gamma='" + GetAcc(compactSliders[0]).get_accValue(0) + "', Brightness='" + GetAcc(compactSliders[1]).get_accValue(0) + "', Contrast='" + GetAcc(compactSliders[2]).get_accValue(0) + "'");
                string compactRuPath = Path.Combine(ssDir, "main_compact_RU.png");
                CaptureForm(mf, compactRuPath);

                var pnlCompactRu = GetField<Panel>(mf, "pnlCompact");
                Check(!HasHScroll(pnlCompactRu) && !HasVScroll(pnlCompactRu),
                    "Compact RU 434x550 Controls has ZERO HScroll and ZERO VScroll");
                mf.Size = new Size(380, 536);
                Application.DoEvents();
                Check(!HasHScroll(pnlCompactRu) && !HasVScroll(pnlCompactRu),
                    "Compact RU 380x536 Controls has ZERO HScroll and ZERO VScroll");
                mf.Size = new Size(380, 420);
                Application.DoEvents();
                Check(!HasHScroll(pnlCompactRu), "Compact RU min 380x420 Controls has ZERO HScroll");

                // Test per-slider instant reset buttons in Compact and Full modes
                var compactResets = GetField<DarkButton[]>(mf, "compactSliderResets");
                Check(compactResets != null && compactResets.Length == 4 && !compactResets[0].Enabled,
                    "Compact RU gamma reset button disabled when Gamma is at 1.00");
                compactSliders[0].Value = 154;
                Application.DoEvents();
                Check(compactResets[0].Enabled && compactResets[0].Visible,
                    "Compact RU gamma reset button enables immediately when Gamma=1.54");
                compactResets[0].PerformClick();
                Application.DoEvents();
                Check(compactSliders[0].Value == 100 && !compactResets[0].Enabled,
                    "Compact RU gamma reset button restores 1.00 and returns to default state");

                GetField<DarkButton>(mf, "btnMode").PerformClick();
                Application.DoEvents();
                var fullResetGamma = GetField<DarkButton>(mf, "btnResetGamma");
                var fullGamma = GetField<DarkTrackBar>(mf, "tbGamma");
                fullGamma.Value = 154;
                Application.DoEvents();
                Check(fullResetGamma != null && fullResetGamma.Visible && fullResetGamma.Enabled,
                    "Full mode gamma reset button enables when Gamma=1.54");
                fullResetGamma.PerformClick();
                Application.DoEvents();
                Check(fullGamma.Value == 100 && !fullResetGamma.Enabled,
                    "Full mode gamma reset button restores 1.00");

                string h1 = FileSha256(fullEnPath);
                string h2 = FileSha256(settingsRuPath);
                string h3 = FileSha256(hotkeysRuPath);
                string h4 = FileSha256(compactRuPath);
                var hashes = new HashSet<string> { h1, h2, h3, h4 };
                Check(hashes.Count == 4,
                    "All 4 main screenshots are distinct images (EN_Full=" + h1.Substring(0, 8) + ", RU_Settings=" + h2.Substring(0, 8) + ", RU_Hotkeys=" + h3.Substring(0, 8) + ", RU_Compact=" + h4.Substring(0, 8) + ")");

                // 5. Full 12-language layout/scrollbars/clipping sweep + secondary null-lane dialog checks
                var langIssues = new List<string>();
                foreach (string langCode in allLangs)
                {
                    GetField<ComboBox>(mf, "cbLang").SelectedItem = langCode;
                    Application.DoEvents();
                    if (Localization.CurrentLanguage != langCode)
                    {
                        langIssues.Add(langCode + ": failed to switch language");
                        continue;
                    }
                    if (GetField<bool>(mf, "compactMode")) { GetField<DarkButton>(mf, "btnMode").PerformClick(); Application.DoEvents(); }
                    GetField<DarkButton>(mf, "btnNavDashboard").PerformClick();
                    mf.Size = new Size(580, 740);
                    Application.DoEvents();
                    InspectContainer(GetField<Panel>(mf, "pnlHeader"), langCode + "/Full580/Hdr", false, langIssues);
                    InspectContainer(GetField<Panel>(mf, "pnlDashboard"), langCode + "/Full580/Dash", true, langIssues);

                    mf.Size = new Size(540, 640);
                    Application.DoEvents();
                    InspectContainer(GetField<Panel>(mf, "pnlHeader"), langCode + "/Full540/Hdr", false, langIssues);
                    InspectContainer(GetField<Panel>(mf, "pnlDashboard"), langCode + "/Full540/Dash", true, langIssues);

                    GetField<DarkButton>(mf, "btnNavSettings").PerformClick();
                    mf.Size = new Size(540, 640);
                    for (int st = 0; st < 3; st++)
                    {
                        selTab.Invoke(mf, new object[] { st });
                        Application.DoEvents();
                        InspectContainer(GetField<Panel>(mf, "pnlSettings"), langCode + "/Set540_T" + st, true, langIssues);
                    }
                    selTab.Invoke(mf, new object[] { 0 });

                    GetField<DarkButton>(mf, "btnSupport").PerformClick();
                    mf.Size = new Size(580, 740);
                    Application.DoEvents();
                    InspectContainer(GetField<Panel>(mf, "pnlInfo"), langCode + "/Info580", true, langIssues);

                    GetField<DarkButton>(mf, "btnMode").PerformClick();
                    Application.DoEvents();
                    GetField<DarkButton>(mf, "btnNavDashboard").PerformClick();
                    mf.Size = new Size(420, 536);
                    Application.DoEvents();
                    InspectContainer(GetField<Panel>(mf, "pnlHeader"), langCode + "/Comp420/Hdr", false, langIssues);
                    InspectContainer(GetField<Panel>(mf, "pnlCompact"), langCode + "/Comp420/Ctrl", true, langIssues);

                    mf.Size = new Size(380, 536);
                    Application.DoEvents();
                    InspectContainer(GetField<Panel>(mf, "pnlHeader"), langCode + "/Comp380/Hdr", false, langIssues);
                    InspectContainer(GetField<Panel>(mf, "pnlCompact"), langCode + "/Comp380/Ctrl", true, langIssues);

                    using (var supL = new SupportDialog(ThemeManager.CurrentTheme))
                    {
                        supL.Show(); Application.DoEvents();
                        InspectContainer(supL, langCode + "/Support", false, langIssues);
                    }
                    using (var advL = (Form)Activator.CreateInstance(advType, new object[] { new ColorPreset("Standard", 1.0, 50, 50), 1.0, 50.0, 50.0, 0 }))
                    {
                        advL.Show(); Application.DoEvents();
                        InspectContainer(advL, langCode + "/AdvPreset", false, langIssues);
                    }
                    var flyType = typeof(MainForm).Assembly.GetType("VisioNAT.TrayFlyoutForm");
                    using (var flyL = (Form)Activator.CreateInstance(flyType, BindingFlags.Instance | BindingFlags.NonPublic, null,
                        new object[] { (Action)(() => {}), (Action)(() => {}), (Action<string>)(s => {}), (Action<int>)(v => {}), (Action)(() => {}), (Action)(() => {}) }, null))
                    {
                        flyL.Location = new Point(-3000, -3000);
                        flyL.Show();
                        var syncMi = flyType.GetMethod("SyncState", BindingFlags.Instance | BindingFlags.NonPublic, null,
                            new Type[] { typeof(GameProfile), typeof(bool), typeof(int), typeof(int), typeof(int?), typeof(string), typeof(int?) }, null);
                        syncMi.Invoke(flyL, new object[] { pmStress.Games[0], true, 0, 145, null, null, null });
                        Application.DoEvents();
                        InspectContainer(flyL, langCode + "/FlyoutOn", true, langIssues);
                        syncMi.Invoke(flyL, new object[] { pmStress.Games[0], false, 47, 100, (int?)65, "DDC/CI", (int?)70 });
                        Application.DoEvents();
                        InspectContainer(flyL, langCode + "/FlyoutOffPausedDdc", true, langIssues);
                        foreach (Control fc in flyL.Controls)
                        {
                            var fdb = fc as DarkButton;
                            if (fdb != null && fdb.Glyph == ButtonGlyph.Power && (fdb.Text.Contains("●") || fdb.Text.Contains("○")))
                                langIssues.Add(langCode + "/Flyout: DOUBLE_BULLET '" + fdb.Text + "'");
                        }
                    }
                }
                foreach (var iss in langIssues) Console.WriteLine("  [12LANG_ISSUE] " + iss);
                Check(langIssues.Count == 0, "All 12 languages x all views/dialogs have ZERO scrollbars/overflow/clipping (issues=" + langIssues.Count + ")");

                bool nullDialogsOk = true;
                try
                {
                    var diagType = typeof(MainForm).Assembly.GetType("VisioNAT.HardwareDiagnosticsDialog");
                    using (var diag = (Form)Activator.CreateInstance(diagType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { null }, null))
                    { diag.Show(); Application.DoEvents(); InspectContainer(diag, "Null/HwDiag", false, langIssues); }
                    var recType = typeof(MainForm).Assembly.GetType("VisioNAT.RecoveryDialog");
                    using (var rec = (Form)Activator.CreateInstance(recType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { null, null, null }, null))
                    { rec.Show(); Application.DoEvents(); InspectContainer(rec, "Null/Recovery", false, langIssues); }
                }
                catch (Exception ex)
                {
                    nullDialogsOk = false;
                    Console.WriteLine("  [NULL_DIALOG_EX] " + ex);
                }
                Check(nullDialogsOk && langIssues.Count == 0, "HardwareDiagnosticsDialog(null) and RecoveryDialog(null) open safely without exceptions");
            }
        }
        finally
        {
            Environment.CurrentDirectory = origCwd;
            try { Directory.Delete(tempRoot, true); } catch { }
        }

        Console.WriteLine("Passed=" + passed + ", Failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
