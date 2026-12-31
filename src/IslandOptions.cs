using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace VantaGlass
{
    // Shared looks may contain visual settings and named commands only. Local
    // launch paths and app exceptions belong to the current Windows profile.
    public sealed partial class Options
    {
        public IslandSettings IslandStyle = new IslandSettings();
        public string[] WheelPaths = new string[9];
        public string[] IslandExceptions = new string[0];

        internal void ValidateIsland()
        {
            if (IslandStyle == null) IslandStyle = new IslandSettings();
            IslandStyle.Validate();
            if (WheelPaths == null || WheelPaths.Length != 9) WheelPaths = new string[9];
            for (int i = 0; i < WheelPaths.Length; i++)
                if (!IslandSettings.ValidTarget(WheelPaths[i])) WheelPaths[i] = null;
            IslandExceptions = (IslandExceptions ?? new string[0])
                .Where(s => !String.IsNullOrWhiteSpace(s) && s.Length < 256 && s.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(64).ToArray();
        }
    }

    public sealed class IslandSettings
    {
        internal static readonly string[] Shapes = { "Pill", "Notch", "Compact", "Wide", "Panel" };
        internal static readonly string[] Motifs = { "Wave", "Cat", "Orbit", "Pulse", "Moon", "None" };
        internal static readonly string[] Glows = { "Off", "Steady", "Pulse", "Aurora" };
        internal static readonly string[] Anchors = { "Top left", "Top center", "Top right", "Bottom left", "Bottom center", "Bottom right" };
        internal static readonly string[] WheelDefault = { "apps", "day", "focus", "pause", "standby", "night", "videos", "files", "studio" };
        internal static readonly string[] QuickDefault = { "apps", "focus", "wheel", "studio" };
        internal static readonly string[] Commands = WheelDefault.Concat(new[] { "display", "sound", "bluetooth", "network", "power", "island", "wheel", "dashboard" }).ToArray();
        internal static readonly string[] Captions = { "Apps", "Day", "Focus", "Pause", "Standby", "Night", "Videos", "Files",
            "Studio", "Display", "Sound", "Bluetooth", "Network", "Power", "Island", "Wheel", "Dashboard" };

        public string Shape = "Pill", Anchor = "Top center", Accent = "Scene", Glow = "Steady", Motif = "Wave";
        public int Scale = 100, X, Y, Opacity = 88, Period = 6, HoverDelay = 200, CloseDelay = 450;
        public bool Hover = true, HideFullscreen = true, PowerSaver = true, HideInApps = true;
        public bool Clock = true, Battery = true, Media, Date, CompactActions, Shelf = true;
        public bool ShowArtwork = true, ShowTimeline = true, QuickBanks = true, Motion = true;
        public bool Dwell;
        public int DwellDelay = 850, WheelRadius = 184;
        public string[] Wheel = (string[])WheelDefault.Clone();
        public string[] Shortcuts = (string[])QuickDefault.Clone();

        internal IslandSettings Copy()
        {
            var copy = (IslandSettings)MemberwiseClone();
            copy.Validate();
            return copy;
        }

        internal static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(value, max)); }

        internal static bool ValidTarget(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length < 3 || !Char.IsLetter(path[0]) || path[1] != ':' || path[2] != '\\' ||
                path.IndexOf(':', 2) >= 0 || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return false;
            try { return String.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        static string[] Sanitize(string[] input, string[] defaults, string prohibited)
        {
            var result = (string[])defaults.Clone();
            if (input != null && input.Length == result.Length)
                for (int i = 0; i < input.Length; i++)
                    if (input[i] != prohibited && Commands.Contains(input[i])) result[i] = input[i];
            return result;
        }

        internal void Validate()
        {
            if (!Shapes.Contains(Shape)) Shape = "Pill";
            if (!Anchors.Contains(Anchor)) Anchor = "Top center";
            if (!Glows.Contains(Glow)) Glow = "Steady";
            if (!Motifs.Contains(Motif)) Motif = "Wave";
            if (!Regex.IsMatch(Accent ?? "", @"\A#[0-9A-Fa-f]{6}\z")) Accent = "Scene";
            Scale = Clamp(Scale, 70, 160);
            X = Clamp(X, -2000, 2000);
            Y = Clamp(Y, -1200, 1200);
            Opacity = Clamp(Opacity, 35, 100);
            Period = Clamp(Period, 2, 16);
            HoverDelay = Clamp(HoverDelay, 50, 1200);
            CloseDelay = Clamp(CloseDelay, 150, 2500);
            DwellDelay = Clamp(DwellDelay, 450, 2000);
            WheelRadius = Clamp(WheelRadius, 138, 290);
            Wheel = Sanitize(Wheel, WheelDefault, "wheel");
            Shortcuts = Sanitize(Shortcuts, QuickDefault, "island");
        }

        internal void Preset(string name)
        {
            Shape = "Pill"; Accent = "Scene"; Glow = "Steady"; Motif = "Wave";
            Scale = 100; Opacity = 88; Period = 6;
            Clock = Battery = Shelf = true;
            Media = Date = CompactActions = false;
            switch (name)
            {
                case "Obsidian": Shape = "Notch"; Accent = "#FF214E"; Motif = "Pulse"; Glow = "Pulse"; Opacity = 98; break;
                case "Aurora": Shape = "Wide"; Accent = "#73F1D7"; Glow = "Aurora"; Motif = "Orbit"; Media = true; break;
                case "Midnight": Shape = "Panel"; Accent = "#A799FF"; Glow = "Pulse"; Motif = "Cat"; CompactActions = true; break;
                case "Cinema": Accent = "#FF3559"; Motif = "Pulse"; Media = true; Opacity = 95; Glow = "Steady"; break;
                case "Minimal": Shape = "Compact"; Motif = "Moon"; Glow = "Off"; Battery = false; Scale = 90; break;
            }
        }
    }
}
