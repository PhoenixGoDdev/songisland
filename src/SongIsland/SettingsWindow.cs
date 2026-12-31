using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using WF = System.Windows.Forms;

namespace SongIsland
{
    /// <summary>Every option in one place. Changes apply instantly and the island shows itself so you can see them.</summary>
    sealed class SettingsWindow
    {
        static SettingsWindow current;

        public static void Open(SongApp app, IslandWindow island)
        {
            if (current != null) { current.win.Activate(); return; }
            current = new SettingsWindow(app, island);
        }

        readonly Window win;
        readonly StackPanel page;
        readonly SongApp app;
        readonly IslandWindow island;
        readonly List<Action> refreshers = new List<Action>();   // re-read the settings into the controls (used by "Reset")
        static readonly Brush Accent = new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6));
        static readonly Brush CardBg = new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1E));
        static readonly Brush Faint = new SolidColorBrush(Color.FromArgb(0xA0, 255, 255, 255));

        SettingsWindow(SongApp app, IslandWindow island)
        {
            this.app = app; this.island = island;
            win = (Window)XamlReader.Parse(Xaml.SettingsPage);
            page = (StackPanel)win.FindName("Page");
            win.SourceInitialized += (s, e) => Native.UseDarkTitleBar(new WindowInteropHelper(win).Handle);
            win.Closed += (s, e) => current = null;
            Build();
            win.Show();
            win.Activate();
            if (Environment.GetEnvironmentVariable("SONGISLAND_SCROLLEND") == "1" && win.Content is ScrollViewer sv)   // debugging aid for screenshots
                win.Dispatcher.BeginInvoke(new Action(() => sv.ScrollToEnd()), System.Windows.Threading.DispatcherPriority.ContextIdle);
            Look();   // let the island show itself so the current design is visible
        }

        void Look() => app.PreviewIsland();

        // ------------------------------------------------------------------ page

        void Build()
        {
            page.Children.Add(new TextBlock { Text = "SongIsland", FontSize = 26, FontWeight = FontWeights.SemiBold });
            page.Children.Add(new TextBlock { Text = "Everything here changes instantly. The island shows itself so you can see it.", Foreground = Faint, FontSize = 13, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap });

            // ---- design
            Heading("Design");
            page.Children.Add(Gallery());
            var glass = Card(
                Toggle("Translucent effect", "See a little of what is behind the island.", () => Settings.Translucent, v => { Settings.Translucent = v; Changed(true); }),
                Choice("How see-through", new[] { "Light", "Medium", "Strong" }, () => Settings.GlassLevel - 1, i => { Settings.GlassLevel = i + 1; Changed(true); }, () => Settings.Translucent),
                Choice("Background", new[] { "Black", "Graphite", "Album colors" }, () => Settings.Background, i => { Settings.Background = i; Changed(true); }),
                Toggle("Album colors on the equalizer and progress bar", null, () => Settings.AccentFromArt, v => { Settings.AccentFromArt = v; Changed(true); }),
                Choice("Show the song name", new[] { "Never", "New song", "Always" },
                    () => Settings.AlwaysShowName ? 2 : Settings.PeekOnSong ? 1 : 0,
                    i => { Settings.AlwaysShowName = i == 2; Settings.PeekOnSong = i > 0; Changed(false); }));
            page.Children.Add(glass);

            // ---- sources
            Heading("What to show");
            page.Children.Add(Card(
                Toggle("Spotify", null, () => Settings.SrcSpotify, v => { Settings.SrcSpotify = v; Changed(false); }),
                Toggle("Apple Music", "The Apple Music and iTunes apps for Windows.", () => Settings.SrcApple, v => { Settings.SrcApple = v; Changed(false); }),
                Toggle("Browsers", "Chrome, Edge, Brave, Firefox... also picks up videos and web players such as YouTube.", () => Settings.SrcBrowsers, v => { Settings.SrcBrowsers = v; Changed(false); }),
                Toggle("Other media apps", "VLC, foobar2000 and any other player that reports what it is playing.", () => Settings.SrcOthers, v => { Settings.SrcOthers = v; Changed(false); })));

            // ---- behaviour
            Heading("Behavior");
            var hideChoices = new[] { 0, 5, 30, 120 };
            var screens = WF.Screen.AllScreens;
            var screenNames = screens.Select((s, i) => "Display " + (i + 1) + (s.Primary ? " (main)" : "")).ToArray();
            page.Children.Add(Card(
                Choice("Hide when paused", new[] { "Never", "5 seconds", "30 seconds", "2 minutes" },
                    () => Math.Max(0, Array.IndexOf(hideChoices, Settings.HidePausedAfter)), i => { Settings.HidePausedAfter = hideChoices[i]; Changed(false); }),
                Toggle("Hide during full-screen apps and games", null, () => Settings.HideFullscreen, v => { Settings.HideFullscreen = v; Changed(false); }),
                Choice("Show on display", screenNames,
                    () => Math.Max(0, Array.FindIndex(screens, s => s.DeviceName == Settings.Monitor)), i => { island.MoveToScreen(screens[i]); Look(); }),
                ShortcutRow(),
                Toggle("Start with Windows", null, () => Settings.StartWithWindows, v => Settings.StartWithWindows = v)));

            // ---- footer
            var reset = new Button { Content = "Reset to defaults", Style = (Style)win.FindResource("Btn"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 20, 0, 0) };
            reset.Click += (s, e) =>
            {
                Settings.ResetAll();
                foreach (var r in refreshers) r();
                Settings.NotifyChanged(); Look();
            };
            page.Children.Add(reset);
            page.Children.Add(new TextBlock { Text = "SongIsland 1.0.0  -  Hide or show the island any time with " + Settings.Hotkey + " or the tray icon.", Foreground = Faint, FontSize = 12, Margin = new Thickness(0, 14, 0, 0), TextWrapping = TextWrapping.Wrap });
        }

        void Changed(bool look)
        {
            Settings.NotifyChanged();
            if (look) Look();
        }

        // ------------------------------------------------------------------ building blocks

        void Heading(string text) =>
            page.Children.Add(new TextBlock { Text = text.ToUpperInvariant(), Foreground = Faint, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 22, 0, 8) });

        static Border Card(params UIElement[] rows)
        {
            var sp = new StackPanel();
            for (int i = 0; i < rows.Length; i++)
            {
                if (i > 0) sp.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(0x1E, 255, 255, 255)), Margin = new Thickness(16, 0, 16, 0) });
                sp.Children.Add(rows[i]);
            }
            return new Border { Background = CardBg, CornerRadius = new CornerRadius(14), Child = sp };
        }

        UIElement Toggle(string title, string sub, Func<bool> get, Action<bool> set)
        {
            var cb = new CheckBox { Style = (Style)win.FindResource("Switch"), IsChecked = get(), VerticalAlignment = VerticalAlignment.Center };
            cb.Click += (s, e) => set(cb.IsChecked == true);
            refreshers.Add(() => cb.IsChecked = get());

            var g = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            text.Children.Add(new TextBlock { Text = title, FontSize = 14 });
            if (sub != null) text.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = Faint, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            g.Children.Add(text);
            Grid.SetColumn(cb, 1); g.Children.Add(cb);
            g.MouseLeftButtonUp += (s, e) => { if (e.OriginalSource is not CheckBox && !(e.OriginalSource is DependencyObject d && IsInside(d, cb))) { cb.IsChecked = cb.IsChecked != true; set(cb.IsChecked == true); } };
            g.Background = Brushes.Transparent;
            return g;
        }

        static bool IsInside(DependencyObject d, DependencyObject parent)
        {
            while (d != null) { if (d == parent) return true; d = VisualTreeHelper.GetParent(d); }
            return false;
        }

        UIElement Choice(string title, string[] labels, Func<int> get, Action<int> set, Func<bool> enabled = null)
        {
            var sp = new StackPanel { Margin = new Thickness(16, 12, 16, 14) };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, Margin = new Thickness(0, 0, 0, 8) });
            var grid = new UniformGrid { Rows = 1 };
            string group = Guid.NewGuid().ToString();
            var buttons = new List<RadioButton>();
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var rb = new RadioButton { Content = labels[i], GroupName = group, Style = (Style)win.FindResource("Seg"), IsChecked = i == get() };
                rb.Checked += (s, e) => set(idx);
                buttons.Add(rb);
                grid.Children.Add(rb);
            }
            sp.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(0x2C, 0x2C, 0x2E)), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Child = grid });

            Action refresh = () =>
            {
                int g = get();
                for (int i = 0; i < buttons.Count; i++) buttons[i].IsChecked = i == g;
                if (enabled != null) { sp.IsEnabled = enabled(); sp.Opacity = sp.IsEnabled ? 1 : 0.4; }
            };
            refreshers.Add(refresh);
            if (enabled != null)
            {
                // follow the switch above it (e.g. "How see-through" is only live when the effect is on)
                win.PreviewMouseLeftButtonUp += (s, e) => win.Dispatcher.BeginInvoke(new Action(() => { sp.IsEnabled = enabled(); sp.Opacity = sp.IsEnabled ? 1 : 0.4; }));
                sp.IsEnabled = enabled(); sp.Opacity = sp.IsEnabled ? 1 : 0.4;
            }
            return sp;
        }

        UIElement ShortcutRow()
        {
            var g = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = "Shortcut to hide or show the island", FontSize = 14 });
            var keys = new TextBlock { Text = Settings.Hotkey, FontSize = 12.5, Foreground = Accent, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 0) };
            text.Children.Add(keys);
            g.Children.Add(text);
            var change = new Button { Content = "Change...", Style = (Style)win.FindResource("Btn"), VerticalAlignment = VerticalAlignment.Center };
            change.Click += (s, e) => { app.ChangeShortcut(); keys.Text = Settings.Hotkey; };
            Grid.SetColumn(change, 1); g.Children.Add(change);
            refreshers.Add(() => { keys.Text = Settings.Hotkey; app.ApplyHotkey(); });
            return g;
        }

        // ------------------------------------------------------------------ the four design cards

        static readonly string[] DesignNames = { "Notch", "Tab", "Floating pill", "Floating card" };

        UIElement Gallery()
        {
            var grid = new UniformGrid { Columns = 4 };
            var cards = new List<Border>();
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var card = DesignCard(idx);
                card.MouseLeftButtonUp += (s, e) =>
                {
                    Settings.Design = idx;
                    foreach (var c in cards) Mark(c, cards.IndexOf(c) == idx);
                    Changed(true);
                };
                cards.Add(card);
                grid.Children.Add(card);
            }
            Action refresh = () => { for (int i = 0; i < cards.Count; i++) Mark(cards[i], i == Settings.Design); };
            refresh();
            refreshers.Add(refresh);
            return grid;
        }

        static void Mark(Border card, bool on)
        {
            card.BorderBrush = on ? Accent : Brushes.Transparent;
            card.Background = on ? new SolidColorBrush(Color.FromRgb(0x26, 0x22, 0x3A)) : CardBg;
        }

        /// <summary>A tiny picture of a screen with the design hanging from (or floating near) its top edge.</summary>
        static Border DesignCard(int design)
        {
            const double cw = 112, ch = 62;
            var screen = new Canvas { Width = cw, Height = ch, ClipToBounds = true, Background = new LinearGradientBrush(Color.FromRgb(0x4B, 0x4B, 0x5A), Color.FromRgb(0x2E, 0x2E, 0x3A), 90) };
            double w = 62, h = design == 3 ? 26 : 24, r = design == 3 ? 8 : 12;
            double f = design == 0 ? 7 : 0, rt = design >= 2 ? r : 0, gap = design >= 2 ? 7 : 0;
            var shape = new Path
            {
                Data = IslandWindow.MakeShape(w, h, r, f, rt, true),
                Fill = Brushes.Black,
                Stroke = design == 0 ? null : new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)), StrokeThickness = 0.8,
            };
            Canvas.SetLeft(shape, (cw - (w + 2 * f)) / 2); Canvas.SetTop(shape, gap);
            screen.Children.Add(shape);
            // the little cover and bars, so it reads as a music island
            var dot = new Ellipse { Width = 11, Height = 11, Fill = new SolidColorBrush(Color.FromRgb(0xF4, 0x72, 0xB6)) };
            Canvas.SetLeft(dot, (cw - w) / 2 + 7); Canvas.SetTop(dot, gap + (h - 11) / 2);
            screen.Children.Add(dot);
            for (int i = 0; i < 3; i++)
            {
                double bh = new[] { 5.0, 9.0, 6.0 }[i];
                var bar = new Rectangle { Width = 2, Height = bh, RadiusX = 1, RadiusY = 1, Fill = Brushes.White };
                Canvas.SetLeft(bar, (cw + w) / 2 - 17 + i * 4); Canvas.SetTop(bar, gap + (h + 9) / 2 - bh);
                screen.Children.Add(bar);
            }

            var sp = new StackPanel { Margin = new Thickness(6) };
            sp.Children.Add(new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = screen });
            sp.Children.Add(new TextBlock { Text = DesignNames[design], FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 7, 0, 2) });
            return new Border { Child = sp, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 8, 10), Background = CardBg };
        }
    }
}
