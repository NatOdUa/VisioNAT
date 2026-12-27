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
    public partial class MainForm
    {
        private void BuildSettingsView(int cardWidth)
        {
            UiFontCache.DisposeChildren(pnlSettings);
            int settingsCardWidth = cardWidth;

            // Segmented sub-tab bar (keeps every Settings tab comfortably inside 540x640 with ZERO scrollbars)
            pnlSettingsTabs = new DoubleBufferedPanel
            {
                Location = new Point(U(12), U(8)),
                Size = new Size(settingsCardWidth, U(30)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            btnSettingsTabGeneral = new DarkButton { Text = Localization.Tr("SettingsTabGeneral"), Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnSettingsTabHotkeys = new DarkButton { Text = Localization.Tr("SettingsTabHotkeys"), Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnSettingsTabSystem = new DarkButton { Text = Localization.Tr("SettingsTabSystem"), Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnSettingsTabGeneral.Click += delegate { SelectSettingsTab(0); };
            btnSettingsTabHotkeys.Click += delegate { SelectSettingsTab(1); };
            btnSettingsTabSystem.Click += delegate { SelectSettingsTab(2); };
            pnlSettingsTabs.Controls.AddRange(new Control[] { btnSettingsTabGeneral, btnSettingsTabHotkeys, btnSettingsTabSystem });
            pnlSettings.Controls.Add(pnlSettingsTabs);

            int tabTop = U(44);

            // ================= TAB 0: GENERAL =================
            int y = tabTop;

            // 1. MONITOR & DISPLAY (compact — diagnostics & recovery moved cleanly to System tab)
            cardDisplay = new ModernCardPanel
            {
                Title = Localization.Tr("SecDisplay"),
                Location = new Point(U(12), y),
                Size = new Size(settingsCardWidth, U(164)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblDisplayTarget = new Label
            {
                Text = Localization.Tr("DisplayTargetLabel"),
                Location = new Point(U(16), U(24)),
                AutoSize = true,
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };

            cbDisplayTarget = new DarkComboBox
            {
                Location = new Point(U(145), U(20)),
                Size = new Size(settingsCardWidth - U(165), U(26)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            PopulateDisplayTargetCombo();
            cbDisplayTarget.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbDisplayTarget.SelectedIndex < 0) return;
                int idx = cbDisplayTarget.SelectedIndex;
                if (idx == 0)
                {
                    profileManager.DisplayTargetMode = 0;
                    profileManager.PinnedDisplayDevice = "";
                }
                else if (idx == 1)
                {
                    profileManager.DisplayTargetMode = 1;
                    profileManager.PinnedDisplayDevice = "";
                }
                else if (idx - 2 < displayTargetDevices.Count)
                {
                    profileManager.DisplayTargetMode = 2;
                    profileManager.PinnedDisplayDevice = displayTargetDevices[idx - 2];
                }
                TrySaveConfig();
                UpdateQuickTelemetry();
                ReconcileHardware("DisplayTargetChanged");
            };

            chkAutoRestore = new DarkCheckBox
            {
                Text = Localization.Tr("AutoRestore"),
                Location = new Point(U(16), U(54)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.AutoRestoreDesktopColors,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkAutoRestore.CheckedChanged += delegate
            {
                profileManager.AutoRestoreDesktopColors = chkAutoRestore.Checked;
                TrySaveConfig();
                ReconcileHardware("AutoRestoreChanged");
            };

            chkAllowDesktop = new DarkCheckBox
            {
                Text = Localization.Tr("AllowDesktop"),
                Location = new Point(U(16), U(80)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.AllowDesktopBoost,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkAllowDesktop.CheckedChanged += delegate
            {
                profileManager.AllowDesktopBoost = chkAllowDesktop.Checked;
                TrySaveConfig();
                ReconcileHardware("AllowDesktopChanged");
            };

            chkHardwareBacklight = new DarkCheckBox
            {
                Text = Localization.Tr("HardwareBacklightOpt"),
                Location = new Point(U(16), U(106)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.HardwareBrightnessEnabled,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkHardwareBacklight.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                profileManager.HardwareBrightnessEnabled = chkHardwareBacklight.Checked;
                TrySaveConfig();
            };

            chkRampGuard = new DarkCheckBox
            {
                Text = Localization.Tr("RampGuardOpt"),
                Location = new Point(U(16), U(132)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.RampGuardEnabled,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkRampGuard.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                profileManager.RampGuardEnabled = chkRampGuard.Checked;
                TrySaveConfig();
                bool inGame = gameWatcher != null && gameWatcher.IsGameInFocus && gameWatcher.ActiveGame != null;
                SyncRampGuardTimer(chkRampGuard.Checked && inGame && isToggledEnabled);
            };

            cardDisplay.Controls.AddRange(new Control[] { lblDisplayTarget, cbDisplayTarget, chkAutoRestore, chkAllowDesktop, chkHardwareBacklight, chkRampGuard });
            pnlSettings.Controls.Add(cardDisplay);

            y += U(172);

            // 2. AUTOMATION & HUD
            cardAutomation = new ModernCardPanel
            {
                Title = Localization.Tr("SecAutomation"),
                Location = new Point(U(14), y),
                Size = new Size(settingsCardWidth, U(150)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkAutoDetect = new DarkCheckBox
            {
                Text = Localization.Tr("AutoDetect"),
                Location = new Point(U(16), U(22)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.AutoDetectGames,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkAutoDetect.CheckedChanged += delegate
            {
                profileManager.AutoDetectGames = chkAutoDetect.Checked;
                TrySaveConfig();
                if (chkAutoDetect.Checked)
                {
                    gameWatcher.Start();
                }
                else
                {
                    gameWatcher.Stop();
                    _activeGameProfile = null;
                }
                ReconcileHardware("AutoDetectChanged");
            };

            chkShowOSD = new DarkCheckBox
            {
                Text = Localization.Tr("ShowOSD"),
                Location = new Point(U(16), U(47)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.ShowInGameOSD,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkShowOSD.CheckedChanged += delegate
            {
                profileManager.ShowInGameOSD = chkShowOSD.Checked;
                TrySaveConfig();
            };

            chkStartup = new DarkCheckBox
            {
                Text = Localization.Tr("StartWithWindows"),
                Location = new Point(U(16), U(72)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.StartWithWindows,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkStartup.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                bool old = profileManager.StartWithWindows;
                profileManager.StartWithWindows = chkStartup.Checked;
                if (!TrySaveConfig())
                {
                    profileManager.StartWithWindows = old;
                    isUpdatingUI = true; chkStartup.Checked = old; isUpdatingUI = false;
                    return;
                }
                if (!SetStartupRegistry(chkStartup.Checked))
                {
                    profileManager.StartWithWindows = old;
                    isUpdatingUI = true; chkStartup.Checked = old; isUpdatingUI = false;
                    bool restored = TrySaveConfig();
                    SetStatus(Localization.Tr("S3StartupFailed") + (restored ? "" : " • " + Localization.Tr("S3ConfigRollback")), Color.Orange);
                }
            };

            chkColorAccuratePause = new DarkCheckBox
            {
                Text = Localization.Tr("ColorAccuratePause"),
                Location = new Point(U(16), U(97)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.ColorAccurateAutoPause,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkColorAccuratePause.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                profileManager.ColorAccurateAutoPause = chkColorAccuratePause.Checked;
                TrySaveConfig();
                ReconcileHardware("ColorAccuratePauseChanged");
            };

            chkTrayFlyout = new DarkCheckBox
            {
                Text = Localization.Tr("TrayQuickFlyoutOpt"),
                Location = new Point(U(16), U(122)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.TrayQuickFlyout,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkTrayFlyout.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                profileManager.TrayQuickFlyout = chkTrayFlyout.Checked;
                TrySaveConfig();
            };

            cardAutomation.Controls.AddRange(new Control[] { chkAutoDetect, chkShowOSD, chkStartup, chkColorAccuratePause, chkTrayFlyout });
            pnlSettings.Controls.Add(cardAutomation);

            y += U(158);

            // 3. TACTILE AUDIO FEEDBACK
            cardAudio = new ModernCardPanel
            {
                Title = Localization.Tr("SecAudio"),
                Location = new Point(U(14), y),
                Size = new Size(settingsCardWidth, U(62)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkAudioFeedback = new DarkCheckBox
            {
                Text = Localization.Tr("AudioFeedback"),
                Location = new Point(U(16), U(26)),
                Size = new Size(settingsCardWidth - U(210), U(22)),
                Checked = profileManager.AudioFeedbackEnabled,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkAudioFeedback.CheckedChanged += delegate
            {
                profileManager.AudioFeedbackEnabled = chkAudioFeedback.Checked;
                AudioFeedback.Enabled = chkAudioFeedback.Checked;
                TrySaveConfig();
                if (chkAudioFeedback.Checked)
                {
                    AudioFeedback.Play(AudioTone.ToggleOn);
                }
            };

            lblVolTitle = new Label { Text = Localization.Tr("AudioVolShort"), Location = new Point(settingsCardWidth - U(195), U(28)), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            tbAudioVolume = new DarkTrackBar
            {
                Location = new Point(settingsCardWidth - U(155), U(25)),
                Size = new Size(U(105), U(24)),
                Minimum = 0,
                Maximum = 100,
                Value = profileManager.AudioFeedbackVolume,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            lblAudioVolVal = new Label { Text = tbAudioVolume.Value + "%", Location = new Point(settingsCardWidth - U(46), U(28)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };

            DateTime lastAudioPreviewTime = DateTime.MinValue;
            tbAudioVolume.ValueChanged += delegate
            {
                int val = tbAudioVolume.Value;
                profileManager.AudioFeedbackVolume = val;
                AudioFeedback.Volume = val;
                lblAudioVolVal.Text = val + "%";
                TrySaveConfig();

                if (chkAudioFeedback.Checked)
                {
                    if ((DateTime.UtcNow - lastAudioPreviewTime).TotalMilliseconds >= 70)
                    {
                        lastAudioPreviewTime = DateTime.UtcNow;
                        AudioFeedback.Play(AudioTone.StepUp);
                    }
                }
            };

            tbAudioVolume.MouseUp += delegate
            {
                if (chkAudioFeedback.Checked)
                {
                    AudioFeedback.Play(AudioTone.StepUp);
                }
            };

            cardAudio.Controls.AddRange(new Control[] { chkAudioFeedback, lblVolTitle, tbAudioVolume, lblAudioVolVal });
            pnlSettings.Controls.Add(cardAudio);

            y += U(70);

            // 4. THEME & OPACITY
            cardAppearance = new ModernCardPanel
            {
                Title = Localization.Tr("SecAppearance"),
                Location = new Point(U(14), y),
                Size = new Size(settingsCardWidth, U(62)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblThemeTitle = new Label { Text = Localization.Tr("ThemeLabel"), Location = new Point(U(16), U(26)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold) };
            cbTheme = new DarkComboBox { Location = new Point(U(72), U(23)), Size = new Size(U(160), U(26)) };
            foreach (var t in ThemeManager.Themes) cbTheme.Items.Add(t.DisplayName);
            cbTheme.SelectedIndex = GetCurrentThemeIndex();
            cbTheme.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbTheme.SelectedIndex < 0) return;
                var selTheme = ThemeManager.Themes[cbTheme.SelectedIndex];
                ThemeManager.CurrentTheme = selTheme;
                profileManager.Theme = selTheme.Id;
                TrySaveConfig();
                ApplyTheme(selTheme);
            };

            lblOpacityTitle = new Label { Text = Localization.Tr("OpacityLabel"), Location = new Point(settingsCardWidth - U(250), U(26)), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold) };
            tbOpacity = new DarkTrackBar
            {
                Location = new Point(settingsCardWidth - U(138), U(23)),
                Size = new Size(U(88), U(24)),
                Minimum = 30,
                Maximum = 100,
                Value = Math.Max(30, Math.Min(100, profileManager.WindowOpacity)),
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 30, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            lblOpacityVal = new Label { Text = tbOpacity.Value + "%", Location = new Point(settingsCardWidth - U(46), U(26)), Size = new Size(U(42), U(20)), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold) };
            tbOpacity.ValueChanged += delegate
            {
                int val = tbOpacity.Value;
                this.Opacity = val / 100.0;
                lblOpacityVal.Text = val + "%";
                profileManager.WindowOpacity = val;
                TrySaveConfig();
            };

            cardAppearance.Controls.AddRange(new Control[] { lblThemeTitle, cbTheme, lblOpacityTitle, tbOpacity, lblOpacityVal });
            pnlSettings.Controls.Add(cardAppearance);

            y += U(78);

            // ================= TAB 2: SYSTEM (Tools + Backup + Night Schedule + Updates) =================
            int sysY = tabTop;
            cardTools = new ModernCardPanel
            {
                Title = Localization.Tr("SecTools"),
                Location = new Point(U(12), sysY),
                Size = new Size(settingsCardWidth, U(62)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            btnDiagnostics = new DarkButton
            {
                Text = Localization.Tr("DiagTitle"),
                Glyph = ButtonGlyph.Sliders,
                Location = new Point(U(16), U(22)),
                Size = new Size(Math.Max(U(110), (settingsCardWidth - U(42)) / 2), U(30)),
                Font = UiFontCache.Get("Segoe UI", 8.25f)
            };
            btnDiagnostics.Enabled = hardwareQueue != null && !isExportMatrixRequested;
            btnDiagnostics.Click += delegate
            {
                if (hardwareQueue == null || hardwareQueue.IsSealed || closingPending || closingApproved) return;
                using (var diagnostics = new HardwareDiagnosticsDialog(hardwareQueue)) diagnostics.ShowDialog(this);
            };
            btnWinDisplaySettings = new DarkButton
            {
                Text = Localization.Tr("BtnWinDisplaySettings"),
                Location = new Point(U(26) + Math.Max(U(110), (settingsCardWidth - U(42)) / 2), U(22)),
                Size = new Size(Math.Max(U(110), (settingsCardWidth - U(42)) / 2), U(30)),
                Font = UiFontCache.Get("Segoe UI", 8.25f)
            };
            btnWinDisplaySettings.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo("ms-settings:display") { UseShellExecute = true }); }
                catch (Exception ex) { Program.Log("Open Display Settings failed: " + ex.Message); }
            };
            cardTools.Controls.AddRange(new Control[] { btnDiagnostics, btnWinDisplaySettings });
            pnlSettings.Controls.Add(cardTools);
            sysY += U(70);

            // 5. BACKUP & CONFIG (System tab)
            cardBackup = new ModernCardPanel
            {
                Title = Localization.Tr("SecBackup"),
                Location = new Point(U(12), sysY),
                Size = new Size(settingsCardWidth, U(62)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            btnExportConfig = new DarkButton
            {
                Text = Localization.Tr("BtnExportConfig"),
                Glyph = ButtonGlyph.Share,
                Location = new Point(U(16), U(22)),
                Size = new Size(U(150), U(30)),
                Font = UiFontCache.Get("Segoe UI", 8.25f)
            };
            btnExportConfig.Click += OnExportConfigClick;

            btnImportConfig = new DarkButton
            {
                Text = Localization.Tr("BtnImportConfig"),
                Glyph = ButtonGlyph.Import,
                Location = new Point(U(176), U(22)),
                Size = new Size(U(150), U(30)),
                Font = UiFontCache.Get("Segoe UI", 8.25f)
            };
            btnImportConfig.Click += OnImportConfigClick;

            cardBackup.Controls.AddRange(new Control[] { btnExportConfig, btnImportConfig });
            pnlSettings.Controls.Add(cardBackup);

            sysY += U(70);

            // 6. NIGHT SHIELD SCHEDULE (opt-in time-based warmth ramp, auto-pauses in games)
            cardNightSchedule = new ModernCardPanel
            {
                Title = Localization.Tr("SecNightSchedule"),
                Location = new Point(U(12), sysY),
                Size = new Size(settingsCardWidth, U(92)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkNightSchedule = new DarkCheckBox
            {
                Text = Localization.Tr("NightScheduleEnable"),
                Location = new Point(U(16), U(22)),
                Size = new Size(settingsCardWidth - U(32), U(22)),
                Checked = profileManager.NightScheduleEnabled,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            chkNightSchedule.CheckedChanged += delegate
            {
                if (isUpdatingUI) return;
                profileManager.NightScheduleEnabled = chkNightSchedule.Checked;
                TrySaveConfig();
                SyncNightScheduleTimer();
                ReconcileHardware("NightScheduleChanged");
            };
            lblNightStart = new Label { Text = Localization.Tr("NightScheduleStart"), Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = true };
            cbNightStart = new DarkComboBox { Size = new Size(U(72), U(24)) };
            cbNightStart.Items.AddRange(new object[] { "18:00", "19:00", "20:00", "21:00", "22:00", "23:00" });
            if (cbNightStart.Items.Contains(profileManager.NightScheduleStart)) cbNightStart.SelectedItem = profileManager.NightScheduleStart;
            else cbNightStart.SelectedItem = "21:00";
            cbNightStart.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbNightStart.SelectedItem == null) return;
                profileManager.NightScheduleStart = cbNightStart.SelectedItem.ToString();
                TrySaveConfig();
                ReconcileHardware("NightScheduleChanged");
            };
            lblNightEnd = new Label { Text = Localization.Tr("NightScheduleEnd"), Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = true };
            cbNightEnd = new DarkComboBox { Size = new Size(U(72), U(24)) };
            cbNightEnd.Items.AddRange(new object[] { "05:00", "06:00", "07:00", "08:00", "09:00", "10:00" });
            if (cbNightEnd.Items.Contains(profileManager.NightScheduleEnd)) cbNightEnd.SelectedItem = profileManager.NightScheduleEnd;
            else cbNightEnd.SelectedItem = "07:00";
            cbNightEnd.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbNightEnd.SelectedItem == null) return;
                profileManager.NightScheduleEnd = cbNightEnd.SelectedItem.ToString();
                TrySaveConfig();
                ReconcileHardware("NightScheduleChanged");
            };
            lblNightWarmth = new Label { Text = Localization.Tr("NightScheduleWarmth"), Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold), AutoSize = true };
            cbNightWarmth = new DarkComboBox { Size = new Size(U(78), U(24)) };
            cbNightWarmth.Items.AddRange(new object[] { "4500K", "5000K", "5500K", "6000K" });
            string kLabel = profileManager.NightScheduleKelvin + "K";
            if (cbNightWarmth.Items.Contains(kLabel)) cbNightWarmth.SelectedItem = kLabel;
            else cbNightWarmth.SelectedItem = "5000K";
            cbNightWarmth.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbNightWarmth.SelectedItem == null) return;
                string rawK = cbNightWarmth.SelectedItem.ToString().TrimEnd('K', 'k');
                int parsedK;
                if (int.TryParse(rawK, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedK))
                {
                    profileManager.NightScheduleKelvin = Math.Max(4500, Math.Min(6500, parsedK));
                    TrySaveConfig();
                    ReconcileHardware("NightScheduleChanged");
                }
            };
            cardNightSchedule.Controls.AddRange(new Control[] { chkNightSchedule, lblNightStart, cbNightStart, lblNightEnd, cbNightEnd, lblNightWarmth, cbNightWarmth });
            pnlSettings.Controls.Add(cardNightSchedule);

            sysY += U(100);

            // ================= TAB 1: HOTKEYS =================
            cardHotkeys = new ModernCardPanel
            {
                Title = Localization.Tr("SecHotkeys"),
                Location = new Point(U(12), tabTop),
                Size = new Size(settingsCardWidth, U(192)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            string[] hkNames = new string[]
            {
                Localization.Tr("HkShortToggle"),
                Localization.Tr("HkShortNext"),
                Localization.Tr("HkShortGammaDec"),
                Localization.Tr("HkShortGammaInc"),
                Localization.Tr("HkShortContrastDec"),
                Localization.Tr("HkShortContrastInc"),
                Localization.Tr("HkShortBrightDec"),
                Localization.Tr("HkShortBrightInc")
            };

            string[] hkValues = new string[]
            {
                profileManager.Hotkeys.Toggle,
                profileManager.Hotkeys.NextPreset,
                profileManager.Hotkeys.GammaDec,
                profileManager.Hotkeys.GammaInc,
                profileManager.Hotkeys.ContrastDec,
                profileManager.Hotkeys.ContrastInc,
                profileManager.Hotkeys.BrightDec,
                profileManager.Hotkeys.BrightInc
            };

            lblHkItems = new Label[8];
            btnHkItems = new HotkeyRecorderButton[8];

            int colW = (settingsCardWidth - U(44)) / 2;
            int btnW = colW < U(245) ? U(104) : U(135);
            int lblW = Math.Max(U(60), colW - btnW - U(8));

            for (int i = 0; i < 8; i++)
            {
                int col = i < 4 ? 0 : 1;
                int row = i % 4;

                int colX = col == 0 ? U(16) : (U(16) + colW + U(12));
                int rowY = U(26) + row * U(29);

                Label lbl = new Label
                {
                    Text = hkNames[i],
                    Location = new Point(colX, rowY + U(4)),
                    Size = new Size(lblW, U(20)),
                    Font = UiFontCache.Get("Segoe UI", 8.25f),
                    ForeColor = ThemeManager.CurrentTheme.TextSecondary,
                    AutoEllipsis = true
                };
                lblHkItems[i] = lbl;
                cardHotkeys.Controls.Add(lbl);

                HotkeyRecorderButton btnHk = new HotkeyRecorderButton
                {
                    HotkeyString = hkValues[i],
                    Location = new Point(colX + lblW + U(6), rowY),
                    Size = new Size(btnW, U(25))
                };
                int idx = i;
                btnHk.HotkeyChanged += (s, newHk) =>
                {
                    OnHotkeyUpdated(idx, newHk);
                };
                btnHkItems[i] = btnHk;
                cardHotkeys.Controls.Add(btnHk);
            }

            btnResetHotkeys = new DarkButton
            {
                Text = Localization.Tr("BtnResetHotkeys"),
                Glyph = ButtonGlyph.Reset,
                Location = new Point(U(16), U(150)),
                Size = new Size(U(180), U(28)),
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnResetHotkeys.ApplyTheme(ThemeManager.CurrentTheme);
            btnResetHotkeys.Click += delegate
            {
                CommitHotkeys(new ProfileManager.HotkeyConfig());
            };
            cardHotkeys.Controls.Add(btnResetHotkeys);

            lblHkHint = new Label
            {
                Text = Localization.Tr("HkHint"),
                Location = new Point(U(206), U(155)),
                Size = new Size(Math.Max(U(100), settingsCardWidth - U(220)), U(20)),
                Font = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Italic),
                ForeColor = ThemeManager.CurrentTheme.TextMuted,
                AutoEllipsis = true
            };
            cardHotkeys.Controls.Add(lblHkHint);

            pnlSettings.Controls.Add(cardHotkeys);
            BuildUpdateCard(settingsCardWidth, sysY);
            ApplySettingsTabVisibility();
            UpdateSettingsTabStyles(ThemeManager.CurrentTheme);
            LayoutSettingsPanel();
        }

        internal void SelectSettingsTab(int idx)
        {
            activeSettingsTab = Math.Max(0, Math.Min(2, idx));
            ApplySettingsTabVisibility();
            UpdateSettingsTabStyles(ThemeManager.CurrentTheme);
            LayoutSettingsPanel();
        }

        private void ApplySettingsTabVisibility()
        {
            bool g = activeSettingsTab == 0;
            bool h = activeSettingsTab == 1;
            bool s = activeSettingsTab == 2;
            if (cardDisplay != null) cardDisplay.Visible = g;
            if (cardAutomation != null) cardAutomation.Visible = g;
            if (cardAudio != null) cardAudio.Visible = g;
            if (cardAppearance != null) cardAppearance.Visible = g;
            if (cardHotkeys != null) cardHotkeys.Visible = h;
            if (cardTools != null) cardTools.Visible = s;
            if (cardBackup != null) cardBackup.Visible = s;
            if (cardNightSchedule != null) cardNightSchedule.Visible = s;
            if (cardUpdates != null) cardUpdates.Visible = s;
        }

        private void UpdateSettingsTabStyles(ThemeDefinition theme)
        {
            if (theme == null) return;
            if (pnlSettingsTabs != null) pnlSettingsTabs.BackColor = theme.WindowBack;
            DarkButton[] tabs = { btnSettingsTabGeneral, btnSettingsTabHotkeys, btnSettingsTabSystem };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null || tabs[i].IsDisposed) continue;
                tabs[i].ApplyTheme(theme);
                if (i == activeSettingsTab)
                {
                    tabs[i].BorderColor = theme.Accent;
                    tabs[i].ForeColor = UiContrast.Readable(theme.Accent, tabs[i].NormalColor);
                    tabs[i].NormalColor = theme.IsDark ? Color.FromArgb(24, 34, 54) : Color.FromArgb(224, 236, 255);
                }
            }
        }

        private void LayoutSettingsPanel()
        {
            if (pnlSettings == null || pnlSettings.IsDisposed || compactMode) return;
            ApplySettingsTabVisibility();
            int scrollY = pnlSettings.AutoScroll ? pnlSettings.AutoScrollPosition.Y : 0;
            int contentH = 0;
            foreach (Control card in pnlSettings.Controls)
            {
                if (!card.Visible) continue;
                int relBottom = card.Bottom - scrollY;
                if (relBottom > contentH) contentH = relBottom;
            }
            contentH += U(10);
            int usableW = UiFontCache.BeginVerticalLayout(pnlSettings, contentH, layoutDpi);
            int cardW = Math.Max(U(260), usableW - U(24));
            if (pnlSettingsTabs != null && !pnlSettingsTabs.IsDisposed)
            {
                pnlSettingsTabs.SetBounds(U(12), U(8) + scrollY, cardW, U(30));
                int tGap = U(6);
                int tW = Math.Max(U(70), (cardW - tGap * 2) / 3);
                if (btnSettingsTabGeneral != null) btnSettingsTabGeneral.SetBounds(0, 0, tW, U(30));
                if (btnSettingsTabHotkeys != null) btnSettingsTabHotkeys.SetBounds(tW + tGap, 0, tW, U(30));
                if (btnSettingsTabSystem != null) btnSettingsTabSystem.SetBounds((tW + tGap) * 2, 0, Math.Max(U(70), cardW - (tW + tGap) * 2), U(30));
            }
            foreach (Control card in pnlSettings.Controls)
            {
                if (card is ModernCardPanel)
                {
                    card.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    card.Left = U(12);
                    card.Width = cardW;
                }
            }
            LayoutSettingsCards();
            UiFontCache.EndVerticalLayout(pnlSettings, contentH);
            if (ThemeManager.CurrentTheme != null) UiFontCache.ApplyScrollTheme(pnlSettings, ThemeManager.CurrentTheme.IsDark);
        }

        private void ThemeNightScheduleCard(ThemeDefinition t)
        {
            if (cardNightSchedule == null || t == null) return;
            cardNightSchedule.ApplyTheme(t);
            if (chkNightSchedule != null) chkNightSchedule.ApplyTheme(t);
            foreach (Label l in new[] { lblNightStart, lblNightEnd, lblNightWarmth })
                if (l != null) l.ForeColor = t.TextSecondary;
            foreach (DarkComboBox cb in new[] { cbNightStart, cbNightEnd, cbNightWarmth })
                if (cb != null) cb.ApplyTheme(t);
        }

        private void PopulateDisplayTargetCombo()
        {
            if (cbDisplayTarget == null || cbDisplayTarget.IsDisposed) return;
            bool prev = isUpdatingUI;
            isUpdatingUI = true;
            try
            {
                displayTargetDevices.Clear();
                cbDisplayTarget.Items.Clear();
                cbDisplayTarget.Items.Add(Localization.Tr("DisplayTargetGame"));
                cbDisplayTarget.Items.Add(Localization.Tr("DisplayTargetAll"));
                List<DisplayEndpointInfo> displays = GammaEngine.GetActiveDisplaysInfo();
                int selectedIdx = profileManager.DisplayTargetMode == 1 ? 1 : 0;
                for (int i = 0; i < displays.Count; i++)
                {
                    DisplayEndpointInfo ep = displays[i];
                    displayTargetDevices.Add(ep.DeviceName);
                    cbDisplayTarget.Items.Add(ep.FormatLabel(true));
                    if (profileManager.DisplayTargetMode == 2 &&
                        string.Equals(ep.DeviceName, profileManager.PinnedDisplayDevice, StringComparison.OrdinalIgnoreCase))
                        selectedIdx = 2 + i;
                }
                if (cbDisplayTarget.Items.Count > 0)
                    cbDisplayTarget.SelectedIndex = Math.Max(0, Math.Min(cbDisplayTarget.Items.Count - 1, selectedIdx));
            }
            finally { isUpdatingUI = prev; }
        }

        private void LayoutSettingsCards()
        {
            if (cardDisplay != null && !cardDisplay.IsDisposed && lblDisplayTarget != null && cbDisplayTarget != null)
            {
                int dtLeft = Math.Max(U(145), lblDisplayTarget.Right + U(10));
                cbDisplayTarget.SetBounds(dtLeft, U(20), Math.Max(U(140), cardDisplay.Width - dtLeft - U(16)), U(26));
            }
            if (cardNightSchedule != null && !cardNightSchedule.IsDisposed && lblNightStart != null && cbNightStart != null &&
                lblNightEnd != null && cbNightEnd != null && lblNightWarmth != null && cbNightWarmth != null)
            {
                int cw = cardNightSchedule.Width;
                int x = U(16), yRow = U(54);
                int wLbl1 = TextRenderer.MeasureText(lblNightStart.Text, lblNightStart.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                int wLbl2 = TextRenderer.MeasureText(lblNightEnd.Text, lblNightEnd.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                int wLbl3 = TextRenderer.MeasureText(lblNightWarmth.Text, lblNightWarmth.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                int gapLbl = U(4), gapGrp = U(10);
                int avail = Math.Max(U(180), cw - U(32) - wLbl1 - wLbl2 - wLbl3 - gapLbl * 3 - gapGrp * 2);
                int cbW = Math.Max(U(64), Math.Min(U(86), avail / 3));
                lblNightStart.Location = new Point(x, yRow + U(4)); x += wLbl1 + gapLbl;
                cbNightStart.SetBounds(x, yRow, cbW, U(24)); x += cbW + gapGrp;
                lblNightEnd.Location = new Point(x, yRow + U(4)); x += wLbl2 + gapLbl;
                cbNightEnd.SetBounds(x, yRow, cbW, U(24)); x += cbW + gapGrp;
                lblNightWarmth.Location = new Point(x, yRow + U(4)); x += wLbl3 + gapLbl;
                cbNightWarmth.SetBounds(x, yRow, Math.Max(U(64), Math.Min(U(86), cw - U(16) - x)), U(24));
            }
            if (cardAudio != null && !cardAudio.IsDisposed && lblVolTitle != null && tbAudioVolume != null && lblAudioVolVal != null && chkAudioFeedback != null)
            {
                int cw = cardAudio.Width;
                lblAudioVolVal.Location = new Point(cw - U(42), U(28));
                tbAudioVolume.SetBounds(cw - U(126), U(25), U(80), U(24));
                int volTextW = TextRenderer.MeasureText(lblVolTitle.Text, lblVolTitle.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                int volLeft = cw - U(132) - volTextW;
                lblVolTitle.Location = new Point(volLeft, U(28));
                chkAudioFeedback.Width = Math.Max(U(120), volLeft - chkAudioFeedback.Left - U(6));
            }
            if (cardAppearance != null && !cardAppearance.IsDisposed && lblThemeTitle != null && cbTheme != null && lblOpacityTitle != null && tbOpacity != null && lblOpacityVal != null)
            {
                int cw = cardAppearance.Width;
                lblOpacityVal.Location = new Point(cw - U(46), U(26));
                tbOpacity.Location = new Point(cw - U(138), U(23));
                int opTextW = TextRenderer.MeasureText(lblOpacityTitle.Text, lblOpacityTitle.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                int opLeft = cw - U(146) - opTextW;
                lblOpacityTitle.Location = new Point(opLeft, U(26));
                int themeLeft = Math.Max(U(72), lblThemeTitle.Right + U(8));
                int themeW = Math.Max(U(105), Math.Min(U(160), opLeft - themeLeft - U(12)));
                cbTheme.SetBounds(themeLeft, U(23), themeW, U(26));
            }
            if (btnDiagnostics != null && !btnDiagnostics.IsDisposed && btnWinDisplaySettings != null && !btnWinDisplaySettings.IsDisposed && cardTools != null)
            {
                int halfT = Math.Max(U(110), (cardTools.Width - U(42)) / 2);
                btnDiagnostics.SetBounds(U(16), U(22), halfT, U(30));
                btnWinDisplaySettings.SetBounds(U(26) + halfT, U(22), halfT, U(30));
            }
            if (btnExportConfig != null && !btnExportConfig.IsDisposed && btnImportConfig != null && !btnImportConfig.IsDisposed && cardBackup != null)
            {
                int halfB = Math.Max(U(110), (cardBackup.Width - U(42)) / 2);
                btnExportConfig.SetBounds(U(16), U(22), halfB, U(30));
                btnImportConfig.SetBounds(U(26) + halfB, U(22), halfB, U(30));
            }
            if (cardHotkeys != null && !cardHotkeys.IsDisposed && lblHkItems != null && btnHkItems != null)
            {
                int cw = cardHotkeys.Width;
                int edge = U(12), midGap = U(10), innerGap = U(6);
                int colW = Math.Max(U(180), (cw - 2 * edge - midGap) / 2);
                for (int col = 0; col < 2; col++)
                {
                    int start = col * 4;
                    int maxLbl = U(64);
                    int maxBtn = col == 1 ? U(114) : U(94);
                    for (int i = start; i < start + 4; i++)
                    {
                        if (lblHkItems[i] != null)
                        {
                            int tw = TextRenderer.MeasureText(lblHkItems[i].Text, lblHkItems[i].Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                            if (tw + U(4) > maxLbl) maxLbl = tw + U(4);
                        }
                        if (btnHkItems[i] != null)
                        {
                            int bw = TextRenderer.MeasureText(btnHkItems[i].Text, btnHkItems[i].Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + U(12);
                            if (bw > maxBtn) maxBtn = bw;
                        }
                    }
                    int btnW = Math.Min(U(135), Math.Max(maxBtn, colW - maxLbl - innerGap));
                    if (colW - btnW - innerGap < maxLbl)
                        btnW = Math.Max(maxBtn, colW - maxLbl - innerGap);
                    btnW = Math.Min(colW - U(64) - innerGap, btnW);
                    int lblW = Math.Max(U(64), colW - btnW - innerGap);
                    int colX = col == 0 ? edge : (edge + colW + midGap);
                    for (int row = 0; row < 4; row++)
                    {
                        int idx = start + row;
                        if (lblHkItems[idx] == null || btnHkItems[idx] == null) continue;
                        int rowY = U(26) + row * U(29);
                        lblHkItems[idx].SetBounds(colX, rowY + U(4), lblW, U(20));
                        btnHkItems[idx].SetBounds(colX + lblW + innerGap, rowY, btnW, U(25));
                    }
                }
                if (btnResetHotkeys != null && lblHkHint != null)
                {
                    int hkGlyphPad = btnResetHotkeys.Glyph != ButtonGlyph.None ? U(20) : 0;
                    int reqBtnW = TextRenderer.MeasureText(btnResetHotkeys.Text, btnResetHotkeys.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + U(22) + hkGlyphPad;
                    btnResetHotkeys.SetBounds(edge, U(150), Math.Max(U(140), Math.Min(U(230), reqBtnW)), U(28));
                    int hintLeft = btnResetHotkeys.Right + U(10);
                    lblHkHint.AutoEllipsis = false;
                    lblHkHint.SetBounds(hintLeft, U(148), Math.Max(U(80), cw - hintLeft - edge), U(32));
                }
            }
        }

        private void OnHotkeyUpdated(int index, string newHk)
        {
            CommitHotkeys(HotkeyManager.WithText(profileManager.Hotkeys,index,newHk));
        }

        private void CommitHotkeys(ProfileManager.HotkeyConfig next)
        {
            var old = profileManager.Hotkeys;
            profileManager.Hotkeys = next;
            if (!TrySaveConfig())
            {
                profileManager.Hotkeys = old;
                RefreshHotkeyStatus();
                return;
            }
            if (!isExportMatrixRequested) hotkeyManager.RegisterAll(next);
            RefreshHotkeyStatus();
            bool all = hotkeyManager.RegisteredCount == 8;
            AudioFeedback.Play(all ? AudioTone.StepUp : AudioTone.Reset);
            SetStatus(all ? Localization.Tr("HotkeyAllRegistered") : Localization.Tr("HotkeyReviewWarning"),
                all ? ThemeManager.CurrentTheme.Accent : Color.Orange);
        }

        private string HotkeyDisplay(int index)
        {
            var values = HotkeyManager.Texts(profileManager.Hotkeys);
            HotkeyRegistrationResult result;
            if (hotkeyManager != null && hotkeyManager.Results.TryGetValue(index+1,out result) && !result.Success)
                return "—";
            return values[index];
        }

        private void RefreshHotkeyStatus()
        {
            if (hotkeyManager == null || profileManager == null) return;
            var values = HotkeyManager.Texts(profileManager.Hotkeys);
            if (btnHkItems != null)
            {
                for (int i=0;i<btnHkItems.Length;i++)
                {
                    var b = btnHkItems[i];
                    if (b == null || b.IsDisposed) continue;
                    HotkeyRegistrationResult r;
                    bool failed = hotkeyManager.Results.TryGetValue(i+1,out r) && !r.Success;
                    b.RegistrationWarning = failed;
                    b.HotkeyString = values[i];
                    string message = failed ? Localization.Tr(r.Failure) +
                        (r.Win32ErrorCode != 0 ? " (" + r.Win32ErrorCode + ")" : "") : values[i];
                    b.AccessibleName = lblHkItems[i].Text + ": " + b.Text;
                    b.AccessibleDescription = message;
                    if (presentationToolTips != null) presentationToolTips.SetToolTip(b,message);
                }
            }
            if (lblHkHint != null && !lblHkHint.IsDisposed)
            {
                lblHkHint.Text = hotkeyManager.Results.Count == 8 && hotkeyManager.RegisteredCount != 8 ?
                    Localization.Tr("HotkeyReviewWarning") : Localization.Tr("HkHint");
                if (presentationToolTips != null) presentationToolTips.SetToolTip(lblHkHint,lblHkHint.Text);
            }
            UpdateQuickTelemetry();
            RefreshCompactValues();
        }

        private void SwitchView(bool showSettings)
        {
            infoView = false;
            isSettingsView = showSettings && !compactMode;
            RefreshPresentationView();
            if (isSettingsView && pnlSettings != null && pnlSettings.IsHandleCreated)
            {
                try { SetWindowTheme(pnlSettings.Handle, ThemeManager.CurrentTheme.IsDark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
            }
        }

        private int GetCurrentThemeIndex()
        {
            for (int i = 0; i < ThemeManager.Themes.Count; i++)
            {
                if (string.Equals(ThemeManager.Themes[i].Id, profileManager.Theme, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return 0;
        }

    }
}
