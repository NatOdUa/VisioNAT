using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Cache;
using System.Runtime.InteropServices;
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
    /// against SHA256SUMS_vX.Y.Z.txt, pure-C# PKZIP extraction, native --apply-update helper
    /// (zero PowerShell), .prev backup, and automatic rollback on ANY premature exit.
    /// Strict C# 5 compatible.
    /// </summary>
    internal static class SelfUpdater
    {
        private const int MaxChecksumFileBytes = 16 * 1024;
        private const long MaxArtifactBytes = 32L * 1024L * 1024L;
        private const int MaxRedirects = 5;
        private const uint SYNCHRONIZE = 0x00100000;
        private const uint WAIT_TIMEOUT = 0x00000102;

        private static readonly uint[] Crc32Table = BuildCrc32Table();

        private static readonly HashSet<string> AllowedPortableFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VisioNAT.exe",
            "app_icon.ico",
            "tray_icon.ico"
        };

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private static uint[] BuildCrc32Table()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    if ((c & 1) != 0) c = 0xEDB88320u ^ (c >> 1);
                    else c >>= 1;
                }
                table[i] = c;
            }
            return table;
        }

        private static uint UpdateCrc32(uint crc, byte[] buffer, int offset, int count)
        {
            uint c = crc;
            for (int i = 0; i < count; i++)
            {
                c = Crc32Table[(c ^ buffer[offset + i]) & 0xFF] ^ (c >> 8);
            }
            return c;
        }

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

        private static bool IsSafeRootAllowlistedName(string entryName)
        {
            if (string.IsNullOrEmpty(entryName)) return false;
            if (entryName.IndexOfAny(new char[] { '/', '\\', ':', '\0' }) >= 0) return false;
            if (entryName.Contains("..")) return false;
            return AllowedPortableFiles.Contains(entryName);
        }

        internal static void ExtractPortableZip(string zipPath, string stageDir)
        {
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                throw new FileNotFoundException("Portable ZIP not found.", zipPath);
            if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true);
            Directory.CreateDirectory(stageDir);

            bool extractedMainExe = false;
            using (FileStream fs = File.OpenRead(zipPath))
            using (BinaryReader br = new BinaryReader(fs))
            {
                long fileLen = fs.Length;
                if (fileLen < 22)
                    throw new InvalidDataException("ZIP archive is too short.");

                int maxSearch = (int)Math.Min(fileLen, 65536L + 22L);
                long searchStart = fileLen - maxSearch;
                fs.Position = searchStart;
                byte[] tail = br.ReadBytes(maxSearch);

                int eocdOffset = -1;
                for (int i = tail.Length - 22; i >= 0; i--)
                {
                    if (tail[i] == 0x50 && tail[i + 1] == 0x4B && tail[i + 2] == 0x05 && tail[i + 3] == 0x06)
                    {
                        int commentLen = tail[i + 20] | (tail[i + 21] << 8);
                        if (i + 22 + commentLen == tail.Length)
                        {
                            eocdOffset = i;
                            break;
                        }
                    }
                }
                if (eocdOffset < 0)
                    throw new InvalidDataException("ZIP end-of-central-directory signature not found.");

                int totalEntries = tail[eocdOffset + 10] | (tail[eocdOffset + 11] << 8);
                uint cdSize = BitConverter.ToUInt32(tail, eocdOffset + 12);
                uint cdOffset = BitConverter.ToUInt32(tail, eocdOffset + 16);
                if (totalEntries == 0 || (long)cdOffset + (long)cdSize > fileLen)
                    throw new InvalidDataException("Invalid ZIP central directory bounds.");

                fs.Position = cdOffset;
                for (int idx = 0; idx < totalEntries; idx++)
                {
                    if (fs.Position + 46 > fileLen)
                        throw new InvalidDataException("Truncated ZIP central directory header.");
                    uint sig = br.ReadUInt32();
                    if (sig != 0x02014B50u)
                        throw new InvalidDataException("Invalid ZIP central directory entry signature.");

                    br.ReadUInt16(); // versionMadeBy
                    br.ReadUInt16(); // versionNeeded
                    br.ReadUInt16(); // flags
                    ushort method = br.ReadUInt16();
                    br.ReadUInt16(); // modTime
                    br.ReadUInt16(); // modDate
                    uint expectedCrc = br.ReadUInt32();
                    uint compSize = br.ReadUInt32();
                    uint uncompSize = br.ReadUInt32();
                    ushort nameLen = br.ReadUInt16();
                    ushort extraLen = br.ReadUInt16();
                    ushort commentLen = br.ReadUInt16();
                    br.ReadUInt16(); // diskStart
                    br.ReadUInt16(); // internalAttrs
                    br.ReadUInt32(); // externalAttrs
                    uint localOffset = br.ReadUInt32();

                    byte[] nameBytes = br.ReadBytes(nameLen);
                    string entryName = Encoding.UTF8.GetString(nameBytes);
                    long nextCdPos = fs.Position + extraLen + commentLen;

                    if (IsSafeRootAllowlistedName(entryName))
                    {
                        if (compSize > MaxArtifactBytes || uncompSize > MaxArtifactBytes)
                            throw new InvalidDataException("ZIP entry exceeds maximum allowed size: " + entryName);
                        if (method != 0 && method != 8)
                            throw new InvalidDataException("Unsupported ZIP compression method (" + method + ") for: " + entryName);
                        if ((long)localOffset + 30 > fileLen)
                            throw new InvalidDataException("Invalid local header offset for: " + entryName);

                        fs.Position = localOffset;
                        uint localSig = br.ReadUInt32();
                        if (localSig != 0x04034B50u)
                            throw new InvalidDataException("Invalid local file header signature for: " + entryName);
                        fs.Position += 22; // skip fixed fields up to nameLen
                        ushort localNameLen = br.ReadUInt16();
                        ushort localExtraLen = br.ReadUInt16();
                        long dataStart = fs.Position + localNameLen + localExtraLen;
                        if (dataStart + compSize > fileLen)
                            throw new InvalidDataException("Truncated ZIP entry data for: " + entryName);

                        fs.Position = dataStart;
                        byte[] compressed = br.ReadBytes((int)compSize);
                        if (compressed.Length != (int)compSize)
                            throw new InvalidDataException("Incomplete ZIP payload for: " + entryName);

                        string destPath = Path.Combine(stageDir, entryName);
                        long totalWritten = 0;
                        uint crc = 0xFFFFFFFFu;
                        byte[] buf = new byte[16384];

                        using (FileStream outFs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            if (method == 0)
                            {
                                outFs.Write(compressed, 0, compressed.Length);
                                totalWritten = compressed.Length;
                                crc = UpdateCrc32(crc, compressed, 0, compressed.Length);
                            }
                            else
                            {
                                using (MemoryStream compMs = new MemoryStream(compressed, false))
                                using (DeflateStream deflate = new DeflateStream(compMs, CompressionMode.Decompress))
                                {
                                    int n;
                                    while ((n = deflate.Read(buf, 0, buf.Length)) > 0)
                                    {
                                        totalWritten += n;
                                        if (totalWritten > MaxArtifactBytes)
                                            throw new InvalidDataException("Decompressed ZIP entry exceeds cap: " + entryName);
                                        outFs.Write(buf, 0, n);
                                        crc = UpdateCrc32(crc, buf, 0, n);
                                    }
                                }
                            }
                            outFs.Flush(true);
                        }

                        uint actualCrc = ~crc;
                        if (totalWritten != uncompSize || actualCrc != expectedCrc)
                            throw new InvalidDataException("ZIP integrity/CRC mismatch for: " + entryName);

                        if (string.Equals(entryName, "VisioNAT.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            if (totalWritten < 4096)
                                throw new InvalidDataException("Extracted VisioNAT.exe is unexpectedly small.");
                            byte[] hdr = new byte[2];
                            using (FileStream chk = File.OpenRead(destPath))
                            {
                                if (chk.Read(hdr, 0, 2) != 2 || hdr[0] != 0x4D || hdr[1] != 0x5A)
                                    throw new InvalidDataException("Extracted VisioNAT.exe missing MZ header.");
                            }
                            extractedMainExe = true;
                        }
                    }

                    fs.Position = nextCdPos;
                }
            }

            if (!extractedMainExe)
                throw new InvalidDataException("Missing VisioNAT.exe in portable archive.");
        }

        private static void CopyWithRetry(string sourcePath, string destPath)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                try
                {
                    File.Copy(sourcePath, destPath, true);
                    return;
                }
                catch (Exception ex)
                {
                    last = ex;
                    Thread.Sleep(200);
                }
            }
            if (last != null) throw last;
        }

        private static void TryDeleteFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static Process StartTargetExe(string exePath, string appDir, bool minimized)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exePath, minimized ? "-minimized" : "")
            {
                UseShellExecute = false,
                WorkingDirectory = appDir
            };
            return Process.Start(psi);
        }

        internal static string BuildNativeUpdaterArgs(int parentPid, string appDir, string exePath,
            string artifactPath, bool isInstalled, bool relaunchMinimized, int waitMs)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("--apply-update");
            sb.Append(" --pid ").Append(parentPid.ToString(CultureInfo.InvariantCulture));
            sb.Append(" --app-dir \"").Append((appDir ?? "").TrimEnd('\\', '/')).Append("\"");
            sb.Append(" --exe \"").Append(exePath ?? "").Append("\"");
            sb.Append(" --artifact \"").Append(artifactPath ?? "").Append("\"");
            sb.Append(" --mode ").Append(isInstalled ? "installed" : "portable");
            if (relaunchMinimized) sb.Append(" --minimized");
            if (waitMs > 0) sb.Append(" --wait-ms ").Append(waitMs.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        internal static bool LaunchNativeUpdater(int parentPid, string appDir, string exePath,
            string artifactPath, bool isInstalled, bool relaunchMinimized)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath) ||
                    string.IsNullOrWhiteSpace(artifactPath) || !File.Exists(artifactPath))
                    return false;

                string workDir = Path.GetDirectoryName(artifactPath);
                if (string.IsNullOrWhiteSpace(workDir)) return false;
                string updaterExe = Path.Combine(workDir, "VisioNAT_updater.exe");
                File.Copy(exePath, updaterExe, true);

                string args = BuildNativeUpdaterArgs(parentPid, appDir, exePath, artifactPath, isInstalled, relaunchMinimized, 3500);
                ProcessStartInfo psi = new ProcessStartInfo(updaterExe, args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = workDir
                };
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Program.Log("Native updater launch failed: " + ex.Message);
                return false;
            }
        }

        private static bool HasFlag(string[] args, string flagName)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flagName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        internal static int RunApplyUpdateCli(string[] args)
        {
            string pidStr = WatchdogRunner.ParseOptionalFlag(args, "--pid");
            string appDir = WatchdogRunner.ParseOptionalFlag(args, "--app-dir");
            string exePath = WatchdogRunner.ParseOptionalFlag(args, "--exe");
            string artifactPath = WatchdogRunner.ParseOptionalFlag(args, "--artifact");
            string mode = WatchdogRunner.ParseOptionalFlag(args, "--mode");
            string waitStr = WatchdogRunner.ParseOptionalFlag(args, "--wait-ms");
            bool minimized = HasFlag(args, "--minimized");

            int parentPid = 0;
            if (!string.IsNullOrWhiteSpace(pidStr))
            {
                if (!int.TryParse(pidStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out parentPid) || parentPid < 0)
                    return 3;
            }
            int waitMs = 3500;
            if (!string.IsNullOrWhiteSpace(waitStr))
            {
                int parsedWait;
                if (int.TryParse(waitStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedWait))
                    waitMs = Math.Max(200, Math.Min(15000, parsedWait));
            }
            if (string.IsNullOrWhiteSpace(appDir) || string.IsNullOrWhiteSpace(exePath) ||
                string.IsNullOrWhiteSpace(artifactPath) || !Directory.Exists(appDir) || !File.Exists(artifactPath))
            {
                return 3;
            }

            bool isInstalled = string.Equals(mode, "installed", StringComparison.OrdinalIgnoreCase);

            if (parentPid > 0)
            {
                IntPtr hParent = OpenProcess(SYNCHRONIZE, false, (uint)parentPid);
                if (hParent != IntPtr.Zero)
                {
                    try
                    {
                        uint waitRes = WaitForSingleObject(hParent, 20000);
                        if (waitRes == WAIT_TIMEOUT) return 1;
                    }
                    finally
                    {
                        CloseHandle(hParent);
                    }
                }
            }

            string workDir = Path.GetDirectoryName(artifactPath);
            string stageDir = string.IsNullOrWhiteSpace(workDir) ? Path.Combine(Path.GetTempPath(), "VisioNAT_upd_stage") : Path.Combine(workDir, "stage");
            string prevPath = exePath + ".prev";
            bool backupOk = false;

            if (File.Exists(exePath))
            {
                try
                {
                    CopyWithRetry(exePath, prevPath);
                    backupOk = true;
                }
                catch (Exception ex)
                {
                    Program.Log("ApplyUpdate backup failed: " + ex.Message);
                    return 1;
                }
            }

            try
            {
                if (isInstalled)
                {
                    ProcessStartInfo instPsi = new ProcessStartInfo(artifactPath, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = workDir ?? appDir
                    };
                    using (Process inst = Process.Start(instPsi))
                    {
                        if (inst == null) throw new InvalidOperationException("Failed to launch installer.");
                        if (!inst.WaitForExit(120000)) throw new TimeoutException("Installer timed out.");
                        if (inst.ExitCode != 0) throw new InvalidOperationException("Installer exited with " + inst.ExitCode);
                    }
                }
                else
                {
                    ExtractPortableZip(artifactPath, stageDir);
                    string newExe = Path.Combine(stageDir, "VisioNAT.exe");
                    CopyWithRetry(newExe, exePath);
                    foreach (string icon in new string[] { "app_icon.ico", "tray_icon.ico" })
                    {
                        string srcIcon = Path.Combine(stageDir, icon);
                        if (File.Exists(srcIcon))
                            CopyWithRetry(srcIcon, Path.Combine(appDir, icon));
                    }
                }

                if (!File.Exists(exePath))
                    throw new FileNotFoundException("Updated executable missing.", exePath);

                using (Process launched = StartTargetExe(exePath, appDir, minimized))
                {
                    if (launched == null)
                        throw new InvalidOperationException("Failed to launch updated executable.");
                    // Any exit within the startup stabilization window (code 0 OR non-zero) triggers rollback.
                    if (launched.WaitForExit(waitMs))
                        throw new InvalidOperationException("Updated executable exited prematurely with code " + launched.ExitCode);
                }

                CleanupTemp(stageDir);
                TryDeleteFile(artifactPath);
                return 0;
            }
            catch (Exception ex)
            {
                Program.Log("ApplyUpdate failed, rolling back: " + ex.Message);
                try
                {
                    if (backupOk && File.Exists(prevPath))
                    {
                        CopyWithRetry(prevPath, exePath);
                        StartTargetExe(exePath, appDir, minimized);
                    }
                }
                catch (Exception rex)
                {
                    Program.Log("ApplyUpdate rollback error: " + rex.Message);
                }
                finally
                {
                    CleanupTemp(stageDir);
                    TryDeleteFile(artifactPath);
                }
                return 2;
            }
        }

        internal static void CleanupStaleTempDirs()
        {
            try
            {
                string ownExe = "";
                try { ownExe = Path.GetFullPath(Process.GetCurrentProcess().MainModule.FileName); } catch { }
                string tempRoot = Path.GetTempPath();
                if (string.IsNullOrWhiteSpace(tempRoot) || !Directory.Exists(tempRoot)) return;
                string[] dirs = Directory.GetDirectories(tempRoot, "VisioNAT_upd_*");
                foreach (string dir in dirs)
                {
                    try
                    {
                        string normDir = Path.GetFullPath(dir).TrimEnd('\\', '/') + "\\";
                        if (!string.IsNullOrEmpty(ownExe) && ownExe.StartsWith(normDir, StringComparison.OrdinalIgnoreCase))
                            continue;
                        Directory.Delete(dir, true);
                    }
                    catch { }
                }
            }
            catch { }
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
    }
}
