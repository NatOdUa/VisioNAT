using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace VisioNAT
{
    internal sealed class UpdateDownloadResult
    {
        internal readonly bool Success;
        internal readonly string ErrorMessage;
        internal readonly string ArtifactPath;
        internal readonly string TempDirectory;
        internal readonly string ExpectedSha256;
        internal readonly bool IsInstalledLayout;

        internal UpdateDownloadResult(bool success, string errorMessage, string artifactPath,
            string tempDirectory, string expectedSha256, bool isInstalledLayout)
        {
            Success = success;
            ErrorMessage = errorMessage ?? "";
            ArtifactPath = artifactPath ?? "";
            TempDirectory = tempDirectory ?? "";
            ExpectedSha256 = expectedSha256 ?? "";
            IsInstalledLayout = isInstalledLayout;
        }
    }

    /// <summary>
    /// Opt-in 1-click self-updater with strict GitHub HTTPS allowlist, SHA-256 verification
    /// against SHA256SUMS_vX.Y.Z.txt, .prev backup, and automatic rollback if new build fails to start.
    /// Strict C# 5 compatible.
    /// </summary>
    internal static class SelfUpdater
    {
        private const int MaxChecksumFileBytes = 16 * 1024;
        private const long MaxArtifactBytes = 32L * 1024L * 1024L;
        private const int MaxRedirects = 5;

        internal static bool IsAllowedDownloadUri(Uri uri)
        {
            if (uri == null || !uri.IsAbsoluteUri) return false;
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
            if (!string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort) return false;
            string raw = uri.OriginalString;
            if (raw.IndexOfAny(new char[] { '\\', ' ', '\t', '\r', '\n', '\0' }) >= 0) return false;

            string host = uri.Host.ToLowerInvariant();
            if (host == "github.com")
            {
                return uri.AbsolutePath.StartsWith("/NatOdUa/VisioNAT/releases/download/v", StringComparison.Ordinal);
            }
            if (host == "objects.githubusercontent.com" || host == "release-assets.githubusercontent.com")
            {
                return uri.AbsolutePath.Length > 1;
            }
            return false;
        }

        internal static bool TryParseChecksum(string sumsText, string fileName, out string sha256Hex)
        {
            sha256Hex = null;
            if (string.IsNullOrWhiteSpace(sumsText) || string.IsNullOrWhiteSpace(fileName)) return false;
            string[] lines = sumsText.Replace("\r\n", "\n").Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length < 66) continue;
                int sep = line.IndexOfAny(new char[] { ' ', '\t' });
                if (sep != 64) continue;
                string hashPart = line.Substring(0, 64);
                bool validHex = true;
                for (int i = 0; i < 64; i++)
                {
                    char c = hashPart[i];
                    if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    {
                        validHex = false;
                        break;
                    }
                }
                if (!validHex) continue;
                string namePart = line.Substring(sep).Trim().TrimStart('*');
                if (string.Equals(namePart, fileName, StringComparison.OrdinalIgnoreCase))
                {
                    sha256Hex = hashPart.ToLowerInvariant();
                    return true;
                }
            }
            return false;
        }

        internal static bool IsInstalledLayout(string baseDir)
        {
            if (string.IsNullOrWhiteSpace(baseDir)) return false;
            try
            {
                string normalized = Path.GetFullPath(baseDir).TrimEnd('\\', '/');
                if (File.Exists(Path.Combine(normalized, "unins000.exe"))) return true;
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(localAppData))
                {
                    string expectedInstall = Path.GetFullPath(Path.Combine(localAppData, "VisioNAT", "app")).TrimEnd('\\', '/');
                    if (string.Equals(normalized, expectedInstall, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static string EscapePsSingleQuoted(string value)
        {
            return (value ?? "").Replace("'", "''");
        }

        internal static string BuildRollbackScript(int parentPid, string appDir, string exePath,
            string artifactPath, bool isInstalled, bool relaunchMinimized)
        {
            string argStr = relaunchMinimized ? "-minimized" : "";
            string sbDir = EscapePsSingleQuoted(appDir);
            string sbExe = EscapePsSingleQuoted(exePath);
            string sbArt = EscapePsSingleQuoted(artifactPath);
            string sbArgs = EscapePsSingleQuoted(argStr);
            string sbMode = isInstalled ? "$true" : "$false";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
            sb.AppendLine("$parentPid = " + parentPid.ToString(System.Globalization.CultureInfo.InvariantCulture));
            sb.AppendLine("$appDir = '" + sbDir + "'");
            sb.AppendLine("$exePath = '" + sbExe + "'");
            sb.AppendLine("$prevPath = $exePath + '.prev'");
            sb.AppendLine("$artifact = '" + sbArt + "'");
            sb.AppendLine("$isInstalled = " + sbMode);
            sb.AppendLine("$launchArgs = '" + sbArgs + "'");
            sb.AppendLine("$workDir = Split-Path -LiteralPath $artifact -Parent");
            sb.AppendLine("$stage = Join-Path $workDir 'stage'");
            sb.AppendLine();
            sb.AppendLine("for ($i = 0; $i -lt 40; $i++) {");
            sb.AppendLine("  if (-not (Get-Process -Id $parentPid -ErrorAction SilentlyContinue)) { break }");
            sb.AppendLine("  Start-Sleep -Milliseconds 500");
            sb.AppendLine("}");
            sb.AppendLine("if (Get-Process -Id $parentPid -ErrorAction SilentlyContinue) { exit 1 }");
            sb.AppendLine();
            sb.AppendLine("$backupOk = $false");
            sb.AppendLine("if (Test-Path -LiteralPath $exePath -PathType Leaf) {");
            sb.AppendLine("  Copy-Item -LiteralPath $exePath -Destination $prevPath -Force");
            sb.AppendLine("  $backupOk = $true");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("function Invoke-Rollback {");
            sb.AppendLine("  if ($backupOk -and (Test-Path -LiteralPath $prevPath -PathType Leaf)) {");
            sb.AppendLine("    Copy-Item -LiteralPath $prevPath -Destination $exePath -Force");
            sb.AppendLine("    if ($launchArgs) { Start-Process -FilePath $exePath -ArgumentList $launchArgs -WorkingDirectory $appDir | Out-Null }");
            sb.AppendLine("    else { Start-Process -FilePath $exePath -WorkingDirectory $appDir | Out-Null }");
            sb.AppendLine("  }");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine("try {");
            sb.AppendLine("  if ($isInstalled) {");
            sb.AppendLine("    $inst = Start-Process -FilePath $artifact -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-' -Wait -PassThru");
            sb.AppendLine("    if ($inst.ExitCode -ne 0) { throw ('Installer exited with ' + $inst.ExitCode) }");
            sb.AppendLine("  } else {");
            sb.AppendLine("    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }");
            sb.AppendLine("    Expand-Archive -LiteralPath $artifact -DestinationPath $stage -Force");
            sb.AppendLine("    $newExe = Join-Path $stage 'VisioNAT.exe'");
            sb.AppendLine("    if (-not (Test-Path -LiteralPath $newExe -PathType Leaf)) { throw 'Missing VisioNAT.exe in archive' }");
            sb.AppendLine("    Copy-Item -LiteralPath $newExe -Destination $exePath -Force");
            sb.AppendLine("    foreach ($icon in @('app_icon.ico','tray_icon.ico')) {");
            sb.AppendLine("      $srcIcon = Join-Path $stage $icon");
            sb.AppendLine("      if (Test-Path -LiteralPath $srcIcon -PathType Leaf) { Copy-Item -LiteralPath $srcIcon -Destination (Join-Path $appDir $icon) -Force }");
            sb.AppendLine("    }");
            sb.AppendLine("  }");
            sb.AppendLine("  if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw 'Updated executable missing' }");
            sb.AppendLine("  if ($launchArgs) { $p = Start-Process -FilePath $exePath -ArgumentList $launchArgs -WorkingDirectory $appDir -PassThru }");
            sb.AppendLine("  else { $p = Start-Process -FilePath $exePath -WorkingDirectory $appDir -PassThru }");
            sb.AppendLine("  Start-Sleep -Milliseconds 3500");
            sb.AppendLine("  if ($p.HasExited -and $p.ExitCode -ne 0) { throw ('New version exited with ' + $p.ExitCode) }");
            sb.AppendLine("} catch {");
            sb.AppendLine("  Invoke-Rollback");
            sb.AppendLine("  exit 2");
            sb.AppendLine("} finally {");
            sb.AppendLine("  try { if (Test-Path -LiteralPath $workDir) { Remove-Item -LiteralPath $workDir -Recurse -Force } } catch {}");
            sb.AppendLine("}");
            return sb.ToString();
        }

        internal static UpdateDownloadResult DownloadAndVerify(string targetVersion, string baseDir,
            Action<int> progressPct, CancellationToken token)
        {
            Version parsed;
            if (!UpdateCheck.TryStableVersion(targetVersion, out parsed))
                return new UpdateDownloadResult(false, "Invalid target version", "", "", "", false);

            bool installed = IsInstalledLayout(baseDir);
            string fileName = installed
                ? "VisioNAT-" + targetVersion + "-windows-setup.exe"
                : "VisioNAT-" + targetVersion + "-windows-portable.zip";
            string sumsName = "SHA256SUMS_v" + targetVersion + ".txt";
            string releaseBase = "https://github.com/NatOdUa/VisioNAT/releases/download/v" + targetVersion + "/";

            string tempDir = Path.Combine(Path.GetTempPath(), "VisioNAT_upd_" + targetVersion + "_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
                Directory.CreateDirectory(tempDir);

                Uri sumsUri = new Uri(releaseBase + sumsName);
                string sumsPath = Path.Combine(tempDir, sumsName);
                string sumsErr = DownloadToFile(sumsUri, sumsPath, MaxChecksumFileBytes, null, token);
                if (sumsErr != null)
                {
                    CleanupTemp(tempDir);
                    return new UpdateDownloadResult(false, sumsErr, "", "", "", installed);
                }

                string expectedHash;
                string sumsText = File.ReadAllText(sumsPath, Encoding.UTF8);
                if (!TryParseChecksum(sumsText, fileName, out expectedHash))
                {
                    CleanupTemp(tempDir);
                    return new UpdateDownloadResult(false, "Checksum entry not found for " + fileName, "", "", "", installed);
                }

                Uri artUri = new Uri(releaseBase + fileName);
                string artPath = Path.Combine(tempDir, fileName);
                string dlErr = DownloadToFile(artUri, artPath, MaxArtifactBytes, progressPct, token);
                if (dlErr != null)
                {
                    CleanupTemp(tempDir);
                    return new UpdateDownloadResult(false, dlErr, "", "", "", installed);
                }

                string actualHash = ComputeFileSha256(artPath);
                if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                {
                    CleanupTemp(tempDir);
                    return new UpdateDownloadResult(false, "SHA-256 verification failed", "", "", "", installed);
                }

                return new UpdateDownloadResult(true, "", artPath, tempDir, expectedHash, installed);
            }
            catch (Exception ex)
            {
                CleanupTemp(tempDir);
                return new UpdateDownloadResult(false, ex.Message, "", "", "", installed);
            }
        }

        private static string DownloadToFile(Uri startUri, string destPath, long maxBytes,
            Action<int> progressPct, CancellationToken token)
        {
            Uri current = startUri;
            for (int hop = 0; hop <= MaxRedirects; hop++)
            {
                if (token.IsCancellationRequested) return "Cancelled";
                if (!IsAllowedDownloadUri(current)) return "Blocked non-GitHub URL";

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(current);
                req.Method = "GET";
                req.AllowAutoRedirect = false;
                req.Timeout = 15000;
                req.ReadWriteTimeout = 20000;
                req.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
                req.UseDefaultCredentials = false;
                req.Credentials = null;
                req.UserAgent = "VisioNAT-Updater/" + BuildInfo.Version;

                using (token.Register(delegate { try { req.Abort(); } catch { } }))
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    int code = (int)resp.StatusCode;
                    if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                    {
                        string loc = resp.Headers["Location"];
                        if (string.IsNullOrEmpty(loc)) return "Empty redirect";
                        Uri next;
                        if (!Uri.TryCreate(current, loc, out next)) return "Invalid redirect URL";
                        current = next;
                        continue;
                    }
                    if (resp.StatusCode != HttpStatusCode.OK) return "HTTP " + code;
                    if (resp.ContentLength > maxBytes) return "File exceeds size cap";

                    long total = resp.ContentLength;
                    long received = 0;
                    int lastPct = -1;
                    using (Stream input = resp.GetResponseStream())
                    using (FileStream output = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buf = new byte[16384];
                        int n;
                        while ((n = input.Read(buf, 0, buf.Length)) > 0)
                        {
                            if (token.IsCancellationRequested) return "Cancelled";
                            received += n;
                            if (received > maxBytes) return "File exceeds size cap";
                            output.Write(buf, 0, n);
                            if (progressPct != null && total > 0)
                            {
                                int pct = (int)Math.Min(100L, (received * 100L) / total);
                                if (pct != lastPct)
                                {
                                    lastPct = pct;
                                    progressPct(pct);
                                }
                            }
                        }
                        output.Flush(true);
                    }
                    if (progressPct != null) progressPct(100);
                    return null;
                }
            }
            return "Too many redirects";
        }

        internal static string ComputeFileSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
            }
        }

        internal static void CleanupTemp(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }

        internal static bool LaunchHelperScript(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath) || !File.Exists(scriptPath)) return false;
            try
            {
                string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string psExe = Path.Combine(sysDir, "WindowsPowerShell\\v1.0\\powershell.exe");
                if (!File.Exists(psExe)) psExe = "powershell.exe";
                ProcessStartInfo psi = new ProcessStartInfo(psExe,
                    "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + scriptPath + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Program.Log("Updater helper launch failed: " + ex.Message);
                return false;
            }
        }
    }
}
