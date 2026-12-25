using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VisioNAT
{
    public partial class MainForm
    {
        private ModernCardPanel cardUpdates;
        private DarkCheckBox chkUpdates;
        private DarkButton btnCheckUpdate, btnInstallUpdate, btnGetUpdate;
        private Label lblUpdateStatus;
        private Timer updateTimer;
        private UpdateCheckSession updateSession;
        private bool updateAuto, updatePreferenceLoaded, updateSaveFailed, updateInstalling;
        private System.Threading.CancellationTokenSource installCts;
        private string updateInstallStatusText;
        private UpdateResult updateLast;
        private string updateNotifiedVersion;
        private static string UpdatePrefPath { get { return Program.ConfigPath + ".updates"; } }
        private void LoadUpdatePreference()
        {
            if (updatePreferenceLoaded) return;
            updatePreferenceLoaded = true;
            updateAuto = UpdatePreference.Read(UpdatePrefPath);
        }
        private void StartUpdateChecks()
        {
            if (hardwareQueue == null || isExportMatrixRequested || updateTimer != null) return;
            LoadUpdatePreference();
            updateSession = new UpdateCheckSession(token => UpdateCheck.Fetch(token));
            updateTimer = new Timer { Interval = 1000 };
            updateTimer.Tick += delegate { PollUpdateChecks(); };
            if (updateAuto && ProjectInfo.UpdateAvailable) updateTimer.Start();
            RefreshUpdateCard();
        }
        private void StopUpdateChecks()
        {
            if (installCts != null) { try { installCts.Cancel(); } catch { } }
            if (updateTimer != null) { updateTimer.Stop(); updateTimer.Dispose(); updateTimer = null; }
            if (updateSession != null) { updateSession.Stop(); updateSession = null; }
        }
        private void PollUpdateChecks()
        {
            if (updateSession == null || closingPending || closingApproved || IsDisposed) return;
            UpdateResult result = updateSession.Take();
            if (result != null) updateLast = result;
            RefreshUpdateCard();
            if (updateLast != null && updateLast.Kind == UpdateKind.Newer && updateNotifiedVersion != updateLast.VersionText &&
                Visible && WindowState != FormWindowState.Minimized && GetForegroundWindow() == Handle &&
                activeAdvancedDialog == null && recoveryDialog == null && !recoveryBusy && trayIcon != null && trayIcon.Visible)
            {
                // Non-modal, no interruption of a game or critical restore dialog. Settings remains the source of truth.
                updateNotifiedVersion = updateLast.VersionText;
                SetStatus(string.Format(Localization.Tr("UpdateNew"), updateLast.VersionText), ThemeManager.CurrentTheme.Accent);
            }
            if (ProjectInfo.UpdateAvailable && updateSession.TryStart(false, updateAuto)) RefreshUpdateCard();
            if (!updateAuto && !updateSession.Busy && updateTimer != null) updateTimer.Stop();
        }
        private void OnAutoUpdateChanged()
        {
            bool wanted = chkUpdates.Checked;
            bool saved = UpdatePreference.Save(UpdatePrefPath, wanted);
            updateSaveFailed = !saved;
            // Fail closed for this session. If an old true preference cannot be removed, warn explicitly.
            if (!saved && !wanted)
            {
                try { File.Delete(UpdatePrefPath); saved = !File.Exists(UpdatePrefPath); } catch { }
                updateSaveFailed = !saved;
            }
            updateAuto = saved && wanted;
            if (updateSession != null) updateSession.Invalidate();
            updateLast = null;
            if (chkUpdates.Checked != updateAuto)
            {
                chkUpdates.CheckedChanged -= AutoUpdateEvent;
                chkUpdates.Checked = updateAuto;
                chkUpdates.CheckedChanged += AutoUpdateEvent;
            }
            if (updateTimer != null) updateTimer.Start();
            RefreshUpdateCard();
        }
        private void AutoUpdateEvent(object sender, EventArgs e) { OnAutoUpdateChanged(); }
        private void ManualUpdateCheck()
        {
            if (updateSession == null || !ProjectInfo.UpdateAvailable || closingPending || closingApproved) return;
            if (updateSession.TryStart(true, updateAuto))
            {
                updateLast = null;
                if (updateTimer != null) updateTimer.Start();
                RefreshUpdateCard();
            }
        }
        private void OpenUpdateLink(string url)
        {
            if (!ProjectInfo.IsAllowedLink(url)) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { SetStatusKey("UpdateLinkError", Color.Orange); }
        }
        private DarkButton UpdateButton(string key, Action click)
        {
            var button = new DarkButton { Text = Localization.Tr(key), Font = UiFontCache.Get("Segoe UI", 8f) };
            button.Click += delegate { click(); };
            return button;
        }
        private void BuildUpdateCard(int width, int y)
        {
            LoadUpdatePreference();
            cardUpdates = new ModernCardPanel { Title = Localization.Tr("UpdateTitle"), Location = new Point(U(14), y),
                Size = new Size(width, U(148)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            chkUpdates = new DarkCheckBox { Text = Localization.Tr("UpdateAuto"), Checked = updateAuto,
                Location = new Point(U(16), U(22)), Size = new Size(width - U(32), U(22)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            chkUpdates.CheckedChanged += AutoUpdateEvent;
            lblUpdateStatus = new Label { Location = new Point(U(16), U(48)), Size = new Size(width - U(32), U(52)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Font = UiFontCache.Get("Segoe UI", 8.5f) };
            btnCheckUpdate = UpdateButton("UpdateCheck", ManualUpdateCheck);
            btnInstallUpdate = UpdateButton("UpdateInstallNow", StartSelfUpdate);
            btnGetUpdate = UpdateButton("UpdateReleasesShort", delegate { OpenUpdateLink(ProjectInfo.Releases); });
            cardUpdates.Controls.AddRange(new Control[] { chkUpdates, lblUpdateStatus, btnCheckUpdate, btnInstallUpdate, btnGetUpdate });
            cardUpdates.SizeChanged += delegate { LayoutUpdateButtons(); };
            pnlSettings.Controls.Add(cardUpdates);
            LayoutUpdateButtons(); RefreshUpdateCard();
        }
        private void StartSelfUpdate()
        {
            if (updateInstalling || updateLast == null || updateLast.Kind != UpdateKind.Newer ||
                !ProjectInfo.UpdateAvailable || closingPending || closingApproved || recoveryBusy) return;
            string targetVer = updateLast.VersionText;
            updateInstalling = true;
            updateInstallStatusText = string.Format(Localization.Tr("UpdateDownloading"), 0);
            RefreshUpdateCard();

            System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource();
            installCts = cts;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            int ownPid = Process.GetCurrentProcess().Id;
            bool relaunchMin = !this.Visible || this.WindowState == FormWindowState.Minimized;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate(object unused)
            {
                UpdateDownloadResult dl = SelfUpdater.DownloadAndVerify(targetVer, baseDir, delegate(int pct)
                {
                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((MethodInvoker)delegate
                            {
                                if (IsDisposed || !updateInstalling) return;
                                updateInstallStatusText = pct >= 100
                                    ? Localization.Tr("UpdateVerifying")
                                    : string.Format(Localization.Tr("UpdateDownloading"), pct);
                                RefreshUpdateCard();
                            });
                        }
                    }
                    catch { }
                }, cts.Token);

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (installCts == cts) installCts = null;
                            cts.Dispose();
                            if (IsDisposed || closingPending || closingApproved)
                            {
                                SelfUpdater.CleanupTemp(dl.TempDirectory);
                                return;
                            }
                            if (!dl.Success)
                            {
                                updateInstalling = false;
                                updateInstallStatusText = string.Format(Localization.Tr("UpdateInstallFailed"), dl.ErrorMessage);
                                RefreshUpdateCard();
                                return;
                            }
                            updateInstallStatusText = Localization.Tr("UpdateApplying");
                            RefreshUpdateCard();
                            string exePath = Process.GetCurrentProcess().MainModule.FileName;
                            string scriptPath = Path.Combine(dl.TempDirectory, "apply_update.ps1");
                            try
                            {
                                File.WriteAllText(scriptPath, SelfUpdater.BuildRollbackScript(
                                    ownPid, baseDir.TrimEnd('\\', '/'), exePath, dl.ArtifactPath, dl.IsInstalledLayout, relaunchMin),
                                    System.Text.Encoding.UTF8);
                            }
                            catch (Exception ex)
                            {
                                SelfUpdater.CleanupTemp(dl.TempDirectory);
                                updateInstalling = false;
                                updateInstallStatusText = string.Format(Localization.Tr("UpdateInstallFailed"), ex.Message);
                                RefreshUpdateCard();
                                return;
                            }
                            DisableMasterAndPersist();
                            if (SelfUpdater.LaunchHelperScript(scriptPath))
                            {
                                ExitApplication();
                            }
                            else
                            {
                                SelfUpdater.CleanupTemp(dl.TempDirectory);
                                updateInstalling = false;
                                updateInstallStatusText = string.Format(Localization.Tr("UpdateInstallFailed"), "helper start failed");
                                RefreshUpdateCard();
                            }
                        });
                    }
                }
                catch { SelfUpdater.CleanupTemp(dl.TempDirectory); }
            });
        }
        private void LayoutUpdateButtons()
        {
            if (cardUpdates == null || btnCheckUpdate == null || btnInstallUpdate == null || btnGetUpdate == null) return;
            int gap = U(8);
            int w = Math.Max(U(80), (cardUpdates.ClientSize.Width - U(32) - gap * 2) / 3);
            btnCheckUpdate.SetBounds(U(16), U(108), w, U(30));
            btnInstallUpdate.SetBounds(U(16) + w + gap, U(108), w, U(30));
            btnGetUpdate.SetBounds(U(16) + (w + gap) * 2, U(108), Math.Max(U(80), cardUpdates.ClientSize.Width - U(16) - (U(16) + (w + gap) * 2)), U(30));
        }
        private void ThemeUpdateCard(ThemeDefinition t)
        {
            if (cardUpdates == null) return;
            cardUpdates.ApplyTheme(t); chkUpdates.ApplyTheme(t); lblUpdateStatus.ForeColor = t.TextSecondary;
            foreach (DarkButton b in new[] { btnCheckUpdate, btnInstallUpdate, btnGetUpdate }) if (b != null) b.ApplyTheme(t);
            if (btnInstallUpdate != null && updateLast != null && updateLast.Kind == UpdateKind.Newer && !updateInstalling)
                btnInstallUpdate.ApplyTheme(t, isAccent: true);
        }
        private void RefreshUpdateCard()
        {
            if (lblUpdateStatus == null || lblUpdateStatus.IsDisposed) return;
            bool available = ProjectInfo.UpdateAvailable && updateSession != null;
            bool busy = (updateSession != null && updateSession.Busy) || updateInstalling;
            bool hasNewer = available && updateLast != null && updateLast.Kind == UpdateKind.Newer;
            chkUpdates.Enabled = (available || updateAuto) && !updateInstalling;
            btnCheckUpdate.Enabled = available && !busy;
            if (btnInstallUpdate != null) btnInstallUpdate.Enabled = hasNewer && !updateInstalling;
            btnGetUpdate.Enabled = available && !updateInstalling;
            string status = Localization.Tr("UpdateIdle");
            if (!string.IsNullOrEmpty(updateInstallStatusText)) status = updateInstallStatusText;
            else if (updateSaveFailed) status = Localization.Tr("UpdateSaveFailed");
            else if (!available) status = Localization.Tr("UpdateUnavailable");
            else if (busy) status = Localization.Tr("UpdateBusy");
            else if (updateLast != null)
            {
                if (updateLast.Kind == UpdateKind.Newer) status = string.Format(Localization.Tr("UpdateNew"), updateLast.VersionText);
                else if (updateLast.Kind == UpdateKind.Current) status = Localization.Tr("UpdateCurrent");
                else if (updateLast.Kind == UpdateKind.Failed) status = Localization.Tr("UpdateFailed");
                else status = Localization.Tr("UpdateUnavailable");
            }
            string text = "VisioNAT " + BuildInfo.InformationalVersion + "\n" + status;
            if (lblUpdateStatus.Text != text) lblUpdateStatus.Text = text;
            if (btnInstallUpdate != null && ThemeManager.CurrentTheme != null)
                btnInstallUpdate.ApplyTheme(ThemeManager.CurrentTheme, isAccent: hasNewer && !updateInstalling);
        }
    }
}
