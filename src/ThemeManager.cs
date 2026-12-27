using System;
using System.Collections.Generic;
using System.Drawing;

namespace VisioNAT
{
    public class ThemeDefinition
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public bool IsDark { get; set; }
        public bool IsGlass { get; set; }

        // Backgrounds
        public Color WindowBack { get; set; }
        public Color HeaderBack { get; set; }
        public Color SubHeaderBack { get; set; }
        public Color CardBack { get; set; }
        public Color CardBorder { get; set; }
        public Color StatusBack { get; set; }

        // Accents
        public Color Accent { get; set; }
        public Color AccentGlow { get; set; }
        public Color AccentSecondary { get; set; }

        // Typography
        public Color TextPrimary { get; set; }
        public Color TextSecondary { get; set; }
        public Color TextMuted { get; set; }

        // Input controls & Combos
        public Color ControlBack { get; set; }
        public Color ControlBorder { get; set; }
        public Color ControlText { get; set; }

        // Sliders
        public Color TrackBack { get; set; }
        public Color TrackFill { get; set; }
        public Color ThumbColor { get; set; }
        public Color ThumbHover { get; set; }
        public Color ThumbBorder { get; set; }

        // Buttons
        public Color ButtonNormal { get; set; }
        public Color ButtonHover { get; set; }
        public Color ButtonPressed { get; set; }
        public Color ButtonBorder { get; set; }
        public Color ButtonText { get; set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public static class ThemeManager
    {
        public static List<ThemeDefinition> Themes { get; private set; }
        public static ThemeDefinition CurrentTheme { get; set; }

        static ThemeManager()
        {
            Themes = new List<ThemeDefinition>();

            // 1. TOKYO NIGHT (NAT Brand Primary - Deep Obsidian Glass & Cyber Cyan)
            Themes.Add(new ThemeDefinition
            {
                Id = "tokyo_night",
                DisplayName = "Tokyo Night (NAT Brand)",
                IsDark = true,
                WindowBack = Color.FromArgb(16, 17, 26),        // #10111a
                HeaderBack = Color.FromArgb(12, 13, 20),        // #0c0d14
                SubHeaderBack = Color.FromArgb(18, 19, 30),     // #12131e
                CardBack = Color.FromArgb(23, 24, 38),          // #171826
                CardBorder = Color.FromArgb(38, 40, 59),        // #26283b
                StatusBack = Color.FromArgb(12, 13, 20),
                Accent = Color.FromArgb(0, 242, 254),           // #00f2fe electric cyan
                AccentGlow = Color.FromArgb(70, 0, 242, 254),
                AccentSecondary = Color.FromArgb(187, 154, 247), // #bb9af7 neon violet
                TextPrimary = Color.FromArgb(192, 202, 245),     // #c0caf5
                TextSecondary = Color.FromArgb(169, 177, 214),   // #a9b1d6
                TextMuted = Color.FromArgb(86, 95, 137),         // #565f89
                ControlBack = Color.FromArgb(31, 33, 51),        // #1f2133
                ControlBorder = Color.FromArgb(47, 51, 77),      // #2f334d
                ControlText = Color.FromArgb(192, 202, 245),
                TrackBack = Color.FromArgb(31, 33, 51),
                TrackFill = Color.FromArgb(0, 242, 254),
                ThumbColor = Color.FromArgb(192, 202, 245),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(0, 242, 254),
                ButtonNormal = Color.FromArgb(36, 38, 60),       // #24263c
                ButtonHover = Color.FromArgb(45, 48, 77),        // #2d304d
                ButtonPressed = Color.FromArgb(26, 28, 44),
                ButtonBorder = Color.FromArgb(40, 42, 62),       // #282a3e
                ButtonText = Color.FromArgb(192, 202, 245)
            });

            // 2. STEAM DARK (Modern deep slate with neon cyan accent)
            Themes.Add(new ThemeDefinition
            {
                Id = "steam",
                DisplayName = "Steam Dark",
                IsDark = true,
                WindowBack = Color.FromArgb(16, 22, 32),
                HeaderBack = Color.FromArgb(11, 15, 23),
                SubHeaderBack = Color.FromArgb(14, 19, 28),
                CardBack = Color.FromArgb(22, 29, 42),
                CardBorder = Color.FromArgb(38, 50, 70),
                StatusBack = Color.FromArgb(10, 14, 20),
                Accent = Color.FromArgb(0, 180, 216),
                AccentGlow = Color.FromArgb(70, 0, 180, 216),
                AccentSecondary = Color.FromArgb(74, 222, 128),
                TextPrimary = Color.FromArgb(240, 246, 252),
                TextSecondary = Color.FromArgb(150, 175, 200),
                TextMuted = Color.FromArgb(100, 125, 150),
                ControlBack = Color.FromArgb(26, 35, 50),
                ControlBorder = Color.FromArgb(50, 68, 95),
                ControlText = Color.FromArgb(240, 246, 252),
                TrackBack = Color.FromArgb(32, 42, 58),
                TrackFill = Color.FromArgb(0, 180, 216),
                ThumbColor = Color.FromArgb(225, 238, 250),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(80, 15, 25, 35),
                ButtonNormal = Color.FromArgb(30, 42, 60),
                ButtonHover = Color.FromArgb(42, 58, 82),
                ButtonPressed = Color.FromArgb(22, 30, 44),
                ButtonBorder = Color.FromArgb(56, 76, 106),
                ButtonText = Color.White
            });

            // 2. OLED PURE BLACK (High contrast pitch-black with vivid neon green)
            Themes.Add(new ThemeDefinition
            {
                Id = "oled",
                DisplayName = "OLED Pure Black",
                IsDark = true,
                WindowBack = Color.FromArgb(0, 0, 0),
                HeaderBack = Color.FromArgb(8, 8, 8),
                SubHeaderBack = Color.FromArgb(12, 12, 12),
                CardBack = Color.FromArgb(16, 16, 16),
                CardBorder = Color.FromArgb(36, 36, 36),
                StatusBack = Color.FromArgb(6, 6, 6),
                Accent = Color.FromArgb(0, 255, 136),
                AccentGlow = Color.FromArgb(70, 0, 255, 136),
                AccentSecondary = Color.FromArgb(0, 229, 255),
                TextPrimary = Color.FromArgb(252, 252, 252),
                TextSecondary = Color.FromArgb(170, 170, 170),
                TextMuted = Color.FromArgb(105, 105, 105),
                ControlBack = Color.FromArgb(24, 24, 24),
                ControlBorder = Color.FromArgb(52, 52, 52),
                ControlText = Color.FromArgb(250, 250, 250),
                TrackBack = Color.FromArgb(30, 30, 30),
                TrackFill = Color.FromArgb(0, 255, 136),
                ThumbColor = Color.FromArgb(240, 240, 240),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(100, 0, 0, 0),
                ButtonNormal = Color.FromArgb(26, 26, 26),
                ButtonHover = Color.FromArgb(40, 40, 40),
                ButtonPressed = Color.FromArgb(16, 16, 16),
                ButtonBorder = Color.FromArgb(60, 60, 60),
                ButtonText = Color.White
            });

            // 3. NORD FROST (Arctic Slate with muted frost-cyan)
            Themes.Add(new ThemeDefinition
            {
                Id = "nord",
                DisplayName = "Nord Frost",
                IsDark = true,
                WindowBack = Color.FromArgb(46, 52, 64),
                HeaderBack = Color.FromArgb(36, 41, 51),
                SubHeaderBack = Color.FromArgb(41, 47, 58),
                CardBack = Color.FromArgb(59, 66, 82),
                CardBorder = Color.FromArgb(76, 86, 106),
                StatusBack = Color.FromArgb(32, 36, 45),
                Accent = Color.FromArgb(136, 192, 208),
                AccentGlow = Color.FromArgb(70, 136, 192, 208),
                AccentSecondary = Color.FromArgb(163, 190, 140),
                TextPrimary = Color.FromArgb(236, 239, 244),
                TextSecondary = Color.FromArgb(216, 222, 233),
                TextMuted = Color.FromArgb(129, 161, 193),
                ControlBack = Color.FromArgb(67, 76, 94),
                ControlBorder = Color.FromArgb(94, 106, 130),
                ControlText = Color.FromArgb(236, 239, 244),
                TrackBack = Color.FromArgb(67, 76, 94),
                TrackFill = Color.FromArgb(136, 192, 208),
                ThumbColor = Color.FromArgb(236, 239, 244),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(80, 40, 46, 58),
                ButtonNormal = Color.FromArgb(67, 76, 94),
                ButtonHover = Color.FromArgb(81, 92, 114),
                ButtonPressed = Color.FromArgb(54, 62, 77),
                ButtonBorder = Color.FromArgb(96, 108, 134),
                ButtonText = Color.FromArgb(236, 239, 244)
            });

            // 4. CYBERPUNK VIOLET (Midnight Synthwave with electric violet and hot pink)
            Themes.Add(new ThemeDefinition
            {
                Id = "cyberpunk",
                DisplayName = "Cyberpunk Violet",
                IsDark = true,
                WindowBack = Color.FromArgb(20, 14, 30),
                HeaderBack = Color.FromArgb(13, 9, 20),
                SubHeaderBack = Color.FromArgb(17, 12, 26),
                CardBack = Color.FromArgb(30, 21, 45),
                CardBorder = Color.FromArgb(62, 42, 90),
                StatusBack = Color.FromArgb(10, 7, 16),
                Accent = Color.FromArgb(190, 40, 255),
                AccentGlow = Color.FromArgb(80, 190, 40, 255),
                AccentSecondary = Color.FromArgb(255, 0, 128),
                TextPrimary = Color.FromArgb(248, 242, 255),
                TextSecondary = Color.FromArgb(185, 170, 210),
                TextMuted = Color.FromArgb(135, 118, 160),
                ControlBack = Color.FromArgb(40, 28, 60),
                ControlBorder = Color.FromArgb(82, 56, 120),
                ControlText = Color.FromArgb(248, 242, 255),
                TrackBack = Color.FromArgb(45, 31, 66),
                TrackFill = Color.FromArgb(190, 40, 255),
                ThumbColor = Color.FromArgb(245, 225, 255),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(100, 20, 10, 35),
                ButtonNormal = Color.FromArgb(42, 29, 62),
                ButtonHover = Color.FromArgb(60, 42, 90),
                ButtonPressed = Color.FromArgb(30, 20, 46),
                ButtonBorder = Color.FromArgb(95, 65, 138),
                ButtonText = Color.FromArgb(250, 245, 255)
            });

            // 5. CLEAN LIGHT (Modern minimalist airy light theme)
            Themes.Add(new ThemeDefinition
            {
                Id = "light",
                DisplayName = "Clean Light",
                IsDark = false,
                WindowBack = Color.FromArgb(243, 245, 249),
                HeaderBack = Color.FromArgb(255, 255, 255),
                SubHeaderBack = Color.FromArgb(248, 250, 252),
                CardBack = Color.FromArgb(255, 255, 255),
                CardBorder = Color.FromArgb(220, 226, 235),
                StatusBack = Color.FromArgb(236, 240, 246),
                Accent = Color.FromArgb(37, 99, 235),
                AccentGlow = Color.FromArgb(60, 37, 99, 235),
                AccentSecondary = Color.FromArgb(16, 185, 129),
                TextPrimary = Color.FromArgb(15, 23, 42),
                TextSecondary = Color.FromArgb(71, 85, 105),
                TextMuted = Color.FromArgb(148, 163, 184),
                ControlBack = Color.FromArgb(248, 250, 252),
                ControlBorder = Color.FromArgb(203, 213, 225),
                ControlText = Color.FromArgb(15, 23, 42),
                TrackBack = Color.FromArgb(226, 232, 240),
                TrackFill = Color.FromArgb(37, 99, 235),
                ThumbColor = Color.FromArgb(37, 99, 235),
                ThumbHover = Color.FromArgb(29, 78, 216),
                ThumbBorder = Color.FromArgb(60, 0, 0, 0),
                ButtonNormal = Color.FromArgb(241, 245, 249),
                ButtonHover = Color.FromArgb(226, 232, 240),
                ButtonPressed = Color.FromArgb(203, 213, 225),
                ButtonBorder = Color.FromArgb(203, 213, 225),
                ButtonText = Color.FromArgb(15, 23, 42)
            });

            // 6. LIQUID GLASS (Win11 DWM Mica / Acrylic backdrop with ice-cyan accent)
            Themes.Add(new ThemeDefinition
            {
                Id = "liquid_glass",
                DisplayName = "Liquid Glass (Win11)",
                IsDark = true,
                IsGlass = true,
                WindowBack = Color.FromArgb(12, 18, 30),
                HeaderBack = Color.FromArgb(10, 15, 26),
                SubHeaderBack = Color.FromArgb(15, 22, 36),
                CardBack = Color.FromArgb(19, 28, 46),
                CardBorder = Color.FromArgb(44, 68, 102),
                StatusBack = Color.FromArgb(9, 14, 24),
                Accent = Color.FromArgb(56, 189, 248),
                AccentGlow = Color.FromArgb(75, 56, 189, 248),
                AccentSecondary = Color.FromArgb(129, 140, 248),
                TextPrimary = Color.FromArgb(240, 249, 255),
                TextSecondary = Color.FromArgb(176, 200, 228),
                TextMuted = Color.FromArgb(120, 148, 184),
                ControlBack = Color.FromArgb(22, 34, 56),
                ControlBorder = Color.FromArgb(52, 78, 116),
                ControlText = Color.FromArgb(240, 249, 255),
                TrackBack = Color.FromArgb(26, 40, 64),
                TrackFill = Color.FromArgb(56, 189, 248),
                ThumbColor = Color.FromArgb(224, 242, 254),
                ThumbHover = Color.FromArgb(255, 255, 255),
                ThumbBorder = Color.FromArgb(56, 189, 248),
                ButtonNormal = Color.FromArgb(26, 40, 64),
                ButtonHover = Color.FromArgb(36, 56, 88),
                ButtonPressed = Color.FromArgb(18, 28, 46),
                ButtonBorder = Color.FromArgb(56, 86, 128),
                ButtonText = Color.FromArgb(240, 249, 255)
            });

            foreach (ThemeDefinition theme in Themes) UiContrast.Improve(theme);
            CurrentTheme = Themes[0]; // Tokyo Night (NAT Brand) by default
        }

        public static ThemeDefinition GetTheme(string id)
        {
            if (string.IsNullOrEmpty(id)) return Themes[0];
            foreach (var t in Themes)
            {
                if (string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return Themes[0];
        }

        public static void SetCurrentTheme(string id)
        {
            CurrentTheme = GetTheme(id);
        }
    }
}
