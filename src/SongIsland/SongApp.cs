using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace SongIsland
{
    sealed class SongApp : Application
    {
        static SongApp instance;
        readonly string[] args;
        WF.NotifyIcon tray;
        MediaService media;
        IslandWindow island;

        public SongApp(string[] a) { args = a; instance = this; }

        /// <summary>Opens the Settings window (tray menu, or the exe was started a second time).</summary>
        public static void OpenSettings() => instance?.OpenSettingsCore();
        void OpenSettingsCore() => SettingsWindow.Open(this, island);

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            DispatcherUnhandledException += (s, ev) => { Log.Write(ev.Exception.ToString()); ev.Handled = true; };

            Settings.Load();
            bool demo = args.Contains("--demo");

            Mode? forced = null;
            int si = Array.IndexOf(args, "--state");
            if (si >= 0 && si + 1 < args.Length && Enum.TryParse<Mode>(args[si + 1], true, out var m)) forced = m;

            // --design N tries a design without touching the saved setting (for screenshots)
            int di = Array.IndexOf(args, "--design");
            if (di >= 0 && di + 1 < args.Length && int.TryParse(args[di + 1], out int dsg) && dsg >= 0 && dsg <= 3) Settings.Design = dsg;

            media = new MediaService(Dispatcher);
            island = new IslandWindow(media, forced);
            BuildTray();
            RegisterHotkey();

            Settings.Changed += () => { island.ApplyDesign(); media.Reselect(); };

            if (demo) media.StartDemo(args.Contains("--paused")); else media.Start();

            if (args.Contains("--settings")) OpenSettingsCore();

            if (args.Contains("--probe"))
            {
                // Writes what Windows knows about the current media sessions to a text file, then quits.
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                t.Tick += async (s, ev) =>
                {
                    t.Stop();
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "songisland-probe.txt"), await media.DescribeAsync());
                    Quit();
                };
                t.Start();
            }

            if (!Settings.FirstRunDone && !demo && !args.Contains("--background"))
            {
                Settings.FirstRunDone = true; Settings.Save();
                tray.ShowBalloonTip(6000, "SongIsland is running",
                    "Play a song in Spotify or Apple Music and the island appears at the top of your screen. " + Settings.Hotkey + " hides it or brings it back. Right-click the tray icon for Settings.",
                    WF.ToolTipIcon.Info);
            }
        }

        /// <summary>Shows the island with a pretend song for a few seconds, so a change in Settings can be seen.</summary>
        public void PreviewIsland()
        {
            if (!media.HasRealTrack && !media.IsDemo) media.BeginPreview(8);
            island.Preview(8);
        }

        void BuildTray()
        {
            var menu = new WF.ContextMenuStrip();
            var toggle = new WF.ToolStripMenuItem("Show / hide island");
            var settings = new WF.ToolStripMenuItem("Settings...") { Font = new Font(WF.SystemInformation.MenuFont, System.Drawing.FontStyle.Bold) };
            var quit = new WF.ToolStripMenuItem("Quit");

            toggle.Click += (s, e) => island.Toggle();
            settings.Click += (s, e) => OpenSettingsCore();
            quit.Click += (s, e) => Quit();

            menu.Items.AddRange(new WF.ToolStripItem[] { settings, toggle, new WF.ToolStripSeparator(), quit });
            menu.Opening += (s, e) => toggle.ShortcutKeyDisplayString = Settings.Hotkey;

            tray = new WF.NotifyIcon
            {
                Icon = LoadIcon(),
                Text = "SongIsland",
                ContextMenuStrip = menu,
                Visible = true,
            };
            tray.MouseDoubleClick += (s, e) => { if (e.Button == WF.MouseButtons.Left) island.Toggle(); };
        }

        public void ApplyHotkey() => RegisterHotkey();

        void RegisterHotkey()
        {
            if (!island.SetHotkey(Settings.Hotkey))
                tray.ShowBalloonTip(6000, "Shortcut not available",
                    Settings.Hotkey + " is already used by another app. Open Settings to pick a different shortcut.",
                    WF.ToolTipIcon.Warning);
        }

        /// <summary>Asks for a new shortcut. Returns true if it was changed.</summary>
        public bool ChangeShortcut()
        {
            island.SetHotkey(null);                       // free the keys so the window can see them
            string chosen = ShortcutDialog.Ask(Settings.Hotkey);
            if (chosen != null) { Settings.Hotkey = chosen; Settings.Save(); }
            RegisterHotkey();
            return chosen != null;
        }

        static Icon LoadIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Environment.ProcessPath) ?? SystemIcons.Application; }
            catch { return SystemIcons.Application; }
        }

        void Quit()
        {
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            Shutdown();
        }
    }
}
