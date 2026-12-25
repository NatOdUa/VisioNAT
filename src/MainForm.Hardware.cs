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
        private void ApplyCurrentPreset()
        {
            if (_editorProfile == null) return;
            ColorPreset preset = _editorProfile.GetActivePreset();
            if (preset == null) return;

            LoadPresetToSliders(preset);

            inGameOSD.UpdateMenu(_editorProfile, delegate(string pName)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    if (!configImportPending && _editorProfile != null)
                    {
                        _editorProfile.SelectedPresetName = pName;
                        ApplyCurrentPreset();
                        RebuildPresetPills(_editorProfile);
                        TrySaveConfig();
                        AudioFeedback.Play(AudioTone.StepUp);
                    }
                });
            });

            ReconcileHardware("ApplyCurrentPreset");
        }

        private void ApplySlidersLive()
        {
            if (isUpdatingUI) return;

            double g = tbGamma.Value / 100.0;
            double b = tbBrightness.Value;
            double c = tbContrast.Value;
            int mode = selectedCurveMode;

            if (lutCurveViewer != null)
            {
                lutCurveViewer.SetParameters(g, b, c, mode, EditorAdvanced());
            }

            if (!isToggledEnabled)
            {
                SetStatusKey("StatusMasterOffPreview", ThemeManager.CurrentTheme.TextSecondary);
                return;
            }

            ReconcileHardware("ApplySlidersLive", isLivePreview: true);
        }

        private bool TrySaveConfig()
        {
            if (configImportPending) return false;
            bool ok = profileManager.Save();
            configSaveFailed = !ok;
            if (!ok) SetStatusKey("StatusSaveFailed", Color.Orange);
            else RefreshStatusLabel();
            return ok;
        }

        private void DisableMasterAndPersist()
        {
            isToggledEnabled = false;
            profileManager.MasterEnabled = false;
            TrySaveConfig();
        }

        private void SetStatus(string text, Color color)
        {
            lastStatusKey = null;
            lastStatus = text;
            lastStatusColor = color;
            RefreshStatusLabel();
            RefreshCompactValues();
        }

        private void SetStatusKey(string key, Color color)
        {
            lastStatusKey = key;
            lastStatus = Localization.Tr(key);
            lastStatusColor = color;
            RefreshStatusLabel();
            RefreshCompactValues();
        }

        // Snapshot only primitive values on UI thread. Hardware callbacks never read
        // controls, profiles, watcher fields or mutable preset objects on the worker.
        private void PostHardware(bool barrier, Func<Func<bool>, ApplyResult> work, Action<ApplyResult> completed)
        {
            if (hardwareQueue == null)
            {
                ApplyResult result;
                try { result = work(delegate { return true; }); }
                catch (Exception ex) { result = new ApplyResult(false, ex.Message); }
                completed(result);
                return;
            }
            long generation = hardwareQueue.Submit(barrier, work, delegate(HardwareWorkQueue<ApplyResult>.Completion done)
            {
                Program.Log(string.Format("Hardware generation {0}: {1}ms", done.Generation, done.ExecutionMilliseconds));
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed || !hardwareQueue.IsCurrent(done.Generation)) return;
                        completed(done.Error == null && done.Result != null ? done.Result :
                            new ApplyResult(false, done.Error == null ? "Hardware operation cancelled" : done.Error.Message));
                    });
                }
                catch (InvalidOperationException) { /* Window handle is closing. */ }
            });
            if (generation < 0) completed(new ApplyResult(false, "Hardware lane stopped; restart VisioNAT"));
        }

        private void RequestRestore(string restoredText, string triggerReason, string restoredKey = null)
        {
            if (configImportPending || closingPending || closingApproved || isExportMatrixRequested || IsDisposed || recoveryBusy || recoveryDialog != null) return;
            if (activeAdvancedDialog != null) { activeAdvancedDialog.CancelHardwarePreview(true); return; }
            if (advancedRestorePending) return; // final preview restore already queued
            SetStatusKey("StatusRestoringCal", ThemeManager.CurrentTheme.TextSecondary);
            PostHardware(true, HardwareRuntime.Restore, delegate(ApplyResult result)
            {
                if (result.Success)
                {
                    if (!string.IsNullOrEmpty(restoredKey)) SetStatusKey(restoredKey, ThemeManager.CurrentTheme.TextSecondary);
                    else SetStatus(restoredText, ThemeManager.CurrentTheme.TextSecondary);
                }
                else
                {
                    SetStatusKey("StatusRestorePending", Color.FromArgb(255, 140, 60));
                }
                if (triggerReason == "HotkeyToggle" && profileManager.ShowInGameOSD)
                    inGameOSD.ShowNotification(Localization.Tr("MasterOff"), result.Success ? Localization.Tr("OsdCalRestored") : Localization.Tr("OsdRestoreUnverified"),
                        result.Success ? Color.FromArgb(255, 140, 60) : Color.FromArgb(255, 80, 80), GetActiveGameScreen());
                UpdateMasterToggleButton();
                RebuildTrayMenu();
            });
        }

        public void ReconcileHardware(string triggerReason, bool isLivePreview = false)
        {
            if (configImportPending || closingPending || closingApproved || isExportMatrixRequested || IsDisposed || recoveryBusy || recoveryDialog != null) return;
            if (activeAdvancedDialog != null) { activeAdvancedDialog.CancelHardwarePreview(!isToggledEnabled); return; }
            if (advancedRestorePending) return;
            if (!isToggledEnabled)
            {
                if ((triggerReason == "DesktopFocused" || triggerReason == "DisplayChange") && !GammaEngine.HasAnyModifiedDisplay())
                {
                    SetStatusKey("StatusMasterOff", ThemeManager.CurrentTheme.TextSecondary);
                    return;
                }
                RequestRestore(Localization.Tr("StatusMasterOff"), triggerReason, "StatusMasterOff");
                return;
            }

            GameProfile runtimeTarget = null;
            bool isInGame = (gameWatcher != null && gameWatcher.IsGameInFocus && gameWatcher.ActiveGame != null);
            if (isInGame)
            {
                runtimeTarget = gameWatcher.ActiveGame;
                _activeGameProfile = runtimeTarget;
                _lastActiveGameProfile = runtimeTarget;
            }
            else if (profileManager.AllowDesktopBoost) runtimeTarget = profileManager.GetDesktopProfile();
            else if (!profileManager.AutoRestoreDesktopColors && _lastActiveGameProfile != null) runtimeTarget = _lastActiveGameProfile;

            if (runtimeTarget == null)
            {
                string text = Localization.Tr("StatusDesktop");
                if (_editorProfile != null && !_editorProfile.IsDesktop)
                {
                    var editorPreset = _editorProfile.GetActivePreset();
                    text = string.Format(Localization.Tr("StatusEditingDesktop"), _editorProfile.Name,
                        editorPreset == null ? "" : editorPreset.Name);
                }
                RequestRestore(text, triggerReason);
                return;
            }

            ColorPreset activePreset = runtimeTarget.GetActivePreset();
            if (activePreset == null)
            {
                RequestRestore(Localization.Tr("StatusDesktop"), triggerReason, "StatusDesktop");
                return;
            }
            double g = activePreset.Gamma, b = activePreset.Brightness, c = activePreset.Contrast;
            int mode = activePreset.CurveMode;
            AdvancedPresetOptions options = activePreset.Advanced;
            bool editingRuntime = _editorProfile == runtimeTarget;
            if (isLivePreview && editingRuntime)
            {
                g = tbGamma.Value / 100.0; b = tbBrightness.Value; c = tbContrast.Value; mode = selectedCurveMode;
                options = EditorAdvanced();
            }
            // Slider drags are immediate/coalesced; animate preset/focus transitions, never restore.
            if (isLivePreview && options.TransitionMs != 0)
                options = new AdvancedPresetOptions(options.ShadowStrength, options.ShadowCutoff, options.Kelvin, 0, options.PreserveCalibration);
            string targetDev = null;
            bool autoTarget = profileManager.DisplayTargetMode == 0 && !runtimeTarget.IsDesktop;
            if (autoTarget)
            {
                targetDev = gameWatcher == null ? null : gameWatcher.ActiveGameMonitorDevice;
                if (string.IsNullOrEmpty(targetDev))
                {
                    RequestRestore(Localization.Tr("StatusDesktop"), triggerReason, "StatusDesktop");
                    return;
                }
            }

            // The HWND is immutable in this request. Recheck foreground/monitor on the
            // worker immediately before applying, rather than trusting a stale UI event.
            IntPtr expectedWindow = isInGame && gameWatcher != null ? gameWatcher.ActiveGameWindowHandle : IntPtr.Zero;
            string gameName = runtimeTarget.IsDesktop ? Localization.Tr("DesktopProfileName") : runtimeTarget.Name, presetName = activePreset.Name;
            string successText;
            if (editingRuntime)
                successText = isLivePreview ?
                    string.Format("γ {0:0.00}  •  {1} {2}%  •  {3} {4}%", g,
                        Localization.Tr("BrightnessLabel").TrimEnd(':', ' '), b,
                        Localization.Tr("ContrastLabel").TrimEnd(':', ' '), c) :
                    string.Format("● " + Localization.Tr("StatusGameActive"), gameName, presetName);
            else
            {
                var editorPreset = _editorProfile == null ? null : _editorProfile.GetActivePreset();
                string editorName = _editorProfile == null ? "" : (_editorProfile.IsDesktop ? Localization.Tr("DesktopProfileName") : _editorProfile.Name);
                successText = string.Format(Localization.Tr("StatusEditingWillApply"), editorName,
                    editorPreset == null ? "" : editorPreset.Name, gameName);
            }
            bool notify = triggerReason == "GameFocused" || triggerReason == "HotkeyToggle" ||
                triggerReason == "HotkeyNextPreset" || triggerReason == "HotkeyAdjustment";
            bool validateForeground = hardwareQueue != null && isInGame;
            SetStatusKey("StatusApplyingLut", ThemeManager.CurrentTheme.TextSecondary);
            PostHardware(false, delegate(Func<bool> canContinue)
            {
                // Keep the guard live for subsequent per-display writes, too. An in-flight
                // native call cannot be interrupted; a pending restore follows it.
                Func<bool> stillCurrent = delegate
                {
                    if (!canContinue()) return false;
                    if (!validateForeground) return true;
                    if (expectedWindow == IntPtr.Zero || GetForegroundWindow() != expectedWindow) return false;
                    return !autoTarget || string.Equals(GammaEngine.GetMonitorDeviceFromWindow(expectedWindow), targetDev,
                        StringComparison.OrdinalIgnoreCase);
                };
                if (!stillCurrent())
                {
                    if (canContinue()) HardwareRuntime.Restore(canContinue);
                    return new ApplyResult(false, "Foreground or monitor changed; apply cancelled");
                }
                ApplyResult result = HardwareRuntime.Apply(g, b, c, mode, targetDev, stillCurrent, options);
                if (!stillCurrent() && canContinue())
                {
                    HardwareRuntime.Restore(canContinue);
                    return new ApplyResult(false, "Foreground or monitor changed; apply cancelled");
                }
                if (!result.Success && stillCurrent() && GammaEngine.IsAnyDisplayModified())
                {
                    // Guarded restoration will never overwrite a foreign ramp.
                    var restored = HardwareRuntime.Restore(canContinue);
                    result.SummaryMessage += restored.Success ? " • Calibration restored" : " • Restoration pending";
                }
                return result;
            }, delegate(ApplyResult result)
            {
                bool complete = result.Success && !result.Partial;
                SetStatus(complete ? successText : result.SummaryMessage,
                    complete ? ThemeManager.CurrentTheme.Accent : Color.FromArgb(255, 140, 60));
                if (notify && profileManager.ShowInGameOSD)
                    inGameOSD.ShowNotification(gameName + " • " + presetName,
                        complete ? string.Format("γ {0:0.00} | B {1}% | C {2}%", g, b, c) : result.SummaryMessage,
                        complete ? ThemeManager.CurrentTheme.Accent : Color.FromArgb(255, 80, 80), GetActiveGameScreen());
                RebuildTrayMenu();
            });
        }


        private void HandleHotkey(int id)
        {
            if (configImportPending || closingPending || closingApproved || isExportMatrixRequested) return;
            if (recoveryBusy || recoveryDialog != null)
            {
                // During startup consent scan, OFF remains effective; ON cannot bypass recovery.
                if (id == HotkeyManager.HK_TOGGLE && isToggledEnabled)
                { DisableMasterAndPersist(); UpdateMasterToggleButton(); RebuildTrayMenu(); }
                return;
            }
            if (id == HotkeyManager.HK_TOGGLE)
            {
                if (isToggledEnabled) DisableMasterAndPersist();
                else
                {
                    // Only enable after the explicit intent has been saved.
                    profileManager.MasterEnabled = true;
                    if (!TrySaveConfig())
                    {
                        profileManager.MasterEnabled = false;
                        SetStatus(Localization.Tr("StatusEnableFailed"), Color.Orange);
                        return;
                    }
                    isToggledEnabled = true;
                }
                UpdateMasterToggleButton();
                bool applyEditorLive = isToggledEnabled && _editorProfile != null && IsCurrentPresetDirty();
                ReconcileHardware("HotkeyToggle", isLivePreview: applyEditorLive);

                AudioFeedback.Play(isToggledEnabled ? AudioTone.ToggleOn : AudioTone.ToggleOff);
                return;
            }

            if (!isToggledEnabled || activeAdvancedDialog != null || advancedRestorePending) return;

            bool isOwnWindowFocused = (Form.ActiveForm == this);
            GameProfile hotkeyTarget = null;
            if (gameWatcher != null && gameWatcher.IsGameInFocus && _activeGameProfile != null)
            {
                hotkeyTarget = _activeGameProfile;
            }
            else if (profileManager.AllowDesktopBoost)
            {
                hotkeyTarget = profileManager.GetDesktopProfile();
            }
            else if (isOwnWindowFocused)
            {
                hotkeyTarget = _editorProfile;
            }
            else
            {
                // Safety: Do NOT silently mutate in-game profiles while user is working in third-party apps
                return;
            }

            if (hotkeyTarget == null) return;

            if (id == HotkeyManager.HK_NEXT_PRESET)
            {
                ColorPreset next = hotkeyTarget.GetNextPreset();
                if (next != null)
                {
                    if (hotkeyTarget == _editorProfile)
                    {
                        LoadPresetToSliders(next);
                        RebuildPresetPills(hotkeyTarget);
                    }
                    TrySaveConfig();
                    ReconcileHardware("HotkeyNextPreset");
                    AudioFeedback.Play(AudioTone.StepUp);


                }
            }
            else
            {
                ColorPreset currentP = hotkeyTarget.GetActivePreset();
                if (currentP == null) return;

                bool modified = false;
                if (id == HotkeyManager.HK_GAMMA_DEC)
                {
                    currentP.Gamma = Math.Max(ColorPreset.MinGamma, Math.Min(ColorPreset.MaxGamma, Math.Round(currentP.Gamma - profileManager.GammaStep, 2)));
                    AudioFeedback.Play(AudioTone.StepDown);
                    modified = true;
                }
                else if (id == HotkeyManager.HK_GAMMA_INC)
                {
                    currentP.Gamma = Math.Max(ColorPreset.MinGamma, Math.Min(ColorPreset.MaxGamma, Math.Round(currentP.Gamma + profileManager.GammaStep, 2)));
                    AudioFeedback.Play(AudioTone.StepUp);
                    modified = true;
                }
                else if (id == HotkeyManager.HK_CONTRAST_DEC)
                {
                    currentP.Contrast = Math.Max(0, Math.Min(100, currentP.Contrast - 1));
                    AudioFeedback.Play(AudioTone.StepDown);
                    modified = true;
                }
                else if (id == HotkeyManager.HK_CONTRAST_INC)
                {
                    currentP.Contrast = Math.Max(0, Math.Min(100, currentP.Contrast + 1));
                    AudioFeedback.Play(AudioTone.StepUp);
                    modified = true;
                }
                else if (id == HotkeyManager.HK_BRIGHT_DEC)
                {
                    currentP.Brightness = Math.Max(0, Math.Min(100, currentP.Brightness - 1));
                    AudioFeedback.Play(AudioTone.StepDown);
                    modified = true;
                }
                else if (id == HotkeyManager.HK_BRIGHT_INC)
                {
                    currentP.Brightness = Math.Max(0, Math.Min(100, currentP.Brightness + 1));
                    AudioFeedback.Play(AudioTone.StepUp);
                    modified = true;
                }

                if (modified)
                {
                    if (hotkeyTarget == _editorProfile)
                    {
                        LoadPresetToSliders(currentP);
                    }
                    TrySaveConfig();
                    ReconcileHardware("HotkeyAdjustment");
                }
            }
        }

        private Screen GetActiveGameScreen()
        {
            if (gameWatcher != null && !string.IsNullOrEmpty(gameWatcher.ActiveGameMonitorDevice))
            {
                foreach (var s in Screen.AllScreens)
                {
                    if (string.Equals(s.DeviceName, gameWatcher.ActiveGameMonitorDevice, StringComparison.OrdinalIgnoreCase))
                        return s;
                }
            }
            return Screen.PrimaryScreen;
        }

        private void ShowOSDUpdate(GameProfile target, ColorPreset preset)
        {
            if (profileManager.ShowInGameOSD && preset != null)
            {
                inGameOSD.ShowNotification(
                    string.Format("{0} • {1}", target != null ? (target.IsDesktop ? Localization.Tr("DesktopProfileName") : target.Name) : "VisioNAT", preset.Name),
                    string.Format("γ {0:0.00}  •  {1} {2}%  •  {3} {4}%", preset.Gamma,
                        Localization.Tr("BrightnessLabel").TrimEnd(':', ' '), preset.Brightness,
                        Localization.Tr("ContrastLabel").TrimEnd(':', ' '), preset.Contrast),
                    ThemeManager.CurrentTheme.Accent,
                    GetActiveGameScreen());
            }
        }

    }
}
