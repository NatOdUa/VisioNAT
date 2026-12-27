using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VisioNAT
{
    public class ColorPreset
    {
        public string Name { get; set; }
        public double Gamma { get; set; }
        public double Brightness { get; set; }
        public double Contrast { get; set; }
        public int CurveMode { get; set; } // 0 = Linear, 1 = S-Curve
        private AdvancedPresetOptions advanced = AdvancedPresetOptions.Default;
        public AdvancedPresetOptions Advanced { get { return advanced; } set { advanced = value ?? AdvancedPresetOptions.Default; } }

        public const double MinGamma = 0.50, MaxGamma = 2.50;

        internal static bool IsFinite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }

        internal static bool ValidParameters(double gamma, double brightness, double contrast, int curveMode)
        {
            return IsFinite(gamma) && gamma >= MinGamma && gamma <= MaxGamma &&
                IsFinite(brightness) && brightness >= 0 && brightness <= 100 &&
                IsFinite(contrast) && contrast >= 0 && contrast <= 100 &&
                (curveMode == 0 || curveMode == 1);
        }

        public ColorPreset(string name, double gamma, double brightness, double contrast, int curveMode = 0)
        {
            this.Name = name ?? "Preset";
            if (!ValidParameters(gamma, brightness, contrast, curveMode))
                throw new ArgumentOutOfRangeException("gamma", "Invalid preset parameters");
            this.Gamma = gamma;
            this.Brightness = brightness;
            this.Contrast = contrast;
            this.CurveMode = curveMode;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public class GameProfile
    {
        public const string DesktopProfileId = "__desktop__";

        public string Id { get; set; }
        public string Name { get; set; }
        public string ExePath { get; set; }
        public bool AutoApply { get; set; }
        public bool IsDesktop { get; set; }
        public string SelectedPresetName { get; set; }
        public List<ColorPreset> Presets { get; set; }

        public GameProfile(string name, string exePath, bool isDesktop = false)
        {
            this.Name = name ?? "Unknown";
            this.ExePath = exePath ?? "";
            this.AutoApply = true;
            this.IsDesktop = isDesktop;
            this.Id = isDesktop ? DesktopProfileId : (name ?? Guid.NewGuid().ToString());
            this.SelectedPresetName = "Day";
            this.Presets = new List<ColorPreset>();
        }

        public ColorPreset GetActivePreset()
        {
            if (Presets == null || Presets.Count == 0)
            {
                return new ColorPreset("Default", 1.0, 50, 50, 0);
            }

            foreach (var p in Presets)
            {
                if (string.Equals(p.Name, SelectedPresetName, StringComparison.OrdinalIgnoreCase))
                    return p;
            }

            return Presets[0];
        }

        public ColorPreset GetNextPreset()
        {
            if (Presets == null || Presets.Count == 0) return null;

            int idx = -1;
            for (int i = 0; i < Presets.Count; i++)
            {
                if (string.Equals(Presets[i].Name, SelectedPresetName, StringComparison.OrdinalIgnoreCase))
                {
                    idx = i;
                    break;
                }
            }

            int nextIdx = (idx + 1) % Presets.Count;
            SelectedPresetName = Presets[nextIdx].Name;
            return Presets[nextIdx];
        }
    }

    public class ProfileManager
    {
        public class DonationWallets
        {
            public string USDT_TRC20 { get; set; }
            public string TON { get; set; }
            public string BTC { get; set; }
            public string ETH { get; set; }
            public string Monobank { get; set; }
            public string Kofi { get; set; }

            public DonationWallets()
            {
                USDT_TRC20 = "";
                TON = "";
                BTC = "";
                ETH = "";
                Monobank = "";
                Kofi = "";
            }
        }

        public class HotkeyConfig
        {
            public string Toggle { get; set; }
            public string NextPreset { get; set; }
            public string GammaDec { get; set; }
            public string GammaInc { get; set; }
            public string ContrastDec { get; set; }
            public string ContrastInc { get; set; }
            public string BrightDec { get; set; }
            public string BrightInc { get; set; }

            public HotkeyConfig()
            {
                Toggle = "Ctrl+F10";
                NextPreset = "Ctrl+Shift+F10";
                GammaDec = "Ctrl+F11";
                GammaInc = "Ctrl+F12";
                ContrastDec = "Ctrl+Shift+F11";
                ContrastInc = "Ctrl+Shift+F12";
                BrightDec = "Ctrl+Alt+Shift+F11";
                BrightInc = "Ctrl+Alt+Shift+F12";
            }
        }

        public class ParsedConfigFile
        {
            public string ConfigVersion { get; set; }
            public string Language { get; set; }
            public string Theme { get; set; }
            public int WindowOpacity { get; set; }
            public int WindowWidth { get; set; }
            public int WindowHeight { get; set; }
            public bool AutoDetectGames { get; set; }
            public bool AutoRestoreDesktopColors { get; set; }
            public bool AllowDesktopBoost { get; set; }
            public int DisplayTargetMode { get; set; }
            public string PinnedDisplayDevice { get; set; }
            public bool RampGuardEnabled { get; set; }
            public bool ShowInGameOSD { get; set; }
            public bool AudioFeedbackEnabled { get; set; }
            public int AudioFeedbackVolume { get; set; }
            public bool StartWithWindows { get; set; }
            public bool MasterEnabled { get; set; }
            public double GammaStep { get; set; }
            public int DefaultCurveMode { get; set; }
            public bool TrayQuickFlyout { get; set; }
            public bool HardwareBrightnessEnabled { get; set; }
            public bool ColorAccurateAutoPause { get; set; }
            public bool NightScheduleEnabled { get; set; }
            public string NightScheduleStart { get; set; }
            public string NightScheduleEnd { get; set; }
            public int NightScheduleKelvin { get; set; }

            public DonationWallets Wallets { get; set; }
            public HotkeyConfig Hotkeys { get; set; }
            public List<GameProfile> Games { get; set; }
            public bool LegacyAchievements, LegacyExtendedMode;
            public int LegacyGammaAdjusted;
            public byte[] SourceBytes;
            public bool HasLegacyMigration { get { return LegacyAchievements || LegacyExtendedMode || LegacyGammaAdjusted > 0; } }

            public ParsedConfigFile()
            {
                ConfigVersion = "2.0"; // Legacy files without a version marker.
                Language = "RU";
                Theme = "Steam Dark";
                WindowOpacity = 100;
                WindowWidth = 580;
                WindowHeight = 740;
                AutoDetectGames = true;
                AutoRestoreDesktopColors = true;
                AllowDesktopBoost = false;
                DisplayTargetMode = 0;
                PinnedDisplayDevice = "";
                RampGuardEnabled = true;
                ShowInGameOSD = false;
                AudioFeedbackEnabled = false;
                AudioFeedbackVolume = 25;
                StartWithWindows = false;
                GammaStep = 0.02;
                DefaultCurveMode = 1;
                TrayQuickFlyout = true;
                HardwareBrightnessEnabled = false;
                ColorAccurateAutoPause = true;
                NightScheduleEnabled = false;
                NightScheduleStart = "21:00";
                NightScheduleEnd = "07:00";
                NightScheduleKelvin = 5000;

                Wallets = new DonationWallets();
                Hotkeys = new HotkeyConfig();
                Games = new List<GameProfile>();
            }
        }

        public string ConfigVersion { get; set; }
        public string Language { get; set; }
        public string Theme { get; set; }
        public int WindowOpacity { get; set; }
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public bool AutoDetectGames { get; set; }
        public bool AutoRestoreDesktopColors { get; set; }
        public bool AllowDesktopBoost { get; set; }
        public int DisplayTargetMode { get; set; } // 0 = Game Screen Only, 1 = All Displays, 2 = Pinned Monitor
        public string PinnedDisplayDevice { get; set; }
        public bool RampGuardEnabled { get; set; }
        public bool ShowInGameOSD { get; set; }
        public bool AudioFeedbackEnabled { get; set; }
        public int AudioFeedbackVolume { get; set; }
        public bool StartWithWindows { get; set; }
        public bool MasterEnabled { get; set; }
        public string ImportMigrationSummary { get; private set; }
        private byte[] migrationSource;
        public bool ConfigWriteBlocked { get; private set; }
        public double GammaStep { get; set; }
        public int DefaultCurveMode { get; set; }
        public bool TrayQuickFlyout { get; set; }
        public bool HardwareBrightnessEnabled { get; set; }
        public bool ColorAccurateAutoPause { get; set; }
        public bool NightScheduleEnabled { get; set; }
        public string NightScheduleStart { get; set; }
        public string NightScheduleEnd { get; set; }
        public int NightScheduleKelvin { get; set; }

        public DonationWallets Wallets { get; set; }
        public HotkeyConfig Hotkeys { get; set; }
        public List<GameProfile> Games { get; set; }

        private string configPath;

        public ProfileManager(string configPath) : this(configPath, true) { }

        private ProfileManager(string configPath, bool load)
        {
            this.configPath = configPath;
            this.ConfigVersion = BuildInfo.ConfigVersion;
            this.Language = Localization.DetectSystemLanguage();
            this.Theme = "tokyo_night";
            this.WindowOpacity = 100;
            this.WindowWidth = 580;
            this.WindowHeight = 740;
            this.AutoDetectGames = true;
            this.AutoRestoreDesktopColors = true;
            this.AllowDesktopBoost = false;
            this.DisplayTargetMode = 0;
            this.PinnedDisplayDevice = "";
            this.RampGuardEnabled = true;
            this.ShowInGameOSD = false; // Safe default (NV-05): OSD is opt-in
            this.AudioFeedbackEnabled = false;
            this.AudioFeedbackVolume = 25;
            this.StartWithWindows = false;
            this.GammaStep = 0.02;
            this.DefaultCurveMode = 1; // S-Curve default
            this.TrayQuickFlyout = true;
            this.HardwareBrightnessEnabled = false; // Opt-in so zero DDC/CI conflict with Twinkle Tray etc.
            this.ColorAccurateAutoPause = true;
            this.NightScheduleEnabled = false;
            this.NightScheduleStart = "21:00";
            this.NightScheduleEnd = "07:00";
            this.NightScheduleKelvin = 5000;
            this.Wallets = new DonationWallets();
            this.Hotkeys = new HotkeyConfig();
            this.Games = new List<GameProfile>();

            if (load) Load();
        }

        internal static bool IsProfileTargetMissing(GameProfile game)
        {
            if (game == null || game.IsDesktop) return false;
            if (string.IsNullOrWhiteSpace(game.ExePath)) return true;
            string[] parts = game.ExePath.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return true;
            bool sawFullPath = false;
            foreach (string raw in parts)
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                if (part.IndexOf('\\') < 0 && part.IndexOf('/') < 0)
                    return false; // bare exe basename matcher
                sawFullPath = true;
                try
                {
                    if (File.Exists(part)) return false;
                }
                catch { }
            }
            return sawFullPath;
        }

        public GameProfile FindGameByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var g in Games)
            {
                if (string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)) return g;
            }
            return null;
        }

        public GameProfile GetDesktopProfile()
        {
            foreach (var g in Games)
            {
                if (g.IsDesktop || g.Id == GameProfile.DesktopProfileId) return g;
            }
            return FindGameByName("[ " + Localization.Tr("DesktopProfileName") + " ]") ??
                   FindGameByName("[ Рабочий стол ]") ??
                   FindGameByName("Desktop") ??
                   FindGameByName("Рабочий стол");
        }

        public bool DeleteProfile(GameProfile profile)
        {
            if (profile == null) return false;
            if (profile.IsDesktop || profile.Id == GameProfile.DesktopProfileId)
            {
                Program.Log("Protected profile: Desktop cannot be deleted.");
                return false;
            }
            return Games.Remove(profile);
        }

        public void Load()
        {
            Games.Clear();
            ConfigWriteBlocked = false;
            string bakPath = configPath + ".bak";

            ParsedConfigFile primaryConfig = null;
            bool primaryLoaded = false;
            bool primaryNeedsReview = false;
            if (File.Exists(configPath))
            {
                primaryLoaded = TryReadForStartup(configPath, out primaryConfig, out primaryNeedsReview);
                if (primaryLoaded && !HasValidProfiles(primaryConfig.Games))
                {
                    primaryLoaded = false;
                }
            }

            ParsedConfigFile bakConfig = null;
            bool bakLoaded = false;
            bool backupNeedsReview = false;
            if (File.Exists(bakPath))
            {
                bakLoaded = TryReadForStartup(bakPath, out bakConfig, out backupNeedsReview);
                if (bakLoaded && !HasValidProfiles(bakConfig.Games))
                {
                    bakLoaded = false;
                }
            }

            // Future-version bytes must never be overwritten by automatic fallback.
            if (IsFutureVersion(primaryConfig) || (!primaryLoaded && IsFutureVersion(bakConfig)))
            {
                CreateDefaultProfiles();
                MasterEnabled = false;
                ConfigWriteBlocked = true;
                Program.Log("Newer configuration schema: automatic saving blocked");
                return;
            }

            // G4 / P1: Recover from .bak ONLY if primary is missing or genuinely corrupt/unparseable!
            // Do NOT consider fewer profiles as corruption (user may have intentionally removed profiles or imported fewer games).
            if (!primaryLoaded && bakLoaded)
            {
                Program.Log("Primary config missing, corrupt, or invalid. Recovering from .bak");
                ApplyParsedConfig(bakConfig);
                MasterEnabled = false; // a corrupt primary is not consent to enable hardware
                EnsureDesktopProfile();
                ConfigWriteBlocked = backupNeedsReview;
                if (!backupNeedsReview && !Save()) ConfigWriteBlocked = true; // no silent save retry
                if (backupNeedsReview) Program.Log("Backup requires explicit import/migration; files kept unchanged");
                return;
            }

            if (primaryLoaded)
            {
                ApplyParsedConfig(primaryConfig);
                EnsureDesktopProfile();
                if (primaryNeedsReview)
                {
                    ConfigWriteBlocked = true;
                    MasterEnabled = false;
                    Program.Log("Configuration requires explicit review/import; original retained");
                }
                return;
            }

            if (!bakLoaded)
            {
                Program.Log("No valid configuration found in primary or backup. Generating defaults.");
                CreateDefaultProfiles();
                if (File.Exists(configPath) || File.Exists(bakPath))
                {
                    MasterEnabled = false;
                    ConfigWriteBlocked = true;
                    Program.Log("Invalid configuration retained; explicit import required");
                }
                else
                {
                    MasterEnabled = true;
                    Save();
                }
                return;
            }

            ApplyParsedConfig(bakConfig);
            EnsureDesktopProfile();
        }

        // Strictly reviewed normal configuration is writable. A legacy/unknown
        // configuration may be displayed but never applied or rewritten automatically.
        private bool TryReadForStartup(string path, out ParsedConfigFile parsed, out bool needsReview)
        {
            needsReview = false;
            if (TryParseFile(path, out parsed, true) && HasValidProfiles(parsed.Games)) return true;
            if (IsFutureVersion(parsed)) return false;
            needsReview = true;
            if (TryParseFile(path, out parsed, true, true) && HasValidProfiles(parsed.Games)) return true;
            if (IsFutureVersion(parsed)) return false;
            return TryParseFile(path, out parsed) && HasValidProfiles(parsed.Games);
        }

        private void ApplyParsedConfig(ParsedConfigFile cfg)
        {
            if (cfg == null) return;
            this.ConfigVersion = cfg.ConfigVersion;
            this.Language = cfg.Language;
            this.Theme = cfg.Theme;
            this.WindowOpacity = cfg.WindowOpacity;
            this.WindowWidth = cfg.WindowWidth;
            this.WindowHeight = cfg.WindowHeight;
            this.AutoDetectGames = cfg.AutoDetectGames;
            this.AutoRestoreDesktopColors = cfg.AutoRestoreDesktopColors;
            this.AllowDesktopBoost = cfg.AllowDesktopBoost;
            this.DisplayTargetMode = cfg.DisplayTargetMode;
            this.PinnedDisplayDevice = cfg.PinnedDisplayDevice ?? "";
            this.RampGuardEnabled = cfg.RampGuardEnabled;
            this.ShowInGameOSD = cfg.ShowInGameOSD;
            this.AudioFeedbackEnabled = cfg.AudioFeedbackEnabled;
            this.AudioFeedbackVolume = cfg.AudioFeedbackVolume;
            this.StartWithWindows = cfg.StartWithWindows;
            this.MasterEnabled = cfg.MasterEnabled;
            this.GammaStep = cfg.GammaStep;
            this.DefaultCurveMode = cfg.DefaultCurveMode;
            this.TrayQuickFlyout = cfg.TrayQuickFlyout;
            this.HardwareBrightnessEnabled = cfg.HardwareBrightnessEnabled;
            this.ColorAccurateAutoPause = cfg.ColorAccurateAutoPause;
            this.NightScheduleEnabled = cfg.NightScheduleEnabled;
            this.NightScheduleStart = cfg.NightScheduleStart;
            this.NightScheduleEnd = cfg.NightScheduleEnd;
            this.NightScheduleKelvin = cfg.NightScheduleKelvin;

            this.Wallets = cfg.Wallets;
            this.Hotkeys = cfg.Hotkeys;
            this.Games = cfg.Games;
        }

        private static bool HasValidProfiles(List<GameProfile> profiles)
        {
            if (profiles == null || profiles.Count == 0) return false;
            // Every profile in a valid config must have a name and at least one color preset
            foreach (var p in profiles)
            {
                if (p == null || string.IsNullOrEmpty(p.Name) || p.Presets == null || p.Presets.Count == 0)
                {
                    return false; // Found a partially written / truncated / corrupt profile!
                }
            }
            return true;
        }

        private void EnsureDesktopProfile()
        {
            GameProfile desktop = GetDesktopProfile();
            if (desktop == null)
            {
                desktop = new GameProfile("[ " + Localization.Tr("DesktopProfileName") + " ]", "*", true);
                desktop.Id = GameProfile.DesktopProfileId;
                desktop.IsDesktop = true;
                desktop.Presets.Add(new ColorPreset("Standard", 1.00, 50, 50, 0));
                desktop.Presets.Add(new ColorPreset("Night", 1.15, 48, 52, 1));
                desktop.Presets.Add(new ColorPreset("Bright", 1.25, 52, 55, 0));
                desktop.SelectedPresetName = "Standard";
                Games.Insert(0, desktop);
            }
            else
            {
                desktop.Id = GameProfile.DesktopProfileId;
                desktop.IsDesktop = true;
            }
        }

        private static bool IsFutureVersion(ParsedConfigFile config)
        {
            Version parsed;
            return config != null && Version.TryParse(config.ConfigVersion, out parsed) && parsed > new Version(BuildInfo.ConfigVersion);
        }

        // Read once into a detached object; the constructor must not load, save
        // or recover the destination until the caller confirms the transaction.
        internal static bool TryCreateImportCandidate(string source, string destination, out ProfileManager candidate, out string error, bool allowKnownLegacyMigration = false)
        {
            candidate = null; error = "Invalid or incompatible configuration";
            var detached = new ProfileManager(destination, false);
            ParsedConfigFile parsed;
            if (!detached.TryParseFile(source, out parsed, true, allowKnownLegacyMigration) || !HasValidProfiles(parsed.Games)) return false;
            detached.ApplyParsedConfig(parsed);
            if (parsed.HasLegacyMigration)
            {
                detached.migrationSource = parsed.SourceBytes;
                var notes = new List<string>();
                if (parsed.LegacyAchievements) notes.Add("Legacy [Achievements] preserved in the original archive, not activated.");
                if (parsed.LegacyExtendedMode) notes.Add("Legacy ExtendedMode preserved in the original archive; view mode not imported.");
                if (parsed.LegacyGammaAdjusted > 0) notes.Add(parsed.LegacyGammaAdjusted + " preset(s): gamma above 2.50 reduced to 2.50.");
                detached.ImportMigrationSummary = string.Join("\n", notes.ToArray());
            }
            detached.MasterEnabled = false;
            detached.EnsureDesktopProfile();
            candidate = detached;
            error = null;
            return true;
        }

        private bool TryParseFile(string path, out ParsedConfigFile parsedConfig, bool strict = false, bool allowKnownLegacyMigration = false)
        {
            parsedConfig = new ParsedConfigFile();
            try
            {
                if (!File.Exists(path)) return false;
                string[] lines;
                using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (input.Length == 0 || input.Length > 2 * 1024 * 1024) return false;
                    using (var buffer = new MemoryStream())
                    {
                        input.CopyTo(buffer);
                        if (buffer.Length == 0 || buffer.Length > 2 * 1024 * 1024) return false;
                        parsedConfig.SourceBytes = buffer.ToArray();
                    }
                    using (var reader = new StreamReader(new MemoryStream(parsedConfig.SourceBytes, false), new UTF8Encoding(false, true), true))
                        lines = reader.ReadToEnd().Split(new[] { '\n' });
                }
                if (lines.Length == 0) return false;

                // Scan the version declaration first. A bad preset appearing before
                // the [Settings] section must not hide a future schema from Load().
                bool settingsSection = false;
                foreach (string line0 in lines)
                {
                    string t = line0.Trim();
                    if (t.StartsWith("[") && t.EndsWith("]"))
                        settingsSection = string.Equals(t.Substring(1, t.Length - 2).Trim(), "Settings", StringComparison.OrdinalIgnoreCase);
                    else if (settingsSection)
                    {
                        int eq = t.IndexOf('=');
                        Version ver;
                        if (eq > 0 && string.Equals(t.Substring(0, eq).Trim(), "ConfigVersion", StringComparison.OrdinalIgnoreCase) &&
                            Version.TryParse(t.Substring(eq + 1).Trim(), out ver) && ver > new Version(BuildInfo.ConfigVersion))
                        { parsedConfig.ConfigVersion = ver.ToString(); return false; }
                    }
                }

                string currentSection = "";
                GameProfile currentProfile = null;
                var tempGames = new List<GameProfile>();
                var sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith(";") || line.StartsWith("#")) continue;

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        currentSection = line.Substring(1, line.Length - 2).Trim();
                        if (strict && !sections.Add(currentSection)) return false;
                        keys.Clear();
                        if (currentSection.StartsWith("Game:", StringComparison.OrdinalIgnoreCase))
                        {
                            string gameName = currentSection.Substring(5).Trim();
                            bool isDesk = (gameName == "[ Рабочий стол ]" || gameName == "Desktop" || gameName == "Рабочий стол" || gameName == "[ Desktop ]");
                            currentProfile = new GameProfile(gameName, isDesk ? "*" : "", isDesk);
                            tempGames.Add(currentProfile);
                        }
                        else
                        {
                            currentProfile = null;
                            bool legacyAchievements = allowKnownLegacyMigration && currentSection.Equals("Achievements", StringComparison.OrdinalIgnoreCase);
                            if (legacyAchievements) parsedConfig.LegacyAchievements = true;
                            if (strict && !legacyAchievements && !currentSection.Equals("Settings", StringComparison.OrdinalIgnoreCase) &&
                                !currentSection.Equals("Donations", StringComparison.OrdinalIgnoreCase) &&
                                !currentSection.Equals("Hotkeys", StringComparison.OrdinalIgnoreCase)) return false;
                        }
                        continue;
                    }

                    int eqIdx = line.IndexOf('=');
                    if (eqIdx <= 0) { if (strict) return false; else continue; }

                    string key = line.Substring(0, eqIdx).Trim();
                    string val = line.Substring(eqIdx + 1).Trim();
                    if (strict && !keys.Add(key)) return false;

                    if (currentSection.Equals("Settings", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key.Equals("ConfigVersion", StringComparison.OrdinalIgnoreCase)) parsedConfig.ConfigVersion = val;
                        else if (key.Equals("Language", StringComparison.OrdinalIgnoreCase)) parsedConfig.Language = val;
                        else if (key.Equals("Theme", StringComparison.OrdinalIgnoreCase)) parsedConfig.Theme = val;
                        else if (key.Equals("WindowOpacity", StringComparison.OrdinalIgnoreCase)) parsedConfig.WindowOpacity = Math.Max(30, Math.Min(100, ParseInt(val, 100, strict)));
                        else if (key.Equals("WindowWidth", StringComparison.OrdinalIgnoreCase)) parsedConfig.WindowWidth = Math.Max(540, Math.Min(4096, ParseInt(val, 580, strict)));
                        else if (key.Equals("WindowHeight", StringComparison.OrdinalIgnoreCase)) parsedConfig.WindowHeight = Math.Max(640, Math.Min(4096, ParseInt(val, 740, strict)));
                        else if (key.Equals("AutoDetectGames", StringComparison.OrdinalIgnoreCase)) parsedConfig.AutoDetectGames = ParseBool(val, true, strict);
                        else if (key.Equals("AutoRestoreDesktopColors", StringComparison.OrdinalIgnoreCase)) parsedConfig.AutoRestoreDesktopColors = ParseBool(val, true, strict);
                        else if (key.Equals("AllowDesktopBoost", StringComparison.OrdinalIgnoreCase)) parsedConfig.AllowDesktopBoost = ParseBool(val, false, strict);
                        else if (key.Equals("DisplayTargetMode", StringComparison.OrdinalIgnoreCase)) parsedConfig.DisplayTargetMode = ParseInt(val, 0, strict);
                        else if (key.Equals("PinnedDisplayDevice", StringComparison.OrdinalIgnoreCase)) parsedConfig.PinnedDisplayDevice = val ?? "";
                        else if (key.Equals("RampGuardEnabled", StringComparison.OrdinalIgnoreCase)) parsedConfig.RampGuardEnabled = ParseBool(val, true, strict);
                        else if (key.Equals("ShowInGameOSD", StringComparison.OrdinalIgnoreCase)) parsedConfig.ShowInGameOSD = ParseBool(val, false, strict);
                        else if (key.Equals("AudioFeedbackEnabled", StringComparison.OrdinalIgnoreCase)) parsedConfig.AudioFeedbackEnabled = ParseBool(val, false, strict);
                        else if (key.Equals("AudioFeedbackVolume", StringComparison.OrdinalIgnoreCase)) parsedConfig.AudioFeedbackVolume = Math.Max(0, Math.Min(100, ParseInt(val, 25, strict)));
                        else if (key.Equals("StartWithWindows", StringComparison.OrdinalIgnoreCase)) parsedConfig.StartWithWindows = ParseBool(val, false, strict);
                        else if (key.Equals("MasterEnabled", StringComparison.OrdinalIgnoreCase)) parsedConfig.MasterEnabled = ParseBool(val, false, true);
                        else if (key.Equals("GammaStep", StringComparison.OrdinalIgnoreCase)) parsedConfig.GammaStep = Math.Max(0.01, Math.Min(0.20, ParseDouble(val, 0.02, true)));
                        else if (key.Equals("DefaultCurveMode", StringComparison.OrdinalIgnoreCase)) parsedConfig.DefaultCurveMode = ParseInt(val, 1, strict);
                        else if (key.Equals("TrayQuickFlyout", StringComparison.OrdinalIgnoreCase)) parsedConfig.TrayQuickFlyout = ParseBool(val, true, strict);
                        else if (key.Equals("HardwareBrightnessEnabled", StringComparison.OrdinalIgnoreCase)) parsedConfig.HardwareBrightnessEnabled = ParseBool(val, false, strict);
                        else if (key.Equals("ColorAccurateAutoPause", StringComparison.OrdinalIgnoreCase)) parsedConfig.ColorAccurateAutoPause = ParseBool(val, true, strict);
                        else if (key.Equals("NightScheduleEnabled", StringComparison.OrdinalIgnoreCase)) parsedConfig.NightScheduleEnabled = ParseBool(val, false, strict);
                        else if (key.Equals("NightScheduleStart", StringComparison.OrdinalIgnoreCase))
                        {
                            int dummyMin;
                            if (!NightSchedule.TryParseTimeOfDay(val, out dummyMin)) { if (strict) return false; }
                            else parsedConfig.NightScheduleStart = val;
                        }
                        else if (key.Equals("NightScheduleEnd", StringComparison.OrdinalIgnoreCase))
                        {
                            int dummyMin;
                            if (!NightSchedule.TryParseTimeOfDay(val, out dummyMin)) { if (strict) return false; }
                            else parsedConfig.NightScheduleEnd = val;
                        }
                        else if (key.Equals("NightScheduleKelvin", StringComparison.OrdinalIgnoreCase)) parsedConfig.NightScheduleKelvin = Math.Max(4500, Math.Min(6500, ParseInt(val, 5000, strict)));
                        else if (allowKnownLegacyMigration && key.Equals("ExtendedMode", StringComparison.OrdinalIgnoreCase))
                        { ParseBool(val, false, true); parsedConfig.LegacyExtendedMode = true; }
                        else if (strict) return false;
                    }
                    else if (currentSection.Equals("Donations", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key.Equals("USDT_TRC20", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.USDT_TRC20 = val;
                        else if (key.Equals("TON", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.TON = val;
                        else if (key.Equals("BTC", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.BTC = val;
                        else if (key.Equals("ETH", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.ETH = val;
                        else if (key.Equals("Monobank", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.Monobank = val;
                        else if (key.Equals("Kofi", StringComparison.OrdinalIgnoreCase)) parsedConfig.Wallets.Kofi = val;
                        else if (strict) return false;
                    }
                    else if (currentSection.Equals("Hotkeys", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key.Equals("Toggle", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.Toggle = val;
                        else if (key.Equals("NextPreset", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.NextPreset = val;
                        else if (key.Equals("GammaDec", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.GammaDec = val;
                        else if (key.Equals("GammaInc", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.GammaInc = val;
                        else if (key.Equals("ContrastDec", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.ContrastDec = val;
                        else if (key.Equals("ContrastInc", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.ContrastInc = val;
                        else if (key.Equals("BrightDec", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.BrightDec = val;
                        else if (key.Equals("BrightInc", StringComparison.OrdinalIgnoreCase)) parsedConfig.Hotkeys.BrightInc = val;
                        else if (strict) return false;
                    }
                    else if (allowKnownLegacyMigration && currentSection.Equals("Achievements", StringComparison.OrdinalIgnoreCase))
                    { /* Obsolete data: preserved verbatim in migrationSource, not interpreted. */ }
                    else if (currentProfile != null)
                    {
                        if (key.Equals("Id", StringComparison.OrdinalIgnoreCase))
                        {
                            currentProfile.Id = val;
                            if (val == GameProfile.DesktopProfileId) currentProfile.IsDesktop = true;
                        }
                        else if (key.Equals("IsDesktop", StringComparison.OrdinalIgnoreCase))
                        {
                            currentProfile.IsDesktop = ParseBool(val, false, strict);
                            if (currentProfile.IsDesktop) currentProfile.Id = GameProfile.DesktopProfileId;
                        }
                        else if (key.Equals("Exe", StringComparison.OrdinalIgnoreCase))
                        {
                            currentProfile.ExePath = val;
                        }
                        else if (key.Equals("Auto", StringComparison.OrdinalIgnoreCase))
                        {
                            currentProfile.AutoApply = ParseBool(val, true, strict);
                        }
                        else if (key.Equals("SelectedPreset", StringComparison.OrdinalIgnoreCase))
                        {
                            currentProfile.SelectedPresetName = val;
                        }
                        else if (key.StartsWith("Preset:", StringComparison.OrdinalIgnoreCase))
                        {
                            string pName = key.Substring(7).Trim();
                            string[] parts = val.Split(',');
                            if (parts.Length < 4 || string.IsNullOrWhiteSpace(pName)) return false;
                            double g = ParseDouble(parts[0], 1.0, true);
                            double b = ParseDouble(parts[1], 50.0, true);
                            double c = ParseDouble(parts[2], 50.0, true);
                            int m = ParseInt(parts[3], 0, true);
                            if (allowKnownLegacyMigration && ColorPreset.IsFinite(g))
                            {
                                if (g >= 30.0 && g <= 300.0)
                                {
                                    g = Math.Round(g / 100.0, 2);
                                    if (g < ColorPreset.MinGamma) g = ColorPreset.MinGamma;
                                    if (g > ColorPreset.MaxGamma) g = ColorPreset.MaxGamma;
                                    parsedConfig.LegacyGammaAdjusted++;
                                }
                                else if (g > ColorPreset.MaxGamma && g <= 3.0)
                                {
                                    g = ColorPreset.MaxGamma;
                                    parsedConfig.LegacyGammaAdjusted++;
                                }
                            }
                            if (!ColorPreset.ValidParameters(g, b, c, m)) return false;
                            if (strict && !AdvancedPresetOptions.ValidFields(parts, 4)) return false;
                            currentProfile.Presets.Add(new ColorPreset(pName, g, b, c, m) { Advanced = AdvancedPresetOptions.FromFields(parts, 4) });
                        }
                        else if (strict) return false;
                    }
                    else if (strict) return false;
                }

                parsedConfig.Games = tempGames;
                Version schema;
                if (!Version.TryParse(parsedConfig.ConfigVersion, out schema) || schema > new Version(BuildInfo.ConfigVersion)) return false;
                if (parsedConfig.DisplayTargetMode < 0 || parsedConfig.DisplayTargetMode > 2 ||
                    parsedConfig.DefaultCurveMode < 0 || parsedConfig.DefaultCurveMode > 1) return false;
                if (parsedConfig.DisplayTargetMode == 2 && string.IsNullOrWhiteSpace(parsedConfig.PinnedDisplayDevice))
                {
                    parsedConfig.DisplayTargetMode = 0;
                    parsedConfig.PinnedDisplayDevice = "";
                }
                if (strict)
                {
                    var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    int desktops = 0;
                    foreach (var game in tempGames)
                    {
                        if (string.IsNullOrWhiteSpace(game.Id) || !ids.Add(game.Id)) return false;
                        if (game.IsDesktop || game.Id == GameProfile.DesktopProfileId) desktops++;
                        if (desktops > 1) return false;
                        var presetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var preset in game.Presets)
                            if (!presetNames.Add(preset.Name)) return false;
                    }
                }
                return tempGames.Count > 0;
            }
            catch (Exception ex)
            {
                Program.Log("ProfileManager.TryParseFile error: " + ex.Message);
                return false;
            }
        }

        private bool TryLoadFromFile(string path)
        {
            ParsedConfigFile cfg;
            if (TryParseFile(path, out cfg) && HasValidProfiles(cfg.Games))
            {
                ApplyParsedConfig(cfg);
                return true;
            }
            return false;
        }

        // Preserve the first valid pre-2.2.0 source separately from the rolling .bak.
        // Loading an ordinary valid legacy INI is still read-only until Save is requested.
        private void PreserveLegacyConfig()
        {
            string backup = configPath + ".pre-v220";
            if (File.Exists(backup)) return;
            ParsedConfigFile old;
            string source = configPath;
            if (!TryParseFile(source, out old) || !HasValidProfiles(old.Games))
            {
                source = configPath + ".bak";
                if (!TryParseFile(source, out old) || !HasValidProfiles(old.Games)) return;
            }
            Version parsed;
            if (!Version.TryParse(old.ConfigVersion, out parsed) || parsed >= new Version(BuildInfo.ConfigVersion)) return;
            string tmp = backup + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { input.CopyTo(output); output.Flush(true); }
                File.Move(tmp, backup); // never overwrite original migration backup
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        public bool Save() { return SaveCore(false); }
        internal bool SaveImported() { return SaveCore(true); }

        private bool SaveCore(bool importing)
        {
            if (ConfigWriteBlocked) return false;
            string tmpPath = configPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (!ColorPreset.IsFinite(GammaStep) || GammaStep < 0.01 || GammaStep > 0.20 || !HasValidProfiles(Games)) return false;
                foreach (var game in Games)
                {
                    if (!SafeField(game.Name, false) || !SafeField(game.Id, false) || !SafeField(game.ExePath, false) ||
                        !SafeField(game.SelectedPresetName, false)) return false;
                    foreach (var preset in game.Presets)
                        if (preset == null || !SafeField(preset.Name, true) ||
                            !ColorPreset.ValidParameters(preset.Gamma, preset.Brightness, preset.Contrast, preset.CurveMode)) return false;
                }
                PreserveLegacyConfig();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; =========================================================");
                sb.AppendLine("; VisioNAT v" + BuildInfo.Version + " Configuration");
                sb.AppendLine("; Universal Hardware Gamma & Color Enhancer for PC Games");
                sb.AppendLine("; Direct Win32 Hardware GDI (SetDeviceGammaRamp)");
                sb.AppendLine("; =========================================================");
                sb.AppendLine();

                sb.AppendLine("[Settings]");
                sb.AppendLine("ConfigVersion=" + BuildInfo.ConfigVersion);
                sb.AppendLine("Language=" + (Language ?? "EN"));
                sb.AppendLine("Theme=" + (Theme ?? "steam"));
                sb.AppendLine("WindowOpacity=" + WindowOpacity);
                sb.AppendLine("WindowWidth=" + WindowWidth);
                sb.AppendLine("WindowHeight=" + WindowHeight);
                sb.AppendLine("AutoDetectGames=" + AutoDetectGames);
                sb.AppendLine("AutoRestoreDesktopColors=" + AutoRestoreDesktopColors);
                sb.AppendLine("AllowDesktopBoost=" + AllowDesktopBoost);
                sb.AppendLine("DisplayTargetMode=" + DisplayTargetMode);
                sb.AppendLine("PinnedDisplayDevice=" + (PinnedDisplayDevice ?? ""));
                sb.AppendLine("RampGuardEnabled=" + RampGuardEnabled);
                sb.AppendLine("ShowInGameOSD=" + ShowInGameOSD);
                sb.AppendLine("AudioFeedbackEnabled=" + AudioFeedbackEnabled);
                sb.AppendLine("AudioFeedbackVolume=" + AudioFeedbackVolume);
                sb.AppendLine("StartWithWindows=" + StartWithWindows);
                sb.AppendLine("MasterEnabled=" + MasterEnabled);
                sb.AppendLine("GammaStep=" + GammaStep.ToString("0.00", CultureInfo.InvariantCulture));
                sb.AppendLine("DefaultCurveMode=" + DefaultCurveMode);
                sb.AppendLine("TrayQuickFlyout=" + TrayQuickFlyout);
                sb.AppendLine("HardwareBrightnessEnabled=" + HardwareBrightnessEnabled);
                sb.AppendLine("ColorAccurateAutoPause=" + ColorAccurateAutoPause);
                sb.AppendLine("NightScheduleEnabled=" + NightScheduleEnabled);
                sb.AppendLine("NightScheduleStart=" + (NightScheduleStart ?? "21:00"));
                sb.AppendLine("NightScheduleEnd=" + (NightScheduleEnd ?? "07:00"));
                sb.AppendLine("NightScheduleKelvin=" + Math.Max(4500, Math.Min(6500, NightScheduleKelvin)));
                sb.AppendLine();

                sb.AppendLine("[Donations]");
                sb.AppendLine("; Specify your wallet addresses to receive support from users");
                sb.AppendLine("USDT_TRC20=" + (Wallets != null ? Wallets.USDT_TRC20 : ""));
                sb.AppendLine("TON=" + (Wallets != null ? Wallets.TON : ""));
                sb.AppendLine("BTC=" + (Wallets != null ? Wallets.BTC : ""));
                sb.AppendLine("ETH=" + (Wallets != null ? Wallets.ETH : ""));
                sb.AppendLine("Monobank=" + (Wallets != null ? Wallets.Monobank : ""));
                sb.AppendLine("Kofi=" + (Wallets != null ? Wallets.Kofi : ""));
                sb.AppendLine();

                sb.AppendLine("[Hotkeys]");
                sb.AppendLine("; Customizable hotkeys (modifiers: Ctrl, Alt, Shift, Win + Key like F1..F12, NumPad0..9, Up, Down, etc.)");
                if (Hotkeys != null)
                {
                    sb.AppendLine("Toggle=" + Hotkeys.Toggle);
                    sb.AppendLine("NextPreset=" + Hotkeys.NextPreset);
                    sb.AppendLine("GammaDec=" + Hotkeys.GammaDec);
                    sb.AppendLine("GammaInc=" + Hotkeys.GammaInc);
                    sb.AppendLine("ContrastDec=" + Hotkeys.ContrastDec);
                    sb.AppendLine("ContrastInc=" + Hotkeys.ContrastInc);
                    sb.AppendLine("BrightDec=" + Hotkeys.BrightDec);
                    sb.AppendLine("BrightInc=" + Hotkeys.BrightInc);
                }
                sb.AppendLine();

                foreach (var game in Games)
                {
                    sb.AppendLine(string.Format("[Game:{0}]", game.Name));
                    sb.AppendLine("Id=" + game.Id);
                    sb.AppendLine("IsDesktop=" + game.IsDesktop);
                    sb.AppendLine("Exe=" + game.ExePath);
                    sb.AppendLine("Auto=" + game.AutoApply);
                    sb.AppendLine("SelectedPreset=" + game.SelectedPresetName);

                    foreach (var preset in game.Presets)
                    {
                        sb.AppendLine(string.Format("Preset:{0}={1},{2},{3},{4}{5}",
                            preset.Name,
                            preset.Gamma.ToString("0.00", CultureInfo.InvariantCulture),
                            preset.Brightness.ToString("0", CultureInfo.InvariantCulture),
                            preset.Contrast.ToString("0", CultureInfo.InvariantCulture),
                            preset.CurveMode, preset.Advanced.Suffix(",")));
                    }
                    sb.AppendLine();
                }

                // True atomic save: flush to .tmp, then Win32 File.Replace with .bak creation
                string bakPath = configPath + ".bak";
                byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());

                using (FileStream fs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true); // Flush OS filesystem buffers
                }

                ParsedConfigFile serialized;
                if (!TryParseFile(tmpPath, out serialized, true) || !HasValidProfiles(serialized.Games))
                    return false; // Never publish a file we cannot read back strictly.

                if (importing && migrationSource != null)
                {
                    string sourceBackup = configPath + ".migration-source." + Guid.NewGuid().ToString("N");
                    using (var sourceCopy = new FileStream(sourceBackup, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        sourceCopy.Write(migrationSource, 0, migrationSource.Length);
                        sourceCopy.Flush(true);
                    }
                }

                if (File.Exists(configPath))
                {
                    ParsedConfigFile previous;
                    bool previousValid = TryParseFile(configPath, out previous, true) && HasValidProfiles(previous.Games);
                    // Never replace the last-good backup with corrupt or unknown-schema bytes.
                    // Preserve the invalid primary separately for deliberate manual recovery.
                    string backup = importing ? configPath + ".pre-import." + Guid.NewGuid().ToString("N") :
                        previousValid ? bakPath : configPath + ".invalid." + Guid.NewGuid().ToString("N");
                    File.Replace(tmpPath, configPath, backup);
                }
                else
                {
                    File.Move(tmpPath, configPath);
                }
                ConfigVersion = BuildInfo.ConfigVersion;
                if (importing) migrationSource = null;
                return true;
            }
            catch (Exception ex)
            {
                Program.Log("ProfileManager.Save failed: " + ex.Message);
                return false;
            }
            finally { try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { } }
        }

        public void CreateDefaultProfiles()
        {
            Games.Clear();

            // Default Desktop / Workspace Profile
            GameProfile desktop = new GameProfile("[ " + Localization.Tr("DesktopProfileName") + " ]", "*", true);
            desktop.Id = GameProfile.DesktopProfileId;
            desktop.IsDesktop = true;
            desktop.Presets.Add(new ColorPreset("Standard", 1.00, 50, 50, 0));
            desktop.Presets.Add(new ColorPreset("Night", 1.15, 48, 52, 1));
            desktop.Presets.Add(new ColorPreset("Bright", 1.25, 52, 55, 0));
            desktop.SelectedPresetName = "Standard";
            Games.Add(desktop);

            var detected = GameScanner.ScanAll();
            foreach (var g in detected)
            {
                Games.Add(g);
            }
        }

        private static bool ParseBool(string val, bool def, bool strict = false)
        {
            bool res;
            if (bool.TryParse(val, out res)) return res;
            if (strict) throw new FormatException("Invalid boolean");
            return def;
        }

        private static bool SafeField(string value, bool presetName)
        {
            return value != null && value.IndexOfAny(new[] { '\r', '\n', '\0' }) < 0 &&
                (!presetName || (value.Length > 0 && value.IndexOf('=') < 0));
        }

        private static double ParseDouble(string val, double def, bool strict = false)
        {
            double res;
            if ((double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out res) ||
                (!strict && double.TryParse(val, NumberStyles.Float, CultureInfo.CurrentCulture, out res))) && ColorPreset.IsFinite(res)) return res;
            if (strict) throw new FormatException("Invalid finite number");
            return def;
        }

        private static int ParseInt(string val, int def, bool strict = false)
        {
            int res;
            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out res)) return res;
            if (strict) throw new FormatException("Invalid integer");
            return def;
        }
    }
}
