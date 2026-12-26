using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Threading;
using System.Diagnostics;

namespace VisioNAT
{
    internal enum UpdateKind { Unavailable, Current, Newer, Failed }
    internal sealed class UpdateResult
    {
        internal readonly UpdateKind Kind;
        internal readonly string VersionText;
        internal UpdateResult(UpdateKind kind, string versionText) { Kind = kind; VersionText = versionText; }
    }
    // Manifest data can never designate a URL, executable, command or filesystem path.
    internal static class UpdateCheck
    {
        internal const int MaximumBytes = 256;
        internal static bool TryStableVersion(string value, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(value) || value.Length > 17) return false;
            string[] parts = value.Split('.');
            if (parts.Length != 3) return false;
            int[] numbers = new int[3];
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length < 1 || parts[i].Length > 5 || (parts[i].Length > 1 && parts[i][0] == '0')) return false;
                foreach (char c in parts[i]) if (c < '0' || c > '9') return false;
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i])) return false;
            }
            version = new Version(numbers[0], numbers[1], numbers[2]);
            return true;
        }
        internal static UpdateResult Parse(byte[] data, string local)
        {
            if (data == null || data.Length == 0 || data.Length > MaximumBytes) return new UpdateResult(UpdateKind.Failed, "");
            foreach (byte b in data) if (b > 127 || (b < 32 && b != 10 && b != 13)) return new UpdateResult(UpdateKind.Failed, "");
            string text = Encoding.ASCII.GetString(data).Replace("\r\n", "\n");
            if (text.EndsWith("\n", StringComparison.Ordinal)) text = text.Substring(0, text.Length - 1);
            string[] lines = text.Split('\n');
            if (lines.Length != 2 || lines[0] != "VISIONAT-UPDATE-1" || !lines[1].StartsWith("stable=", StringComparison.Ordinal)) return new UpdateResult(UpdateKind.Failed, "");
            string remote = lines[1].Substring(7);
            if (remote == "none") return new UpdateResult(UpdateKind.Unavailable, "");
            Version a, bver;
            if (!TryStableVersion(local, out a) || !TryStableVersion(remote, out bver)) return new UpdateResult(UpdateKind.Failed, "");
            return new UpdateResult(bver > a ? UpdateKind.Newer : UpdateKind.Current, remote);
        }
        internal static UpdateResult TryParseGitHubLatestLocation(string location, string local)
        {
            const string prefix = "https://github.com/NatOdUa/VisioNAT/releases/tag/v";
            if (string.IsNullOrEmpty(location) ||
                location.IndexOfAny(new char[] { '\\', '%', '?', '#', '\r', '\n', '\t', ' ' }) >= 0 ||
                !location.StartsWith(prefix, StringComparison.Ordinal))
                return null;
            string remote = location.Substring(prefix.Length);
            Version a, bver;
            if (!TryStableVersion(local, out a) || !TryStableVersion(remote, out bver))
                return null;
            return new UpdateResult(bver > a ? UpdateKind.Newer : UpdateKind.Current, remote);
        }
        private static UpdateResult FetchGitHubLatestFallback(CancellationToken token)
        {
            const string latestUrl = "https://github.com/NatOdUa/VisioNAT/releases/latest";
            HttpWebRequest request = null;
            try
            {
                if (token.IsCancellationRequested) return new UpdateResult(UpdateKind.Unavailable, "");
                request = (HttpWebRequest)WebRequest.Create(latestUrl);
                request.Method = "GET";
                request.AllowAutoRedirect = false;
                request.Timeout = 8000;
                request.ReadWriteTimeout = 4000;
                request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
                request.UseDefaultCredentials = false;
                request.Credentials = null;
                request.PreAuthenticate = false;
                request.UserAgent = "VisioNAT-Update/1";
                HttpWebRequest captured = request;
                using (token.Register(delegate { try { captured.Abort(); } catch { } }))
                using (var watchdog = new Timer(delegate(object ignored) { try { captured.Abort(); } catch { } }, null, 12000, Timeout.Infinite))
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    int code = (int)response.StatusCode;
                    if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                    {
                        UpdateResult parsed = TryParseGitHubLatestLocation(response.Headers["Location"], BuildInfo.Version);
                        if (parsed != null) return parsed;
                    }
                    return new UpdateResult(UpdateKind.Failed, "");
                }
            }
            catch (WebException ex)
            {
                try
                {
                    HttpWebResponse resp = ex.Response as HttpWebResponse;
                    if (resp != null)
                    {
                        int code = (int)resp.StatusCode;
                        if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                        {
                            UpdateResult parsed = TryParseGitHubLatestLocation(resp.Headers["Location"], BuildInfo.Version);
                            resp.Dispose();
                            if (parsed != null) return parsed;
                        }
                        else resp.Dispose();
                    }
                }
                catch { }
                return new UpdateResult(UpdateKind.Failed, "");
            }
            catch (Exception) { return new UpdateResult(UpdateKind.Failed, ""); }
            finally { if (request != null) try { request.Abort(); } catch { } }
        }
        internal static UpdateResult Fetch() { return Fetch(CancellationToken.None); }
        internal static UpdateResult Fetch(CancellationToken token)
        {
            if (token.IsCancellationRequested) return new UpdateResult(UpdateKind.Unavailable, "");
            if (!ProjectInfo.UpdateAvailable) return new UpdateResult(UpdateKind.Unavailable, "");
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            HttpWebRequest request = null;
            UpdateResult primaryResult = null;
            try
            {
                request = (HttpWebRequest)WebRequest.Create(ProjectInfo.UpdateManifest);
                request.Method = "GET";
                request.AllowAutoRedirect = false;
                request.Timeout = 8000;
                request.ReadWriteTimeout = 4000;
                request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
                request.UseDefaultCredentials = false;
                request.Credentials = null;
                request.PreAuthenticate = false;
                request.AutomaticDecompression = DecompressionMethods.None;
                request.UserAgent = "VisioNAT-Update/1";
                request.Accept = "text/plain";
                // Whole-operation watchdog (including slow streaming). No global certificate overrides.
                HttpWebRequest captured = request;
                using (token.Register(delegate { try { captured.Abort(); } catch { } }))
                using (var watchdog = new Timer(delegate(object ignored) { try { captured.Abort(); } catch { } }, null, 12000, Timeout.Infinite))
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > MaximumBytes ||
                        !string.Equals((response.ContentType ?? "").Split(';')[0].Trim(), "text/plain", StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(response.ContentEncoding) && !response.ContentEncoding.Equals("identity", StringComparison.OrdinalIgnoreCase)))
                        primaryResult = new UpdateResult(UpdateKind.Failed, "");
                    else using (Stream input = response.GetResponseStream())
                    using (var output = new MemoryStream())
                    {
                        byte[] buffer = new byte[MaximumBytes + 1];
                        int n;
                        while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (token.IsCancellationRequested) return new UpdateResult(UpdateKind.Unavailable, "");
                            if (output.Length + n > MaximumBytes) { primaryResult = new UpdateResult(UpdateKind.Failed, ""); break; }
                            output.Write(buffer, 0, n);
                        }
                        if (primaryResult == null)
                            primaryResult = Parse(output.ToArray(), BuildInfo.Version);
                    }
                }
            }
            catch (WebException ex) { if (ex.Response != null) ex.Response.Dispose(); primaryResult = new UpdateResult(UpdateKind.Failed, ""); }
            catch (Exception) { primaryResult = new UpdateResult(UpdateKind.Failed, ""); }
            finally { if (request != null) try { request.Abort(); } catch { } }
            if (primaryResult != null && primaryResult.Kind != UpdateKind.Failed) return primaryResult;
            if (token.IsCancellationRequested) return new UpdateResult(UpdateKind.Unavailable, "");
            return FetchGitHubLatestFallback(token);
        }
    }
    // Independent of the profile INI: importing somebody else's presets is not network consent.
    internal static class UpdatePreference
    {
        internal static bool Read(string path)
        {
            try { using (var s = File.OpenRead(path)) { if (s.Length != 10) return false; byte[] b = new byte[10]; int i = 0, n; while (i < b.Length && (n = s.Read(b, i, b.Length - i)) > 0) i += n; return i == 10 && Encoding.ASCII.GetString(b) == "auto=true\n"; } }
            catch { return false; }
        }
        internal static bool Save(string path, bool enabled)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.ASCII.GetBytes(enabled ? "auto=true\n" : "auto=false\n");
                using (var s = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { s.Write(bytes, 0, bytes.Length); s.Flush(true); }
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
                return true;
            }
            catch { return false; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
        }
    }
    // A single bounded worker. No UI callbacks or hardware operations from the worker.
    internal sealed class UpdateCheckSession
    {
        private readonly object gate = new object();
        private readonly Func<CancellationToken, UpdateResult> fetch;
        private CancellationTokenSource active;
        private int generation;
        private bool busy, stopped;
        private UpdateResult result;
        private readonly Stopwatch elapsed = Stopwatch.StartNew();
        private long due = 30000;
        internal UpdateCheckSession(Func<CancellationToken, UpdateResult> fetcher) { fetch = fetcher; }
        internal UpdateCheckSession(Func<UpdateResult> fetcher) : this(token => fetcher()) { }
        internal bool Busy { get { lock (gate) return busy; } }
        internal void Invalidate() { lock (gate) { generation++; result = null; due = elapsed.ElapsedMilliseconds + 1000; if (active != null) active.Cancel(); } }
        internal void Stop() { lock (gate) { stopped = true; generation++; result = null; if (active != null) active.Cancel(); } }
        internal bool TryStart(bool manual, bool enabled)
        {
            lock (gate)
            {
                if (stopped || busy || (!manual && (!enabled || elapsed.ElapsedMilliseconds < due))) return false;
                busy = true; result = null; int started = generation;
                var source = new CancellationTokenSource(); active = source;
                due = elapsed.ElapsedMilliseconds + 24L * 60 * 60 * 1000;
                if (!ThreadPool.QueueUserWorkItem(delegate(object unused)
                {
                    UpdateResult r;
                    try { r = fetch(source.Token); } catch { r = new UpdateResult(UpdateKind.Failed, ""); }
                    lock (gate) { busy = false; active = null; source.Dispose(); if (!stopped && started == generation) result = r; }
                })) { busy = false; active = null; source.Dispose(); return false; }
                return true;
            }
        }
        internal UpdateResult Take()
        { lock (gate) { UpdateResult r = result; result = null; return r; } }
    }
}
