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
        private void OnAddActiveGameClick(object sender, EventArgs e)
        {
            if (activePickerCountdown > 0)
            {
                activePickerTimer.Stop();
                activePickerCountdown = 0;
                btnAddCurrentGame.Text = Localization.Tr("BtnAddGame");
                SetStatusKey("StatusActiveWinCancel", ThemeManager.CurrentTheme.TextSecondary);
                return;
            }

            activePickerCountdown = 3;
            btnAddCurrentGame.Text = string.Format("{0} ({1}s)...", Localization.Tr("BtnAddGame"), activePickerCountdown);
            SetStatusKey("StatusActiveWinPrompt", ThemeManager.CurrentTheme.Accent);

            if (activePickerTimer == null)
            {
                activePickerTimer = new Timer();
                activePickerTimer.Interval = 1000;
                activePickerTimer.Tick += delegate
                {
                    activePickerCountdown--;
                    if (activePickerCountdown > 0)
                    {
                        btnAddCurrentGame.Text = string.Format("{0} ({1}s)...", Localization.Tr("BtnAddGame"), activePickerCountdown);
                    }
                    else
                    {
                        activePickerTimer.Stop();
                        btnAddCurrentGame.Text = Localization.Tr("BtnAddGame");
                        ProcessActiveWindowSelection();
                    }
                };
            }
            activePickerTimer.Start();
        }

        private void ProcessActiveWindowSelection()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == this.Handle)
            {
                SetStatusKey("StatusActiveWinExpired", ThemeManager.CurrentTheme.TextSecondary);
                return;
            }

            string path = gameWatcher.GetProcessImagePathFromHwnd(fg);
            if (String.IsNullOrEmpty(path) || GameWatcher.IsOwnAlias(Path.GetFileName(path)) ||
                String.Equals(Path.GetFileName(path), "explorer.exe", StringComparison.OrdinalIgnoreCase))
            {
                SetStatus(Localization.Tr("S3NoExe"), Color.Orange);
                return;
            }
            AddExecutableProfile(path, Path.GetFileNameWithoutExtension(path));
        }

        private void AddExecutableProfile(string path, string friendlyName)
        {
            path = ExecutableMatcher.AbsoluteExe(path);
            if (path == null || GameWatcher.IsOwnAlias(Path.GetFileName(path)))
            {
                SetStatus(Localization.Tr("S3NoExe"), Color.Orange);
                return;
            }
            bool ambiguous;
            var existing = ExecutableMatcher.Match(profileManager.Games, path, null, true, out ambiguous);
            if (ambiguous)
            {
                SetStatus(Localization.Tr("S3AmbiguousExe"), Color.Orange);
                return;
            }
            if (existing != null)
            {
                cbGames.SelectedItem = existing.Name;
                SelectGame(existing);
                SetStatus(existing.Name, ThemeManager.CurrentTheme.Accent);
                return;
            }
            string baseName = (friendlyName ?? "").Trim().Replace("\r", " ").Replace("\n", " ").Replace("\0", "");
            if (baseName.Length == 0) baseName = Path.GetFileNameWithoutExtension(path);
            string name = baseName;
            for (int i = 2; profileManager.FindGameByName(name) != null; i++) name = baseName + " (" + i + ")";
            var newProfile = new GameProfile(name, path);
            newProfile.Presets.Add(new ColorPreset("Day", 1.10, 50, 50, 0));
            newProfile.Presets.Add(new ColorPreset("Night", 1.75, 54, 60, 1));
            newProfile.SelectedPresetName = "Night";
            profileManager.Games.Add(newProfile);
            if (!TrySaveConfig())
            {
                profileManager.Games.Remove(newProfile);
                PopulateGamesList();
                return;
            }
            PopulateGamesList();
            SelectGame(newProfile);
            AudioFeedback.Play(AudioTone.StepUp);
            SetStatus(name, ThemeManager.CurrentTheme.Accent);
        }

        private void OnScanGamesClick(object sender, EventArgs e)
        {
            SetStatusKey("StatusScanningGames", ThemeManager.CurrentTheme.Accent);
            btnScanGames.Enabled = false;

            var scanOwner = profileManager;
            GameScanner.ScanAllAsync(delegate(List<GameProfile> scanned)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (configImportPending || scanOwner != profileManager || IsDisposed || closingPending || closingApproved) return;
                    btnScanGames.Enabled = true;
                    var addedProfiles = new List<GameProfile>();
                    foreach (var g in scanned)
                    {
                        if (profileManager.FindGameByName(g.Name) == null)
                        {
                            profileManager.Games.Add(g);
                            addedProfiles.Add(g);
                        }
                    }

                    if (addedProfiles.Count > 0)
                    {
                        if (!TrySaveConfig())
                        {
                            foreach (var addedProfile in addedProfiles) profileManager.Games.Remove(addedProfile);
                            PopulateGamesList();
                            return;
                        }
                        PopulateGamesList();
                        AudioFeedback.Play(AudioTone.StepUp);
                        SetStatus(string.Format(Localization.Tr("ScanResultMsg"), addedProfiles.Count), ThemeManager.CurrentTheme.Accent);
                    }
                    else
                    {
                        SetStatus(Localization.Tr("ScanNoNewMsg"), ThemeManager.CurrentTheme.TextSecondary);
                    }
                });
            });
        }

        private void OnBrowseGameClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Executable files (*.exe)|*.exe";
                ofd.CheckFileExists = true;
                ofd.Title = Localization.Tr("BrowseGameTitle");
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string path = ofd.FileName;
                    string friendlyName = null;
                    try
                    {
                        var vi = FileVersionInfo.GetVersionInfo(path);
                        if (!string.IsNullOrEmpty(vi.FileDescription)) friendlyName = vi.FileDescription.Trim();
                    }
                    catch { }
                    if (string.IsNullOrEmpty(friendlyName)) friendlyName = Path.GetFileNameWithoutExtension(path);

                    AddExecutableProfile(path, friendlyName);
                }
            }
        }

        private void OnDeleteGameClick(object sender, EventArgs e)
        {
            if (currentGame == null || currentGame.IsDesktop)
            {
                SetStatusKey("ProtectedDesktopMsg", Color.Orange);
                return;
            }

            if (profileManager.Games.Count <= 1)
            {
                SetStatusKey("CannotDeleteLastMsg", Color.Orange);
                return;
            }

            var toDelete = currentGame;
            int index = profileManager.Games.IndexOf(toDelete);
            bool removed = profileManager.DeleteProfile(toDelete);
            if (removed)
            {
                if (!TrySaveConfig())
                {
                    profileManager.Games.Insert(Math.Max(0, index), toDelete);
                    PopulateGamesList();
                    SelectGame(toDelete);
                    return;
                }
                if (_activeGameProfile == toDelete) _activeGameProfile = null;
                if (_lastActiveGameProfile == toDelete) _lastActiveGameProfile = null;
                _editorProfile = null;
                PopulateGamesList();
                if (profileManager.Games.Count > 0) SelectGame(profileManager.Games[0]);
                ReconcileHardware("DeleteGame");
            }
        }

        private void OnSavePresetClick(object sender, EventArgs e)
        {
            if (currentGame == null || configImportPending || closingPending || closingApproved) return;
            ColorPreset currentPreset = currentGame.GetActivePreset();
            if (currentPreset != null)
            {
                double oldGamma = currentPreset.Gamma, oldBrightness = currentPreset.Brightness, oldContrast = currentPreset.Contrast;
                int oldCurve = currentPreset.CurveMode;
                AdvancedPresetOptions oldAdvanced = currentPreset.Advanced;
                currentPreset.Gamma = tbGamma.Value / 100.0;
                currentPreset.Brightness = tbBrightness.Value;
                currentPreset.Contrast = tbContrast.Value;
                currentPreset.CurveMode = selectedCurveMode;
                currentPreset.Advanced = EditorAdvanced();
                if (!TrySaveConfig())
                {
                    currentPreset.Gamma = oldGamma; currentPreset.Brightness = oldBrightness;
                    currentPreset.Contrast = oldContrast; currentPreset.CurveMode = oldCurve;
                    currentPreset.Advanced = oldAdvanced;
                    LoadPresetToSliders(currentPreset); RebuildPresetPills(currentGame);
                    ReconcileHardware("SavePresetFailed");
                    return;
                }

                RebuildPresetPills(currentGame);
                UpdateUnsavedIndicator();
                AudioFeedback.Play(AudioTone.StepUp);
                SetStatus(string.Format(Localization.Tr("StatusPresetSaved"), currentPreset.Name), ThemeManager.CurrentTheme.AccentSecondary);
            }
        }

        private void AddNamedPresetFromTemplate(string baseName, double gamma, double brightness, double contrast, int curveMode, AdvancedPresetOptions advanced)
        {
            if (currentGame == null || configImportPending || closingPending || closingApproved) return;
            string name = baseName;
            int suffix = 2;
            while (currentGame.Presets.Exists(delegate(ColorPreset p) { return string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase); }))
            {
                name = baseName + " " + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }
            string prevSelected = currentGame.SelectedPresetName;
            var newPreset = new ColorPreset(name, gamma, brightness, contrast, curveMode) { Advanced = advanced ?? AdvancedPresetOptions.Default };
            currentGame.Presets.Add(newPreset);
            currentGame.SelectedPresetName = name;
            if (!TrySaveConfig())
            {
                currentGame.Presets.Remove(newPreset);
                currentGame.SelectedPresetName = prevSelected;
                SelectGame(currentGame);
                return;
            }
            SelectGame(currentGame);
            AudioFeedback.Play(AudioTone.StepUp);
            SetStatus(string.Format(Localization.Tr("StatusPresetCreated"), name), ThemeManager.CurrentTheme.AccentSecondary);
        }

        private void AddCustomPresetPrompt()
        {
            if (currentGame == null) return;
            string defName = "Custom " + (currentGame.Presets.Count + 1);
            string name = DarkInputDialog.Prompt(this, Localization.Tr("PresetPromptTitle"), Localization.Tr("PresetPromptDesc"), defName, ThemeManager.CurrentTheme);
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (name.IndexOfAny(new[] { '=', '\r', '\n', '\0' }) >= 0)
            {
                SetStatusKey("ErrInvalidPresetName", Color.Orange);
                AudioFeedback.Play(AudioTone.Reset);
                return;
            }
            if (currentGame.Presets.Exists(delegate(ColorPreset p) { return string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase); }))
            {
                SetStatus(string.Format(Localization.Tr("ErrPresetExists"), name), Color.Orange);
                AudioFeedback.Play(AudioTone.Reset);
                return;
            }

            double g = tbGamma.Value / 100.0;
            double b = tbBrightness.Value;
            double c = tbContrast.Value;
            int mode = selectedCurveMode;

            string prevSelected = currentGame.SelectedPresetName;
            var newPreset = new ColorPreset(name, g, b, c, mode) { Advanced = EditorAdvanced() };
            currentGame.Presets.Add(newPreset);
            currentGame.SelectedPresetName = name;
            if (!TrySaveConfig())
            {
                currentGame.Presets.Remove(newPreset);
                currentGame.SelectedPresetName = prevSelected;
                SelectGame(currentGame);
                return;
            }

            SelectGame(currentGame);
            AudioFeedback.Play(AudioTone.StepUp);
            SetStatus(string.Format(Localization.Tr("StatusPresetCreated"), name), ThemeManager.CurrentTheme.AccentSecondary);
        }

        private void OnAddPresetClick(object sender, EventArgs e)
        {
            if (currentGame == null) return;
            Control anchor = sender as Control;
            if (anchor == null || isExportMatrixRequested)
            {
                AddCustomPresetPrompt();
                return;
            }
            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add(Localization.Tr("TemplateCustom"), delegate { AddCustomPresetPrompt(); });
            menu.MenuItems.Add("-");
            menu.MenuItems.Add(Localization.Tr("TemplateTarkovShadow"), delegate
            {
                AddNamedPresetFromTemplate("Tarkov Shadow Lift", 1.35, 50, 54, 1,
                    new AdvancedPresetOptions(45, 40, 6500, 0, false, 100, 100, 100));
            });
            menu.MenuItems.Add(Localization.Tr("TemplateTarkovNight"), delegate
            {
                AddNamedPresetFromTemplate("Tarkov Night Raid", 1.55, 52, 56, 1,
                    new AdvancedPresetOptions(60, 45, 6500, 0, false, 100, 100, 100));
            });
            menu.MenuItems.Add(Localization.Tr("TemplateProjectorLamp"), delegate
            {
                AddNamedPresetFromTemplate("Projector Lamp Boost", 1.30, 50, 56, 1,
                    new AdvancedPresetOptions(35, 40, 6500, 0, false, 100, 94, 98));
            });
            menu.MenuItems.Add(Localization.Tr("TemplateNightShield"), delegate
            {
                AddNamedPresetFromTemplate("Night Shield 4800K", 1.00, 48, 50, 0,
                    new AdvancedPresetOptions(0, 40, 4800, 0, false, 100, 100, 100));
            });
            menu.Show(anchor, new Point(0, anchor.Height));
        }

        private void OnDeletePresetClick(object sender, EventArgs e)
        {
            if (currentGame == null) return;
            if (currentGame.Presets.Count <= 1)
            {
                SetStatusKey("CannotDeleteLastPreset", Color.Orange);
                return;
            }

            ColorPreset active = currentGame.GetActivePreset();
            int idx = currentGame.Presets.IndexOf(active);
            currentGame.Presets.Remove(active);
            currentGame.SelectedPresetName = currentGame.Presets[0].Name;
            if (!TrySaveConfig())
            {
                if (idx >= 0 && idx <= currentGame.Presets.Count) currentGame.Presets.Insert(idx, active);
                else currentGame.Presets.Add(active);
                currentGame.SelectedPresetName = active.Name;
                SelectGame(currentGame);
                return;
            }

            SelectGame(currentGame);
            AudioFeedback.Play(AudioTone.StepDown);
            SetStatusKey("StatusPresetDeleted", ThemeManager.CurrentTheme.TextSecondary);
        }

        private void OnSharePresetClick(object sender, EventArgs e)
        {
            if (currentGame == null) return;
            ColorPreset p = currentGame.GetActivePreset();
            if (p == null) return;

            string code = string.Format(CultureInfo.InvariantCulture, "GCC:P:{0}:{1:0.00}:{2}:{3}:{4}",
                p.Name, p.Gamma, (int)Math.Round(p.Brightness), (int)Math.Round(p.Contrast), p.CurveMode) + p.Advanced.Suffix(":");

            try
            {
                Clipboard.SetText(code);
                AudioFeedback.Play(AudioTone.StepUp);
                SetStatus(Localization.Tr("PresetCopied") + " [" + code + "]", ThemeManager.CurrentTheme.AccentSecondary);

                string oldText = btnSharePreset.Text;
                Color oldBorder = btnSharePreset.BorderColor;
                if (btnSharePreset.IconOnly)
                {
                    btnSharePreset.BorderColor = ThemeManager.CurrentTheme.AccentSecondary;
                    btnSharePreset.Invalidate();
                }
                else
                {
                    btnSharePreset.Text = "✓ " + Localization.Tr("ProjectCopied");
                }
                Timer t = new Timer { Interval = 1600 };
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    if (!btnSharePreset.IsDisposed)
                    {
                        if (btnSharePreset.IconOnly) btnSharePreset.BorderColor = oldBorder;
                        else btnSharePreset.Text = oldText;
                        btnSharePreset.Invalidate();
                    }
                };
                t.Start();
            }
            catch { }
        }

        private void OnImportPresetClick(object sender, EventArgs e)
        {
            if (currentGame == null) return;
            try
            {
                string clip = Clipboard.GetText();
                if (string.IsNullOrEmpty(clip) || !clip.StartsWith("GCC:P:", StringComparison.OrdinalIgnoreCase))
                {
                    SetStatusKey("InvalidPresetCode", Color.Orange);
                    AudioFeedback.Play(AudioTone.Reset);
                    return;
                }

                string[] parts = clip.Trim().Split(':');
                if (parts.Length < 7)
                {
                    SetStatusKey("InvalidPresetCode", Color.Orange);
                    AudioFeedback.Play(AudioTone.Reset);
                    return;
                }

                string name = parts[2];
                double gamma = double.Parse(parts[3], CultureInfo.InvariantCulture);
                double bright = double.Parse(parts[4], CultureInfo.InvariantCulture);
                double contrast = double.Parse(parts[5], CultureInfo.InvariantCulture);
                int curve = int.Parse(parts[6]);
                AdvancedPresetOptions importedAdvanced = AdvancedPresetOptions.FromFields(parts, 7);
                if (!ColorPreset.ValidParameters(gamma, bright, contrast, curve) ||
                    !AdvancedPresetOptions.ValidFields(parts, 7) || string.IsNullOrWhiteSpace(name) ||
                    name.IndexOfAny(new[] { '=', '\r', '\n', '\0' }) >= 0)
                    throw new FormatException("Invalid preset parameters");

                ColorPreset found = null;
                foreach (var p in currentGame.Presets)
                {
                    if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        found = p;
                        break;
                    }
                }

                var originalPreset = found;
                string previousSelection = currentGame.SelectedPresetName;
                ColorPreset previousPreset = found == null ? null :
                    new ColorPreset(found.Name, found.Gamma, found.Brightness, found.Contrast, found.CurveMode) { Advanced = found.Advanced };
                if (found != null)
                {
                    found.Gamma = gamma;
                    found.Brightness = bright;
                    found.Contrast = contrast;
                    found.CurveMode = curve;
                    found.Advanced = importedAdvanced;
                }
                else
                {
                    found = new ColorPreset(name, gamma, bright, contrast, curve) { Advanced = importedAdvanced };
                    currentGame.Presets.Add(found);
                }

                currentGame.SelectedPresetName = found.Name;
                if (!TrySaveConfig())
                {
                    if (originalPreset == null) currentGame.Presets.Remove(found);
                    else
                    {
                        found.Gamma = previousPreset.Gamma; found.Brightness = previousPreset.Brightness;
                        found.Contrast = previousPreset.Contrast; found.CurveMode = previousPreset.CurveMode;
                        found.Advanced = previousPreset.Advanced;
                    }
                    currentGame.SelectedPresetName = previousSelection;
                    SelectGame(currentGame);
                    return;
                }
                SelectGame(currentGame);
                AudioFeedback.Play(AudioTone.StepUp);
                SetStatus(Localization.Tr("PresetImported") + " (" + found.Name + ")", ThemeManager.CurrentTheme.AccentSecondary);
            }
            catch (Exception ex)
            {
                SetStatus(string.Format(Localization.Tr("ErrImportFailed"), ex.Message), Color.Orange);
                AudioFeedback.Play(AudioTone.Reset);
            }
        }

        private void OnExportConfigClick(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Configuration files (*.ini)|*.ini|All files (*.*)|*.*";
                sfd.FileName = "VisioNAT_Backup_" + DateTime.Now.ToString("yyyyMMdd") + ".ini";
                sfd.Title = Localization.Tr("BtnExportConfig").TrimEnd('.');
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        if (!TrySaveConfig()) throw new IOException("Configuration could not be saved");
                        string cfgPath = Program.ConfigPath;
                        File.Copy(cfgPath, sfd.FileName, true);
                        AudioFeedback.Play(AudioTone.StepUp);
                        SetStatus(string.Format(Localization.Tr("StatusBackupSaved"), Path.GetFileName(sfd.FileName)), ThemeManager.CurrentTheme.AccentSecondary);
                    }
                    catch (Exception ex)
                    {
                        SetStatus(string.Format(Localization.Tr("ErrBackupFailed"), ex.Message), Color.Orange);
                        AudioFeedback.Play(AudioTone.Reset);
                    }
                }
            }
        }

        private void OnImportConfigClick(object sender, EventArgs e)
        {
            if (configImportPending || closingPending || closingApproved || recoveryBusy || recoveryDialog != null ||
                activeAdvancedDialog != null || advancedRestorePending || isExportMatrixRequested) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Configuration files (*.ini)|*.ini|All files (*.*)|*.*";
                ofd.Title = Localization.Tr("BtnImportConfig").TrimEnd('.');
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                ProfileManager candidate; string error;
                if (!ProfileManager.TryCreateImportCandidate(ofd.FileName, Program.ConfigPath, out candidate, out error) &&
                    !ProfileManager.TryCreateImportCandidate(ofd.FileName, Program.ConfigPath, out candidate, out error, true))
                {
                    SetStatus(error + " • " + Localization.Tr("ImportExistingKept"), Color.Orange);
                    AudioFeedback.Play(AudioTone.Reset);
                    return;
                }
                string migrationWarning = string.IsNullOrEmpty(candidate.ImportMigrationSummary) ? "" :
                    "\n\n" + Localization.Tr("ImportMigrationNotice") + "\n" + candidate.ImportMigrationSummary;
                if (MessageBox.Show(string.Format(Localization.Tr("ImportConfirmQuestion"), candidate.Games.Count) + migrationWarning,
                    "VisioNAT", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                string sourceName = Path.GetFileName(ofd.FileName);
                candidate.StartWithWindows = profileManager.StartWithWindows;
                candidate.MasterEnabled = false;
                configImportPending = true;
                isToggledEnabled = false; // stop new hardware applies without touching original file
                UpdateMasterToggleButton();
                this.Enabled = false;
                SetStatus(Localization.Tr("ImportRestoringFirst"), ThemeManager.CurrentTheme.TextSecondary);
                PostHardware(true, HardwareRuntime.Restore, delegate(ApplyResult result)
                {
                    // Do not commit before the real serialized restore has completed.
                    // Pending UI/game actions are blocked until the transaction ends.
                    if (!configImportPending) return; // explicit exit cancelled import
                    configImportPending = false;
                    this.Enabled = true;
                    if (IsDisposed || closingPending || closingApproved) return;
                    if (!result.Success)
                    {
                        profileManager.MasterEnabled = false;
                        configSaveFailed = true;
                        SetStatus(Localization.Tr("ImportRestoreFailed"), Color.Orange);
                        UpdateMasterToggleButton(); RebuildTrayMenu();
                        return;
                    }
                    if (!candidate.SaveImported())
                    {
                        profileManager.MasterEnabled = false;
                        configSaveFailed = true;
                        SetStatus(Localization.Tr("ImportCommitFailed"), Color.Orange);
                        UpdateMasterToggleButton(); RebuildTrayMenu();
                        return;
                    }

                    try
                    {
                        profileManager = candidate;
                        fullClientSize = new Size(candidate.WindowWidth, candidate.WindowHeight);
                        configSaveFailed = false;
                        Localization.CurrentLanguage = profileManager.Language;
                        ThemeManager.SetCurrentTheme(profileManager.Theme);
                        AudioFeedback.Enabled = profileManager.AudioFeedbackEnabled;
                        AudioFeedback.Volume = profileManager.AudioFeedbackVolume;
                        if (gameWatcher != null) { gameWatcher.Stop(); gameWatcher.Dispose(); }
                        _activeGameProfile = null;
                        _lastActiveGameProfile = null;
                        _editorProfile = null;
                        gameWatcher = new GameWatcher(profileManager);
                        BindEvents();
                        if (profileManager.AutoDetectGames) gameWatcher.Start();
                        if (hotkeyManager != null)
                        {
                            hotkeyManager.UnregisterAll();
                            hotkeyManager.RegisterAll(profileManager.Hotkeys);
                        }
                        BuildUI();
                        ApplyTheme(ThemeManager.CurrentTheme);
                        PopulateGamesList();
                        if (profileManager.Games.Count > 0) SelectGame(profileManager.Games[0]);
                        RebuildTrayMenu();
                        SetStatus(string.Format(Localization.Tr("StatusConfigImported"), sourceName), ThemeManager.CurrentTheme.AccentSecondary);
                    }
                    catch (Exception ex)
                    {
                        // The committed configuration is valid and its predecessor
                        // was archived. Never silently apply partially rebuilt UI.
                        isToggledEnabled = false;
                        profileManager.MasterEnabled = false;
                        SetStatus(string.Format(Localization.Tr("StatusImportRestart"), ex.Message), Color.Orange);
                    }
                });
            }
        }


        private static Icon CreateTrayIcon()
        {
            try
            {
                string trayIcoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tray_icon.ico");
                if (File.Exists(trayIcoPath))
                {
                    return new Icon(trayIcoPath, SystemInformation.SmallIconSize);
                }
                string appIcoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico");
                if (File.Exists(appIcoPath))
                {
                    return new Icon(appIcoPath, SystemInformation.SmallIconSize);
                }
            }
            catch { }

            try
            {
                using (Bitmap bmp = new Bitmap(32, 32))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    // Dark badge circle #0f111a
                    using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(15, 17, 26)))
                    {
                        g.FillEllipse(bgBrush, 1, 1, 29, 29);
                    }

                    // Electric cyan border #00d4ff
                    using (Pen borderPen = new Pen(Color.FromArgb(0, 212, 255), 1.8f))
                    {
                        g.DrawEllipse(borderPen, 1.5f, 1.5f, 28f, 28f);
                    }

                    // Neon Cyan Lightning ⚡ #7dcfff
                    using (SolidBrush boltBrush = new SolidBrush(Color.FromArgb(125, 207, 255)))
                    {
                        PointF[] boltPoints = new PointF[]
                        {
                            new PointF(18f, 4f),
                            new PointF(9f, 16f),
                            new PointF(15f, 16f),
                            new PointF(13f, 28f),
                            new PointF(23f, 14f),
                            new PointF(17f, 14f)
                        };
                        g.FillPolygon(boltBrush, boltPoints);
                    }

                    IntPtr hIcon = bmp.GetHicon();
                    return Icon.FromHandle(hIcon);
                }
            }
            catch
            {
                return SystemIcons.Application;
            }
        }

        private void SetupTray()
        {
            trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                Text = BuildInfo.DisplayName + " (NAT Suite)",
                Visible = true
            };

            ContextMenu menu = new ContextMenu();
            menu.Popup += delegate { RebuildTrayMenu(menu); };
            RebuildTrayMenu(menu);

            trayIcon.ContextMenu = menu;

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Middle)
                {
                    HandleHotkey(HotkeyManager.HK_TOGGLE);
                }
                else if (e.Button == MouseButtons.Left)
                {
                    if (profileManager.TrayQuickFlyout)
                    {
                        ToggleTrayFlyout();
                    }
                    else if (this.Visible && this.WindowState != FormWindowState.Minimized)
                    {
                        this.WindowState = FormWindowState.Minimized;
                        this.Hide();
                    }
                    else
                    {
                        ShowAndRestoreWindow();
                    }
                }
            };

            trayIcon.DoubleClick += delegate
            {
                CloseTrayFlyout();
                ShowAndRestoreWindow();
            };
        }

        private int GetPauseRemainingMinutes()
        {
            if (!pauseUntilUtc.HasValue) return 0;
            TimeSpan rem = pauseUntilUtc.Value - DateTime.UtcNow;
            if (rem.TotalSeconds <= 0) return 0;
            return Math.Max(1, (int)Math.Ceiling(rem.TotalMinutes));
        }

        private void TogglePauseOneHour()
        {
            if (configImportPending || closingPending || closingApproved) return;
            if (pauseUntilUtc.HasValue && DateTime.UtcNow < pauseUntilUtc.Value)
            {
                pauseUntilUtc = null;
                if (pauseTimer != null) pauseTimer.Stop();
            }
            else
            {
                pauseUntilUtc = DateTime.UtcNow.AddHours(1);
                if (pauseTimer == null)
                {
                    pauseTimer = new Timer { Interval = 30000 };
                    pauseTimer.Tick += delegate
                    {
                        if (!pauseUntilUtc.HasValue || DateTime.UtcNow >= pauseUntilUtc.Value)
                        {
                            pauseUntilUtc = null;
                            pauseTimer.Stop();
                            RebuildTrayMenu();
                            ReconcileHardware("PauseExpired");
                        }
                    };
                }
                pauseTimer.Start();
            }
            RebuildTrayMenu();
            ReconcileHardware("PauseToggle");
            SyncTrayFlyout();
        }

        private void SyncNightScheduleTimer()
        {
            if (isExportMatrixRequested || profileManager == null) return;
            if (profileManager.NightScheduleEnabled)
            {
                if (nightScheduleTimer == null)
                {
                    nightScheduleTimer = new Timer { Interval = 60000 };
                    nightScheduleTimer.Tick += delegate
                    {
                        if (!closingPending && !closingApproved && isToggledEnabled)
                            ReconcileHardware("NightScheduleTick");
                    };
                }
                nightScheduleTimer.Start();
            }
            else if (nightScheduleTimer != null)
            {
                nightScheduleTimer.Stop();
            }
        }

        private void CloseTrayFlyout()
        {
            if (trayFlyout != null && !trayFlyout.IsDisposed)
            {
                try { trayFlyout.Close(); } catch { }
            }
            trayFlyout = null;
        }

        private string flyoutSelectedDevice = "";

        private void SyncTrayFlyout()
        {
            if (trayFlyout == null || trayFlyout.IsDisposed) return;
            GameProfile target = _activeGameProfile ?? _lastActiveGameProfile ?? _editorProfile;
            int gVal = tbGamma != null ? tbGamma.Value : 100;
            if (target != null && target != _editorProfile && target.GetActivePreset() != null)
                gVal = (int)Math.Round(target.GetActivePreset().Gamma * 100.0);
            bool ddcOn = profileManager != null && profileManager.HardwareBrightnessEnabled;
            MonitorBacklightSnapshot cached = (ddcOn && backlightController != null)
                ? backlightController.GetCachedSnapshot(flyoutSelectedDevice)
                : null;
            int? hwPct = cached != null ? cached.BrightnessPercent : null;
            int? hwContrast = cached != null ? cached.ContrastPercent : null;
            string hwSrc = cached != null ? cached.Source : null;
            trayFlyout.SyncState(target, isToggledEnabled, GetPauseRemainingMinutes(), gVal, hwPct, hwSrc, hwContrast);
        }

        private void RequestFlyoutBacklightRead(TrayFlyoutForm targetFlyout, string deviceName)
        {
            if (profileManager == null || !profileManager.HardwareBrightnessEnabled || backlightController == null) return;
            backlightController.ReadMonitorAsync(deviceName, delegate(int token, MonitorBacklightSnapshot snap)
            {
                if (snap == null || (!snap.BrightnessPercent.HasValue && !snap.ContrastPercent.HasValue)) return;
                try
                {
                    if (!IsDisposed && IsHandleCreated && targetFlyout != null && !targetFlyout.IsDisposed)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (trayFlyout == targetFlyout && !targetFlyout.IsDisposed && targetFlyout.Visible &&
                                string.Equals(flyoutSelectedDevice, deviceName, StringComparison.OrdinalIgnoreCase))
                                SyncTrayFlyout();
                        });
                    }
                }
                catch { }
            });
        }

        private void ToggleTrayFlyout()
        {
            if (trayFlyout != null && !trayFlyout.IsDisposed && trayFlyout.Visible)
            {
                CloseTrayFlyout();
                return;
            }
            CloseTrayFlyout();
            var displays = GammaEngine.GetActiveDisplaysInfo();
            if (displays.Count > 0)
            {
                bool stillPresent = false;
                foreach (var d in displays)
                    if (string.Equals(d.DeviceName, flyoutSelectedDevice, StringComparison.OrdinalIgnoreCase))
                    { stillPresent = true; break; }
                if (!stillPresent) flyoutSelectedDevice = displays[0].DeviceName;
            }
            trayFlyout = new TrayFlyoutForm(
                delegate
                {
                    HandleHotkey(HotkeyManager.HK_TOGGLE);
                    SyncTrayFlyout();
                },
                delegate
                {
                    TogglePauseOneHour();
                },
                delegate(string pName)
                {
                    GameProfile target = _activeGameProfile ?? _lastActiveGameProfile ?? _editorProfile;
                    if (target == null) return;
                    target.SelectedPresetName = pName;
                    if (target == _editorProfile)
                    {
                        LoadPresetToSliders(target.GetActivePreset());
                        RebuildPresetPills(target);
                    }
                    TrySaveConfig();
                    ReconcileHardware("FlyoutPreset");
                    AudioFeedback.Play(AudioTone.StepUp);
                    SyncTrayFlyout();
                },
                delegate(int newGammaVal)
                {
                    if (tbGamma == null) return;
                    GameProfile target = _activeGameProfile ?? _lastActiveGameProfile ?? _editorProfile;
                    if (target != null && target == _editorProfile)
                    {
                        tbGamma.Value = Math.Max(tbGamma.Minimum, Math.Min(tbGamma.Maximum, newGammaVal));
                    }
                    else if (target != null && target.GetActivePreset() != null)
                    {
                        target.GetActivePreset().Gamma = Math.Max(ColorPreset.MinGamma, Math.Min(ColorPreset.MaxGamma, newGammaVal / 100.0));
                        ReconcileHardware("FlyoutGamma", isLivePreview: false);
                    }
                },
                delegate
                {
                    RestoreFromUi();
                    AudioFeedback.Play(AudioTone.Reset);
                    SyncTrayFlyout();
                },
                delegate
                {
                    ShowAndRestoreWindow();
                },
                delegate(int newBacklightPct)
                {
                    if (profileManager != null && profileManager.HardwareBrightnessEnabled && backlightController != null)
                        backlightController.SetBrightnessAsync(flyoutSelectedDevice, newBacklightPct);
                },
                delegate(int newContrastPct)
                {
                    if (profileManager != null && profileManager.HardwareBrightnessEnabled && backlightController != null)
                        backlightController.SetContrastAsync(flyoutSelectedDevice, newContrastPct);
                },
                delegate(string selectedDev)
                {
                    flyoutSelectedDevice = selectedDev ?? "";
                    var fresh = GammaEngine.GetActiveDisplaysInfo();
                    if (trayFlyout != null && !trayFlyout.IsDisposed)
                        trayFlyout.SyncDisplays(fresh, flyoutSelectedDevice);
                    SyncTrayFlyout();
                    RequestFlyoutBacklightRead(trayFlyout, flyoutSelectedDevice);
                },
                delegate(string hdrDev, bool enableHdr)
                {
                    string err;
                    bool ok = GammaEngine.TrySetDisplayHdr(hdrDev, enableHdr, out err);
                    if (!ok && !string.IsNullOrEmpty(err))
                        SetStatus(err, Color.Orange);
                    var fresh = GammaEngine.GetActiveDisplaysInfo();
                    if (trayFlyout != null && !trayFlyout.IsDisposed)
                        trayFlyout.SyncDisplays(fresh, flyoutSelectedDevice);
                    ReconcileHardware("HdrToggle");
                });
            trayFlyout.FormClosed += delegate { trayFlyout = null; };
            trayFlyout.SyncDisplays(displays, flyoutSelectedDevice);
            SyncTrayFlyout();
            trayFlyout.PositionNearCursor();
            trayFlyout.Show();
            trayFlyout.Activate();

            // Strictly async DDC/CI read so flyout opens instantaneously (<10ms) even with sleeping projectors
            RequestFlyoutBacklightRead(trayFlyout, flyoutSelectedDevice);
        }

        private void RebuildTrayMenu()
        {
            if (trayIcon != null && trayIcon.ContextMenu != null)
            {
                RebuildTrayMenu(trayIcon.ContextMenu);
            }
        }

        private void RebuildTrayMenu(ContextMenu menu)
        {
            menu.MenuItems.Clear();

            GameProfile targetGame = _activeGameProfile ?? _lastActiveGameProfile ?? _editorProfile;
            if (targetGame != null)
            {
                string gameLabel = targetGame.IsDesktop ? Localization.Tr("DesktopProfileName") : targetGame.Name;
                string headerTitle = string.Format(Localization.Tr("TrayGame"), gameLabel);
                if (gameWatcher != null && !gameWatcher.IsGameInFocus && !targetGame.IsDesktop)
                {
                    headerTitle += " " + Localization.Tr("TrayWillApply");
                }
                MenuItem miHeader = new MenuItem(headerTitle);
                miHeader.Enabled = false;
                menu.MenuItems.Add(miHeader);

                foreach (var preset in targetGame.Presets)
                {
                    string pName = preset.Name;
                    var capturedGame = targetGame;
                    MenuItem miPreset = new MenuItem(pName, delegate
                    {
                        capturedGame.SelectedPresetName = pName;
                        if (capturedGame == _editorProfile)
                        {
                            LoadPresetToSliders(capturedGame.GetActivePreset());
                            RebuildPresetPills(capturedGame);
                        }
                        TrySaveConfig();
                        ReconcileHardware("TrayPresetSelect");
                        AudioFeedback.Play(AudioTone.StepUp);
                    });
                    miPreset.RadioCheck = true;
                    miPreset.Checked = string.Equals(pName, capturedGame.SelectedPresetName, StringComparison.OrdinalIgnoreCase);
                    menu.MenuItems.Add(miPreset);
                }

                menu.MenuItems.Add("-");
            }

            MenuItem miToggle = new MenuItem(Localization.Tr(isToggledEnabled ? "MasterOn" : "MasterOff"), delegate
            {
                HandleHotkey(HotkeyManager.HK_TOGGLE);
            });
            miToggle.Checked = isToggledEnabled;
            menu.MenuItems.Add(miToggle);

            int remMins = GetPauseRemainingMinutes();
            MenuItem miPause = new MenuItem(
                remMins > 0 ? string.Format(Localization.Tr("TrayResumePause"), remMins) : Localization.Tr("TrayPause1h"),
                delegate { TogglePauseOneHour(); });
            miPause.Checked = remMins > 0;
            menu.MenuItems.Add(miPause);

            menu.MenuItems.Add("-");

            menu.MenuItems.Add(Localization.Tr("TrayOpen"), delegate
            {
                ShowAndRestoreWindow();
            });

            menu.MenuItems.Add(Localization.Tr("TrayRestore"), delegate
            {
                RestoreFromUi();
                AudioFeedback.Play(AudioTone.Reset);
            });

            menu.MenuItems.Add("-");

            menu.MenuItems.Add(Localization.Tr("TrayExit"), delegate
            {
                ExitApplication();
            });
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Program.Log(string.Format("MainForm OnResize: WindowState={0}", this.WindowState));
            if (this.WindowState == FormWindowState.Minimized)
            {
                if (trayIcon != null && trayIcon.Visible)
                {
                    this.Hide();
                }
            }
            else if (this.WindowState == FormWindowState.Normal)
            {
                LayoutPresentationShell();
            }
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            SaveWindowGeometry();
        }

        private bool isExplicitExit = false;

        public void ExitApplication()
        {
            isExplicitExit = true;
            this.Close();
        }

        private bool ConfirmExitAfterFailedRestore()
        {
            if (ConfirmExitForTesting != null) return ConfirmExitForTesting();
            return MessageBox.Show(Localization.Tr("ExitRestoreWarning"), "VisioNAT", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private void StopExitWaitTimer()
        {
            if (exitWaitTimer == null) return;
            exitWaitTimer.Stop();
            exitWaitTimer.Dispose();
            exitWaitTimer = null;
        }

        private void FinishInteractiveExit(ApplyResult result)
        {
            StopExitWaitTimer();
            if (!closingPending || closingApproved || IsDisposed) return;
            if (exitTimeoutPromptOpen) { deferredExitResult = result; return; }
            var restoreResult = result as HardwareRestoreResult;
            if (!result.Success && (restoreResult == null || restoreResult.HasDirtyDisplays) && !ConfirmExitAfterFailedRestore())
            {
                closingPending = false;
                isExplicitExit = false;
                SetStatus(Localization.Tr("StatusRestorePending"), Color.FromArgb(255, 140, 60));
                return;
            }
            ApproveInteractiveClose();
        }

        private void ApproveInteractiveClose()
        {
            StopExitWaitTimer();
            closingApproved = true;
            closingPending = false;
            BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) Close(); });
        }

        private void PromptSlowExit()
        {
            StopExitWaitTimer();
            if (!closingPending || closingApproved || exitTimeoutPromptOpen || IsDisposed) return;
            bool exitAnyway;
            exitTimeoutPromptOpen = true;
            try
            {
                exitAnyway = ConfirmExitTimeoutForTesting != null ? ConfirmExitTimeoutForTesting() :
                    MessageBox.Show(Localization.Tr("ExitRestoreTimeout"),
                        "VisioNAT", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
            finally { exitTimeoutPromptOpen = false; }
            // WinForms modal loops can deliver the hardware completion while the question is open.
            var completed = deferredExitResult;
            deferredExitResult = null;
            if (IsDisposed || !closingPending || closingApproved) return;
            if (completed != null && completed.Success) { FinishInteractiveExit(completed); return; }
            if (exitAnyway)
            {
                hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                Program.Log("User approved exit with restoration unverified; recovery evidence retained.");
                ApproveInteractiveClose();
                return;
            }
            if (completed != null) FinishInteractiveExit(completed);
            else SetStatus(Localization.Tr("StatusDriverBusy"), Color.Orange);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Program.Log(string.Format("MainForm OnFormClosing: CloseReason={0}, isExplicitExit={1}", e.CloseReason, isExplicitExit));
            if (isExportMatrixRequested)
            {
                e.Cancel = false;
                base.OnFormClosing(e);
                return;
            }

            if (configImportPending && e.CloseReason == CloseReason.UserClosing)
            {
                if (!isExplicitExit)
                {
                    e.Cancel = true;
                    return;
                }
                // Explicit tray Exit cancels a pending import. Never commit its
                // candidate after the close request; hardware restoration remains serialized.
                configImportPending = false;
                this.Enabled = true;
                profileManager.MasterEnabled = false;
                configSaveFailed = true;
            }
            if (e.CloseReason == CloseReason.UserClosing && !isExplicitExit && !closingApproved && !closingPending)
            {
                // Minimize to tray instead of quitting
                e.Cancel = true;
                SaveWindowGeometry();
                this.WindowState = FormWindowState.Minimized;
                this.Hide();
                return;
            }

            if (activeAdvancedDialog != null) activeAdvancedDialog.DetachHardwarePreview();
            advancedRestorePending = false; // the exit restore supersedes the editor cleanup

            if (hardwareQueue != null && !closingApproved)
            {
                if (hardwareQueue.IsSealed || e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing)
                {
                    // OS shutdown cannot depend on an asynchronous second Close message.
                    // Seal the worker; an already running native call must finish first.
                    hardwareQueue.SealAndRestore(HardwareRuntime.Restore);
                    var result = hardwareQueue.JoinForShutdown();
                    if (result == null || result.Error != null || result.Result == null || !result.Result.Success)
                        Program.Log("OS shutdown: hardware restoration could not be verified.");
                    closingApproved = true;
                }
                else
                {
                    e.Cancel = true;
                    if (closingPending)
                    {
                        if (exitWaitTimer == null && !exitTimeoutPromptOpen) PromptSlowExit();
                        return;
                    }
                    closingPending = true;
                    deferredExitResult = null;
                    if (topologyTimer != null) topologyTimer.Stop();
                    SetStatusKey("StatusRestoringExit", ThemeManager.CurrentTheme.TextSecondary);
                    exitWaitTimer = new Timer { Interval = HardwareWorkQueue<ApplyResult>.ShutdownWaitMilliseconds };
                    exitWaitTimer.Tick += delegate { PromptSlowExit(); };
                    exitWaitTimer.Start();
                    PostHardware(true, HardwareRuntime.Restore, FinishInteractiveExit);
                    return;
                }
            }
            else if (hardwareQueue == null)
            {
                // Explicit synchronous fake-backend path for existing tests.
                bool restored = GammaEngine.RestoreAllDisplays();
                if (!restored && GammaEngine.IsAnyDisplayModified() &&
                    MessageBox.Show(Localization.Tr("ExitRestoreWarning"), "VisioNAT", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.No)
                {
                    isExplicitExit = false; e.Cancel = true; return;
                }
            }
            StopExitWaitTimer();
            CloseTrayFlyout();
            if (pauseTimer != null) { pauseTimer.Stop(); pauseTimer.Dispose(); pauseTimer = null; }
            if (nightScheduleTimer != null) { nightScheduleTimer.Stop(); nightScheduleTimer.Dispose(); nightScheduleTimer = null; }
            if (rampGuardTimer != null) { rampGuardTimer.Stop(); rampGuardTimer.Dispose(); rampGuardTimer = null; }
            if (lazyWatchdog != null) { lazyWatchdog.StopIfRunning(); lazyWatchdog.Dispose(); lazyWatchdog = null; }
            if (backlightController != null) { backlightController.Dispose(); backlightController = null; }
            if (wtsRegistered)
            {
                try { WTSUnRegisterSessionNotification(Handle); } catch { }
                wtsRegistered = false;
            }
            if (topologyTimer != null) { topologyTimer.Stop(); topologyTimer.Dispose(); topologyTimer = null; }
            if (hotkeyManager != null) hotkeyManager.UnregisterAll();
            if (gameWatcher != null) gameWatcher.Dispose();
            if (trayIcon != null) trayIcon.Visible = false;
            Application.RemoveMessageFilter(this);
            base.OnFormClosing(e);
        }

        private bool SetStartupRegistry(bool enable)
        {
#if NATVISION_DEV
            Program.Log("DEV build: startup registry changes deliberately disabled.");
            return true;
#else
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupCommand.RegistryPath, true))
                {
                    if (key == null) return false;
                    object value = key.GetValue(StartupCommand.RegistryName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                    string path = Application.ExecutablePath;
                    // Never steal an entry belonging to an older or separate portable installation.
                    if (value != null && !StartupCommand.IsOwned(value as string,path)) return false;
                    if (enable) key.SetValue(StartupCommand.RegistryName,StartupCommand.ForExecutable(path),RegistryValueKind.String);
                    else if (value != null) key.DeleteValue(StartupCommand.RegistryName,false);
                    return true;
                }
            }
            catch { return false; }
#endif
        }
    }
}
