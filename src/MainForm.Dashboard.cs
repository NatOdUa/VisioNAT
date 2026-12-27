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
        private void BuildDashboardView(int cardWidth)
        {
            UiFontCache.DisposeChildren(pnlDashboard);
            int y = U(8);

            // --- Card 1: ACTIVE GAME BAR ---
            pnlGameCard = new ModernCardPanel
            {
                Title = "",
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(104)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblGameLabel = new Label
            {
                Text = Localization.Tr("GameLabel"),
                Location = new Point(U(14), U(14)),
                AutoSize = true,
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };

            int cbX = Math.Max(U(60), lblGameLabel.PreferredWidth + U(24));
            int cbWidth = cardWidth - cbX - U(14);

            cbGames = new DarkComboBox
            {
                Location = new Point(cbX, U(10)),
                Size = new Size(cbWidth, U(28)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cbGames.SelectedIndexChanged += delegate
            {
                if (isUpdatingUI || cbGames.SelectedIndex < 0) return;
                SelectGame(profileManager.Games[cbGames.SelectedIndex]);
            };

            int btnDelWidth = U(28);
            int btnAddWidth = U(116);
            int btnBrowseWidth = U(120);
            int btnScanWidth = U(155);

            int delX = cardWidth - U(14) - btnDelWidth;
            int addX = delX - U(6) - btnAddWidth;
            int browseX = addX - U(6) - btnBrowseWidth;
            int scanX = browseX - U(6) - btnScanWidth;

            btnScanGames = new DarkButton
            {
                Text = Localization.Tr("BtnScanGames"),
                Glyph = ButtonGlyph.Search,
                Location = new Point(scanX, U(44)),
                Size = new Size(btnScanWidth, U(24)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnScanGames.Click += OnScanGamesClick;

            btnBrowseGame = new DarkButton
            {
                Text = Localization.Tr("BtnBrowseGame"),
                Glyph = ButtonGlyph.Folder,
                Location = new Point(browseX, U(44)),
                Size = new Size(btnBrowseWidth, U(24)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnBrowseGame.Click += OnBrowseGameClick;

            btnAddCurrentGame = new DarkButton
            {
                Text = Localization.Tr("BtnAddGame"),
                Glyph = ButtonGlyph.Target,
                Location = new Point(addX, U(44)),
                Size = new Size(btnAddWidth, U(24)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnAddCurrentGame.Click += OnAddActiveGameClick;

            btnDeleteGame = new DarkButton
            {
                Text = "",
                Glyph = ButtonGlyph.Delete,
                AccessibleName = Localization.Tr("BtnDeleteGame"),
                Location = new Point(delX, U(44)),
                Size = new Size(btnDelWidth, U(24)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnDeleteGame.Click += OnDeleteGameClick;

            lblExeInfo = new Label
            {
                Name = "lblExeInfo",
                Text = Localization.Tr("Target") + " -",
                Location = new Point(U(14), U(78)),
                Size = new Size(cardWidth - U(28), U(18)),
                AutoEllipsis = true,
                Font = UiFontCache.Get("Segoe UI", 7.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            pnlGameCard.Controls.AddRange(new Control[] { lblGameLabel, cbGames, btnScanGames, btnBrowseGame, btnAddCurrentGame, btnDeleteGame, lblExeInfo });
            pnlDashboard.Controls.Add(pnlGameCard);

            LayoutGameCard();
            y = pnlGameCard.Bottom + U(10);

            // --- Card 2: PRESET HERO PILLS (constant height, header toolbar + pills or combo for >4) ---
            pnlPresetsCard = new ModernCardPanel
            {
                Title = "",
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(72)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblPresetTitle = new Label
            {
                Text = Localization.Tr("SecPresets"),
                Location = new Point(U(14), U(10)),
                AutoSize = true,
                Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold)
            };

            btnAddPreset = new DarkButton
            {
                Text = Localization.Tr("BtnAddPreset"),
                Glyph = ButtonGlyph.Plus,
                Height = U(23),
                Font = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btnAddPreset.Click += OnAddPresetClick;

            btnDeletePreset = new DarkButton
            {
                Text = Localization.Tr("BtnDeletePreset"),
                Glyph = ButtonGlyph.Delete,
                Height = U(23),
                Font = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btnDeletePreset.Click += OnDeletePresetClick;

            btnAdvancedPreset = new DarkButton
            {
                Text = Localization.Tr("AdvancedPreset"),
                Glyph = ButtonGlyph.Sliders,
                Height = U(23),
                Font = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btnAdvancedPreset.Click += OnAdvancedPresetClick;

            pnlPresetPills = new DoubleBufferedFlowLayoutPanel
            {
                Location = new Point(U(12), U(33)),
                Size = new Size(cardWidth - U(24), U(33)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                WrapContents = false,
                AutoScroll = false
            };

            cbPresetOverflow = new DarkComboBox
            {
                Location = new Point(U(14), U(34)),
                Size = new Size(cardWidth - U(28), U(28)),
                Visible = false
            };
            cbPresetOverflow.SelectionChangeCommitted += delegate
            {
                if (isUpdatingUI || currentGame == null || cbPresetOverflow.SelectedIndex < 0 ||
                    cbPresetOverflow.SelectedIndex >= currentGame.Presets.Count) return;
                SelectPresetFromUi(currentGame, currentGame.Presets[cbPresetOverflow.SelectedIndex]);
            };

            pnlPresetsCard.Controls.AddRange(new Control[] { lblPresetTitle, btnAddPreset, btnDeletePreset, btnAdvancedPreset, pnlPresetPills, cbPresetOverflow });
            pnlDashboard.Controls.Add(pnlPresetsCard);

            y += U(82);

            // Dedicated curve card for wide 2-column layout (NV-07)
            pnlCurveCard = new ModernCardPanel
            {
                Title = "",
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(230)),
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lblCurveCardTitle = new Label
            {
                Text = Localization.Tr("SecLutCurve"),
                Location = new Point(U(14), U(8)),
                AutoSize = true,
                Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold)
            };
            pnlCurveCard.Controls.Add(lblCurveCardTitle);
            pnlDashboard.Controls.Add(pnlCurveCard);

            // --- Card 3: MASTER SLIDERS ---
            pnlSlidersCard = new ModernCardPanel
            {
                Title = "",
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(212)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblSlidersTitle = new Label
            {
                Text = Localization.Tr("SecHardwareTuning"),
                Location = new Point(U(14), U(9)),
                AutoSize = true,
                Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold)
            };

            btnQuickCompare = new DarkButton
            {
                Text = Localization.Tr("BtnQuickAB"),
                Glyph = ButtonGlyph.Compare,
                AccessibleName = Localization.Tr("BtnQuickABTip"),
                Height = U(22),
                Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnQuickCompare.Click += delegate { ToggleQuickCompare(); };

            btnResetAll = new DarkButton
            {
                Text = Localization.Tr("UiReset"),
                Glyph = ButtonGlyph.Reset,
                AccessibleName = Localization.Tr("UiReset"),
                Height = U(22),
                Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btnResetAll.Click += delegate { ResetPreviewSliders(); };

            int lutWidth = U(160);
            int lutHeight = U(144);
            int lutX = cardWidth - U(14) - lutWidth;
            int sliderLeft = U(14);
            int sliderWidth = lutX - U(20) - sliderLeft;
            int resetW = U(22);
            int resetGap = U(4);
            int trackWidth = Math.Max(U(80), sliderWidth - resetW - resetGap);
            int valWidth = U(56);
            int valX = sliderLeft + sliderWidth - valWidth;

            // Gamma
            lblGammaTitle = new Label { Text = Localization.Tr("GammaLabel"), Location = new Point(sliderLeft, U(24)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold) };
            lblGammaVal = new Label { Text = "1.00", Location = new Point(valX, U(24)), Size = new Size(valWidth, U(16)), TextAlign = ContentAlignment.MiddleRight, Font = UiFontCache.Get("Segoe UI", 9.0f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            tbGamma = new DarkTrackBar
            {
                Location = new Point(sliderLeft, U(40)),
                Size = new Size(trackWidth, U(20)),
                Minimum = (int)(ColorPreset.MinGamma * 100),
                Maximum = (int)(ColorPreset.MaxGamma * 100),
                Value = 100,
                AccessibleValueFormatter = v => (v / 100.0).ToString("0.00", CultureInfo.InvariantCulture),
                AccessibleValueParser = raw => DarkTrackBar.ParseGammaAccessibleValue(raw, (int)(ColorPreset.MinGamma * 100), (int)(ColorPreset.MaxGamma * 100)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            btnResetGamma = CreateSliderResetButton(Localization.Tr("GammaLabel"), sliderLeft + trackWidth + resetGap, U(40), resetW);
            btnResetGamma.Click += delegate { if (tbGamma.Value != 100) { tbGamma.Value = 100; AudioFeedback.Play(AudioTone.Reset); } };
            tbGamma.ValueChanged += delegate
            {
                lblGammaVal.Text = (tbGamma.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                UpdateSliderResetButtons();
                ApplySlidersLive();
                if (!string.IsNullOrEmpty(lastStatusKey))
                {
                    lastStatus = Localization.Tr(lastStatusKey);
                    RefreshStatusLabel();
                }
                RefreshCompactValues();
            };

            // Brightness
            lblBrightTitle = new Label { Text = Localization.Tr("BrightnessLabel"), Location = new Point(sliderLeft, U(61)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold) };
            lblBrightnessVal = new Label { Text = "50%", Location = new Point(valX, U(61)), Size = new Size(valWidth, U(16)), TextAlign = ContentAlignment.MiddleRight, Font = UiFontCache.Get("Segoe UI", 9.0f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            tbBrightness = new DarkTrackBar
            {
                Location = new Point(sliderLeft, U(77)),
                Size = new Size(trackWidth, U(20)),
                Minimum = 0,
                Maximum = 100,
                Value = 50,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            btnResetBrightness = CreateSliderResetButton(Localization.Tr("BrightnessLabel"), sliderLeft + trackWidth + resetGap, U(77), resetW);
            btnResetBrightness.Click += delegate { if (tbBrightness.Value != 50) { tbBrightness.Value = 50; AudioFeedback.Play(AudioTone.Reset); } };
            tbBrightness.ValueChanged += delegate
            {
                lblBrightnessVal.Text = tbBrightness.Value + "%";
                UpdateSliderResetButtons();
                ApplySlidersLive();
                if (!string.IsNullOrEmpty(lastStatusKey))
                {
                    lastStatus = Localization.Tr(lastStatusKey);
                    RefreshStatusLabel();
                }
                RefreshCompactValues();
            };

            // Contrast
            lblContrastTitle = new Label { Text = Localization.Tr("ContrastLabel"), Location = new Point(sliderLeft, U(98)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold) };
            lblContrastVal = new Label { Text = "50%", Location = new Point(valX, U(98)), Size = new Size(valWidth, U(16)), TextAlign = ContentAlignment.MiddleRight, Font = UiFontCache.Get("Segoe UI", 9.0f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            tbContrast = new DarkTrackBar
            {
                Location = new Point(sliderLeft, U(114)),
                Size = new Size(trackWidth, U(20)),
                Minimum = 0,
                Maximum = 100,
                Value = 50,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            btnResetContrast = CreateSliderResetButton(Localization.Tr("ContrastLabel"), sliderLeft + trackWidth + resetGap, U(114), resetW);
            btnResetContrast.Click += delegate { if (tbContrast.Value != 50) { tbContrast.Value = 50; AudioFeedback.Play(AudioTone.Reset); } };
            tbContrast.ValueChanged += delegate
            {
                lblContrastVal.Text = tbContrast.Value + "%";
                UpdateSliderResetButtons();
                ApplySlidersLive();
                if (!string.IsNullOrEmpty(lastStatusKey))
                {
                    lastStatus = Localization.Tr(lastStatusKey);
                    RefreshStatusLabel();
                }
                RefreshCompactValues();
            };

            // Dark Boost / Shadow Lift
            lblShadowTitle = new Label { Text = Localization.Tr("ShadowBoostShort"), Location = new Point(sliderLeft, U(135)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold) };
            lblShadowVal = new Label { Text = "0%", Location = new Point(valX, U(135)), Size = new Size(valWidth, U(16)), TextAlign = ContentAlignment.MiddleRight, Font = UiFontCache.Get("Segoe UI", 9.0f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            tbShadowBoost = new DarkTrackBar
            {
                Location = new Point(sliderLeft, U(151)),
                Size = new Size(trackWidth, U(20)),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                AccessibleValueFormatter = v => v.ToString(CultureInfo.InvariantCulture) + "%",
                AccessibleValueParser = raw => DarkTrackBar.ParsePercentAccessibleValue(raw, 0, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            btnResetShadow = CreateSliderResetButton(Localization.Tr("ShadowBoostShort"), sliderLeft + trackWidth + resetGap, U(151), resetW);
            btnResetShadow.Click += delegate { if (tbShadowBoost.Value != 0) { tbShadowBoost.Value = 0; AudioFeedback.Play(AudioTone.Reset); } };
            tbShadowBoost.ValueChanged += delegate
            {
                lblShadowVal.Text = tbShadowBoost.Value + "%";
                UpdateSliderResetButtons();
                ApplySlidersLive();
                if (!string.IsNullOrEmpty(lastStatusKey))
                {
                    lastStatus = Localization.Tr(lastStatusKey);
                    RefreshStatusLabel();
                }
                RefreshCompactValues();
            };

            // Real-time Live LUT Curve Monitor - aligned with 4 sliders
            lutCurveViewer = new LutCurveViewer
            {
                Location = new Point(lutX, U(28)),
                Size = new Size(lutWidth, lutHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            lutCurveViewer.ApplyTheme(ThemeManager.CurrentTheme);

            // Tone curve selector below sliders
            lblCurveTitle = new Label { Text = Localization.Tr("ToneCurve"), Location = new Point(U(14), U(182)), AutoSize = true, Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold) };

            btnCurveLinear = new DarkButton
            {
                Text = Localization.Tr("CurveLinearShort"),
                Location = new Point(U(135), U(178)),
                Size = new Size(U(125), U(26)),
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnCurveLinear.Click += delegate
            {
                selectedCurveMode = 0;
                UpdateCurveButtonStyles();
                ApplySlidersLive();
                AudioFeedback.Play(AudioTone.StepUp);
            };

            btnCurveSCurve = new DarkButton
            {
                Text = Localization.Tr("CurveSCurveShort"),
                Location = new Point(U(266), U(178)),
                Size = new Size(U(130), U(26)),
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnCurveSCurve.Click += delegate
            {
                selectedCurveMode = 1;
                UpdateCurveButtonStyles();
                ApplySlidersLive();
                AudioFeedback.Play(AudioTone.StepUp);
            };

            pnlSlidersCard.Controls.AddRange(new Control[] {
                lblSlidersTitle, btnQuickCompare, btnResetAll,
                lblGammaTitle, lblGammaVal, tbGamma, btnResetGamma,
                lblBrightTitle, lblBrightnessVal, tbBrightness, btnResetBrightness,
                lblContrastTitle, lblContrastVal, tbContrast, btnResetContrast,
                lblShadowTitle, lblShadowVal, tbShadowBoost, btnResetShadow,
                lutCurveViewer,
                lblCurveTitle, btnCurveLinear, btnCurveSCurve
            });
            pnlDashboard.Controls.Add(pnlSlidersCard);

            y += U(242);

            // --- Card 4: ACTION TOOLBAR ---
            pnlActionBar = new DoubleBufferedPanel
            {
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(34)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            btnSavePreset = new DarkButton
            {
                Text = Localization.Tr("BtnSavePreset"),
                Glyph = ButtonGlyph.Save,
                Location = new Point(0, 0),
                Size = new Size(U(110), U(32)),
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold)
            };
            btnSavePreset.Click += OnSavePresetClick;

            btnSharePreset = new DarkButton
            {
                Text = Localization.Tr("BtnSharePreset"),
                Glyph = ButtonGlyph.Share,
                Location = new Point(U(116), 0),
                Size = new Size(U(88), U(32)),
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnSharePreset.Click += OnSharePresetClick;

            btnImportPreset = new DarkButton
            {
                Text = Localization.Tr("BtnImportPreset"),
                Glyph = ButtonGlyph.Import,
                Location = new Point(U(210), 0),
                Size = new Size(U(88), U(32)),
                Font = UiFontCache.Get("Segoe UI", 8f)
            };
            btnImportPreset.Click += OnImportPresetClick;

            btnMasterToggle = new DarkButton
            {
                Text = isToggledEnabled ? Localization.Tr("MasterOn") : Localization.Tr("MasterOff"),
                Glyph = ButtonGlyph.Power,
                Location = new Point(cardWidth - U(238), 0),
                Size = new Size(U(116), U(32)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold)
            };
            btnMasterToggle.Click += delegate
            {
                quickCompareActive = false;
                HandleHotkey(HotkeyManager.HK_TOGGLE);
                UpdateMasterToggleButton();
            };

            btnRestoreColors = new DarkButton
            {
                Text = Localization.Tr("UiRestore"),
                Glyph = ButtonGlyph.Restore,
                AccessibleName = Localization.Tr("UiRestore"),
                Location = new Point(cardWidth - U(116), 0),
                Size = new Size(U(116), U(32)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = UiFontCache.Get("Segoe UI", 8f, FontStyle.Bold)
            };
            btnRestoreColors.Click += delegate { quickCompareActive = false; RestoreFromUi(); };

            pnlActionBar.Controls.AddRange(new Control[] { btnSavePreset, btnSharePreset, btnImportPreset, btnMasterToggle, btnRestoreColors });
            pnlDashboard.Controls.Add(pnlActionBar);
            UpdateMasterToggleButton();

            y += U(42);

            // --- Card 5: QUICK TELEMETRY & HOTKEYS CHEAT SHEET ---
            cardQuickInfo = new ModernCardPanel
            {
                Title = Localization.Tr("SecSystemStatus"),
                Location = new Point(U(14), y),
                Size = new Size(cardWidth, U(72)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblQuickHotkeys = new Label
            {
                Location = new Point(U(14), U(20)),
                Size = new Size(cardWidth - U(28), U(46)),
                Font = UiFontCache.Get("Segoe UI", 7.75f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            UpdateQuickTelemetry();

            cardQuickInfo.Controls.Add(lblQuickHotkeys);
            pnlDashboard.Controls.Add(cardQuickInfo);

            LayoutDashboardCards();
        }

        private static string StripLeadingBullet(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.TrimStart('○', '●', ' ');
        }

        private void UpdateMasterToggleButton()
        {
            if (btnMasterToggle != null)
            {
                btnMasterToggle.Text = StripLeadingBullet(isToggledEnabled ? Localization.Tr("MasterOn") : Localization.Tr("MasterOff"));
                var theme = ThemeManager.CurrentTheme;
                if (theme != null)
                {
                    btnMasterToggle.ApplyTheme(theme, isSuccess: isToggledEnabled);
                    if (!isToggledEnabled)
                    {
                        Color offBorder = Color.FromArgb(245, 158, 11);
                        btnMasterToggle.BorderColor = offBorder;
                        btnMasterToggle.ForeColor = UiContrast.Readable(offBorder, btnMasterToggle.NormalColor);
                    }
                }
            }
            UpdateQuickCompareButton();
            RefreshCompactValues();
        }

        private bool IsCurrentPresetDirty()
        {
            if (_editorProfile == null || tbGamma == null || tbBrightness == null || tbContrast == null) return false;
            ColorPreset p = _editorProfile.GetActivePreset();
            if (p == null) return false;
            return tbGamma.Value != (int)Math.Round(p.Gamma * 100) ||
                   tbBrightness.Value != (int)Math.Round(p.Brightness) ||
                   tbContrast.Value != (int)Math.Round(p.Contrast) ||
                   (tbShadowBoost != null && tbShadowBoost.Value != p.Advanced.ShadowStrength) ||
                   selectedCurveMode != p.CurveMode;
        }

        private void UpdateUnsavedIndicator()
        {
            var theme = ThemeManager.CurrentTheme;
            if (theme == null) return;
            bool dirty = IsCurrentPresetDirty();
            if (btnSavePreset != null && !btnSavePreset.IsDisposed)
                btnSavePreset.ApplyTheme(theme, isSuccess: dirty);
            if (compactSave != null && !compactSave.IsDisposed)
                compactSave.ApplyTheme(theme, isSuccess: dirty);
        }

        private void UpdateQuickCompareButton()
        {
            if (btnQuickCompare == null || btnQuickCompare.IsDisposed) return;
            var theme = ThemeManager.CurrentTheme;
            if (theme == null) return;
            btnQuickCompare.Enabled = isToggledEnabled;
            btnQuickCompare.ApplyTheme(theme);
            if (quickCompareActive && isToggledEnabled)
            {
                btnQuickCompare.BorderColor = theme.Accent;
                btnQuickCompare.ForeColor = UiContrast.Readable(theme.Accent, btnQuickCompare.NormalColor);
                btnQuickCompare.NormalColor = theme.IsDark ? Color.FromArgb(24, 38, 60) : Color.FromArgb(224, 236, 255);
            }
        }

        private void ToggleQuickCompare()
        {
            if (!isToggledEnabled || configImportPending || closingPending || closingApproved) return;
            quickCompareActive = !quickCompareActive;
            UpdateQuickCompareButton();
            if (quickCompareActive)
            {
                if (lutCurveViewer != null) lutCurveViewer.SetParameters(1.0, 50, 50, 0, AdvancedPresetOptions.Default);
                RequestRestore(Localization.Tr("BtnQuickABTip"), "QuickCompare", null);
            }
            else
            {
                if (lutCurveViewer != null && tbGamma != null)
                    lutCurveViewer.SetParameters(tbGamma.Value / 100.0, tbBrightness.Value, tbContrast.Value, selectedCurveMode, EditorAdvanced());
                ReconcileHardware("QuickCompareEnd", isLivePreview: true);
            }
        }

        private void LayoutGameCard()
        {
            if (pnlGameCard == null || btnDeleteGame == null || lblExeInfo == null) return;
            int edge = U(12), gap = U(6), width = Math.Max(U(120), pnlGameCard.ClientSize.Width - edge * 2);
            int cbX = Math.Max(U(56), lblGameLabel.PreferredWidth + U(20));
            cbGames.SetBounds(cbX, U(6), Math.Max(U(70), pnlGameCard.Width - cbX - edge), U(26));
            DarkButton[] actions = { btnScanGames, btnBrowseGame, btnAddCurrentGame, btnDeleteGame };
            int x = edge, y = U(36);
            foreach (DarkButton button in actions)
            {
                button.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                int glyphPad = button.Glyph != ButtonGlyph.None ? U(18) : 0;
                int wanted = button == btnDeleteGame ? U(32) : Math.Max(U(76),
                    TextRenderer.MeasureText(button.Text, button.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + U(16) + glyphPad);
                wanted = Math.Min(wanted, width);
                if (x > edge && x + wanted > edge + width) { x = edge; y += U(29); }
                button.SetBounds(x, y, wanted, U(25));
                x += wanted + gap;
            }
            lblExeInfo.SetBounds(edge, y + U(28), width, U(17));
            pnlGameCard.Height = lblExeInfo.Bottom + U(5);
        }

        private void LayoutDashboardCards()
        {
            if (pnlDashboard == null || pnlDashboard.IsDisposed || compactMode) return;
            int scrollY = pnlDashboard.AutoScroll ? pnlDashboard.AutoScrollPosition.Y : 0;
            int pass1W = pnlDashboard.AutoScroll
                ? Math.Max(1, pnlDashboard.Width - LayoutScrollBarWidth)
                : Math.Max(1, pnlDashboard.Width);
            int contentH = ComputeAndApplyDashboardLayout(pass1W, scrollY);
            int usableW = UiFontCache.BeginVerticalLayout(pnlDashboard, contentH, layoutDpi);
            if (usableW != pass1W)
            {
                scrollY = pnlDashboard.AutoScroll ? pnlDashboard.AutoScrollPosition.Y : 0;
                contentH = ComputeAndApplyDashboardLayout(usableW, scrollY);
            }
            UiFontCache.EndVerticalLayout(pnlDashboard, contentH);
        }

        private int ComputeAndApplyDashboardLayout(int usableW, int scrollY)
        {
            int marginX = U(12);
            int gapY = U(8);
            int cardWidth = Math.Max(U(260), usableW - marginX * 2);

            if (pnlGameCard != null)
            {
                pnlGameCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                pnlGameCard.Location = new Point(marginX, U(6) + scrollY);
                pnlGameCard.Width = cardWidth;
                LayoutGameCard();
            }
            bool isTwoColumn = usableW >= U(840);
            int bottomY = pnlGameCard != null ? pnlGameCard.Bottom : U(8);

            if (isTwoColumn)
            {
                int col1Width = (int)((cardWidth - U(14)) * 0.56);
                int col2Width = cardWidth - U(14) - col1Width;

                if (pnlPresetsCard != null && pnlGameCard != null)
                {
                    pnlPresetsCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlPresetsCard.Location = new Point(marginX, pnlGameCard.Bottom + gapY);
                    pnlPresetsCard.Width = col1Width;
                    LayoutPresetPillsContainer(col1Width);
                }

                if (pnlSlidersCard != null && pnlPresetsCard != null)
                {
                    pnlSlidersCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlSlidersCard.Location = new Point(marginX, pnlPresetsCard.Bottom + gapY);
                    pnlSlidersCard.Width = col1Width;
                    pnlSlidersCard.Height = U(216);

                    int valWidth = U(56);
                    int sliderWidth = col1Width - U(28);
                    PositionSliderRow(tbGamma, btnResetGamma, lblGammaVal, U(14), sliderWidth, valWidth);
                    PositionSliderRow(tbBrightness, btnResetBrightness, lblBrightnessVal, U(14), sliderWidth, valWidth);
                    PositionSliderRow(tbContrast, btnResetContrast, lblContrastVal, U(14), sliderWidth, valWidth);
                    PositionSliderRow(tbShadowBoost, btnResetShadow, lblShadowVal, U(14), sliderWidth, valWidth);
                    LayoutSlidersHeader(col1Width);
                    LayoutToneCurveRow(col1Width);
                }

                if (pnlActionBar != null && pnlSlidersCard != null)
                {
                    pnlActionBar.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlActionBar.Location = new Point(marginX, pnlSlidersCard.Bottom + gapY);
                    pnlActionBar.Width = col1Width;
                    LayoutActionBarButtons(col1Width);
                    bottomY = pnlActionBar.Bottom;
                }

                if (pnlCurveCard != null && pnlGameCard != null)
                {
                    pnlCurveCard.Visible = true;
                    pnlCurveCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlCurveCard.Location = new Point(marginX + col1Width + U(14), pnlGameCard.Bottom + gapY);
                    pnlCurveCard.Width = col2Width;
                    pnlCurveCard.Height = U(244);

                    if (lutCurveViewer != null)
                    {
                        if (lutCurveViewer.Parent != pnlCurveCard)
                        {
                            if (lutCurveViewer.Parent != null) lutCurveViewer.Parent.Controls.Remove(lutCurveViewer);
                            pnlCurveCard.Controls.Add(lutCurveViewer);
                        }
                        lutCurveViewer.Location = new Point(U(14), U(24));
                        lutCurveViewer.Size = new Size(col2Width - U(28), U(206));
                        lutCurveViewer.Visible = true;
                    }
                }

                if (cardQuickInfo != null && pnlCurveCard != null)
                {
                    cardQuickInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    cardQuickInfo.Location = new Point(marginX + col1Width + U(14), pnlCurveCard.Bottom + gapY);
                    cardQuickInfo.Width = col2Width;
                    cardQuickInfo.Height = U(96);

                    if (lblQuickHotkeys != null)
                    {
                        lblQuickHotkeys.Location = new Point(U(14), U(22));
                        lblQuickHotkeys.Width = col2Width - U(28);
                        lblQuickHotkeys.Height = cardQuickInfo.Height - U(26);
                    }
                    bottomY = Math.Max(bottomY, cardQuickInfo.Bottom);
                }
            }
            else
            {
                if (pnlCurveCard != null) pnlCurveCard.Visible = false;

                if (pnlPresetsCard != null && pnlGameCard != null)
                {
                    pnlPresetsCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlPresetsCard.Location = new Point(marginX, pnlGameCard.Bottom + gapY);
                    pnlPresetsCard.Width = cardWidth;
                    LayoutPresetPillsContainer(cardWidth);
                }

                if (pnlSlidersCard != null && pnlPresetsCard != null)
                {
                    pnlSlidersCard.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlSlidersCard.Location = new Point(marginX, pnlPresetsCard.Bottom + gapY);
                    pnlSlidersCard.Width = cardWidth;
                    pnlSlidersCard.Height = U(212);

                    if (lutCurveViewer != null)
                    {
                        if (lutCurveViewer.Parent != pnlSlidersCard)
                        {
                            if (lutCurveViewer.Parent != null) lutCurveViewer.Parent.Controls.Remove(lutCurveViewer);
                            pnlSlidersCard.Controls.Add(lutCurveViewer);
                        }
                        int lutW = (cardWidth >= U(700)) ? U(210) : Math.Min(U(164), Math.Max(U(118), cardWidth / 3));
                        lutCurveViewer.Location = new Point(pnlSlidersCard.Width - U(14) - lutW, U(28));
                        lutCurveViewer.Size = new Size(lutW, U(144));
                        lutCurveViewer.Visible = true;

                        int valWidth = U(56);
                        int sliderLeft = U(14);
                        int sliderWidth = Math.Max(U(120), lutCurveViewer.Left - U(18) - sliderLeft);
                        PositionSliderRow(tbGamma, btnResetGamma, lblGammaVal, sliderLeft, sliderWidth, valWidth);
                        PositionSliderRow(tbBrightness, btnResetBrightness, lblBrightnessVal, sliderLeft, sliderWidth, valWidth);
                        PositionSliderRow(tbContrast, btnResetContrast, lblContrastVal, sliderLeft, sliderWidth, valWidth);
                        PositionSliderRow(tbShadowBoost, btnResetShadow, lblShadowVal, sliderLeft, sliderWidth, valWidth);
                    }
                    LayoutSlidersHeader(cardWidth);
                    LayoutToneCurveRow(cardWidth);
                }

                if (pnlActionBar != null && pnlSlidersCard != null)
                {
                    pnlActionBar.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    pnlActionBar.Location = new Point(marginX, pnlSlidersCard.Bottom + gapY);
                    pnlActionBar.Width = cardWidth;
                    LayoutActionBarButtons(cardWidth);
                    bottomY = pnlActionBar.Bottom;
                }

                if (cardQuickInfo != null && pnlActionBar != null)
                {
                    cardQuickInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    cardQuickInfo.Location = new Point(marginX, pnlActionBar.Bottom + gapY);
                    cardQuickInfo.Width = cardWidth;
                    cardQuickInfo.Height = U(74);

                    if (lblQuickHotkeys != null)
                    {
                        lblQuickHotkeys.Location = new Point(U(14), U(21));
                        lblQuickHotkeys.Width = cardWidth - U(28);
                        lblQuickHotkeys.Height = U(48);
                    }
                    bottomY = cardQuickInfo.Bottom;
                }
            }
            return (bottomY - scrollY) + U(4);
        }

        private void LayoutSlidersHeader(int cardWidth)
        {
            if (btnResetAll == null || btnQuickCompare == null || lblSlidersTitle == null) return;
            int right = cardWidth - U(14);
            int gap = U(5);
            int wReset = MeasureActionButtonWidth(btnResetAll, U(66));
            int wAb = MeasureActionButtonWidth(btnQuickCompare, U(48));
            btnResetAll.SetBounds(Math.Max(U(120), right - wReset), U(3), wReset, U(20));
            btnQuickCompare.SetBounds(Math.Max(U(60), btnResetAll.Left - gap - wAb), U(3), wAb, U(20));
            if (presentationToolTips != null)
            {
                presentationToolTips.SetToolTip(btnQuickCompare, Localization.Tr("BtnQuickABTip"));
                presentationToolTips.SetToolTip(btnResetAll, Localization.Tr("UiReset"));
            }
        }

        private void LayoutPresetPillsContainer(int containerWidth)
        {
            if (pnlPresetsCard == null || pnlPresetPills == null) return;
            int edge = U(12), gap = U(5);
            int right = containerWidth - edge;
            if (btnAdvancedPreset != null && btnDeletePreset != null && btnAddPreset != null)
            {
                bool showDel = currentGame != null && currentGame.Presets.Count > 1;
                btnDeletePreset.Visible = showDel;
                int wAdv = MeasureActionButtonWidth(btnAdvancedPreset, U(68));
                int wDel = showDel ? MeasureActionButtonWidth(btnDeletePreset, U(52)) : 0;
                int wAdd = MeasureActionButtonWidth(btnAddPreset, U(56));
                int titleRight = lblPresetTitle != null ? lblPresetTitle.Right + U(8) : U(120);
                int maxTotal = Math.Max(U(160), right - titleRight);
                int needed = wAdv + (showDel ? wDel + gap : 0) + wAdd + gap;
                int rowY = U(5);
                if (needed <= maxTotal)
                {
                    btnAdvancedPreset.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    btnDeletePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    btnAddPreset.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    btnAdvancedPreset.SetBounds(right - wAdv, rowY, wAdv, U(22));
                    int cursor = btnAdvancedPreset.Left - gap;
                    if (showDel)
                    {
                        btnDeletePreset.SetBounds(cursor - wDel, rowY, wDel, U(22));
                        cursor = btnDeletePreset.Left - gap;
                    }
                    btnAddPreset.SetBounds(cursor - wAdd, rowY, wAdd, U(22));
                }
                else
                {
                    // Place toolbar on its own clean full-width row below title only if label is extraordinarily wide
                    int cursor = edge;
                    btnAddPreset.SetBounds(cursor, U(24), wAdd, U(22)); cursor += wAdd + gap;
                    if (showDel) { btnDeletePreset.SetBounds(cursor, U(24), wDel, U(22)); cursor += wDel + gap; }
                    btnAdvancedPreset.SetBounds(cursor, U(24), wAdv, U(22));
                }
            }
            int contentTop = (btnAddPreset != null && btnAddPreset.Top > U(15)) ? U(50) : U(30);
            int availPillsW = Math.Max(U(100), containerWidth - edge * 2);
            int totalPillsW = 0;
            foreach (Control c in pnlPresetPills.Controls)
                totalPillsW += c.Width + c.Margin.Horizontal;
            bool useDropdown = currentGame != null && (currentGame.Presets.Count > 4 || totalPillsW > availPillsW);
            pnlPresetPills.Visible = !useDropdown;
            if (cbPresetOverflow != null)
            {
                if (useDropdown && currentGame != null && cbPresetOverflow.Items.Count != currentGame.Presets.Count)
                {
                    bool prevUp = isUpdatingUI;
                    isUpdatingUI = true;
                    cbPresetOverflow.Items.Clear();
                    int sel = 0;
                    for (int i = 0; i < currentGame.Presets.Count; i++)
                    {
                        var pr = currentGame.Presets[i];
                        cbPresetOverflow.Items.Add(string.Format(CultureInfo.InvariantCulture, "{0} ({1:0.00})", pr.Name, pr.Gamma));
                        if (string.Equals(pr.Name, currentGame.SelectedPresetName, StringComparison.OrdinalIgnoreCase)) sel = i;
                    }
                    if (cbPresetOverflow.Items.Count > 0) cbPresetOverflow.SelectedIndex = sel;
                    isUpdatingUI = prevUp;
                }
                cbPresetOverflow.Visible = useDropdown;
                cbPresetOverflow.SetBounds(edge, contentTop + U(1), availPillsW, U(26));
            }
            pnlPresetPills.Location = new Point(edge, contentTop);
            pnlPresetPills.Width = availPillsW;
            pnlPresetPills.Height = U(31);
            pnlPresetsCard.Height = contentTop + U(35);
        }

        private DarkButton CreateSliderResetButton(string labelText, int x, int y, int w)
        {
            string cleanLabel = (labelText ?? "").TrimEnd(':', ' ');
            var b = new DarkButton
            {
                Text = "↺",
                AccessibleName = Localization.Tr("UiReset") + ": " + cleanLabel,
                Location = new Point(x, y),
                Size = new Size(w, U(20)),
                Font = UiFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.ApplyTheme(ThemeManager.CurrentTheme);
            return b;
        }

        private void PositionSliderRow(DarkTrackBar tb, DarkButton resetBtn, Label valLbl, int sliderLeft, int sliderWidth, int valWidth)
        {
            int resetW = U(22), resetGap = U(4);
            int trackW = Math.Max(U(80), sliderWidth - resetW - resetGap);
            if (tb != null)
            {
                tb.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                tb.SetBounds(sliderLeft, tb.Top, trackW, U(18));
            }
            if (resetBtn != null && tb != null)
            {
                resetBtn.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                resetBtn.SetBounds(sliderLeft + trackW + resetGap, tb.Top, resetW, U(18));
            }
            if (valLbl != null)
            {
                valLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                valLbl.SetBounds(sliderLeft + sliderWidth - valWidth, valLbl.Top, valWidth, U(15));
            }
        }

        private void UpdateSliderResetButtons()
        {
            var theme = ThemeManager.CurrentTheme;
            if (theme == null) return;
            UpdateSingleResetButton(btnResetGamma, tbGamma != null && tbGamma.Value != 100, theme);
            UpdateSingleResetButton(btnResetBrightness, tbBrightness != null && tbBrightness.Value != 50, theme);
            UpdateSingleResetButton(btnResetContrast, tbContrast != null && tbContrast.Value != 50, theme);
            UpdateSingleResetButton(btnResetShadow, tbShadowBoost != null && tbShadowBoost.Value != 0, theme);
            UpdateUnsavedIndicator();
        }

        private static void UpdateSingleResetButton(DarkButton btn, bool modified, ThemeDefinition theme)
        {
            if (btn == null || btn.IsDisposed || theme == null) return;
            btn.Enabled = modified;
            btn.ApplyTheme(theme);
            if (modified)
            {
                btn.BorderColor = theme.Accent;
                btn.ForeColor = UiContrast.Readable(theme.Accent, btn.NormalColor);
            }
        }

        private void LayoutToneCurveRow(int cardWidth)
        {
            if (lblCurveTitle == null || btnCurveLinear == null || btnCurveSCurve == null) return;
            int left = Math.Max(U(125), lblCurveTitle.Right + U(10));
            int avail = Math.Max(U(160), cardWidth - left - U(14));
            int gap = U(6);
            int btnW = (avail - gap) / 2;
            int wLin = Math.Min(btnW, Math.Max(U(95), TextRenderer.MeasureText(btnCurveLinear.Text, btnCurveLinear.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + U(18)));
            int wSC = Math.Min(avail - wLin - gap, Math.Max(U(95), TextRenderer.MeasureText(btnCurveSCurve.Text, btnCurveSCurve.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + U(18)));
            wLin = Math.Max(U(80), Math.Min(wLin, avail - wSC - gap));
            btnCurveLinear.SetBounds(left, U(180), wLin, U(26));
            btnCurveSCurve.SetBounds(btnCurveLinear.Right + gap, U(180), Math.Max(U(80), wSC), U(26));
        }

        private int MeasureActionButtonWidth(DarkButton b, int minW)
        {
            if (b == null) return minW;
            int glyphPad = b.Glyph != ButtonGlyph.None ? U(18) : 0;
            return Math.Max(minW, TextRenderer.MeasureText(b.Text ?? "", b.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + U(16) + glyphPad);
        }

        private void LayoutActionBarButtons(int width)
        {
            if (pnlActionBar == null) return;
            int gap = U(5);
            int wSave = MeasureActionButtonWidth(btnSavePreset, U(82));
            int wShare = MeasureActionButtonWidth(btnSharePreset, U(72));
            int wImport = MeasureActionButtonWidth(btnImportPreset, U(72));
            int wMaster = MeasureActionButtonWidth(btnMasterToggle, U(104));
            int wRestore = MeasureActionButtonWidth(btnRestoreColors, U(98));
            int totalSingle = wSave + wShare + wImport + wMaster + wRestore + gap * 4;
            int iconW = U(32);
            int totalCompactIcons = wSave + iconW + iconW + wMaster + wRestore + gap * 4;

            if (presentationToolTips != null)
            {
                if (btnSharePreset != null) presentationToolTips.SetToolTip(btnSharePreset, btnSharePreset.Text);
                if (btnImportPreset != null) presentationToolTips.SetToolTip(btnImportPreset, btnImportPreset.Text);
            }

            if (totalSingle <= width)
            {
                pnlActionBar.Height = U(32);
                int h = U(32);
                if (btnSavePreset != null) { btnSavePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSavePreset.SetBounds(0, 0, wSave, h); }
                if (btnSharePreset != null) { btnSharePreset.IconOnly = false; btnSharePreset.AccessibleName = btnSharePreset.Text; btnSharePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSharePreset.SetBounds(wSave + gap, 0, wShare, h); }
                if (btnImportPreset != null) { btnImportPreset.IconOnly = false; btnImportPreset.AccessibleName = btnImportPreset.Text; btnImportPreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnImportPreset.SetBounds(wSave + wShare + gap * 2, 0, wImport, h); }
                if (btnRestoreColors != null) { btnRestoreColors.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnRestoreColors.SetBounds(width - wRestore, 0, wRestore, h); }
                if (btnMasterToggle != null) { btnMasterToggle.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnMasterToggle.SetBounds(width - wRestore - gap - wMaster, 0, wMaster, h); }
            }
            else if (totalCompactIcons <= width)
            {
                // Keep all 5 actions on one clean balanced row by turning Share/Import into crisp icon-only buttons
                pnlActionBar.Height = U(32);
                int h = U(32);
                if (btnSavePreset != null) { btnSavePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSavePreset.SetBounds(0, 0, wSave, h); }
                if (btnSharePreset != null) { btnSharePreset.IconOnly = true; btnSharePreset.AccessibleName = btnSharePreset.Text; btnSharePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSharePreset.SetBounds(wSave + gap, 0, iconW, h); }
                if (btnImportPreset != null) { btnImportPreset.IconOnly = true; btnImportPreset.AccessibleName = btnImportPreset.Text; btnImportPreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnImportPreset.SetBounds(wSave + iconW + gap * 2, 0, iconW, h); }
                if (btnRestoreColors != null) { btnRestoreColors.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnRestoreColors.SetBounds(width - wRestore, 0, wRestore, h); }
                if (btnMasterToggle != null) { btnMasterToggle.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnMasterToggle.SetBounds(width - wRestore - gap - wMaster, 0, wMaster, h); }
            }
            else
            {
                pnlActionBar.Height = U(68);
                int h = U(31);
                int row1Total = wSave + wShare + wImport + gap * 2;
                if (row1Total > width)
                {
                    int even = Math.Max(U(60), (width - gap * 2) / 3);
                    wSave = wShare = wImport = even;
                }
                if (btnSavePreset != null) { btnSavePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSavePreset.SetBounds(0, 0, wSave, h); }
                if (btnSharePreset != null) { btnSharePreset.IconOnly = false; btnSharePreset.AccessibleName = btnSharePreset.Text; btnSharePreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnSharePreset.SetBounds(wSave + gap, 0, wShare, h); }
                if (btnImportPreset != null) { btnImportPreset.IconOnly = false; btnImportPreset.AccessibleName = btnImportPreset.Text; btnImportPreset.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnImportPreset.SetBounds(wSave + wShare + gap * 2, 0, wImport, h); }

                int row2Total = wMaster + wRestore + gap;
                if (row2Total > width)
                {
                    wMaster = Math.Max(U(90), (width - gap) / 2);
                    wRestore = Math.Max(U(70), width - gap - wMaster);
                }
                if (btnMasterToggle != null) { btnMasterToggle.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnMasterToggle.SetBounds(0, U(36), wMaster, h); }
                if (btnRestoreColors != null) { btnRestoreColors.Anchor = AnchorStyles.Top | AnchorStyles.Left; btnRestoreColors.SetBounds(wMaster + gap, U(36), wRestore, h); }
            }
        }

        private void UpdateQuickTelemetry()
        {
            if (lblQuickHotkeys == null || profileManager == null) return;
            string displayModeStr = profileManager.DisplayTargetMode == 1
                ? Localization.Tr("TelemAllDisplays")
                : (profileManager.DisplayTargetMode == 2 && !string.IsNullOrWhiteSpace(profileManager.PinnedDisplayDevice)
                    ? profileManager.PinnedDisplayDevice
                    : Localization.Tr("TelemGameScreenAuto"));
            string gammaWord = Localization.Tr("GammaLabel").TrimEnd(':', ' ');
            lblQuickHotkeys.Text = string.Format(
                "{0}:  {1} ({2})  •  {3} ({4})  •  {5}/{6} ({7} \u00B10.02)\n" +
                "{8}:   {9}  •  {10}: {11}",
                Localization.Tr("TelemHotkeys"), HotkeyDisplay(0), Localization.Tr("TelemToggle"),
                HotkeyDisplay(1), Localization.Tr("TelemNextPreset"),
                HotkeyDisplay(2), HotkeyDisplay(3), gammaWord,
                Localization.Tr("TelemEngine"), Localization.Tr("EngineGdiShort"),
                Localization.Tr("TelemDisplay"), displayModeStr);
        }


        public void ApplyTheme(ThemeDefinition theme)
        {
            if (theme == null) return;

            this.BackColor = theme.WindowBack;
            this.ForeColor = theme.TextPrimary;
            UpdateDwmTitleBar(theme.IsDark);

            // Header
            if (pnlHeader != null) pnlHeader.BackColor = theme.HeaderBack;
            if (lblTitle != null) lblTitle.ForeColor = UiContrast.Readable(theme.Accent, theme.HeaderBack);

            if (cbLang != null) cbLang.ApplyTheme(theme);
            if (btnSupport != null) btnSupport.ApplyTheme(theme);

            if (btnMin != null)
            {
                btnMin.ApplyTheme(theme);
                btnMin.NormalColor = theme.HeaderBack;
                btnMin.BorderColor = Color.Transparent;
                btnMin.HoverColor = Color.FromArgb(40, theme.Accent);
                btnMin.ForeColor = theme.TextSecondary;
                btnMin.HoverForeColor = theme.Accent;
            }

            if (btnClose != null)
            {
                btnClose.ApplyTheme(theme);
                btnClose.NormalColor = theme.HeaderBack;
                btnClose.BorderColor = Color.Transparent;
                btnClose.HoverColor = Color.FromArgb(220, 38, 38);
                btnClose.ForeColor = theme.TextSecondary;
                btnClose.HoverForeColor = Color.White;
            }

            // Dashboard View Cards & Controls
            if (pnlDashboard != null) pnlDashboard.BackColor = theme.WindowBack;
            if (pnlGameCard != null) pnlGameCard.ApplyTheme(theme);
            if (lblGameLabel != null) lblGameLabel.ForeColor = theme.TextPrimary;
            if (cbGames != null) cbGames.ApplyTheme(theme);
            if (btnScanGames != null) btnScanGames.ApplyTheme(theme);
            if (btnBrowseGame != null) btnBrowseGame.ApplyTheme(theme);
            if (btnAddCurrentGame != null) btnAddCurrentGame.ApplyTheme(theme);
            if (btnDeleteGame != null) btnDeleteGame.ApplyTheme(theme, isDanger: true);
            if (lblExeInfo != null) UpdateExeInfoDisplay(currentGame, theme);

            if (pnlPresetsCard != null) pnlPresetsCard.ApplyTheme(theme);
            if (lblPresetTitle != null) lblPresetTitle.ForeColor = theme.TextSecondary;

            if (pnlSlidersCard != null) pnlSlidersCard.ApplyTheme(theme);
            if (pnlCurveCard != null) pnlCurveCard.ApplyTheme(theme);
            if (lblCurveCardTitle != null) lblCurveCardTitle.ForeColor = theme.Accent;
            if (lblSlidersTitle != null) lblSlidersTitle.ForeColor = theme.TextSecondary;
            if (lblGammaTitle != null) lblGammaTitle.ForeColor = theme.TextPrimary;
            if (lblGammaVal != null) lblGammaVal.ForeColor = theme.Accent;
            if (tbGamma != null) tbGamma.ApplyTheme(theme);

            if (lblBrightTitle != null) lblBrightTitle.ForeColor = theme.TextPrimary;
            if (lblBrightnessVal != null) lblBrightnessVal.ForeColor = theme.Accent;
            if (tbBrightness != null) tbBrightness.ApplyTheme(theme);

            if (lblContrastTitle != null) lblContrastTitle.ForeColor = theme.TextPrimary;
            if (lblContrastVal != null) lblContrastVal.ForeColor = theme.Accent;
            if (tbContrast != null) tbContrast.ApplyTheme(theme);

            if (lblShadowTitle != null) lblShadowTitle.ForeColor = theme.TextPrimary;
            if (lblShadowVal != null) lblShadowVal.ForeColor = theme.Accent;
            if (tbShadowBoost != null) tbShadowBoost.ApplyTheme(theme);

            if (lblCurveTitle != null) lblCurveTitle.ForeColor = theme.TextSecondary;
            if (lutCurveViewer != null) lutCurveViewer.ApplyTheme(theme);
            UpdateCurveButtonStyles();

            if (btnSavePreset != null) btnSavePreset.ApplyTheme(theme);
            if (btnSharePreset != null) btnSharePreset.ApplyTheme(theme);
            if (btnImportPreset != null) btnImportPreset.ApplyTheme(theme);
            if (btnResetAll != null) btnResetAll.ApplyTheme(theme);
            if (btnRestoreColors != null) btnRestoreColors.ApplyTheme(theme, isDanger: true);
            if (cbPresetOverflow != null) cbPresetOverflow.ApplyTheme(theme);
            if (btnAddPreset != null) btnAddPreset.ApplyTheme(theme);
            if (btnDeletePreset != null) btnDeletePreset.ApplyTheme(theme, isDanger: true);
            if (btnAdvancedPreset != null) btnAdvancedPreset.ApplyTheme(theme);
            UpdateQuickCompareButton();
            UpdateUnsavedIndicator();
            UpdateSliderResetButtons();
            if (btnMasterToggle != null) { btnMasterToggle.ApplyTheme(theme); UpdateMasterToggleButton(); }

            if (cardQuickInfo != null)
            {
                cardQuickInfo.ApplyTheme(theme);
                if (lblQuickHotkeys != null) lblQuickHotkeys.ForeColor = theme.TextSecondary;
            }

            // Settings View Cards & Controls
            if (pnlSettings != null) pnlSettings.BackColor = theme.WindowBack;
            if (cardDisplay != null) cardDisplay.ApplyTheme(theme);
            if (btnDiagnostics != null) btnDiagnostics.ApplyTheme(theme);
            if (btnWinDisplaySettings != null) btnWinDisplaySettings.ApplyTheme(theme);
            if (lblDisplayTarget != null) lblDisplayTarget.ForeColor = theme.TextPrimary;
            if (cbDisplayTarget != null) cbDisplayTarget.ApplyTheme(theme);
            if (chkAutoRestore != null) chkAutoRestore.ApplyTheme(theme);
            if (chkAllowDesktop != null) chkAllowDesktop.ApplyTheme(theme);
            if (chkHardwareBacklight != null) chkHardwareBacklight.ApplyTheme(theme);
            if (chkRampGuard != null) chkRampGuard.ApplyTheme(theme);

            if (cardAutomation != null) cardAutomation.ApplyTheme(theme);
            if (chkAutoDetect != null) chkAutoDetect.ApplyTheme(theme);
            if (chkShowOSD != null) chkShowOSD.ApplyTheme(theme);
            if (chkStartup != null) chkStartup.ApplyTheme(theme);
            if (chkColorAccuratePause != null) chkColorAccuratePause.ApplyTheme(theme);
            if (chkTrayFlyout != null) chkTrayFlyout.ApplyTheme(theme);

            if (cardAudio != null) cardAudio.ApplyTheme(theme);
            if (chkAudioFeedback != null) chkAudioFeedback.ApplyTheme(theme);
            if (lblVolTitle != null) lblVolTitle.ForeColor = theme.TextSecondary;
            if (tbAudioVolume != null) tbAudioVolume.ApplyTheme(theme);
            if (lblAudioVolVal != null) lblAudioVolVal.ForeColor = theme.Accent;

            if (cardAppearance != null) cardAppearance.ApplyTheme(theme);
            if (lblThemeTitle != null) lblThemeTitle.ForeColor = theme.TextSecondary;
            if (cbTheme != null)
            {
                cbTheme.ApplyTheme(theme);
                int idx = GetCurrentThemeIndex();
                if (cbTheme.SelectedIndex != idx)
                {
                    isUpdatingUI = true;
                    cbTheme.SelectedIndex = idx;
                    isUpdatingUI = false;
                }
            }
            if (lblOpacityTitle != null) lblOpacityTitle.ForeColor = theme.TextSecondary;
            if (tbOpacity != null) tbOpacity.ApplyTheme(theme);
            if (lblOpacityVal != null) lblOpacityVal.ForeColor = theme.Accent;

            if (cardTools != null) cardTools.ApplyTheme(theme);
            if (cardBackup != null) cardBackup.ApplyTheme(theme);
            UpdateSettingsTabStyles(theme);
            if (btnExportConfig != null) btnExportConfig.ApplyTheme(theme);
            if (btnImportConfig != null) btnImportConfig.ApplyTheme(theme);

            if (cardHotkeys != null) cardHotkeys.ApplyTheme(theme);
            if (lblHkItems != null)
            {
                for (int i = 0; i < lblHkItems.Length; i++)
                {
                    if (lblHkItems[i] != null) lblHkItems[i].ForeColor = theme.TextSecondary;
                }
            }
            if (btnHkItems != null)
            {
                for (int i = 0; i < btnHkItems.Length; i++)
                {
                    if (btnHkItems[i] != null) btnHkItems[i].Invalidate();
                }
            }
            if (btnResetHotkeys != null) btnResetHotkeys.ApplyTheme(theme);
            if (lblHkHint != null) lblHkHint.ForeColor = theme.TextMuted;

            ThemeNightScheduleCard(theme);
            ThemeUpdateCard(theme);

            // Status bar
            if (pnlStatus != null) pnlStatus.BackColor = theme.StatusBack;
            ThemePresentation(theme);
            RefreshPresentationView();

            if (currentGame != null)
            {
                RebuildPresetPills(currentGame);
            }

            this.Invalidate(true);
        }

        private void UpdateCurveButtonStyles()
        {
            var theme = ThemeManager.CurrentTheme;
            if (btnCurveLinear != null)
            {
                btnCurveLinear.ApplyTheme(theme);
                if (selectedCurveMode == 0)
                {
                    btnCurveLinear.BorderColor = theme.Accent;
                    btnCurveLinear.ForeColor = theme.Accent;
                    btnCurveLinear.NormalColor = theme.IsDark ? Color.FromArgb(24, 32, 54) : Color.FromArgb(224, 236, 255);
                    btnCurveLinear.Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold);
                }
                else
                {
                    btnCurveLinear.Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular);
                }
            }
            if (btnCurveSCurve != null)
            {
                btnCurveSCurve.ApplyTheme(theme);
                if (selectedCurveMode == 1)
                {
                    btnCurveSCurve.BorderColor = theme.Accent;
                    btnCurveSCurve.ForeColor = theme.Accent;
                    btnCurveSCurve.NormalColor = theme.IsDark ? Color.FromArgb(24, 32, 54) : Color.FromArgb(224, 236, 255);
                    btnCurveSCurve.Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold);
                }
                else
                {
                    btnCurveSCurve.Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular);
                }
            }

            if (lutCurveViewer != null && tbGamma != null && tbBrightness != null && tbContrast != null)
            {
                lutCurveViewer.SetParameters(tbGamma.Value / 100.0, tbBrightness.Value, tbContrast.Value, selectedCurveMode, EditorAdvanced());
            }
        }

        private string FormatGameDisplayName(GameProfile g)
        {
            if (g == null) return "";
            if (g.IsDesktop) return Localization.Tr("DesktopProfileName");
            return ProfileManager.IsProfileTargetMissing(g) ? ("⚠ " + g.Name) : g.Name;
        }

        private void UpdateExeInfoDisplay(GameProfile game, ThemeDefinition theme)
        {
            if (lblExeInfo == null || game == null) return;
            ThemeDefinition t = theme ?? ThemeManager.CurrentTheme;
            if (game.IsDesktop)
            {
                lblExeInfo.Text = Localization.Tr("Target") + " " + Localization.Tr("DesktopProfileName");
                lblExeInfo.ForeColor = t != null ? t.TextSecondary : Color.LightGray;
            }
            else if (ProfileManager.IsProfileTargetMissing(game))
            {
                string warn = string.IsNullOrWhiteSpace(game.ExePath)
                    ? Localization.Tr("ProfileTargetUnbound")
                    : (Localization.Tr("ProfileTargetMissing") + " — " + game.ExePath);
                lblExeInfo.Text = "⚠ " + warn;
                lblExeInfo.ForeColor = t != null
                    ? UiContrast.Readable(Color.FromArgb(245, 158, 11), t.CardBack)
                    : Color.Orange;
            }
            else
            {
                lblExeInfo.Text = Localization.Tr("Target") + " " + game.ExePath;
                lblExeInfo.ForeColor = t != null ? t.TextSecondary : Color.LightGray;
            }
            if (presentationToolTips != null) presentationToolTips.SetToolTip(lblExeInfo, lblExeInfo.Text);
        }

        private void PopulateGamesList()
        {
            isUpdatingUI = true;
            cbGames.Items.Clear();
            foreach (var g in profileManager.Games)
            {
                cbGames.Items.Add(FormatGameDisplayName(g));
            }

            if (cbGames.Items.Count > 0)
            {
                cbGames.SelectedIndex = 0;
            }
            isUpdatingUI = false;
            RefreshCompactLists();
        }

        private void SelectGame(GameProfile game)
        {
            _editorProfile = game;
            isUpdatingUI = true;
            if (cbGames != null && profileManager.Games.Contains(game))
                cbGames.SelectedIndex = profileManager.Games.IndexOf(game);

            if (lblExeInfo != null) UpdateExeInfoDisplay(game, ThemeManager.CurrentTheme);

            if (btnDeleteGame != null)
            {
                btnDeleteGame.Enabled = !game.IsDesktop && profileManager.Games.Count > 1;
            }

            RebuildPresetPills(game);
            isUpdatingUI = false;

            ColorPreset preset = game.GetActivePreset();
            if (preset != null)
            {
                LoadPresetToSliders(preset);
            }

            RefreshCompactLists();

            // A language/theme presentation rebuild must not schedule hardware or lose the preview.
            // Only apply to hardware when user actually selects a game.
            if (isToggledEnabled && !rebuildingLocalizedView)
            {
                if (_activeGameProfile != null && _editorProfile == _activeGameProfile)
                {
                    ReconcileHardware("SelectGameActive");
                }
                else if (_activeGameProfile == null && _editorProfile != null && _editorProfile.IsDesktop && profileManager.AllowDesktopBoost)
                {
                    ReconcileHardware("SelectGameDesktop");
                }
                else
                {
                    SetStatus(string.Format(Localization.Tr("StatusEditingDesktop"), game.IsDesktop ? Localization.Tr("DesktopProfileName") : game.Name, preset != null ? preset.Name : ""), ThemeManager.CurrentTheme.TextSecondary);
                }
            }
        }

        private void LoadPresetToSliders(ColorPreset preset)
        {
            if (preset == null) return;
            isUpdatingUI = true;
            tbGamma.Value = (int)Math.Round(preset.Gamma * 100);
            tbBrightness.Value = (int)Math.Round(preset.Brightness);
            tbContrast.Value = (int)Math.Round(preset.Contrast);
            if (tbShadowBoost != null) tbShadowBoost.Value = preset.Advanced.ShadowStrength;
            selectedCurveMode = preset.CurveMode;
            UpdateCurveButtonStyles();

            lblGammaVal.Text = preset.Gamma.ToString("0.00", CultureInfo.InvariantCulture);
            lblBrightnessVal.Text = ((int)Math.Round(preset.Brightness)).ToString() + "%";
            lblContrastVal.Text = ((int)Math.Round(preset.Contrast)).ToString() + "%";
            if (lblShadowVal != null) lblShadowVal.Text = preset.Advanced.ShadowStrength.ToString(CultureInfo.InvariantCulture) + "%";
            if (lutCurveViewer != null)
            {
                lutCurveViewer.SetParameters(preset.Gamma, preset.Brightness, preset.Contrast, preset.CurveMode, preset.Advanced);
            }
            isUpdatingUI = false;
            UpdateSliderResetButtons();
            RefreshCompactValues();
        }

        private void RebuildPresetPills(GameProfile game)
        {
            if (pnlPresetPills == null || game == null) return;
            while (pnlPresetPills.Controls.Count > 0)
            {
                Control c = pnlPresetPills.Controls[0];
                pnlPresetPills.Controls.RemoveAt(0);
                c.Dispose();
            }
            var theme = ThemeManager.CurrentTheme;
            pnlPresetPills.BackColor = theme.CardBack;

            if (btnDeletePreset != null) btnDeletePreset.Visible = game.Presets.Count > 1;
            if (btnAdvancedPreset != null)
            {
                btnAdvancedPreset.ApplyTheme(theme);
                var act = game.GetActivePreset();
                if (act != null && !act.Advanced.IsDefault)
                    btnAdvancedPreset.ForeColor = UiContrast.Readable(theme.Accent, btnAdvancedPreset.NormalColor);
            }

            if (game.Presets.Count > 4 && cbPresetOverflow != null)
            {
                bool prevUpdating = isUpdatingUI;
                isUpdatingUI = true;
                cbPresetOverflow.Items.Clear();
                int sel = 0;
                for (int i = 0; i < game.Presets.Count; i++)
                {
                    var preset = game.Presets[i];
                    cbPresetOverflow.Items.Add(string.Format(CultureInfo.InvariantCulture, "{0} ({1:0.00})", preset.Name, preset.Gamma));
                    if (string.Equals(preset.Name, game.SelectedPresetName, StringComparison.OrdinalIgnoreCase)) sel = i;
                }
                if (cbPresetOverflow.Items.Count > 0) cbPresetOverflow.SelectedIndex = sel;
                isUpdatingUI = prevUpdating;
            }
            else
            {
                foreach (var preset in game.Presets)
                {
                    bool isActive = string.Equals(preset.Name, game.SelectedPresetName, StringComparison.OrdinalIgnoreCase);
                    string btnText = string.Format(CultureInfo.InvariantCulture, "{0} ({1:0.00})", preset.Name, preset.Gamma);
                    DarkButton btn = new DarkButton
                    {
                        Text = btnText,
                        Height = U(30),
                        AutoSize = true,
                        Padding = new Padding(U(11), 0, U(11), 0),
                        Margin = new Padding(0, 0, U(6), 0),
                        Font = UiFontCache.Get("Segoe UI", 8.25f, isActive ? FontStyle.Bold : FontStyle.Regular)
                    };
                    btn.ApplyTheme(theme);
                    if (isActive)
                    {
                        btn.BorderColor = theme.Accent;
                        btn.ForeColor = UiContrast.Readable(theme.Accent, btn.NormalColor);
                        btn.NormalColor = theme.IsDark ? Color.FromArgb(24, 32, 54) : Color.FromArgb(224, 236, 255);
                    }
                    ColorPreset pCopy = preset;
                    btn.Click += delegate { SelectPresetFromUi(game, pCopy); };
                    pnlPresetPills.Controls.Add(btn);
                }
            }
            LayoutDashboardCards();
            RefreshCompactLists();
        }

        private AdvancedPresetOptions EditorAdvanced()
        {
            if (_editorProfile == null) return AdvancedPresetOptions.Default;
            AdvancedPresetOptions baseOpt = _editorProfile.GetActivePreset().Advanced;
            int shadow = tbShadowBoost != null ? tbShadowBoost.Value : baseOpt.ShadowStrength;
            if (shadow == baseOpt.ShadowStrength) return baseOpt;
            return new AdvancedPresetOptions(shadow, baseOpt.ShadowCutoff, baseOpt.Kelvin, baseOpt.TransitionMs,
                baseOpt.PreserveCalibration, baseOpt.RedGain, baseOpt.GreenGain, baseOpt.BlueGain);
        }

        private void OnAdvancedPresetClick(object sender, EventArgs e)
        {
            var editor = _editorProfile;
            if (configImportPending || editor == null || closingPending || closingApproved || isExportMatrixRequested || activeAdvancedDialog != null || advancedRestorePending) return;
            var preset = editor.GetActivePreset();
            var original = preset.Advanced;
            using (var dialog = new AdvancedPresetDialog(preset, tbGamma.Value / 100.0, tbBrightness.Value, tbContrast.Value, selectedCurveMode))
            {
                bool hardwareEnabled = hardwareQueue != null && !hardwareQueue.IsSealed && !recoveryBusy && recoveryDialog == null;
                try
                {
                    if (hardwareEnabled)
                    {
                        // Suspend ordinary reconciliation while the modal editor holds its lease.
                        activeAdvancedDialog = dialog;
                        dialog.AttachHardwarePreview(new HardwarePreviewSession(hardwareQueue), delegate
                        {
                            return isToggledEnabled && !closingPending && !closingApproved && !IsDisposed &&
                                !hardwareQueue.IsSealed && _editorProfile == editor && profileManager.Games.Contains(editor) &&
                                editor.GetActivePreset() == preset && preset.Advanced == original;
                        });
                    }
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    if (closingPending || closingApproved || IsDisposed) return;
                    if (_editorProfile != editor || !profileManager.Games.Contains(editor) || editor.GetActivePreset() != preset || preset.Advanced != original)
                    {
                        SetStatusKey("AdvancedChanged", Color.Orange);
                        return;
                    }
                    preset.Advanced = dialog.Options;
                    TrySaveConfig();
                    RebuildPresetPills(editor);
                    ApplySlidersLive();
                }
                finally
                {
                    if (hardwareEnabled)
                    {
                        dialog.DetachHardwarePreview();
                        activeAdvancedDialog = null;
                        FinishAdvancedPreview();
                    }
                }
            }
        }

        private void FinishAdvancedPreview()
        {
            if (closingPending || closingApproved || IsDisposed || hardwareQueue == null || hardwareQueue.IsSealed) return;
            advancedRestorePending = true;
            SetStatus(Localization.Tr("HardwarePreviewRestoring"), ThemeManager.CurrentTheme.TextSecondary);
            PostHardware(true, HardwarePreviewSession.RestoreBaseline, delegate(ApplyResult result)
            {
                advancedRestorePending = false;
                if (!result.Success)
                {
                    // Do not resume a normal boost over an unverified preview restoration.
                    DisableMasterAndPersist();
                    UpdateMasterToggleButton(); RebuildTrayMenu();
                    SetStatus(Localization.Tr("StatusRestorePending"), Color.FromArgb(255, 140, 60));
                    return;
                }
                ReconcileHardware("AdvancedPreviewClosed");
            });
        }

    }
}
