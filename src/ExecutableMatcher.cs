using System;
using System.Collections.Generic;
using System.IO;

namespace VisioNAT
{
    // Explicit absolute paths are never reduced to a filename rule.
    // Old filename lists remain supported. Ambiguous rules fail closed.
    internal static class ExecutableMatcher
    {
        internal static string AbsoluteExe(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string p = value.Trim().Replace('/', '\\');
            if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) p = @"\\" + p.Substring(8);
            else if (p.StartsWith(@"\\?\", StringComparison.OrdinalIgnoreCase)) p = p.Substring(4);
            if (p.StartsWith(@"\\.\", StringComparison.OrdinalIgnoreCase)) return null;
            bool drive = p.Length >= 3 && Char.IsLetter(p[0]) && p[1] == ':' && p[2] == '\\';
            if (!drive && !p.StartsWith(@"\\", StringComparison.Ordinal)) return null;
            if (p.IndexOfAny(new[] {'\r','\n','\0','*','?','"','<','>','|'}) >= 0 ||
                p.IndexOf(':', drive ? 2 : 0) >= 0) return null;
            try
            {
                p = Path.GetFullPath(p);
                return String.Equals(Path.GetExtension(p), ".exe", StringComparison.OrdinalIgnoreCase) ? p : null;
            }
            catch { return null; }
        }

        internal static string FileNameRule(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string p = value.Trim();
            if (p.IndexOfAny(new[] {'\\','/',':','*','?','"','<','>','|','\r','\n','\0',',',';'}) >= 0) return null;
            return p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && p.Length > 4 ? p : null;
        }

        private static bool Same(string a, string b)
        { return a != null && b != null && String.Equals(a,b,StringComparison.OrdinalIgnoreCase); }

        private static IEnumerable<string> Rules(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) yield break;
            // A single absolute path is literal, including commas and semicolons.
            if (AbsoluteExe(value) != null) { yield return value.Trim(); yield break; }
            var tokens = value.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
            // Never turn a malformed/relative path plus a token into a broad basename rule.
            bool pathList = value.IndexOfAny(new[] {'\\','/',':'}) >= 0;
            if (pathList)
                foreach (string token in tokens)
                    if (AbsoluteExe(token) == null) yield break;
            foreach (string token in tokens) yield return token.Trim();
        }

        internal static GameProfile Match(IEnumerable<GameProfile> games, string fullPath, string filename, bool exactOnly)
        {
            bool ignored;
            return Match(games, fullPath, filename, exactOnly, out ignored);
        }

        internal static GameProfile Match(IEnumerable<GameProfile> games, string fullPath, string filename, bool exactOnly, out bool ambiguous)
        {
            ambiguous = false;
            string full = AbsoluteExe(fullPath);
            string name = full != null ? Path.GetFileName(full) : FileNameRule(filename);
            GameProfile exact = null, fallback = null;
            bool duplicateExact = false, duplicateFallback = false, explicitSameName = false;
            if (games == null || name == null) return null;
            foreach (var game in games)
            {
                if (game == null || game.IsDesktop || game.Id == GameProfile.DesktopProfileId) continue;
                foreach (string rule in Rules(game.ExePath))
                {
                    string path = AbsoluteExe(rule);
                    if (path != null)
                    {
                        if (Same(Path.GetFileName(path), name)) explicitSameName = true;
                        if (Same(path, full))
                        {
                            if (exact != null && exact != game) duplicateExact = true;
                            exact = game;
                        }
                    }
                    else if (Same(FileNameRule(rule), name))
                    {
                        if (fallback != null && fallback != game) duplicateFallback = true;
                        fallback = game;
                    }
                }
            }
            if (duplicateExact) { ambiguous = true; return null; }
            if (exact != null) return exact;
            if (exactOnly || (full == null && explicitSameName)) return null;
            if (duplicateFallback) { ambiguous = true; return null; }
            return fallback;
        }
    }
}
