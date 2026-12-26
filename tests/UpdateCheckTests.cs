using System;
using System.IO;
using System.Text;
using System.Threading;
namespace VisioNAT.Tests
{
    internal static class UpdateCheckTests
    {
        private static int failed, passed;
        private static void Check(bool ok, string name) { Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + name); if (ok) passed++; else failed++; }
        private static UpdateResult Parse(string text) { return UpdateCheck.Parse(Encoding.UTF8.GetBytes(text), "2.3.1"); }
        private static bool WaitIdle(UpdateCheckSession session) { return SpinWait.SpinUntil(delegate { return !session.Busy; }, 3000); }
        static int Main()
        {
            string prefix = "VISIONAT-UPDATE-1\nstable=";
            Check(Parse(prefix+"2.3.2\n").Kind==UpdateKind.Newer,"new stable version");
            Check(Parse(prefix+"2.10.0").Kind==UpdateKind.Newer,"numeric not lexical comparison");
            Check(Parse(prefix+"2.3.1").Kind==UpdateKind.Current,"equal version");
            Check(Parse(prefix+"2.3.0").Kind==UpdateKind.Current,"no downgrade");
            Check(Parse(prefix+"none\n").Kind==UpdateKind.Unavailable,"unpublished channel");
            Check(Parse("VISIONAT-UPDATE-1\r\nstable=3.0.0\r\n").Kind==UpdateKind.Newer,"CRLF accepted");
            foreach(string bad in new[]{"", "2.2", "2.2.2.0", "2.2.2-dev", "02.2.2", "-1.2.3", "2.2.999999", "2.2.2\nurl=https://evil.test", "2.2.2\nstable=9.0.0", "2.2.2\n\n", "２.2.2", "2.2.2\0", "https://evil.test"}) Check(Parse(prefix+bad).Kind==UpdateKind.Failed,"reject bad manifest: "+bad.Replace("\n"," | "));
            Check(UpdateCheck.Parse(new byte[257],"2.3.1").Kind==UpdateKind.Failed,"bounded response");
            Check(UpdateCheck.TryParseGitHubLatestLocation("https://github.com/NatOdUa/VisioNAT/releases/tag/v2.4.0","2.3.1").Kind==UpdateKind.Newer,"github latest fallback newer");
            Check(UpdateCheck.TryParseGitHubLatestLocation("https://github.com/NatOdUa/VisioNAT/releases/tag/v2.3.1","2.3.1").Kind==UpdateKind.Current,"github latest fallback current");
            Check(UpdateCheck.TryParseGitHubLatestLocation("https://github.com/NatOdUa/VisioNAT/releases/tag/v2.3.0","2.3.1").Kind==UpdateKind.Current,"github latest fallback no downgrade");
            foreach(string badLoc in new[]{"", "http://github.com/NatOdUa/VisioNAT/releases/tag/v2.4.0", "https://evil.test/NatOdUa/VisioNAT/releases/tag/v2.4.0", "https://github.com/NatOdUa/VisioNAT/releases/tag/v2.4.0?x=1", "https://github.com/NatOdUa/VisioNAT/releases/tag/v2.4.0-rc1", "https://github.com/NatOdUa/VisioNAT/releases/tag/2.4.0"}) Check(UpdateCheck.TryParseGitHubLatestLocation(badLoc,"2.3.1")==null,"reject bad github latest location: "+badLoc);
            string dir=Path.Combine(Path.GetTempPath(),"visionat-updates-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try {
                string path=Path.Combine(dir,"profiles.ini.updates");
                Check(!UpdatePreference.Read(path),"first launch opt-out");
                Check(UpdatePreference.Save(path,true)&&UpdatePreference.Read(path),"opt-in persisted");
                Check(UpdatePreference.Save(path,false)&&!UpdatePreference.Read(path),"opt-out persisted");
                File.WriteAllText(path,"auto=true\nextra"); Check(!UpdatePreference.Read(path),"malformed consent fails closed");
                Check(!UpdatePreference.Read(Path.Combine(dir,"profiles.dev.ini.updates")),"DEV consent independent");
            } finally { Directory.Delete(dir,true); }
            using (var entered=new ManualResetEvent(false)) using(var leave=new ManualResetEvent(false)) {
                int calls=0;
                var session=new UpdateCheckSession(delegate() { Interlocked.Increment(ref calls); entered.Set(); leave.WaitOne(2000); return new UpdateResult(UpdateKind.Newer,"3.0.0"); });
                Check(!session.TryStart(false,false)&&calls==0,"auto off no fetch");
                Check(session.TryStart(true,false)&&entered.WaitOne(2000),"manual allowed with auto off");
                Check(!session.TryStart(true,false),"no concurrent fetch");
                session.Invalidate(); leave.Set(); Check(WaitIdle(session)&&session.Take()==null,"obsolete result discarded");
                Check(session.TryStart(true,false)&&WaitIdle(session),"next manual check");
                var result=session.Take(); Check(result!=null&&result.Kind==UpdateKind.Newer,"fresh result delivered");
                session.Stop(); Check(!session.TryStart(true,true),"stopped session cannot fetch");
            }
            bool pub = ProjectInfo.PublicEndpointsEnabled;
            Check(!pub || ProjectInfo.IsAllowedLink(ProjectInfo.UpdateManifest),"configured endpoint HTTPS");
            foreach(var dict in Localization.AllDictionaries) foreach(string key in new[]{"UpdateTitle","UpdateAuto","UpdateCheck","UpdateDownload","UpdateIdle","UpdateBusy","UpdateNew","UpdateCurrent","UpdateFailed","UpdateUnavailable","UpdateSaveFailed","UpdateLinkError"}) Check(dict.Value.ContainsKey(key)&&!string.IsNullOrWhiteSpace(dict.Value[key]),dict.Key+" "+key);
            Console.WriteLine("Update checks: "+passed+" PASS / "+failed+" FAIL"); return failed==0?0:1;
        }
    }
}
