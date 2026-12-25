using System;
using System.Collections.Generic;
using System.IO;

namespace GlassDesk
{
    internal static class StudioProfiles
    {
        public static readonly string[] BuiltIn = { "Development", "School", "Gaming", "Minimal", "Productivity", "Custom" };
        static string Folder { get { return Path.Combine(StudioStorage.Root, "Profiles"); } }
        internal static bool Valid(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 48 || name != name.Trim()) return false;
            foreach (char c in name) if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ' ')) return false;
            return true;
        }
        static string PathFor(string name)
        {
            if (!Valid(name)) throw new ArgumentException("Invalid profile name");
            return Path.Combine(Folder, "profile-" + name + ".ini");
        }
        public static List<string> Names()
        {
            var result = new List<string>(BuiltIn);
            if (Directory.Exists(Folder)) foreach (var f in Directory.GetFiles(Folder, "profile-*.ini")) {
                string n = Path.GetFileNameWithoutExtension(f).Substring(8);
                if (Valid(n) && !result.Exists(x => string.Equals(x,n,StringComparison.OrdinalIgnoreCase))) result.Add(n);
            }
            return result;
        }
        internal static Settings Activate(Settings previous, string name)
        {
            string next = PathFor(name);
            previous.SaveOrThrow();
            string current = Path.Combine(StudioStorage.Root, "settings.ini");
            StudioStorage.Replace(PathFor(previous.ProfileName), File.ReadAllText(current), true);
            Settings result;
            if (File.Exists(next)) result = Settings.Read(next);
            else {
                // A new profile starts from the user's layout; built-in modes change a small set of defaults.
                result = Settings.Read(current);
                if (name == "Gaming") { result.LowPower = true; result.DockLiteGames = true; result.MenuBarOn = false; }
                if (name == "Minimal") { result.DockRunning = false; result.MenuBarOn = false; result.ShowFences = false; result.DockRealBlur = false; result.DockShow = "auto"; }
                if (name == "Development" || name == "Productivity") { result.MenuBarOn = true; result.DockRunning = true; }
                if (name == "School") { result.ShowNotes = true; result.ShowFocus = true; result.ShowCalendar = true; }
            }
            result.StartWithWindows=previous.StartWithWindows;
            result.ProfileName = name; result.SaveOrThrow(); return result;
        }
    }
}

