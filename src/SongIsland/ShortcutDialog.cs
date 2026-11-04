using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;

namespace SongIsland
{
    /// <summary>A tiny window: press the keys you want, press Save.</summary>
    static class ShortcutDialog
    {
        /// <summary>Returns the new shortcut like "Ctrl+Alt+M", or null if cancelled.</summary>
        public static string Ask(string current)
        {
            var win = (Window)XamlReader.Parse(Xaml.Shortcut);
            var keys = (TextBlock)win.FindName("Keys");
            var msg = (TextBlock)win.FindName("Msg");
            var save = (Button)win.FindName("Save");
            var cancel = (Button)win.FindName("Cancel");
            var reset = (Button)win.FindName("Reset");

            string chosen = null;
            keys.Text = current;

            win.PreviewKeyDown += (s, e) =>
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                if (key == Key.ImeProcessed) key = e.ImeProcessedKey;
                e.Handled = true;
                if (Hotkeys.IsModifierKey(key)) { keys.Text = Hotkeys.Format(Keyboard.Modifiers, Key.None).Replace("None", "...").TrimEnd('+'); return; }
                string spec = Hotkeys.Format(Keyboard.Modifiers, key);
                if (!Hotkeys.TryParse(spec, out _, out _)) { msg.Text = "Hold Ctrl, Alt, Shift or Win as well."; return; }
                keys.Text = spec; msg.Text = ""; chosen = spec; save.IsEnabled = true;
            };
            save.IsEnabled = false;
            save.Click += (s, e) => { win.DialogResult = true; };
            cancel.Click += (s, e) => { win.DialogResult = false; };
            reset.Click += (s, e) => { keys.Text = "Ctrl+Alt+M"; chosen = "Ctrl+Alt+M"; msg.Text = ""; save.IsEnabled = true; };

            return win.ShowDialog() == true ? chosen : null;
        }
    }
}
