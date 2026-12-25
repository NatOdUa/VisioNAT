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
        private DarkButton btnCheckUpdate, btnGetUpdate;
        private Label lblUpdateStatus;
        private Timer updateTimer;
        private UpdateCheckSession updateSession;
        private bool updateAuto, updatePreferenceLoaded, updateSaveFailed;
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
                Size = new Size(width, U(152)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            chkUpdates = new DarkCheckBox { Text = Localization.Tr("UpdateAuto"), Checked = updateAuto,
                Location = new Point(U(16), U(24)), Size = new Size(width - U(32), U(24)), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            chkUpdates.CheckedChanged += AutoUpdateEvent;
            lblUpdateStatus = new Label { Location = new Point(U(16), U(52)), Size = new Size(width - U(32), U(54)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Font = UiFontCache.Get("Segoe UI", 8.5f) };
            btnCheckUpdate = UpdateButton("UpdateCheck", ManualUpdateCheck);
            btnGetUpdate = UpdateButton("UpdateDownload", delegate { OpenUpdateLink(ProjectInfo.Releases); });
            cardUpdates.Controls.AddRange(new Control[] { chkUpdates, lblUpdateStatus, btnCheckUpdate, btnGetUpdate });
            cardUpdates.SizeChanged += delegate { LayoutUpdateButtons(); };
            pnlSettings.Controls.Add(cardUpdates);
            LayoutUpdateButtons(); RefreshUpdateCard();
        }
        private void LayoutUpdateButtons()
        {
            if (cardUpdates == null || btnCheckUpdate == null) return;
            int w = Math.Max(U(80), (cardUpdates.ClientSize.Width - U(42)) / 2);
            btnCheckUpdate.SetBounds(U(16), U(112), w, U(30)); btnGetUpdate.SetBounds(U(26) + w, U(112), w, U(30));
        }
        private void ThemeUpdateCard(ThemeDefinition t)
        {
            if (cardUpdates == null) return;
            cardUpdates.ApplyTheme(t); chkUpdates.ApplyTheme(t); lblUpdateStatus.ForeColor = t.TextSecondary;
            foreach (DarkButton b in new[] { btnCheckUpdate, btnGetUpdate }) b.ApplyTheme(t);
        }
        private void RefreshUpdateCard()
        {
            if (lblUpdateStatus == null || lblUpdateStatus.IsDisposed) return;
            bool available = ProjectInfo.UpdateAvailable && updateSession != null;
            bool busy = updateSession != null && updateSession.Busy;
            chkUpdates.Enabled = available || updateAuto;
            btnCheckUpdate.Enabled = available && !busy;
            btnGetUpdate.Enabled = available && updateLast != null && updateLast.Kind == UpdateKind.Newer;
            string status = Localization.Tr("UpdateIdle");
            if (updateSaveFailed) status = Localization.Tr("UpdateSaveFailed");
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
        }
    }
}
