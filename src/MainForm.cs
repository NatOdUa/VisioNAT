using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VisioNAT
{
    public partial class MainForm : Form, IMessageFilter
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSRegisterSessionNotification(IntPtr hWnd, int dwFlags);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSUnRegisterSessionNotification(IntPtr hWnd);

        private const int WM_POWERBROADCAST = 0x0218;
        private const int PBT_APMRESUMESUSPEND = 0x0007;
        private const int PBT_APMRESUMEAUTOMATIC = 0x0012;
        private const int WM_WTSSESSION_CHANGE = 0x02B1;
        private const int WTS_SESSION_UNLOCK = 0x8;
        private const int NOTIFY_FOR_THIS_SESSION = 0;

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        private ProfileManager profileManager;
        private GameWatcher gameWatcher;
        private HotkeyManager hotkeyManager;
        private bool instanceUiReady;
        private InGameOSD inGameOSD;

        // Navigation & Views
        private DoubleBufferedPanel pnlHeader;
        private DoubleBufferedPanel pnlDashboard;
        private DoubleBufferedPanel pnlSettings;
        private DoubleBufferedPanel pnlStatus;

        private Label lblTitle;
        private Panel headerLogo;
        private DarkButton btnNavDashboard;
        private DarkButton btnNavSettings;
        private DarkComboBox cbLang;
        private DarkButton btnSupport;
        private DarkButton btnMin;
        private DarkButton btnClose;

        // Dashboard View Controls
        private ModernCardPanel pnlGameCard;
        private Label lblGameLabel;
        private DarkComboBox cbGames;
        private DarkButton btnScanGames;
        private DarkButton btnBrowseGame;
        private DarkButton btnAddCurrentGame;
        private DarkButton btnDeleteGame;
        private Label lblExeInfo;

        private ModernCardPanel pnlPresetsCard;
        private Label lblPresetTitle;
        private DoubleBufferedFlowLayoutPanel pnlPresetPills;
        private DarkComboBox cbPresetOverflow;
        private DarkButton btnAddPreset, btnDeletePreset, btnAdvancedPreset;

        private ModernCardPanel pnlSlidersCard;
        private Label lblSlidersTitle;
        private DarkButton btnQuickCompare;
        private bool quickCompareActive;
        private Label lblGammaTitle;
        private Label lblGammaVal;
        private DarkTrackBar tbGamma;
        private DarkButton btnResetGamma;

        private Label lblBrightTitle;
        private Label lblBrightnessVal;
        private DarkTrackBar tbBrightness;
        private DarkButton btnResetBrightness;

        private Label lblContrastTitle;
        private Label lblContrastVal;
        private DarkTrackBar tbContrast;
        private DarkButton btnResetContrast;

        private Label lblShadowTitle;
        private Label lblShadowVal;
        private DarkTrackBar tbShadowBoost;
        private DarkButton btnResetShadow;

        private Label lblCurveTitle;
        private DarkButton btnCurveLinear;
        private DarkButton btnCurveSCurve;
        private LutCurveViewer lutCurveViewer;

        private DoubleBufferedPanel pnlActionBar;
        private DarkButton btnSavePreset;
        private DarkButton btnSharePreset;
        private DarkButton btnImportPreset;
        private DarkButton btnResetAll;
        private DarkButton btnMasterToggle;
        private DarkButton btnRestoreColors;

        private ModernCardPanel cardQuickInfo;
        private Label lblQuickHotkeys;

        // Settings View Controls
        private int activeSettingsTab = 0;
        private DoubleBufferedPanel pnlSettingsTabs;
        private DarkButton btnSettingsTabGeneral, btnSettingsTabHotkeys, btnSettingsTabSystem;
        private ModernCardPanel cardDisplay;
        private ModernCardPanel cardTools;
        private DarkButton btnDiagnostics;
        private DarkButton btnWinDisplaySettings;
        private Label lblDisplayTarget;
        private DarkComboBox cbDisplayTarget;
        private DarkCheckBox chkAutoRestore;
        private DarkCheckBox chkAllowDesktop;
        private DarkCheckBox chkHardwareBacklight;
        private DarkCheckBox chkRampGuard;
        private readonly List<string> displayTargetDevices = new List<string>();

        private ModernCardPanel cardAutomation;
        private DarkCheckBox chkAutoDetect;
        private DarkCheckBox chkShowOSD;
        private DarkCheckBox chkStartup;
        private DarkCheckBox chkColorAccuratePause;
        private DarkCheckBox chkTrayFlyout;

        private ModernCardPanel cardNightSchedule;
        private DarkCheckBox chkNightSchedule;
        private Label lblNightStart, lblNightEnd, lblNightWarmth;
        private DarkComboBox cbNightStart, cbNightEnd, cbNightWarmth;

        private ModernCardPanel cardAudio;
        private DarkCheckBox chkAudioFeedback;
        private Label lblVolTitle;
        private DarkTrackBar tbAudioVolume;
        private Label lblAudioVolVal;

        private ModernCardPanel cardAppearance;
        private Label lblThemeTitle;
        private DarkComboBox cbTheme;
        private Label lblOpacityTitle;
        private DarkTrackBar tbOpacity;
        private Label lblOpacityVal;

        private ModernCardPanel cardBackup;
        private DarkButton btnExportConfig;
        private DarkButton btnImportConfig;

        private ModernCardPanel cardHotkeys;
        private Label[] lblHkItems;
        private HotkeyRecorderButton[] btnHkItems;
        private DarkButton btnResetHotkeys;
        private Label lblHkHint;

        // Status bar & Tray
        private Label lblStatus;
        private NotifyIcon trayIcon;

        private bool isUpdatingUI = false;
        private bool rebuildingLocalizedView;
        private bool initialTrayStart;
        private bool isToggledEnabled;
        private bool configImportPending;
        private bool configSaveFailed;
        private bool isSettingsView = false;
        private int selectedCurveMode = 1;

        // Core State Coordinator (NV-03)
        private GameProfile _editorProfile;
        private GameProfile _activeGameProfile;
        private GameProfile _lastActiveGameProfile;
        private GameProfile currentGame { get { return _editorProfile; } set { _editorProfile = value; } }

        private ModernCardPanel pnlCurveCard;
        private Label lblCurveCardTitle;

        private Timer activePickerTimer;
        private int activePickerCountdown = 0;
        private bool isExportMatrixRequested = false;

        public MainForm(bool startMinimized) : this(startMinimized, false)
        {
        }

        public MainForm(bool startMinimized, bool exportMatrix) : this(startMinimized, exportMatrix, null)
        {
        }

        // Only the production entry point provides the single hardware lane. The
        // two-argument constructor is retained for the existing fake-backend tests.
        private readonly HardwareWorkQueue<ApplyResult> hardwareQueue;
        private bool closingPending, closingApproved;
        private Timer exitWaitTimer;
        private bool exitTimeoutPromptOpen;
        private ApplyResult deferredExitResult;
#pragma warning disable 0649
        internal Func<bool> ConfirmExitTimeoutForTesting;
#pragma warning restore 0649
#pragma warning disable 0649
        internal Func<bool> ConfirmExitForTesting;
#pragma warning restore 0649
        internal bool IsClosingPendingForTesting { get { return closingPending; } }
        private Timer topologyTimer;
        private AdvancedPresetDialog activeAdvancedDialog;
        private bool advancedRestorePending;
        private bool recoveryBusy;
        private RecoveryDialog recoveryDialog;
        private LazyWatchdogController lazyWatchdog;
        private DateTime? pauseUntilUtc;
        private Timer pauseTimer;
        private Timer nightScheduleTimer;
        private Timer rampGuardTimer;
        private bool rampGuardForeignNotified;
        private TrayFlyoutForm trayFlyout;
        private MonitorBacklightController backlightController;
        private bool wtsRegistered;
        private string pendingTopologyReason = "DisplayChange";
        private bool pendingOsResumeReset;

        internal MainForm(bool startMinimized, bool exportMatrix, HardwareWorkQueue<ApplyResult> queue, Func<IntPtr,HotkeyManager> hotkeyFactory = null)
        {
            initialTrayStart = startMinimized;
            hardwareQueue = queue;
            recoveryBusy = queue != null && GammaEngine.RecoveryJournal != null && !exportMatrix;
            this.isExportMatrixRequested = exportMatrix;
            string cfgPath = Program.ConfigPath;
            profileManager = new ProfileManager(cfgPath);
            isToggledEnabled = profileManager.MasterEnabled && !profileManager.ConfigWriteBlocked;
            configSaveFailed = profileManager.ConfigWriteBlocked;
            Localization.CurrentLanguage = profileManager.Language;

            ThemeManager.SetCurrentTheme(profileManager.Theme);

            this.Text = BuildInfo.DisplayName + " — Gamma & Vision Controller (NAT Suite)";
            Icon resolvedIcon = UiFontCache.ResolveAppIcon();
            if (resolvedIcon != null)
            {
                try { this.Icon = resolvedIcon; } catch { }
            }
            else
            {
                try { this.Icon = CreateTrayIcon(); } catch { }
            }
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(Math.Max(540, profileManager.WindowWidth), Math.Max(640, profileManager.WindowHeight));
            this.MinimumSize = new Size(540, 640);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.ResizeRedraw, true);
            this.Font = UiFontCache.Get("Segoe UI", 9f);

            // Register global message filter for instant Ctrl + MouseWheel 5% step opacity adjustment
            Application.AddMessageFilter(this);

            // Apply saved opacity (range 30..100)
            int opVal = Math.Max(30, Math.Min(100, profileManager.WindowOpacity));
            this.Opacity = opVal / 100.0;

            // Production initialization happens on the hardware lane, not the UI thread.
            if (hardwareQueue == null && !isExportMatrixRequested) GammaEngine.Initialize();
            if (hardwareQueue != null && !isExportMatrixRequested) lazyWatchdog = new LazyWatchdogController();
            if (hardwareQueue != null && !isExportMatrixRequested) backlightController = new MonitorBacklightController();

            AudioFeedback.Enabled = profileManager.AudioFeedbackEnabled;
            AudioFeedback.Volume = profileManager.AudioFeedbackVolume;

            inGameOSD = new InGameOSD();
            inGameOSD.NextPresetRequested += delegate
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    HandleHotkey(HotkeyManager.HK_NEXT_PRESET);
                });
            };
            inGameOSD.ToggleRequested += delegate
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    HandleHotkey(HotkeyManager.HK_TOGGLE);
                });
            };
            inGameOSD.OpenAppRequested += delegate
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    ShowAndRestoreWindow();
                });
            };

            gameWatcher = new GameWatcher(profileManager);
            hotkeyManager = hotkeyFactory == null ? new HotkeyManager(this.Handle) : hotkeyFactory(this.Handle);

            LoadPresentation();
            BuildUI();
            SetupTray();
            BindEvents();

            if (!isExportMatrixRequested)
            {
                hotkeyManager.RegisterAll(profileManager.Hotkeys);
                RefreshHotkeyStatus();
                gameWatcher.Start();
                SyncNightScheduleTimer();
            }

            // Select initial game
            if (profileManager.Games.Count > 0)
            {
                SelectGame(profileManager.Games[0]);
            }

            ApplyTheme(ThemeManager.CurrentTheme);
            SwitchView(false);

            if (startMinimized)
            {
                // ShowInTaskbar can recreate the HWND and reset WindowState.
                this.ShowInTaskbar = false;
                this.WindowState = FormWindowState.Minimized;
            }
            else
            {
                this.WindowState = FormWindowState.Normal;
                this.ShowInTaskbar = true;
            }
            if (hardwareQueue != null && !isExportMatrixRequested)
                ReconcileHardware("Startup");
            instanceUiReady = true;
        }

        public void ShowAndRestoreWindow()
        {
            initialTrayStart = false;
            Program.Log("ShowAndRestoreWindow called.");
            this.Show();
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            this.ShowInTaskbar = true;
            this.Visible = true;
            KeepWindowOnScreen();
            this.BringToFront();
            this.Activate();
            InstanceActivation.SignalIfBackground(this.Handle);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000; // WS_CLIPCHILDREN
                cp.Style |= 0x04000000; // WS_CLIPSIBLINGS
                cp.Style |= 0x00040000; // WS_THICKFRAME
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        private const int WM_MOUSEWHEEL = 0x020A;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL && (Control.ModifierKeys & Keys.Control) == Keys.Control)
            {
                Point cursor = Cursor.Position;
                if (this.Bounds.Contains(cursor) && this.Visible && this.WindowState != FormWindowState.Minimized)
                {
                    int delta = ((short)((m.WParam.ToInt64() >> 16) & 0xffff)) > 0 ? 5 : -5;
                    int newOpacity = Math.Max(30, Math.Min(100, profileManager.WindowOpacity + delta));
                    if (newOpacity != profileManager.WindowOpacity)
                    {
                        profileManager.WindowOpacity = newOpacity;
                        this.Opacity = newOpacity / 100.0;
                        TrySaveConfig();
                        if (tbOpacity != null)
                        {
                            tbOpacity.Value = newOpacity;
                        }
                        if (lblOpacityVal != null)
                        {
                            lblOpacityVal.Text = newOpacity + "%";
                        }
                        SetStatus(Localization.Tr("OpacityLabel") + " " + newOpacity + "%", ThemeManager.CurrentTheme.AccentSecondary);
                    }
                    return true;
                }
            }
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var theme = ThemeManager.CurrentTheme;
            if (theme != null)
            {
                using (Pen p = new Pen(theme.CardBorder, 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, this.ClientSize.Width - 1, this.ClientSize.Height - 1);
                }
            }
        }

        private void Header_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            StopUpdateChecks();
            if (presentationToolTips != null) { presentationToolTips.Dispose(); presentationToolTips = null; }
            try { Application.RemoveMessageFilter(this); } catch { }
            base.OnFormClosed(e);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Program.Log(string.Format("MainForm OnLoad: WindowState={0}, ShowInTaskbar={1}", this.WindowState, this.ShowInTaskbar));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateDwmTitleBar(ThemeManager.CurrentTheme != null ? ThemeManager.CurrentTheme.IsDark : true);
            if (hotkeyManager != null && profileManager != null && !isExportMatrixRequested && !closingPending && !closingApproved)
            {
                hotkeyManager.UpdateHandle(Handle);
                hotkeyManager.RegisterAll(profileManager.Hotkeys);
                RefreshHotkeyStatus();
            }
            if (!wtsRegistered && hardwareQueue != null && !isExportMatrixRequested && !closingPending && !closingApproved)
            {
                try { wtsRegistered = WTSRegisterSessionNotification(Handle, NOTIFY_FOR_THIS_SESSION); }
                catch { wtsRegistered = false; }
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (wtsRegistered)
            {
                try { WTSUnRegisterSessionNotification(Handle); } catch { }
                wtsRegistered = false;
            }
            if (hotkeyManager != null) hotkeyManager.UnregisterAll();
            base.OnHandleDestroyed(e);
        }

        protected override bool ShowWithoutActivation { get { return initialTrayStart || base.ShowWithoutActivation; } }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Program.Log(string.Format("MainForm OnShown: WindowState={0}, Visible={1}, HWND={2}", this.WindowState, this.Visible, this.Handle.ToInt64()));
            UpdateDwmTitleBar(ThemeManager.CurrentTheme != null ? ThemeManager.CurrentTheme.IsDark : true);
            if (initialTrayStart && !isExportMatrixRequested)
            {
                this.ShowInTaskbar = false;
                this.Hide();
                Program.Log("Initial tray start: Visible=" + this.Visible + ", ShowInTaskbar=" + this.ShowInTaskbar);
            }
            else if (this.WindowState != FormWindowState.Minimized)
            {
                this.BringToFront();
                this.Activate();
            }

            if (isExportMatrixRequested)
            {
                Program.Log("Automated screenshot matrix export requested via CLI. Executing...");
                ExportLayoutMatrixScreenshots();
                this.Close();
                return;
            }
            if (recoveryBusy) StartRecoveryScan(false);
            StartUpdateChecks();
        }

        private void StartRecoveryScan(bool manual)
        {
            if (configImportPending || hardwareQueue == null || GammaEngine.RecoveryJournal == null || hardwareQueue.IsSealed || closingPending || closingApproved) return;
            if (manual && recoveryDialog != null) { recoveryDialog.Activate(); return; }
            if (manual && recoveryBusy) return;
            if (activeAdvancedDialog != null || advancedRestorePending) return;
            recoveryBusy = true;
            if (manual) { DisableMasterAndPersist(); UpdateMasterToggleButton(); RebuildTrayMenu(); }
            long gen = hardwareQueue.Submit(true, delegate(Func<bool> unused)
            {
                if (manual)
                {
                    HardwareRuntime.Restore(unused);
                    return GammaEngine.RecoveryJournal.Scan();
                }
                return GammaEngine.RecoveryJournal.AutoResolveStartup();
            }, delegate(HardwareWorkQueue<ApplyResult>.Completion done)
            {
                try { BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || closingPending || closingApproved) return;
                    recoveryBusy = false;
                    if (!manual)
                    {
                        var auto = done.Result as StartupRecoveryResult;
                        if (auto != null && auto.RestoredCount > 0)
                        {
                            Program.Log("Crash recovery: silently restored baseline on " + auto.RestoredCount + " display(s)");
                            SetStatusKey("OsdCalRestored", ThemeManager.CurrentTheme.TextSecondary);
                        }
                        if (auto != null && auto.ArchivedCount > 0)
                        {
                            Program.Log("Crash recovery: silently archived " + auto.ArchivedCount + " stale record(s)");
                        }
                        if (done.Error != null)
                        {
                            Program.Log("Startup recovery error: " + done.Error.Message);
                        }
                        ReconcileHardware("RecoveryStartupClear");
                        return;
                    }
                    var result = done.Result as RecoveryScan;
                    if (result == null || done.Error != null)
                    {
                        DisableMasterAndPersist(); UpdateMasterToggleButton(); RebuildTrayMenu();
                        SetStatus(Localization.Tr("RecoveryError"), Color.Orange); return;
                    }
                    if (result.Success && result.Items.Count == 0) { ReconcileHardware("RecoveryStartupClear"); return; }
                    DisableMasterAndPersist(); UpdateMasterToggleButton(); RebuildTrayMenu();
                    SetStatus(Localization.Tr("RecoveryBlocked"), Color.Orange);
                    ShowAndRestoreWindow();
                    recoveryDialog = new RecoveryDialog(hardwareQueue, GammaEngine.RecoveryJournal, result);
                    recoveryDialog.FormClosed += delegate
                    {
                        recoveryDialog = null;
                        if (closingPending || closingApproved || IsDisposed) return;
                        DisableMasterAndPersist(); UpdateMasterToggleButton(); RebuildTrayMenu();
                        RequestRestore(Localization.Tr("StatusMasterOff"), "RecoveryClosed", "StatusMasterOff");
                    };
                    recoveryDialog.Show(this);
                }); } catch (InvalidOperationException) { }
            });
            if (gen < 0) { recoveryBusy = false; DisableMasterAndPersist(); UpdateMasterToggleButton(); }
        }

        private void ExportLayoutMatrixScreenshots()
        {
            string outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "screenshots");
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            string originalLang = profileManager.Language;
            Size originalSize = this.ClientSize;
            bool originalView = isSettingsView;

            try
            {
                string[] languages = new string[] { "EN", "RU", "UA", "DE", "FR", "ES", "PT", "PL", "IT", "ZH", "JA", "KO" };

                // 1. Minimum resolution (540x640) for ALL 12 languages (Dashboard)
                foreach (string lang in languages)
                {
                    Localization.CurrentLanguage = lang;
                    profileManager.Language = lang;
                    UpdateLocalizedTexts();
                    this.ClientSize = new Size(540, 640);
                    SwitchView(false);
                    this.Refresh();
                    Application.DoEvents();

                    using (Bitmap bmp = new Bitmap(this.Width, this.Height))
                    {
                        this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                        bmp.Save(Path.Combine(outDir, string.Format("dash_540x640_{0}.png", lang)), System.Drawing.Imaging.ImageFormat.Png);
                    }
                }

                // 2. Settings View (540x640) for RU and EN
                foreach (string lang in new string[] { "RU", "EN" })
                {
                    Localization.CurrentLanguage = lang;
                    profileManager.Language = lang;
                    UpdateLocalizedTexts();
                    this.ClientSize = new Size(540, 640);
                    SwitchView(true);
                    this.Refresh();
                    Application.DoEvents();

                    using (Bitmap bmp = new Bitmap(this.Width, this.Height))
                    {
                        this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                        bmp.Save(Path.Combine(outDir, string.Format("settings_540x640_{0}.png", lang)), System.Drawing.Imaging.ImageFormat.Png);
                    }
                }

                // 3. Medium resolution (720x720) for RU and EN (Dashboard & Settings)
                foreach (string lang in new string[] { "RU", "EN" })
                {
                    Localization.CurrentLanguage = lang;
                    profileManager.Language = lang;
                    UpdateLocalizedTexts();
                    this.ClientSize = new Size(720, 720);

                    SwitchView(false);
                    this.Refresh();
                    Application.DoEvents();
                    using (Bitmap bmp = new Bitmap(this.Width, this.Height))
                    {
                        this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                        bmp.Save(Path.Combine(outDir, string.Format("dash_720x720_{0}.png", lang)), System.Drawing.Imaging.ImageFormat.Png);
                    }

                    SwitchView(true);
                    this.Refresh();
                    Application.DoEvents();
                    using (Bitmap bmp = new Bitmap(this.Width, this.Height))
                    {
                        this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                        bmp.Save(Path.Combine(outDir, string.Format("settings_720x720_{0}.png", lang)), System.Drawing.Imaging.ImageFormat.Png);
                    }
                }

                // 4. Wide resolution (960x780) for RU and EN (Dashboard)
                foreach (string lang in new string[] { "RU", "EN" })
                {
                    Localization.CurrentLanguage = lang;
                    profileManager.Language = lang;
                    UpdateLocalizedTexts();
                    this.ClientSize = new Size(960, 780);

                    SwitchView(false);
                    this.Refresh();
                    Application.DoEvents();
                    using (Bitmap bmp = new Bitmap(this.Width, this.Height))
                    {
                        this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                        bmp.Save(Path.Combine(outDir, string.Format("dash_960x780_{0}.png", lang)), System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
            finally
            {
                // Guarantee original state restoration without saving or live gamma changes
                Localization.CurrentLanguage = originalLang;
                profileManager.Language = originalLang;
                UpdateLocalizedTexts();
                this.ClientSize = originalSize;
                SwitchView(originalView);
                this.Refresh();
                Application.DoEvents();
            }

            Program.Log("ExportLayoutMatrixScreenshots completed. Total screenshots exported to " + outDir);
        }

        private void UpdateDwmTitleBar(bool isDark)
        {
            try
            {
                UiFontCache.ApplyWindowChrome(this, ThemeManager.CurrentTheme);
                UiFontCache.ApplyScrollTheme(pnlDashboard, isDark);
                UiFontCache.ApplyScrollTheme(pnlSettings, isDark);
                UiFontCache.ApplyScrollTheme(pnlCompact, isDark);
                UiFontCache.ApplyScrollTheme(pnlInfo, isDark);
            }
            catch { }
        }

        private void LayoutHeader()
        {
            LayoutPresentationHeader();
        }

        private void BuildUI()
        {
            pnlCompact = null;
            pnlInfo = null;
            while (this.Controls.Count > 0)
            {
                Control c = this.Controls[0];
                this.Controls.RemoveAt(0);
                c.Dispose();
            }
            // Construct the full view at its own geometry even in compact mode.
            int w = compactMode ? Math.Max(U(540), U(fullClientSize.Width)) : Math.Max(U(540), ClientSize.Width);
            int h = compactMode ? Math.Max(U(640), U(fullClientSize.Height)) : Math.Max(U(640), ClientSize.Height);

            // ================= 1. HEADER (Logo, Nav Tabs, Lang, Support) =================
            pnlHeader = new DoubleBufferedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(Math.Max(1, ClientSize.Width), U(80)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(14, 18, 26)
            };

            lblTitle = new Label
            {
                Text = "VisioNAT",
                Font = UiFontCache.Get("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(36, 12),
                AutoSize = true
            };
            headerLogo = new Panel { Size = new Size(20, 20), Location = new Point(12, 11), BackColor = Color.Transparent, TabStop = false };
            headerLogo.Paint += delegate(object s, PaintEventArgs e)
            {
                if (Icon != null)
                {
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawIcon(Icon, headerLogo.ClientRectangle);
                }
            };
            headerLogo.MouseDown += Header_MouseDown;
            lblTitle.MouseDown += Header_MouseDown;
            pnlHeader.MouseDown += Header_MouseDown;

            btnNavDashboard = new DarkButton
            {
                Text = Localization.Tr("NavControls"),
                Location = new Point(116, 9),
                Size = new Size(92, 30),
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnNavDashboard.Click += delegate { SwitchView(false); };

            btnNavSettings = new DarkButton
            {
                Text = Localization.Tr("NavSettings"),
                Location = new Point(212, 9),
                Size = new Size(92, 30),
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Regular)
            };
            btnNavSettings.Click += delegate { SwitchView(true); };

            cbLang = new DarkComboBox
            {
                Location = new Point(w - 224, 9),
                Size = new Size(56, 30)
            };
            cbLang.Items.AddRange(new object[] { "EN", "RU", "UA", "DE", "FR", "ES", "PT", "PL", "IT", "ZH", "JA", "KO" });
            cbLang.SelectedItem = profileManager.Language;
            cbLang.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbLang.SelectedItem == null) return;
                profileManager.Language = cbLang.SelectedItem.ToString();
                Localization.CurrentLanguage = profileManager.Language;
                TrySaveConfig();
                UpdateLocalizedTexts();
            };

            btnSupport = new DarkButton
            {
                Text = Localization.Tr("UiInfo"),
                Location = new Point(w - 162, 9),
                Size = new Size(86, 30),
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold)
            };
            btnSupport.Click += delegate { infoView = true; RefreshPresentationView(); };
            btnMode = new DarkButton { Text = Localization.Tr(compactMode ? "UiFull" : "UiSimple"),
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold) };
            btnMode.Click += delegate { TogglePresentation(); };

            btnMin = new DarkButton
            {
                Text = "—",
                Location = new Point(w - 70, 9),
                Size = new Size(30, 30),
                Font = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold)
            };
            btnMin.Click += delegate
            {
                this.WindowState = FormWindowState.Minimized;
                this.Hide();
            };

            btnClose = new DarkButton
            {
                Text = "",
                Glyph = ButtonGlyph.Delete,
                AccessibleName = Localization.Tr("Close"),
                Location = new Point(w - 36, 9),
                Size = new Size(30, 30),
                Font = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold),
                HoverForeColor = Color.White
            };
            btnClose.Click += delegate
            {
                this.Close();
            };

            pnlHeader.Controls.AddRange(new Control[] { headerLogo, lblTitle, btnNavDashboard, btnNavSettings, cbLang, btnSupport, btnMode, btnMin, btnClose });
            pnlHeader.Resize += delegate { LayoutHeader(); };
            LayoutHeader();

            // ================= 2. CONTENT VIEWS =================
            int viewTop = U(80);
            int viewHeight = Math.Max(U(200), h - viewTop - U(28));
            int cardWidth = Math.Max(U(490), w - U(28));

            // View 1: DASHBOARD (Clean, zero unnecessary scrollbars)
            pnlDashboard = new DoubleBufferedPanel
            {
                Location = new Point(0, viewTop),
                Size = new Size(w, viewHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                AutoScroll = false
            };

            BuildDashboardView(cardWidth);

            // View 2: SETTINGS (Categorized cards with clean vertical scroll only when needed)
            pnlSettings = new DoubleBufferedPanel
            {
                Location = new Point(0, viewTop),
                Size = new Size(w, viewHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                AutoScroll = false,
                Visible = false
            };

            BuildSettingsView(cardWidth);

            // ================= 3. BOTTOM STATUS STRIP =================
            pnlStatus = new DoubleBufferedPanel
            {
                Location = new Point(0, h - 28),
                Size = new Size(w, 28),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(10, 14, 20)
            };

            lblStatus = new Label
            {
                Text = Localization.Tr("UiWaiting"),
                Location = new Point(14, 5),
                Size = new Size(w - 28, 18),
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            pnlStatus.Controls.Add(lblStatus);

            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlDashboard);
            this.Controls.Add(pnlSettings);
            this.Controls.Add(pnlStatus);

            tbGamma.AccessibleName = lblGammaTitle.Text;
            tbBrightness.AccessibleName = lblBrightTitle.Text;
            tbContrast.AccessibleName = lblContrastTitle.Text;
            cbGames.AccessibleName = lblGameLabel.Text;
            cbLang.AccessibleName = Localization.Tr("A11yLanguage");
            tbOpacity.AccessibleName = lblOpacityTitle.Text;
            tbAudioVolume.AccessibleName = lblVolTitle.Text;
            btnMin.AccessibleName = Localization.Tr("A11yMinimize");
            btnClose.AccessibleName = Localization.Tr("Close");
            BuildPresentationViews();
            ConfigureComboRows(this);
            LayoutPresentationShell();
            RefreshHotkeyStatus();
            PopulateGamesList();
            RefreshStatusLabel();
        }


        private void BindEvents()
        {
            GameWatcher boundWatcher = gameWatcher;
            boundWatcher.GameFocused += delegate(GameProfile game, ColorPreset preset)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || boundWatcher != gameWatcher || boundWatcher.IsDisposed ||
                        !boundWatcher.IsGameInFocus || boundWatcher.ActiveGame != game) return;
                    _activeGameProfile = game;
                    _lastActiveGameProfile = game;
                    ReconcileHardware("GameFocused");
                });
            };
            boundWatcher.DesktopFocused += delegate
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || boundWatcher != gameWatcher || boundWatcher.IsDisposed || boundWatcher.IsGameInFocus) return;
                    _activeGameProfile = null;
                    ReconcileHardware("DesktopFocused");
                });
            };
        }

        private const int WM_DISPLAYCHANGE = 0x007E;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == DpiGeometry.WmDpiChanged && HandleMonitorDpiChange(ref m)) return;
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (this.FormBorderStyle == FormBorderStyle.None && (int)m.Result == HTCLIENT)
                {
                    int x = (short)(m.LParam.ToInt32() & 0xFFFF);
                    int y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                    Point clientPoint = this.PointToClient(new Point(x, y));
                    int borderGrip = U(8);

                    bool onLeft = clientPoint.X <= borderGrip;
                    bool onRight = clientPoint.X >= this.ClientSize.Width - borderGrip;
                    bool onTop = clientPoint.Y <= borderGrip;
                    bool onBottom = clientPoint.Y >= this.ClientSize.Height - borderGrip;

                    if (onTop && onLeft) m.Result = (IntPtr)HTTOPLEFT;
                    else if (onTop && onRight) m.Result = (IntPtr)HTTOPRIGHT;
                    else if (onBottom && onLeft) m.Result = (IntPtr)HTBOTTOMLEFT;
                    else if (onBottom && onRight) m.Result = (IntPtr)HTBOTTOMRIGHT;
                    else if (onLeft) m.Result = (IntPtr)HTLEFT;
                    else if (onRight) m.Result = (IntPtr)HTRIGHT;
                    else if (onTop) m.Result = (IntPtr)HTTOP;
                    else if (onBottom) m.Result = (IntPtr)HTBOTTOM;
                }
                return;
            }
            if (Program.WM_SHOWME != 0 && m.Msg == Program.WM_SHOWME)
            {
                if (instanceUiReady && !closingPending && !closingApproved && !IsDisposed)
                {
                    ShowAndRestoreWindow();
                    m.Result = (IntPtr)InstanceActivation.Acknowledged;
                }
                else m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == HotkeyManager.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                // While recording a new shortcut, never apply an existing global action.
                bool recording = btnHkItems != null && Array.Exists(btnHkItems, b => b != null && !b.IsDisposed && b.IsRecording);
                if (!recording && hotkeyManager != null && hotkeyManager.AcceptMessage(id,m.LParam)) HandleHotkey(id);
                return;
            }
            else if (m.Msg == WM_DISPLAYCHANGE)
            {
                ScheduleTopologyReconcile("DisplayChange", 150, false);
            }
            else if (m.Msg == WM_POWERBROADCAST)
            {
                int wp = m.WParam.ToInt32();
                if (wp == PBT_APMRESUMEAUTOMATIC || wp == PBT_APMRESUMESUSPEND)
                    ScheduleTopologyReconcile("PowerResume", 500, true);
            }
            else if (m.Msg == WM_WTSSESSION_CHANGE)
            {
                if (m.WParam.ToInt32() == WTS_SESSION_UNLOCK)
                    ScheduleTopologyReconcile("SessionUnlock", 500, true);
            }

            base.WndProc(ref m);
        }

        private void ScheduleTopologyReconcile(string reason, int delayMs, bool osResume)
        {
            if (isExportMatrixRequested || closingPending || closingApproved || profileManager == null || gameWatcher == null || trayIcon == null)
                return;
            if (!osResume)
                RequestRestore(Localization.Tr("StatusDesktop"), "DisplayChangeBarrier", "StatusDesktop");
            pendingTopologyReason = reason;
            pendingOsResumeReset = pendingOsResumeReset || osResume;
            if (topologyTimer == null)
            {
                topologyTimer = new Timer { Interval = Math.Max(150, delayMs) };
                topologyTimer.Tick += delegate
                {
                    topologyTimer.Stop();
                    string r = pendingTopologyReason;
                    bool doResume = pendingOsResumeReset;
                    pendingOsResumeReset = false;
                    if (doResume && hardwareQueue != null)
                    {
                        PostHardware(false, delegate(Func<bool> unused)
                        {
                            GammaEngine.OnOsPowerOrSessionResume();
                            return new ApplyResult(true, "OS resume reconciled");
                        }, delegate
                        {
                            if (IsDisposed || closingPending || closingApproved) return;
                            if (gameWatcher != null) gameWatcher.CheckNow();
                            ReconcileHardware(r);
                        });
                        return;
                    }
                    if (gameWatcher != null) gameWatcher.CheckNow();
                    ReconcileHardware(r);
                };
            }
            else
            {
                topologyTimer.Interval = Math.Max(150, delayMs);
            }
            topologyTimer.Stop();
            topologyTimer.Start();
        }

        internal void SetStateForTesting(GameProfile editor, GameProfile active, bool masterToggle)
        {
            _editorProfile = editor;
            _activeGameProfile = active;
            isToggledEnabled = masterToggle;
            UpdateMasterToggleButton();
        }

        internal GameProfile GetActiveGameProfileForTesting() { return _activeGameProfile; }
        internal GameProfile GetEditorProfileForTesting() { return _editorProfile; }
        internal bool GetMasterToggleForTesting() { return isToggledEnabled; }
        internal void HandleHotkeyForTesting(int id) { HandleHotkey(id); }
        internal string GetStatusTextForTesting() { return lblStatus != null ? lblStatus.Text : ""; }
        internal DarkButton GetBtnDeleteGameForTesting() { return btnDeleteGame; }
        internal void OnDeleteGameClickForTesting() { OnDeleteGameClick(null, EventArgs.Empty); }
        internal ProfileManager GetProfileManagerForTesting() { return profileManager; }
        internal GameWatcher GetGameWatcherForTesting() { return gameWatcher; }
        internal HotkeyManager GetHotkeyManagerForTesting() { return hotkeyManager; }
        internal void TriggerFormClosingForTesting(FormClosingEventArgs e) { OnFormClosing(e); }


        private void UpdateLocalizedTexts()
        {
            var savedGame = currentGame;
            int gamma = tbGamma.Value, brightness = tbBrightness.Value, contrast = tbContrast.Value;
            int curve = selectedCurveMode;
            rebuildingLocalizedView = true;
            this.SuspendLayout();
            try
            {
                BuildUI();
                ApplyTheme(ThemeManager.CurrentTheme);
                PopulateGamesList();
                if (savedGame != null && profileManager.Games.Contains(savedGame))
                {
                    SelectGame(savedGame);
                    isUpdatingUI = true;
                    try
                    {
                        tbGamma.Value = gamma; tbBrightness.Value = brightness; tbContrast.Value = contrast;
                        selectedCurveMode = curve;
                        UpdateCurveButtonStyles();
                        lutCurveViewer.SetParameters(gamma / 100.0, brightness, contrast, curve, EditorAdvanced());
                    }
                    finally { isUpdatingUI = false; }
                }
                if (!string.IsNullOrEmpty(lastStatusKey))
                {
                    lastStatus = Localization.Tr(lastStatusKey);
                    RefreshStatusLabel();
                }
                RefreshCompactValues();
            }
            finally
            {
                this.ResumeLayout(true);
                rebuildingLocalizedView = false;
            }
        }

    }
}
