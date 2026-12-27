using System;

namespace VisioNAT
{
    // Compile-time project metadata and endpoint allowlist (not loaded from user INI).
    internal static class ProjectInfo
    {
        internal const string Publisher = "NAT (nertyog)";
#if VISIONAT_PUBLIC_RELEASE && !NATVISION_DEV
        internal const bool PublicEndpointsEnabled = true;
#else
        internal const bool PublicEndpointsEnabled = false;
#endif
        internal const string CandidateWebsite = "https://visionat.nat.od.ua";
        internal const string CandidateStudioWebsite = "https://nat.od.ua";
        internal const string CandidateRepository = "https://github.com/NatOdUa/VisioNAT";
        internal const string CandidateUpdateManifest = "https://visionat.nat.od.ua/updates/stable.txt";
        internal const string Website = PublicEndpointsEnabled ? CandidateWebsite : "";
        internal const string StudioWebsite = PublicEndpointsEnabled ? CandidateStudioWebsite : "";
        internal const string Repository = PublicEndpointsEnabled ? CandidateRepository : "";
        internal const string Issues = PublicEndpointsEnabled ? CandidateRepository + "/issues" : "";
        internal const string Releases = PublicEndpointsEnabled ? CandidateRepository + "/releases" : "";
        internal const string Docs = PublicEndpointsEnabled ? CandidateRepository + "/blob/main/docs/USER_GUIDE.md" : "";
        internal const string UpdateManifest = PublicEndpointsEnabled ? CandidateUpdateManifest : "";
        internal static bool UpdateAvailable { get { return IsAllowedLink(UpdateManifest); } }
        private static string WebsiteLangPath(string lang)
        {
            string code = (lang ?? "EN").ToUpperInvariant();
            if (code == "EN") return "/";
            if (code == "UA") return "/uk/";
            switch (code)
            {
                case "RU": case "DE": case "FR": case "ES": case "PT":
                case "PL": case "IT": case "ZH": case "JA": case "KO":
                    return "/" + code.ToLowerInvariant() + "/";
                default: return "/";
            }
        }
        internal static string LocalizedWebsite(string lang)
        {
            if (!IsAllowedLink(Website)) return "";
            return Website + WebsiteLangPath(lang);
        }
        internal static string LocalizedDocs(string lang)
        {
            if (!IsAllowedLink(Repository)) return "";
            switch ((lang ?? "EN").ToUpperInvariant())
            {
                case "RU": return Repository + "/blob/main/docs/USER_GUIDE.ru.md";
                case "UA": return Repository + "/blob/main/docs/USER_GUIDE.uk.md";
                default: return Repository + "/blob/main/docs/USER_GUIDE.md";
            }
        }
        internal const string ContactEmail = PublicEndpointsEnabled ? "info@nat.od.ua" : "";
        internal static string LocalizedSupport(string lang)
        {
            if (!IsAllowedLink(Website)) return "";
            return Website + WebsiteLangPath(lang) + "support/";
        }
        internal static bool IsAllowedLink(string value)
        {
            Uri uri;
            if (string.IsNullOrEmpty(value) || value.IndexOfAny(new char[] { '\\', '%', '?', '\r', '\n', '\t', ' ' }) >= 0 ||
                !Uri.TryCreate(value, UriKind.Absolute, out uri) ||
                uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort)
                return false;
            // Exact canonical website, update manifest, or GitHub destination.
            if (value == CandidateWebsite ||
                value == CandidateWebsite + "/" ||
                value == CandidateWebsite + "/support/" ||
                value == CandidateStudioWebsite ||
                value == CandidateStudioWebsite + "/" ||
                value == CandidateUpdateManifest ||
                value == CandidateRepository ||
                value == CandidateRepository + "/issues" ||
                value == CandidateRepository + "/releases" ||
                value == CandidateRepository + "/blob/main/README.ru.md" ||
                value == CandidateRepository + "/blob/main/README.uk.md" ||
                value == CandidateRepository + "/blob/main/SUPPORT.md" ||
                value == CandidateRepository + "/blob/main/PRIVACY.md" ||
                value == CandidateRepository + "/blob/main/docs/USER_GUIDE.md" ||
                value == CandidateRepository + "/blob/main/docs/USER_GUIDE.ru.md" ||
                value == CandidateRepository + "/blob/main/docs/USER_GUIDE.uk.md")
                return true;
            foreach (string code in new string[] { "ru", "uk", "de", "fr", "es", "pt", "pl", "it", "zh", "ja", "ko" })
            {
                if (value == CandidateWebsite + "/" + code + "/" ||
                    value == CandidateWebsite + "/" + code + "/support/")
                    return true;
            }
            return false;
        }
    }
}
