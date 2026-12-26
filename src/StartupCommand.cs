using System;

namespace VisioNAT
{
    internal static class StartupCommand
    {
        internal const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string RegistryName = "GameColorControl";
        internal static string ForExecutable(string path) { return "\"" + path + "\" -minimized"; }
        internal static bool IsOwned(string command, string executable)
        {
            return !String.IsNullOrEmpty(executable) && String.Equals(command,ForExecutable(executable),StringComparison.OrdinalIgnoreCase);
        }
    }
}
