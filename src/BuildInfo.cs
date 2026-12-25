using System.Reflection;
using System.IO;

[assembly: AssemblyTitle(VisioNAT.BuildInfo.DisplayName)]
[assembly: AssemblyProduct("VisioNAT")]
[assembly: AssemblyVersion(VisioNAT.BuildInfo.BinaryVersion)]
[assembly: AssemblyFileVersion(VisioNAT.BuildInfo.BinaryVersion)]
[assembly: AssemblyInformationalVersion(VisioNAT.BuildInfo.InformationalVersion)]

namespace VisioNAT
{
    // One source of truth for both DEV and production. Keep the mutex shared with v2.1.2.
    internal static class BuildInfo
    {
        internal const string Version = "2.3.0";
        internal const string BinaryVersion = Version + ".0";
        internal const string ConfigVersion = "2.2.0";
        internal const string MutexName = "GameColorControl_Universal_Mutex_2026";
#if NATVISION_DEV
        internal const string InformationalVersion = Version + "-dev";
        internal const string DisplayName = "VisioNAT v" + Version + " DEV";
        internal const string ConfigFileName = "profiles.dev.ini";
        internal const string LogFileName = "app.dev.log";
        internal const string RecoveryFolderName = "recovery-dev";
#else
        internal const string InformationalVersion = Version;
        internal const string DisplayName = "VisioNAT v" + Version;
        internal const string ConfigFileName = "profiles.ini";
        internal const string LogFileName = "app.log";
        internal const string RecoveryFolderName = "recovery";
#endif
        internal static string RecoveryPath(string localAppData)
        { return Path.Combine(localAppData, "GameColorControl", RecoveryFolderName); }
    }
}
