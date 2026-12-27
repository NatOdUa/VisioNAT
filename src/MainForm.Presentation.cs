using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace VisioNAT
{
    public partial class MainForm
    {
        private UiPresentation uiPresentation;
        private Size fullClientSize;
        private bool compactMode, infoView, changingPresentation, syncingCompact;
        private DoubleBufferedPanel pnlCompact, pnlInfo;
        private ModernCardPanel compactProfileCard, compactTuningCard, compactActionCard, infoCard;
        private Label compactGameLabel, compactPresetLabel, compactTarget, compactActive, compactHotkeys;
        private DarkComboBox compactGames, compactPresets;
        private DarkTrackBar[] compactSliders;
        private DarkButton[] compactSliderResets;
        private Label[] compactSliderNames, compactSliderValues;
        private DarkButton btnMode, compactMaster, compactRestore, compactSave, compactReset, compactAddGame, compactAddPreset;
        private Label infoTitle, infoDescription, infoMeta, infoUnavailable;
        private Panel infoLogo;
        private DarkButton[] infoActions;
        private string lastStatus;
        private string lastStatusKey;
        private Color lastStatusColor;
        private bool uiPrefsFailed;
        private ToolTip presentationToolTips;
        private float layoutScale = 1f;

        private int layoutDpi = 96;
        private bool dpiReflowQueued;
        private int pendingDpi;
        private Rectangle pendingDpiBounds;
        private int U(int n) { return (int)Math.Round(n * (double)layoutScale, MidpointRounding.AwayFromZero); }
        private int Logical(int n) { return DpiGeometry.Logical(n, layoutDpi); }
        private int LayoutScrollBarWidth { get { return DpiGeometry.ScrollBar(layoutDpi); } }

        private void SetLayoutDpi(int dpi)
        {
            layoutDpi = DpiGeometry.ClampDpi(dpi);
            layoutScale = layoutDpi / 96f; // also exposed by existing UI regression tests
        }

        private bool HandleMonitorDpiChange(ref Message m)
        {
            if (!DpiGeometry.IsPerMonitorV2 || uiPresentation == null || pnlCompact == null ||
                IsDisposed || Disposing || m.LParam == IntPtr.Zero) return false;
            int dpi = (int)(m.WParam.ToInt64() & 0xffff);
            if (dpi < 96 || dpi > 480) return false;
            var rect = (DpiGeometry.NativeRect)System.Runtime.InteropServices.Marshal.PtrToStructure(
                m.LParam, typeof(DpiGeometry.NativeRect));
            pendingDpi = dpi;
            pendingDpiBounds = rect.Rectangle;
            QueueDpiReflow();
            // Explicit manual geometry: do not let WinForms apply a second scale.
            m.Result = IntPtr.Zero;
            return true;
        }

        private void QueueDpiReflow()
        {
            if (dpiReflowQueued) return;
            dpiReflowQueued = true;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    int dpi = pendingDpi;
                    Rectangle target = pendingDpiBounds;
                    pendingDpi = 0;
                    try
                    {
                        if (!IsDisposed && !Disposing && !closingPending && !closingApproved)
                            ReflowForDpi(dpi, target);
                    }
                    finally
                    {
                        dpiReflowQueued = false;
                        if (pendingDpi != 0 && !IsDisposed && !Disposing && !closingPending && !closingApproved)
                            QueueDpiReflow();
                    }
                });
            }
            catch (InvalidOperationException) { dpiReflowQueued = false; pendingDpi = 0; }
        }

        private void ConfigureComboRows(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                var combo = child as DarkComboBox;
                if (combo != null) { combo.LayoutDpi = layoutDpi; combo.ItemHeight = U(22); }
                var track = child as DarkTrackBar;
                if (track != null) track.LayoutDpi = layoutDpi;
                var check = child as DarkCheckBox;
                if (check != null) check.LayoutDpi = layoutDpi;
                if (child.HasChildren) ConfigureComboRows(child);
            }
        }

        private void ReflowForDpi(int dpi, Rectangle suggestedBounds)
        {
            if (dpi == layoutDpi) return;
            // Preserve physical position (including negative monitor coordinates),
            // canonical editor values, selected view and logical window sizes.
            int oldDpi = layoutDpi;
            Point settingsScroll = pnlSettings == null ? Point.Empty : pnlSettings.AutoScrollPosition;
            Point dashScroll = pnlDashboard == null ? Point.Empty : pnlDashboard.AutoScrollPosition;
            Point compactScroll = pnlCompact == null ? Point.Empty : pnlCompact.AutoScrollPosition;
            Point infoScroll = pnlInfo == null ? Point.Empty : pnlInfo.AutoScrollPosition;
            SuspendLayout();
            changingPresentation = true;
            try
            {
                SetLayoutDpi(dpi);
                Rectangle area = Screen.FromRectangle(suggestedBounds).WorkingArea;
                MinimumSize = new Size(Math.Min(U(compactMode ? 380 : 540), area.Width),
                    Math.Min(U(compactMode ? 420 : 640), area.Height));
                if (WindowState == FormWindowState.Normal)
                    Bounds = UiPresentation.Fit(suggestedBounds, area);
                UpdateLocalizedTexts();
            }
            finally { changingPresentation = false; ResumeLayout(false); }
            RefreshPresentationView();
            RestoreScroll(pnlSettings, settingsScroll, oldDpi);
            RestoreScroll(pnlDashboard, dashScroll, oldDpi);
            RestoreScroll(pnlCompact, compactScroll, oldDpi);
            RestoreScroll(pnlInfo, infoScroll, oldDpi);
            Program.Log("DPI reflow: " + oldDpi + " -> " + layoutDpi + ", client=" + ClientSize.Width + "x" + ClientSize.Height);
        }

        private void RestoreScroll(ScrollableControl panel, Point previous, int oldDpi)
        {
            if (panel != null && !panel.IsDisposed)
                panel.AutoScrollPosition = new Point(U(DpiGeometry.Logical(-previous.X, oldDpi)),
                    U(DpiGeometry.Logical(-previous.Y, oldDpi)));
        }

        private static string UiPrefPath { get { return Program.ConfigPath + ".ui"; } }

        private void LoadPresentation()
        {
            SetLayoutDpi(DpiGeometry.ForWindow(this));
            fullClientSize = new Size(Math.Max(540, Logical(ClientSize.Width)), Math.Max(640, Logical(ClientSize.Height)));
            uiPresentation = isExportMatrixRequested ? new UiPresentation() : UiPresentation.Read(UiPrefPath);
            compactMode = !isExportMatrixRequested && uiPresentation.Compact;
            if (!isExportMatrixRequested) ApplyPresentationSize();
        }

        private void ApplyPresentationSize()
        {
            changingPresentation = true;
            try
            {
                Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
                int minW = compactMode ? U(380) : U(540);
                int minH = compactMode ? U(420) : U(640);
                MinimumSize = new Size(Math.Min(minW, area.Width), Math.Min(minH, area.Height));
                Size desired = compactMode ? new Size(U(uiPresentation.Width), U(uiPresentation.Height)) : new Size(U(fullClientSize.Width), U(fullClientSize.Height));
                int frameW = Width - ClientSize.Width, frameH = Height - ClientSize.Height;
                ClientSize = new Size(Math.Max(1, Math.Min(desired.Width, area.Width - frameW)),
                    Math.Max(1, Math.Min(desired.Height, area.Height - frameH)));
                KeepWindowOnScreen();
            }
            finally { changingPresentation = false; }
        }

        private void KeepWindowOnScreen()
        {
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            if (!area.Contains(Bounds))
            {
                MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
                Bounds = UiPresentation.Fit(Bounds, area);
            }
        }

        private void TogglePresentation()
        {
            if (uiPresentation == null || configImportPending || closingPending || closingApproved) return;
            RememberPresentationSize();
            compactMode = !compactMode;
            uiPresentation.Compact = compactMode;
            infoView = false; isSettingsView = false;
            ApplyPresentationSize();
            RefreshPresentationView();
            SavePresentationPreference();
            btnNavDashboard.Focus();
        }

        private void RememberPresentationSize()
        {
            if (uiPresentation == null || changingPresentation || dpiReflowQueued || isExportMatrixRequested || WindowState != FormWindowState.Normal) return;
            if (compactMode)
            {
                uiPresentation.Width = Math.Max(380, Math.Min(1200, Logical(ClientSize.Width)));
                uiPresentation.Height = Math.Max(420, Math.Min(1600, Logical(ClientSize.Height)));
            }
            else fullClientSize = new Size(Logical(ClientSize.Width), Logical(ClientSize.Height));
        }

        private void SavePresentationPreference()
        {
            if (uiPresentation == null || isExportMatrixRequested || changingPresentation) return;
            uiPrefsFailed = !uiPresentation.Save(UiPrefPath);
            RefreshStatusLabel();
        }

        private void SaveWindowGeometry()
        {
            if (uiPresentation == null || changingPresentation || dpiReflowQueued || isExportMatrixRequested || WindowState != FormWindowState.Normal) return;
            RememberPresentationSize();
            SavePresentationPreference();
            if (!compactMode && profileManager != null && !profileManager.ConfigWriteBlocked)
            {
                profileManager.WindowWidth = fullClientSize.Width;
                profileManager.WindowHeight = fullClientSize.Height;
                TrySaveConfig();
            }
        }

        private Label PresentationLabel(string text, bool strong)
        {
            return new Label { Text = text, Font = UiFontCache.Get("Segoe UI", strong ? 9f : 8.5f,
                strong ? FontStyle.Bold : FontStyle.Regular), TextAlign = ContentAlignment.MiddleLeft };
        }

        private DarkButton PresentationButton(string key, Action action)
        {
            var b = new DarkButton { Text = Localization.Tr(key), Font = UiFontCache.Get("Segoe UI", 9f),
                AccessibleRole = AccessibleRole.PushButton };
            b.Click += delegate { action(); };
            return b;
        }

        private void BuildPresentationViews()
        {
            if (presentationToolTips != null) presentationToolTips.Dispose();
            presentationToolTips = new ToolTip { ShowAlways = true, AutoPopDelay = 12000 };
            pnlCompact = new DoubleBufferedPanel { Name = "pnlCompact", AutoScroll = false, Visible = false };
            compactProfileCard = new ModernCardPanel();
            compactTuningCard = new ModernCardPanel();
            compactActionCard = new ModernCardPanel();
            compactGameLabel = PresentationLabel(Localization.Tr("GameLabel"), true);
            compactPresetLabel = PresentationLabel(Localization.Tr("PresetLabel"), true);
            compactTarget = PresentationLabel("", false);
            compactActive = PresentationLabel("", true);
            compactHotkeys = PresentationLabel("", false);
            compactHotkeys.Font = UiFontCache.Get("Segoe UI", 8f);
            compactGames = new DarkComboBox { AccessibleName = compactGameLabel.Text, Name = "compactGames" };
            compactPresets = new DarkComboBox { AccessibleName = compactPresetLabel.Text, Name = "compactPresets" };
            compactAddGame = new DarkButton
            {
                Name = "compactAddGame",
                Text = "",
                Glyph = ButtonGlyph.Plus,
                IconOnly = true,
                Cursor = Cursors.Hand,
                AccessibleRole = AccessibleRole.PushButton,
                AccessibleName = Localization.Tr("BtnBrowseGame")
            };
            compactAddGame.Click += delegate
            {
                if (configImportPending || closingPending || closingApproved || profileManager.ConfigWriteBlocked) return;
                ContextMenu addMenu = new ContextMenu();
                addMenu.MenuItems.Add(Localization.Tr("BtnBrowseGame"), delegate { OnBrowseGameClick(compactAddGame, EventArgs.Empty); RefreshCompactLists(); });
                addMenu.MenuItems.Add(Localization.Tr("BtnAddGame"), delegate { OnAddActiveGameClick(compactAddGame, EventArgs.Empty); });
                addMenu.MenuItems.Add(Localization.Tr("BtnScanGames"), delegate { OnScanGamesClick(compactAddGame, EventArgs.Empty); RefreshCompactLists(); });
                addMenu.Show(compactAddGame, new Point(0, compactAddGame.Height));
            };
            compactAddPreset = new DarkButton
            {
                Name = "compactAddPreset",
                Text = "",
                Glyph = ButtonGlyph.Plus,
                IconOnly = true,
                Cursor = Cursors.Hand,
                AccessibleRole = AccessibleRole.PushButton,
                AccessibleName = Localization.Tr("BtnAddPreset")
            };
            compactAddPreset.Click += delegate
            {
                if (configImportPending || closingPending || closingApproved || profileManager.ConfigWriteBlocked || currentGame == null) return;
                OnAddPresetClick(compactAddPreset, EventArgs.Empty);
                RefreshCompactLists();
            };
            compactGames.SelectionChangeCommitted += delegate
            {
                if (syncingCompact || !compactMode || compactGames.SelectedIndex < 0 ||
                    compactGames.SelectedIndex >= profileManager.Games.Count || configImportPending || closingPending || closingApproved) return;
                isUpdatingUI = true;
                cbGames.SelectedIndex = compactGames.SelectedIndex;
                isUpdatingUI = false;
                SelectGame(profileManager.Games[compactGames.SelectedIndex]);
            };
            compactPresets.SelectionChangeCommitted += delegate
            {
                if (syncingCompact || !compactMode || currentGame == null || compactPresets.SelectedIndex < 0 ||
                    compactPresets.SelectedIndex >= currentGame.Presets.Count) return;
                SelectPresetFromUi(currentGame, currentGame.Presets[compactPresets.SelectedIndex]);
            };
            compactGames.TabIndex = 0; compactAddGame.TabIndex = 1; compactPresets.TabIndex = 2; compactAddPreset.TabIndex = 3;
            compactProfileCard.Controls.AddRange(new Control[] { compactActive, compactTarget, compactGameLabel, compactPresetLabel,
                compactGames, compactAddGame, compactPresets, compactAddPreset });

            compactSliders = new DarkTrackBar[4];
            compactSliderResets = new DarkButton[4];
            compactSliderNames = new Label[4];
            compactSliderValues = new Label[4];
            DarkTrackBar[] originals = { tbGamma, tbBrightness, tbContrast, tbShadowBoost };
            int[] defaults = { 100, 50, 50, 0 };
            string[] names = { "GammaLabel", "BrightnessLabel", "ContrastLabel", "ShadowBoostShort" };
            for (int i = 0; i < 4; i++)
            {
                DarkTrackBar original = originals[i];
                int defVal = defaults[i];
                var slider = new DarkTrackBar { Minimum = original.Minimum, Maximum = original.Maximum,
                    Value = original.Value, AccessibleName = Localization.Tr(names[i]),
                    AccessibleValueFormatter = original.AccessibleValueFormatter,
                    AccessibleValueParser = original.AccessibleValueParser,
                    Name = "compactSlider" + i };
                slider.ValueChanged += delegate
                {
                    if (syncingCompact || !compactMode || closingPending || closingApproved || configImportPending) return;
                    original.Value = slider.Value;
                };
                slider.TabIndex = i;
                var resetBtn = new DarkButton
                {
                    Text = "↺",
                    Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Name = "compactSliderReset" + i,
                    AccessibleName = Localization.Tr("UiReset") + ": " + Localization.Tr(names[i]).TrimEnd(':', ' ')
                };
                resetBtn.Click += delegate
                {
                    if (closingPending || closingApproved || configImportPending) return;
                    if (original.Value != defVal) { original.Value = defVal; AudioFeedback.Play(AudioTone.Reset); }
                };
                compactSliders[i] = slider;
                compactSliderResets[i] = resetBtn;
                compactSliderNames[i] = PresentationLabel(Localization.Tr(names[i]), true);
                compactSliderValues[i] = PresentationLabel("", true);
                compactSliderValues[i].TextAlign = ContentAlignment.MiddleRight;
                compactTuningCard.Controls.AddRange(new Control[] { compactSliderNames[i], slider, resetBtn, compactSliderValues[i] });
            }
            compactMaster = PresentationButton("MasterOff", delegate { HandleHotkey(HotkeyManager.HK_TOGGLE); });
            compactMaster.Glyph = ButtonGlyph.Power;
            compactRestore = PresentationButton("UiRestore", RestoreFromUi);
            compactRestore.Glyph = ButtonGlyph.Restore;
            compactSave = PresentationButton("BtnSavePreset", delegate { OnSavePresetClick(compactSave, EventArgs.Empty); });
            compactSave.Glyph = ButtonGlyph.Save;
            compactReset = PresentationButton("UiReset", ResetPreviewSliders);
            compactReset.Glyph = ButtonGlyph.Reset;
            compactActionCard.Controls.AddRange(new Control[] { compactSave, compactReset, compactHotkeys });
            pnlStatus.Controls.AddRange(new Control[] { compactMaster, compactRestore });
            compactProfileCard.TabIndex = 0; compactTuningCard.TabIndex = 1; compactActionCard.TabIndex = 2;
            compactMaster.TabIndex = 0; compactRestore.TabIndex = 1; compactSave.TabIndex = 2; compactReset.TabIndex = 3;
            pnlCompact.Controls.AddRange(new Control[] { compactProfileCard, compactTuningCard, compactActionCard });

            pnlInfo = new DoubleBufferedPanel { Name = "pnlInfo", AutoScroll = false, Visible = false };
            infoCard = new ModernCardPanel();
            infoTitle = PresentationLabel("VisioNAT " + BuildInfo.InformationalVersion, true);
            pnlInfo.AccessibleName = Localization.Tr("UiInfo");
            infoTitle.Font = UiFontCache.Get("Segoe UI", 15f, FontStyle.Bold);
            infoDescription = PresentationLabel(Localization.Tr("SupportDesc"), false);
            infoMeta = PresentationLabel("NAT (nertyog)  •  nat.od.ua  •  MIT", true);
            infoUnavailable = PresentationLabel(ProjectInfo.IsAllowedLink(ProjectInfo.Website) ? ProjectInfo.ContactEmail :
                Localization.Tr("ProjectUnconfigured"), false);
            infoActions = new DarkButton[]
            {
                InfoLink("ProjectWebsite", ProjectInfo.LocalizedWebsite(Localization.CurrentLanguage)),
                InfoLink("ProjectSource", ProjectInfo.Repository),
                InfoLink("ProjectDocs", ProjectInfo.LocalizedDocs(Localization.CurrentLanguage)),
                InfoLink("ProjectIssues", ProjectInfo.Issues),
                InfoLink("ProjectSupport", ProjectInfo.LocalizedSupport(Localization.CurrentLanguage)),
                PresentationButton("UiCopyDiagnostic", CopyPublicDiagnostic),
                PresentationButton("UiSupportOfflineBtn", delegate
                {
                    using (var dlg = new SupportDialog(ThemeManager.CurrentTheme)) dlg.ShowDialog(this);
                })
            };
            infoActions[6].Font = UiFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            infoLogo = new Panel { TabStop = false };
            infoLogo.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (Icon != null) e.Graphics.DrawIcon(Icon, infoLogo.ClientRectangle);
            };
            infoCard.Controls.Add(infoLogo);
            infoCard.Controls.AddRange(new Control[] { infoTitle, infoDescription, infoMeta, infoUnavailable });
            for (int i=0;i<infoActions.Length;i++) infoActions[i].TabIndex=i;
            infoCard.Controls.AddRange(infoActions);
            pnlInfo.Controls.Add(infoCard);
            Controls.Add(pnlCompact);
            Controls.Add(pnlInfo);
            foreach (Control control in new Control[] { btnMode, btnSupport, compactMaster, compactSave, compactReset, compactRestore,
                btnScanGames, btnBrowseGame, btnAddCurrentGame })
                if (control != null) presentationToolTips.SetToolTip(control, control.Text);
            if (btnResetAll != null) presentationToolTips.SetToolTip(btnResetAll, Localization.Tr("UiReset"));
            foreach (var b in new[] { btnResetGamma, btnResetBrightness, btnResetContrast, btnResetShadow })
                if (b != null) presentationToolTips.SetToolTip(b, b.AccessibleName);
            if (compactSliderResets != null)
                foreach (var b in compactSliderResets)
                    if (b != null) presentationToolTips.SetToolTip(b, b.AccessibleName);
            RefreshCompactLists();
            RefreshPresentationView();
        }

        private DarkButton InfoLink(string key, string url)
        {
            DarkButton b = PresentationButton(key, delegate { OpenUpdateLink(url); });
            b.Enabled = ProjectInfo.IsAllowedLink(url);
            return b;
        }

        private void CopyPublicDiagnostic()
        {
            // Deliberately omit profile names, paths, host/user names, display IDs,
            // local addresses, wallet data, logs, and recovery ramps.
            string safe = "VisioNAT " + BuildInfo.InformationalVersion + "\nOS: " + Environment.OSVersion.Version +
                "\nProcess: " + (Environment.Is64BitProcess ? "64-bit" : "32-bit") +
                "\nDisplays: " + Screen.AllScreens.Length + "\nUI: " + (compactMode ? "compact" : "full") +
                "\nMaster requested: " + (isToggledEnabled ? "ON" : "OFF") +
                "\nConfiguration review: " + (profileManager.ConfigWriteBlocked ? "required" : "no");
            try { Clipboard.SetText(safe); SetStatus(Localization.Tr("ProjectCopied"), ThemeManager.CurrentTheme.TextSecondary); }
            catch { SetStatus(Localization.Tr("UiCopyFailed"), Color.Orange); }
        }

        private void RestoreFromUi()
        {
            if (configImportPending || closingPending || closingApproved || isExportMatrixRequested) return;
            DisableMasterAndPersist();
            UpdateMasterToggleButton();
            ReconcileHardware("TrayRestore");
            RebuildTrayMenu();
        }

        private void ResetPreviewSliders()
        {
            if (configImportPending || closingPending || closingApproved) return;
            isUpdatingUI = true;
            try { tbGamma.Value = 100; tbBrightness.Value = 50; tbContrast.Value = 50; if (tbShadowBoost != null) tbShadowBoost.Value = 0; selectedCurveMode = 0; }
            finally { isUpdatingUI = false; }
            UpdateCurveButtonStyles();
            ApplySlidersLive();
            AudioFeedback.Play(AudioTone.Reset);
        }

        private void SelectPresetFromUi(GameProfile game, ColorPreset preset)
        {
            if (game == null || game != currentGame || preset == null || !game.Presets.Contains(preset) ||
                configImportPending || closingPending || closingApproved) { RefreshCompactLists(); return; }
            string previous = game.SelectedPresetName;
            game.SelectedPresetName = preset.Name;
            if (!TrySaveConfig())
            {
                game.SelectedPresetName = previous;
                RebuildPresetPills(game);
                return;
            }
            ApplyCurrentPreset();
            RebuildPresetPills(game);
            AudioFeedback.Play(AudioTone.StepUp);
        }

        private void RefreshCompactLists()
        {
            if (compactGames == null || compactGames.IsDisposed || compactPresets == null || compactPresets.IsDisposed) return;
            syncingCompact = true;
            try
            {
                compactGames.Items.Clear();
                foreach (var game in profileManager.Games)
                    compactGames.Items.Add(FormatGameDisplayName(game));
                compactGames.SelectedIndex = profileManager.Games.IndexOf(currentGame);
                compactPresets.Items.Clear();
                if (currentGame != null)
                {
                    foreach (var preset in currentGame.Presets) compactPresets.Items.Add(preset.Name);
                    compactPresets.SelectedIndex = currentGame.Presets.IndexOf(currentGame.GetActivePreset());
                }
            }
            finally { syncingCompact = false; }
            RefreshCompactValues();
        }

        private void RefreshCompactValues()
        {
            if (compactSliders == null || compactSliders.Length != 4 || compactSliders[3] == null ||
                compactSliders[3].IsDisposed || tbGamma == null || compactMaster == null) return;
            syncingCompact = true;
            try
            {
                compactSliders[0].Value = tbGamma.Value;
                compactSliders[1].Value = tbBrightness.Value;
                compactSliders[2].Value = tbContrast.Value;
                compactSliders[3].Value = tbShadowBoost != null ? tbShadowBoost.Value : 0;
                compactSliderValues[0].Text = (tbGamma.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                compactSliderValues[1].Text = tbBrightness.Value + "%";
                compactSliderValues[2].Text = tbContrast.Value + "%";
                compactSliderValues[3].Text = (tbShadowBoost != null ? tbShadowBoost.Value : 0) + "%";
                var themeForResets = ThemeManager.CurrentTheme;
                if (compactSliderResets != null && compactSliderResets.Length == 4 && themeForResets != null)
                {
                    int[] defs = { 100, 50, 50, 0 };
                    for (int i = 0; i < 4; i++)
                        UpdateSingleResetButton(compactSliderResets[i], compactSliders[i].Value != defs[i], themeForResets);
                }
                compactMaster.Text = StripLeadingBullet(Localization.Tr(isToggledEnabled ? "MasterOn" : "MasterOff"));
                if (presentationToolTips != null) presentationToolTips.SetToolTip(compactMaster, compactMaster.Text);
                compactMaster.Enabled = !profileManager.ConfigWriteBlocked || isToggledEnabled;
                var theme = ThemeManager.CurrentTheme;
                if (theme != null)
                {
                    compactMaster.ApplyTheme(theme, isSuccess: isToggledEnabled);
                    Color offBorder = Color.FromArgb(245, 158, 11);
                    if (!isToggledEnabled)
                    {
                        compactMaster.BorderColor = offBorder;
                        compactMaster.ForeColor = UiContrast.Readable(offBorder, compactMaster.NormalColor);
                    }
                    bool dirty = IsCurrentPresetDirty();
                    compactSave.ApplyTheme(theme, isSuccess: dirty);
                }
                compactSave.Enabled = currentGame != null && !profileManager.ConfigWriteBlocked;
                if (compactAddGame != null && !compactAddGame.IsDisposed)
                    compactAddGame.Enabled = !profileManager.ConfigWriteBlocked;
                if (compactAddPreset != null && !compactAddPreset.IsDisposed)
                    compactAddPreset.Enabled = currentGame != null && !profileManager.ConfigWriteBlocked;
                compactActive.Text = Localization.Tr("UiForeground") + ": " +
                    (_activeGameProfile == null ? "—" : (_activeGameProfile.IsDesktop ? Localization.Tr("DesktopProfileName") : _activeGameProfile.Name));
                compactTarget.Text = Localization.Tr("TelemDisplay") + ": " +
                    (profileManager.DisplayTargetMode == 1
                        ? Localization.Tr("TelemAllDisplays")
                        : (profileManager.DisplayTargetMode == 2 && !string.IsNullOrWhiteSpace(profileManager.PinnedDisplayDevice)
                            ? profileManager.PinnedDisplayDevice
                            : Localization.Tr("TelemGameScreenAuto")));
                compactHotkeys.Text = Localization.Tr("TelemHotkeys") + ": " + HotkeyDisplay(0) + " (" +
                    Localization.Tr("TelemToggle") + ")  •  " + HotkeyDisplay(1) + " (" + Localization.Tr("TelemNextPreset") + ")";
            }
            finally { syncingCompact = false; }
        }

        private void RefreshPresentationView()
        {
            if (pnlCompact == null || pnlCompact.IsDisposed || pnlInfo == null) return;
            pnlDashboard.Visible = !compactMode && !isSettingsView && !infoView;
            pnlSettings.Visible = !compactMode && isSettingsView && !infoView;
            pnlCompact.Visible = compactMode && !infoView;
            pnlInfo.Visible = infoView;
            btnNavSettings.Visible = !compactMode;
            btnMode.Text = Localization.Tr(compactMode ? "UiFull" : "UiSimple");
            if (presentationToolTips != null) presentationToolTips.SetToolTip(btnMode, btnMode.Text);
            btnNavDashboard.Text = Localization.Tr("UiControls");
            btnNavSettings.Text = Localization.Tr("UiSettings");
            btnSupport.Text = Localization.Tr("UiInfoShort");
            btnSupport.AccessibleName = Localization.Tr("UiInfo");
            if (presentationToolTips != null) presentationToolTips.SetToolTip(btnSupport, btnSupport.AccessibleName);
            var t = ThemeManager.CurrentTheme;
            foreach (DarkButton b in new[] { btnNavDashboard, btnNavSettings, btnSupport })
            {
                b.ApplyTheme(t);
                bool active = b == btnSupport ? infoView : b == btnNavSettings ? !infoView && isSettingsView : !infoView && !isSettingsView;
                if (active) { b.BorderColor = t.Accent; b.ForeColor = UiContrast.Readable(t.Accent, b.NormalColor); }
            }
            LayoutPresentationShell();
            RefreshCompactValues();
        }

        private void ThemePresentation(ThemeDefinition t)
        {
            if (pnlCompact == null || pnlCompact.IsDisposed || infoCard == null) return;
            pnlCompact.BackColor = pnlInfo.BackColor = t.WindowBack;
            infoLogo.BackColor = t.CardBack;
            foreach (ModernCardPanel c in new[] { compactProfileCard, compactTuningCard, compactActionCard, infoCard }) c.ApplyTheme(t);
            foreach (Label l in new[] { compactGameLabel, compactPresetLabel, compactActive, compactTarget, compactHotkeys,
                infoTitle, infoMeta, infoDescription, infoUnavailable }) l.ForeColor = UiContrast.Readable(t.TextPrimary, t.CardBack);
            foreach (Label l in compactSliderNames) l.ForeColor = t.TextPrimary;
            foreach (Label l in compactSliderValues) l.ForeColor = UiContrast.Readable(t.Accent, t.CardBack);
            compactGames.ApplyTheme(t); compactPresets.ApplyTheme(t);
            foreach (var slider in compactSliders) slider.ApplyTheme(t);
            if (compactSliderResets != null && compactSliders != null)
            {
                int[] defs = { 100, 50, 50, 0 };
                for (int i = 0; i < 4 && i < compactSliderResets.Length; i++)
                    UpdateSingleResetButton(compactSliderResets[i], compactSliders[i] != null && compactSliders[i].Value != defs[i], t);
            }
            for (int i = 0; i < infoActions.Length; i++) infoActions[i].ApplyTheme(t);
            if (infoActions.Length > 6 && infoActions[6] != null)
            {
                infoActions[6].BorderColor = t.Accent;
                infoActions[6].ForeColor = UiContrast.Readable(t.Accent, infoActions[6].NormalColor);
            }
            if (compactAddGame != null && !compactAddGame.IsDisposed)
            {
                compactAddGame.AccessibleName = Localization.Tr("BtnBrowseGame");
                if (presentationToolTips != null) presentationToolTips.SetToolTip(compactAddGame, Localization.Tr("BtnBrowseGame") + " / " + Localization.Tr("BtnAddGame"));
            }
            if (compactAddPreset != null && !compactAddPreset.IsDisposed)
            {
                compactAddPreset.AccessibleName = Localization.Tr("BtnAddPreset");
                if (presentationToolTips != null) presentationToolTips.SetToolTip(compactAddPreset, Localization.Tr("BtnAddPreset"));
            }
            foreach (var b in new[] { btnMode, compactMaster, compactRestore, compactSave, compactReset, compactAddGame, compactAddPreset })
                if (b != null && !b.IsDisposed) b.ApplyTheme(t);
            compactRestore.ApplyTheme(t, isDanger: true);
            UpdateUnsavedIndicator();
            RefreshStatusLabel();
        }

        private void LayoutPresentationHeader()
        {
            if (pnlHeader == null || lblTitle == null || btnMode == null || btnMode.IsDisposed ||
                btnMode.Parent != pnlHeader || btnClose == null || btnClose.IsDisposed) return;
            int w = pnlHeader.ClientSize.Width, edge = U(10), gap = U(5);
            pnlHeader.Height = U(80);
            if (headerLogo != null && !headerLogo.IsDisposed)
                headerLogo.SetBounds(edge, U(11), U(20), U(20));
            lblTitle.Location = new Point(headerLogo != null ? edge + U(25) : edge, U(11));
            btnClose.SetBounds(w - edge - U(30), U(6), U(30), U(30));
            btnMin.SetBounds(btnClose.Left - gap - U(30), U(6), U(30), U(30));
            cbLang.SetBounds(btnMin.Left - gap - U(54), U(6), U(54), U(30));
            int modeW = Math.Min(Math.Max(U(70), w/3), Math.Max(U(92), TextRenderer.MeasureText(btnMode.Text, btnMode.Font).Width + U(12)));
            // Use the second row for the mode switch; brand and language never collide.
            btnMode.SetBounds(w-edge-modeW, U(43), modeW, U(29));
            int n = compactMode ? 2 : 3;
            int tab = Math.Max(U(45), (btnMode.Left - edge - gap*n) / n);
            btnNavDashboard.SetBounds(edge, U(43), tab, U(29));
            if (!compactMode) btnNavSettings.SetBounds(edge+tab+gap, U(43), tab, U(29));
            btnSupport.SetBounds(edge+(tab+gap)*(n-1), U(43), tab, U(29));
        }

        private void LayoutPresentationShell()
        {
            if (pnlCompact == null || pnlCompact.IsDisposed || pnlStatus == null || changingPresentation) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            if (pnlHeader != null && !pnlHeader.IsDisposed) pnlHeader.SetBounds(0, 0, w, U(80));
            LayoutPresentationHeader();
            int top = pnlHeader.Height;
            int statusH = U(compactMode ? 94 : 30);
            int body = Math.Max(1, h - top - statusH);
            pnlStatus.SetBounds(0, h-statusH, w, statusH);
            compactMaster.Visible = compactRestore.Visible = compactMode;
            if (compactMode)
            {
                int half = (w-U(28))/2;
                compactMaster.SetBounds(U(10),U(4),half,U(31));
                compactRestore.SetBounds(U(18)+half,U(4),half,U(31));
            }
            int statusTop = U(compactMode ? 39 : 4);
            lblStatus.SetBounds(U(10), statusTop, Math.Max(1,w-U(20)), statusH-statusTop-U(4));
            if (!compactMode)
            {
                pnlDashboard.SetBounds(0, top, w, body);
                pnlSettings.SetBounds(0, top, w, body);
                LayoutSettingsPanel();
                LayoutDashboardCards();
            }
            pnlCompact.SetBounds(0, top, w, body);
            pnlInfo.SetBounds(0, top, w, body);
            LayoutCompactCards();
            LayoutInfoCard();
            if (ThemeManager.CurrentTheme != null)
            {
                bool dark = ThemeManager.CurrentTheme.IsDark;
                UiFontCache.ApplyScrollTheme(pnlDashboard, dark);
                UiFontCache.ApplyScrollTheme(pnlSettings, dark);
                UiFontCache.ApplyScrollTheme(pnlCompact, dark);
                UiFontCache.ApplyScrollTheme(pnlInfo, dark);
            }
        }

        private void LayoutCompactCards()
        {
            int contentH = U(318);
            int usableW = UiFontCache.BeginVerticalLayout(pnlCompact, contentH, layoutDpi);
            int w = Math.Max(U(220), usableW - U(24));
            int edge = U(10), inner = w - 2 * edge, half = (inner - U(8)) / 2;
            int addW = U(26), addGap = U(4);
            int comboW = Math.Max(U(60), half - addW - addGap);
            int scrollY = pnlCompact.AutoScroll ? pnlCompact.AutoScrollPosition.Y : 0;
            int x = U(12), y = U(4) + scrollY;
            compactProfileCard.SetBounds(x, y, w, U(96));
            compactActive.SetBounds(edge, U(2), inner, U(20));
            compactTarget.SetBounds(edge, U(22), inner, U(20));
            compactGameLabel.SetBounds(edge, U(44), half, U(15));
            compactPresetLabel.SetBounds(edge + half + U(8), U(44), half, U(15));
            compactGames.SetBounds(edge, U(61), comboW, U(26));
            if (compactAddGame != null && !compactAddGame.IsDisposed)
                compactAddGame.SetBounds(edge + comboW + addGap, U(61), addW, U(26));
            int rightX = edge + half + U(8);
            compactPresets.SetBounds(rightX, U(61), comboW, U(26));
            if (compactAddPreset != null && !compactAddPreset.IsDisposed)
                compactAddPreset.SetBounds(rightX + comboW + addGap, U(61), addW, U(26));
            compactTuningCard.SetBounds(x, y + U(101), w, U(138));
            int resetW = U(22), resetGap = U(4);
            for (int i = 0; i < 4; i++)
            {
                int yy = U(3 + 33 * i);
                compactSliderNames[i].SetBounds(edge, yy, inner - U(65), U(15));
                compactSliderValues[i].SetBounds(w - edge - U(65), yy, U(65), U(15));
                compactSliders[i].SetBounds(edge, yy + U(15), inner - resetW - resetGap, U(17));
                if (compactSliderResets != null && i < compactSliderResets.Length && compactSliderResets[i] != null)
                    compactSliderResets[i].SetBounds(w - edge - resetW, yy + U(15), resetW, U(17));
            }
            compactActionCard.SetBounds(x, y + U(244), w, U(68));
            compactSave.SetBounds(edge, U(5), half, U(28)); compactReset.SetBounds(edge + half + U(8), U(5), half, U(28));
            compactHotkeys.SetBounds(edge, U(35), inner, U(29));
            UiFontCache.EndVerticalLayout(pnlCompact, contentH);
        }

        private void LayoutInfoCard()
        {
            int scrollY = pnlInfo.AutoScroll ? pnlInfo.AutoScrollPosition.Y : 0;
            int pass1W = pnlInfo.AutoScroll
                ? Math.Max(1, pnlInfo.Width - LayoutScrollBarWidth)
                : Math.Max(1, pnlInfo.Width);
            int contentH = ComputeAndApplyInfoLayout(pass1W, scrollY);
            int usableW = UiFontCache.BeginVerticalLayout(pnlInfo, contentH, layoutDpi);
            if (usableW != pass1W)
            {
                scrollY = pnlInfo.AutoScroll ? pnlInfo.AutoScrollPosition.Y : 0;
                contentH = ComputeAndApplyInfoLayout(usableW, scrollY);
            }
            UiFontCache.EndVerticalLayout(pnlInfo, contentH);
        }

        private int ComputeAndApplyInfoLayout(int usableW, int scrollY)
        {
            int w = Math.Max(U(220), usableW - U(24));
            int inner = w - U(24), yy = U(10);
            infoCard.SetBounds(U(12), U(8) + scrollY, w, U(414));
            infoLogo.SetBounds(U(12), yy, U(30), U(30));
            infoTitle.SetBounds(U(48), yy, inner - U(36), U(30)); yy += U(34);
            infoMeta.SetBounds(U(12), yy, inner, U(24)); yy += U(26);
            int descH = Math.Max(U(44), TextRenderer.MeasureText(infoDescription.Text, infoDescription.Font,
                new Size(inner, 10000), TextFormatFlags.WordBreak).Height + U(4));
            infoDescription.SetBounds(U(12), yy, inner, descH); yy += descH + U(4);
            int unavailableH = Math.Max(U(24), TextRenderer.MeasureText(infoUnavailable.Text, infoUnavailable.Font,
                new Size(inner, 10000), TextFormatFlags.WordBreak).Height + U(4));
            infoUnavailable.SetBounds(U(12), yy, inner, unavailableH); yy += unavailableH + U(6);

            int half = (inner - U(8)) / 2;
            bool twoCol = inner >= U(320);
            if (twoCol)
            {
                for (int i = 0; i < infoActions.Length; i++)
                {
                    int tw = TextRenderer.MeasureText(infoActions[i].Text ?? "", infoActions[i].Font,
                        new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
                    if (tw + U(14) > half) { twoCol = false; break; }
                }
            }
            if (twoCol)
            {
                int paired = (infoActions.Length % 2 == 1) ? infoActions.Length - 1 : infoActions.Length;
                for (int i = 0; i < paired; i++)
                    infoActions[i].SetBounds(U(12) + (i % 2) * (half + U(8)), yy + (i / 2) * U(35), half, U(30));
                yy += (paired / 2) * U(35);
                if (paired < infoActions.Length)
                {
                    yy += U(4);
                    infoActions[paired].SetBounds(U(12), yy, inner, U(32));
                    yy += U(38);
                }
            }
            else
            {
                foreach (var b in infoActions) { b.SetBounds(U(12), yy, inner, U(29)); yy += U(34); }
            }
            infoCard.Height = yy + U(6);
            return infoCard.Height + U(16);
        }

        private void RefreshStatusLabel()
        {
            if (lblStatus == null || lblStatus.IsDisposed || profileManager == null) return;
            var t=ThemeManager.CurrentTheme;
            bool review=profileManager.ConfigWriteBlocked;
            string prefix=review ? Localization.Tr("UiReview") + " • " :
                configSaveFailed ? Localization.Tr("UiUnsaved") + " • " : "";
            if (uiPrefsFailed) prefix += Localization.Tr("UiPreferenceFailed") + " • ";
            lblStatus.Text=prefix+(lastStatus ?? Localization.Tr("UiWaiting"));
            lblStatus.AccessibleName=lblStatus.Text;
            if (presentationToolTips != null) presentationToolTips.SetToolTip(lblStatus, lblStatus.Text);
            lblStatus.ForeColor=UiContrast.Readable(review || configSaveFailed || uiPrefsFailed ? Color.Orange :
                lastStatusColor.IsEmpty ? t.TextSecondary : lastStatusColor,t.StatusBack);
        }
    }
}
