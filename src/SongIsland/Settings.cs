using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace SongIsland
{
    static class Settings
    {
        // ---- look
        /// <summary>0 Notch, 1 Tab, 2 Floating pill, 3 Floating card.</summary>
        public static int Design = 0;
        public static bool Translucent = true;
        /// <summary>1 light, 2 medium, 3 strong (only matters when Translucent is on).</summary>
        public static int GlassLevel = 2;
        /// <summary>0 black, 1 graphite, 2 tinted by the album cover.</summary>
        public static int Background = 0;
        public static bool AccentFromArt = true;
        public static bool PeekOnSong = true;
        public static bool AlwaysShowName = false;

        // ---- what to show
        public static bool SrcSpotify = true;
        public static bool SrcApple = true;
        public static bool SrcBrowsers = false;
        public static bool SrcOthers = false;

        // ---- behaviour
        /// <summary>Device name of the monitor the island lives on (empty = primary).</summary>
        public static string Monitor = "";
        /// <summary>Hide the island this many seconds after pausing (0 = never).</summary>
        public static int HidePausedAfter = 5;
        public static bool HideFullscreen = true;
        /// <summary>Global shortcut that hides the island or brings it back.</summary>
        public static string Hotkey = "Ctrl+Alt+M";
        public static bool FirstRunDone = false;

        /// <summary>Raised after the user changes something in the Settings window.</summary>
        public static event Action Changed;
        public static void NotifyChanged() { Save(); Changed?.Invoke(); }

        public static void ResetLook()
        {
            Design = 0; Translucent = true; GlassLevel = 2; Background = 0; AccentFromArt = true; PeekOnSong = true; AlwaysShowName = false;
        }

        public static void ResetAll()
        {
            ResetLook();
            SrcSpotify = true; SrcApple = true; SrcBrowsers = false; SrcOthers = false;
            HidePausedAfter = 5; HideFullscreen = true; Hotkey = "Ctrl+Alt+M";
        }

        public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SongIsland");
        static string FilePath => Path.Combine(Dir, "settings.ini");

        static bool B(string v, bool def) => v == "1" ? true : v == "0" ? false : def;
        static int I(string v, int def, int min, int max) => int.TryParse(v, out int n) && n >= min && n <= max ? n : def;

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "Design": Design = I(v, Design, 0, 3); break;
                        case "Translucent": Translucent = B(v, Translucent); break;
                        case "GlassLevel": GlassLevel = I(v, GlassLevel, 1, 3); break;
                        case "Background": Background = I(v, Background, 0, 2); break;
                        case "AccentFromArt": AccentFromArt = B(v, AccentFromArt); break;
                        case "PeekOnSong": PeekOnSong = B(v, PeekOnSong); break;
                        case "AlwaysShowName": AlwaysShowName = B(v, AlwaysShowName); break;
                        case "SrcSpotify": SrcSpotify = B(v, SrcSpotify); break;
                        case "SrcApple": SrcApple = B(v, SrcApple); break;
                        case "SrcBrowsers": SrcBrowsers = B(v, SrcBrowsers); break;
                        case "SrcOthers": SrcOthers = B(v, SrcOthers); break;
                        case "Monitor": Monitor = v; break;
                        case "HidePausedAfter": HidePausedAfter = I(v, HidePausedAfter, 0, 86400); break;
                        case "HideFullscreen": HideFullscreen = B(v, HideFullscreen); break;
                        case "Hotkey": if (v.Length > 0) Hotkey = v; break;
                        case "FirstRunDone": FirstRunDone = B(v, FirstRunDone); break;
                    }
                }
            }
            catch { }
        }

        static string F(bool b) => b ? "1" : "0";

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new[]
                {
                    "Design=" + Design,
                    "Translucent=" + F(Translucent),
                    "GlassLevel=" + GlassLevel,
                    "Background=" + Background,
                    "AccentFromArt=" + F(AccentFromArt),
                    "PeekOnSong=" + F(PeekOnSong),
                    "AlwaysShowName=" + F(AlwaysShowName),
                    "SrcSpotify=" + F(SrcSpotify),
                    "SrcApple=" + F(SrcApple),
                    "SrcBrowsers=" + F(SrcBrowsers),
                    "SrcOthers=" + F(SrcOthers),
                    "Monitor=" + Monitor,
                    "HidePausedAfter=" + HidePausedAfter,
                    "HideFullscreen=" + F(HideFullscreen),
                    "Hotkey=" + Hotkey,
                    "FirstRunDone=" + F(FirstRunDone),
                });
            }
            catch { }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool StartWithWindows
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue("SongIsland") != null; }
                catch { return false; }
            }
            set
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey))
                    {
                        if (value) k.SetValue("SongIsland", "\"" + Environment.ProcessPath + "\" --background");
                        else k.DeleteValue("SongIsland", false);
                    }
                }
                catch { }
            }
        }
    }

    static class Log
    {
        public static void Write(string text)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now.ToString("s") + "  " + text + Environment.NewLine);
            }
            catch { }
        }
    }
}
