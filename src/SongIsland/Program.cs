using System;
using System.Linq;
using System.Threading;
using System.Windows;

namespace SongIsland
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // --demo runs a separate copy with a pretend song, so it can be tried next to the real one.
            string suffix = args.Contains("--demo") ? ".Demo" : "";
            string activateName = @"Local\SongIsland.Activate" + suffix;
            using (var mutex = new Mutex(true, @"Local\SongIsland.SingleInstance" + suffix, out bool first))
            {
                if (!first)
                {
                    // Already running: ask the running copy to open its Settings window (e.g. the Start-menu shortcut was clicked).
                    try { EventWaitHandle.OpenExisting(activateName).Set(); } catch { }
                    return;
                }

                var app = new SongApp(args);
                var activate = new EventWaitHandle(false, EventResetMode.AutoReset, activateName);
                new Thread(() =>
                {
                    while (activate.WaitOne())
                        Application.Current?.Dispatcher.BeginInvoke(new Action(SongApp.OpenSettings));
                }) { IsBackground = true, Name = "SongIsland activation listener" }.Start();

                app.Run();
            }
        }
    }
}
