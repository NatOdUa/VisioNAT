using System;
namespace VisioNAT.Tests
{
    internal static class ProjectInfoTests
    {
        static int Main()
        {
            int bad = 0;
            Action<bool, string> check = delegate(bool ok, string label) {
                Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + label); if (!ok) bad++;
            };
            check(ProjectInfo.IsAllowedLink(ProjectInfo.CandidateRepository + "/issues"), "official issues accepted");
            check(ProjectInfo.IsAllowedLink(ProjectInfo.CandidateRepository + "/releases"), "official releases accepted");
            check(!ProjectInfo.IsAllowedLink("https://example.org/issues"), "foreign HTTPS rejected");
            foreach (string url in new string[] {null, "", "http://example.org", "file:///C:/", "javascript:alert(1)", "https://user@example.org", "https://example.org:1234/"})
                check(!ProjectInfo.IsAllowedLink(url), "non-approved URL shape rejected");
            var personal = new ProfileManager.DonationWallets(); personal.USDT_TRC20 = "untrusted-personal-value";
            bool independent = true;
            foreach (var dest in SupportDestinations.All)
                if (dest.Value == personal.USDT_TRC20) independent = false;
            check(SupportDestinations.All.Length == 14 && independent, "official support destinations independent of personal INI");
            check(new ProfileManager.DonationWallets().USDT_TRC20 == "", "no default personal payment address");
            check(BuildInfo.ConfigVersion == "2.2.0" && BuildInfo.Version == "2.4.1", "branding does not change schema");
            check(BuildInfo.MutexName == "GameColorControl_Universal_Mutex_2026", "compatibility mutex");
            foreach (var lang in Localization.AllDictionaries)
            {
                check(lang.Value.ContainsKey("ProjectSupport") && !string.IsNullOrWhiteSpace(lang.Value["ProjectSupport"]), "support label " + lang.Key);
                check(!lang.Value["BtnSupport"].Contains("Донат"), "support wording " + lang.Key);
            }
            bool pub = ProjectInfo.PublicEndpointsEnabled;
            check(ProjectInfo.Publisher == "NAT (nertyog)", "unified publisher");
            check(ProjectInfo.ContactEmail == (pub ? "info@nat.od.ua" : ""), "unified contact email gate");
            check(ProjectInfo.IsAllowedLink(ProjectInfo.CandidateWebsite + "/"), "official website root accepted");
            check(ProjectInfo.IsAllowedLink(ProjectInfo.CandidateStudioWebsite + "/"), "official studio website accepted");
            check(ProjectInfo.IsAllowedLink(ProjectInfo.CandidateUpdateManifest), "official update manifest accepted");
            check(pub ? ProjectInfo.LocalizedWebsite("UA") == "https://visionat.nat.od.ua/uk/" : ProjectInfo.LocalizedWebsite("UA") == "", "localized website gate");
            check(pub ? ProjectInfo.LocalizedSupport("RU") == "https://visionat.nat.od.ua/ru/support/" : ProjectInfo.LocalizedSupport("RU") == "", "localized support gate");
            return bad == 0 ? 0 : 1;
        }
    }
}
