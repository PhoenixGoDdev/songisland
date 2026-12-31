using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace SongIsland
{
    enum Mode { Compact, Peek, Card }

    /// <summary>A damped spring. Gives the island its bouncy "alive" motion and stays smooth if it is interrupted mid-move.</summary>
    sealed class Spring
    {
        public double X, V, T, K, Zeta;
        public Spring(double x, double k = 360, double zeta = 0.78) { X = T = x; K = k; Zeta = zeta; }
        public bool Settled(double eps) => Math.Abs(X - T) < eps && Math.Abs(V) < eps * 10;
        public void Snap() { X = T; V = 0; }
        public void Step(double dt)
        {
            double c = 2 * Zeta * Math.Sqrt(K);
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.004));
            double h = dt / n;
            for (int i = 0; i < n; i++) { V += (K * (T - X) - c * V) * h; X += V * h; }
        }
    }

    sealed class IslandWindow
    {
        // Sizes in device-independent pixels per design: [compact, peek, card] = width, height, corner radius.
        // Designs: 0 Notch (hangs from the top edge with smooth curves), 1 Tab (hangs from the top edge, plain),
        //          2 Floating pill, 3 Floating card.
        static readonly (double W, double H, double R)[][] AllDims =
        {
            new[] { (144.0, 34.0, 17.0), (312.0, 52.0, 24.0), (400.0, 120.0, 32.0) },
            new[] { (144.0, 34.0, 17.0), (312.0, 52.0, 24.0), (400.0, 120.0, 32.0) },
            new[] { (144.0, 36.0, 18.0), (312.0, 54.0, 27.0), (400.0, 120.0, 34.0) },
            new[] { (144.0, 36.0, 12.0), (312.0, 54.0, 16.0), (400.0, 120.0, 22.0) },
        };
        (double W, double H, double R)[] dims = AllDims[0];
        int design;
        double topGap;                       // space between the screen edge and the island (floating designs only)
        const double FlareMax = 16;          // the concave curve where the island meets the top of the screen
        // The window never changes size (resizing a see-through window makes it flash). It is big enough for the largest
        // design, and only the part under the island takes mouse input (see ApplyRegion).
        const double WinW = 460, WinH = 150;

        readonly Window win;
        readonly MediaService media;
        readonly Dispatcher disp;
        readonly Mode? forced;
        readonly IntPtr hwnd;

        readonly Border barArt, cardArt, barEq, seekTrack, seekFill;
        readonly Grid pill, content, bar, card, seekHit;
        readonly Path shapeFill, shapeLine;
        readonly StackPanel barText;
        readonly TextBlock barTitle, barArtist, cardTitle, cardArtist, timeL, timeR, barNote, cardNote;
        readonly Button prevBtn, playBtn, nextBtn, closeBtn;
        readonly Path playIcon, pauseIcon;
        readonly TranslateTransform pillShift;
        readonly SolidColorBrush accent = new SolidColorBrush(Colors.White);
        readonly List<ScaleTransform> eqA;

        readonly Spring sW = new Spring(AllDims[0][0].W), sH = new Spring(AllDims[0][0].H), sR = new Spring(AllDims[0][0].R);
        readonly Spring sCard = new Spring(0, 300, 1.0), sText = new Spring(0, 300, 1.0), sVis = new Spring(0, 300, 1.0);
        readonly Spring sAX = new Spring(0, 240, 0.92), sAY = new Spring(0, 240, 0.92);

        Mode mode = Mode.Compact;
        bool shown, hover, pressed, dragging, seeking, rendering, wasPlaying, seenMedia;
        bool dismissed;   // the user hid it: stays hidden until they bring it back
        bool pinned;      // the user brought it back by hand: stay visible even while paused
        const int HotkeyId = 1;
        DateTime hoverSince, leaveAt, peekUntil, cardUntil, previewUntil, pausedSince = DateTime.UtcNow, lastHousekeeping = DateTime.UtcNow;
        string lastKey = "";
        ImageSource artShown;
        System.Drawing.Rectangle screenBounds;   // the monitor the island is on
        Color artAccent = Colors.White;      // vivid colour from the current cover (white if the cover is grey)
        double winW = WinW, winH = WinH, seekFrac, curScale = 1;
        long lastTicks;
        Native.POINT startCursor; double startAX, startAY;

        public IslandWindow(MediaService m, Mode? forcedMode)
        {
            media = m; forced = forcedMode; disp = Dispatcher.CurrentDispatcher;
            win = (Window)XamlReader.Parse(Xaml.Island);
            T F<T>(string name) where T : class => (T)win.FindName(name);

            pill = F<Grid>("Pill"); content = F<Grid>("Content"); shapeFill = F<Path>("ShapeFill"); shapeLine = F<Path>("ShapeLine");
            barArt = F<Border>("BarArt"); cardArt = F<Border>("CardArt"); barEq = F<Border>("BarEq");
            seekTrack = F<Border>("SeekTrack"); seekFill = F<Border>("SeekFill");
            bar = F<Grid>("Bar"); card = F<Grid>("Card"); seekHit = F<Grid>("SeekHit"); barText = F<StackPanel>("BarText");
            barTitle = F<TextBlock>("BarTitle"); barArtist = F<TextBlock>("BarArtist"); cardTitle = F<TextBlock>("CardTitle"); cardArtist = F<TextBlock>("CardArtist");
            timeL = F<TextBlock>("TimeL"); timeR = F<TextBlock>("TimeR"); barNote = F<TextBlock>("BarNote"); cardNote = F<TextBlock>("CardNote");
            prevBtn = F<Button>("PrevBtn"); playBtn = F<Button>("PlayBtn"); nextBtn = F<Button>("NextBtn"); closeBtn = F<Button>("CloseBtn");
            playIcon = F<Path>("PlayIcon"); pauseIcon = F<Path>("PauseIcon"); pillShift = F<TranslateTransform>("PillShift");
            seekFill.Background = accent;

            eqA = BuildEq(barEq);

            prevBtn.Click += (s, e) => media.Previous();
            nextBtn.Click += (s, e) => media.Next();
            playBtn.Click += (s, e) => media.TogglePlayPause();
            closeBtn.Click += (s, e) => Dismiss();

            pill.MouseEnter += (s, e) => { hover = true; hoverSince = DateTime.UtcNow; };
            pill.MouseLeave += (s, e) => { hover = false; leaveAt = DateTime.UtcNow; };
            pill.MouseLeftButtonDown += PillDown;
            pill.MouseMove += PillMove;
            pill.MouseLeftButtonUp += PillUp;
            pill.LostMouseCapture += (s, e) => { if (pressed) EndDrag(); };

            seekHit.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                var i = media.Info;
                if (!i.CanSeek || i.Duration <= TimeSpan.Zero) return;
                seeking = true; seekHit.CaptureMouse(); seekFrac = Frac(e); UpdateProgress();
            };
            seekHit.MouseMove += (s, e) => { if (seeking) { seekFrac = Frac(e); UpdateProgress(); } };
            seekHit.MouseLeftButtonUp += (s, e) =>
            {
                if (!seeking) return;
                e.Handled = true; seeking = false; seekHit.ReleaseMouseCapture();
                media.SeekTo(TimeSpan.FromSeconds(seekFrac * media.Info.Duration.TotalSeconds));
                UpdateProgress();
            };

            win.Opacity = 0;
            hwnd = new WindowInteropHelper(win).EnsureHandle();
            Native.AddExStyle(hwnd, Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW);   // never steals focus from what you are doing
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);

            PlaceOnSavedScreen(false);
            ApplyDesign();

            media.Changed += OnMedia;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => disp.BeginInvoke(new Action(() => PlaceOnSavedScreen(false)));

            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
            timer.Tick += Tick;
            timer.Start();
        }

        // ------------------------------------------------------------------ equalizer

        List<ScaleTransform> BuildEq(Border host)
        {
            var list = new List<ScaleTransform>();
            var sp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Height = 16 };
            for (int i = 0; i < 4; i++)
            {
                var st = new ScaleTransform(1, 0.25);
                sp.Children.Add(new Rectangle
                {
                    Width = 3, Height = 16, RadiusX = 1.5, RadiusY = 1.5, Fill = accent,
                    Margin = new Thickness(i == 0 ? 0 : 2.5, 0, 0, 0),
                    RenderTransform = st, RenderTransformOrigin = new Point(0.5, 1), VerticalAlignment = VerticalAlignment.Bottom,
                });
                list.Add(st);
            }
            host.Child = sp;
            return list;
        }

        void SetEqPlaying(bool playing)
        {
            for (int i = 0; i < eqA.Count; i++)
            {
                var st = eqA[i];
                if (playing)
                {
                    var a = new DoubleAnimation(0.22, 1.0, TimeSpan.FromMilliseconds(360 + i * 95))
                    {
                        AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                        EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                        BeginTime = TimeSpan.FromMilliseconds(i * 70),
                    };
                    Timeline.SetDesiredFrameRate(a, 30);
                    st.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                }
                else
                {
                    st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    st.ScaleY = 0.25;
                }
            }
        }

        /// <summary>A vivid colour taken from the cover art, used for the equalizer and the progress bar.</summary>
        static Color AccentFrom(ImageSource art)
        {
            try
            {
                if (art is BitmapSource bs)
                {
                    var t = new TransformedBitmap(bs, new ScaleTransform(8.0 / bs.PixelWidth, 8.0 / bs.PixelHeight));
                    var f = new FormatConvertedBitmap(t, PixelFormats.Bgra32, null, 0);
                    int w = f.PixelWidth, h = f.PixelHeight;
                    var px = new byte[w * h * 4];
                    f.CopyPixels(px, w * 4, 0);
                    double r = 0, g = 0, b = 0, sum = 0;
                    for (int i = 0; i < px.Length; i += 4)
                    {
                        double B = px[i], G = px[i + 1], R = px[i + 2];
                        double mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B));
                        double sat = mx < 1 ? 0 : (mx - mn) / mx;
                        double wt = 0.05 + sat * sat * (mx / 255.0);     // favour colourful, bright pixels
                        r += R * wt; g += G * wt; b += B * wt; sum += wt;
                    }
                    r /= sum; g /= sum; b /= sum;
                    double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                    if (max < 1 || (max - min) / max < 0.14) return Colors.White;      // grey cover: stay white
                    double k = 255.0 / max;                                              // make it vivid
                    r = r * k; g = g * k; b = b * k;
                    r += (255 - r) * 0.12; g += (255 - g) * 0.12; b += (255 - b) * 0.12;
                    return Color.FromRgb((byte)r, (byte)g, (byte)b);
                }
            }
            catch { }
            return Colors.White;
        }

        // ------------------------------------------------------------------ media updates

        void OnMedia()
        {
            var i = media.Info;
            string t = i.HasTrack ? i.Title : "Nothing playing";
            string a = i.HasTrack ? i.Artist : "Play a song in Spotify or Apple Music";
            barTitle.Text = cardTitle.Text = t;
            barArtist.Text = cardArtist.Text = a;
            playBtn.IsEnabled = i.HasTrack; playBtn.Opacity = i.HasTrack ? 1 : 0.35;
            if (string.IsNullOrEmpty(i.AppId)) dismissed = false;    // the music app was closed: next time it opens, show the island again

            if (!ReferenceEquals(i.Art, artShown))
            {
                artShown = i.Art;
                if (i.Art != null)
                {
                    barArt.Background = new ImageBrush(i.Art) { Stretch = Stretch.UniformToFill };
                    cardArt.Background = new ImageBrush(i.Art) { Stretch = Stretch.UniformToFill };
                    artAccent = AccentFrom(i.Art);
                }
                else
                {
                    barArt.Background = cardArt.Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2E));
                    artAccent = Colors.White;
                }
                barNote.Visibility = cardNote.Visibility = i.Art == null ? Visibility.Visible : Visibility.Collapsed;
                ApplyColors();
            }

            playIcon.Visibility = i.Playing ? Visibility.Collapsed : Visibility.Visible;
            pauseIcon.Visibility = i.Playing ? Visibility.Visible : Visibility.Collapsed;
            prevBtn.IsEnabled = i.CanPrev; prevBtn.Opacity = i.CanPrev ? 1 : 0.35;
            nextBtn.IsEnabled = i.CanNext; nextBtn.Opacity = i.CanNext ? 1 : 0.35;

            if (!seenMedia)
            {
                seenMedia = true;
                if (!i.Playing) pausedSince = DateTime.UtcNow.AddMinutes(-10);   // already paused when we started: stay out of the way
            }
            if (i.Playing != wasPlaying)
            {
                wasPlaying = i.Playing;
                if (!i.Playing) pausedSince = DateTime.UtcNow;
                else pinned = false;                         // playing again: the normal hide-when-paused rules apply from now on
                SetEqPlaying(i.Playing);
            }
            if (i.Key != lastKey)
            {
                lastKey = i.Key;
                if (i.HasTrack && Settings.PeekOnSong) Peek(3800);   // a new song: briefly show its name
            }
            UpdateProgress();
        }

        static string Fmt(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
        }

        void UpdateProgress()
        {
            var i = media.Info;
            double dur = i.Duration.TotalSeconds;
            var pos = seeking ? TimeSpan.FromSeconds(seekFrac * dur) : i.Position();
            double f = dur > 0 ? Math.Min(1, Math.Max(0, pos.TotalSeconds / dur)) : 0;
            seekFill.Width = f * Math.Max(0, seekTrack.ActualWidth);
            timeL.Text = Fmt(pos);
            timeR.Text = dur > 0 ? Fmt(i.Duration) : "";
            seekHit.Cursor = i.CanSeek && dur > 0 ? Cursors.Hand : Cursors.Arrow;
        }

        double Frac(MouseEventArgs e) => Math.Min(1, Math.Max(0, e.GetPosition(seekTrack).X / Math.Max(1, seekTrack.ActualWidth)));

        void Peek(int ms) { peekUntil = DateTime.UtcNow.AddMilliseconds(ms); }

        // ------------------------------------------------------------------ show / hide / mode

        bool ShouldShow(DateTime now)
        {
            if (now < previewUntil) return true;            // Settings is showing off a design
            if (dismissed) return false;
            if (pinned) return true;
            var i = media.Info;
            if (!i.HasTrack || i.Stopped) return false;
            int after = Settings.HidePausedAfter;
            if (after > 0 && !i.Playing && !hover && !dragging && !seeking && (now - pausedSince).TotalSeconds > after) return false;
            if (Settings.HideFullscreen && Native.IsFullscreenAppRunning(screenBounds)) return false;
            return true;
        }

        // ------------------------------------------------------------------ hide / bring back

        /// <summary>Hide it until the user brings it back (shortcut, tray icon) or the music app is closed and reopened.</summary>
        public void Dismiss()
        {
            dismissed = true; pinned = false; hover = false; cardUntil = DateTime.MinValue;
            SetShown(false);
        }

        /// <summary>Bring it back by hand, even when paused or idle, and open the controls for a few seconds.</summary>
        public void ShowNow()
        {
            dismissed = false; pinned = true; cardUntil = DateTime.UtcNow.AddSeconds(4.5);
            SetShown(true);
        }

        public void Toggle()
        {
            if (shown && !dismissed) Dismiss(); else ShowNow();
        }

        /// <summary>(Re)registers the global shortcut. Pass null to release it. False if another app already owns it.</summary>
        public bool SetHotkey(string spec)
        {
            Native.UnregisterHotKey(hwnd, HotkeyId);
            if (string.IsNullOrWhiteSpace(spec)) return true;
            if (!Hotkeys.TryParse(spec, out uint mods, out uint vk)) return false;
            closeBtn.ToolTip = "Hide  (" + spec + " brings it back)";
            return Native.RegisterHotKey(hwnd, HotkeyId, mods | Native.MOD_NOREPEAT, vk);
        }

        IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == Native.WM_HOTKEY && w.ToInt32() == HotkeyId) { handled = true; Toggle(); }
            return IntPtr.Zero;
        }

        void SetShown(bool on)
        {
            if (on == shown) return;
            shown = on;
            if (on)
            {
                if (sVis.X < 0.05 && !forced.HasValue) ResetShape();   // always pop up small, then open
                win.Show();
                ApplyBounds();
                sVis.T = 1;
                if (Settings.PeekOnSong) Peek(4000);
            }
            else sVis.T = 0;
            Kick();
        }

        void ResetShape()
        {
            mode = Mode.Compact;
            var d = dims[0];
            sW.X = sW.T = d.W; sH.X = sH.T = d.H; sR.X = sR.T = d.R;
            sCard.X = sCard.T = 0; sText.X = sText.T = 0;
            foreach (var s in new[] { sW, sH, sR, sCard, sText }) s.V = 0;
            Apply();
        }

        // ------------------------------------------------------------------ design (from Settings)

        /// <summary>Re-reads the look settings: shape, size, colours, translucency.</summary>
        public void ApplyDesign()
        {
            design = Settings.Design;
            dims = AllDims[design];
            topGap = design >= 2 ? 10 : 0;
            pill.Margin = new Thickness(0, topGap, 0, 0);
            var d = dims[(int)mode];
            sW.T = d.W; sH.T = d.H; sR.T = d.R;
            if (!shown || sVis.X < 0.05) { sW.Snap(); sH.Snap(); sR.Snap(); }
            ApplyColors();
            ApplyBounds();
            Apply();
            Kick();
        }

        void ApplyColors()
        {
            accent.Color = Settings.AccentFromArt ? artAccent : Colors.White;
            UpdateFill();
        }

        /// <summary>The island's body: solid or see-through, black / graphite / tinted by the cover.</summary>
        void UpdateFill()
        {
            byte aBot, aTop;
            if (!Settings.Translucent) aBot = aTop = 255;
            else
            {
                aBot = Settings.GlassLevel == 1 ? (byte)0xEC : Settings.GlassLevel == 2 ? (byte)0xD2 : (byte)0xA8;
                aTop = (byte)Math.Min(255, aBot + 0x1E);                  // a little more solid at the top, where it meets the screen edge
            }
            Color cTop, cBot;
            bool colourful = artAccent != Colors.White;
            switch (Settings.Background)
            {
                case 1: cTop = Color.FromRgb(24, 24, 27); cBot = Color.FromRgb(46, 46, 52); break;
                case 2 when colourful:
                    cTop = Color.FromRgb((byte)(artAccent.R * 0.17), (byte)(artAccent.G * 0.17), (byte)(artAccent.B * 0.17));
                    cBot = Color.FromRgb((byte)(artAccent.R * 0.34), (byte)(artAccent.G * 0.34), (byte)(artAccent.B * 0.34));
                    break;
                case 2: cTop = Color.FromRgb(24, 24, 27); cBot = Color.FromRgb(46, 46, 52); break;
                default: cTop = Colors.Black; cBot = Color.FromRgb(10, 10, 16); break;
            }
            var br = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            br.GradientStops.Add(new GradientStop(Color.FromArgb(aTop, cTop.R, cTop.G, cTop.B), 0));
            br.GradientStops.Add(new GradientStop(Color.FromArgb(aBot, cBot.R, cBot.G, cBot.B), 1));
            br.Freeze();
            shapeFill.Fill = br;
        }

        /// <summary>Shows the island open for a few seconds (used while the user is changing settings).</summary>
        public void Preview(double seconds)
        {
            previewUntil = DateTime.UtcNow.AddSeconds(seconds);
            cardUntil = previewUntil;
            SetShown(true);
        }

        Mode Want(DateTime now)
        {
            if (forced.HasValue) return forced.Value;
            if (dragging || seeking || pressed) return mode;                      // never change shape while you are holding it
            if (now < cardUntil) return Mode.Card;                                // just brought back by hand: show the controls
            bool hovered = hover && (now - hoverSince).TotalMilliseconds >= 110;
            bool lingering = mode == Mode.Card && !hover && (now - leaveAt).TotalMilliseconds < 450;
            if (hovered || lingering) return Mode.Card;
            return Settings.AlwaysShowName || now < peekUntil ? Mode.Peek : Mode.Compact;
        }

        void SetMode(Mode m)
        {
            if (m == mode) return;
            mode = m;
            var d = dims[(int)m];
            sW.T = d.W; sH.T = d.H; sR.T = d.R;
            sCard.T = m == Mode.Card ? 1 : 0;
            sText.T = m == Mode.Peek ? 1 : 0;
            Kick();
        }

        void Tick(object sender, EventArgs e)
        {
            var now = DateTime.UtcNow;
            SetShown(ShouldShow(now));
            if (!shown) return;
            SetMode(Want(now));
            if (mode == Mode.Card || sCard.X > 0.02) UpdateProgress();

            if ((now - lastHousekeeping).TotalSeconds >= 2)
            {
                lastHousekeeping = now;
                if (!rendering && !dragging)
                {
                    Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                    ApplyBounds();                           // heal after DPI changes or other apps nudging the window
                }
            }
        }

        // ------------------------------------------------------------------ animation

        void Kick()
        {
            if (rendering) return;
            rendering = true;
            lastTicks = Stopwatch.GetTimestamp();
            CompositionTarget.Rendering += Frame;
        }

        void Frame(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            double dt = (now - lastTicks) / (double)Stopwatch.Frequency;
            if (dt <= 0) return;
            lastTicks = now;
            if (dt > 0.05) dt = 0.05;

            sW.Step(dt); sH.Step(dt); sR.Step(dt); sCard.Step(dt); sText.Step(dt); sVis.Step(dt);
            bool moving = !(sAX.Settled(0.5) && sAY.Settled(0.5));
            if (moving) { sAX.Step(dt); sAY.Step(dt); }
            Apply();
            if (moving) ApplyBounds();

            bool done = sW.Settled(0.15) && sH.Settled(0.15) && sR.Settled(0.15)
                     && sCard.Settled(0.004) && sText.Settled(0.004) && sVis.Settled(0.004)
                     && sAX.Settled(0.5) && sAY.Settled(0.5);
            if (!done) return;

            foreach (var s in new[] { sW, sH, sR, sCard, sText, sVis, sAX, sAY }) s.Snap();
            Apply();
            CompositionTarget.Rendering -= Frame;
            rendering = false;
            if (!shown) win.Hide();
        }

        static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);

        void Apply()
        {
            double w = Math.Max(24, sW.X), h = Math.Max(12, sH.X);
            double r = Math.Max(0, Math.Min(sR.X, Math.Min(w, h) / 2));
            bool attached = design < 2;                      // hangs from the top edge of the screen
            double f = design == 0 ? Math.Min(FlareMax, r * 0.6) : 0;      // smooth curve into the edge: Notch only
            double rt = attached ? 0 : r;                    // floating designs are rounded on top too
            pill.Width = w + 2 * f; pill.Height = h;
            content.Margin = new Thickness(f, 0, f, 0);
            shapeFill.Data = MakeShape(w, h, r, f, rt, true);
            shapeLine.Data = design == 0 ? null : MakeShape(w, h, r, f, rt, false);     // Notch has no outline

            double c = Clamp01(sCard.X), t = Clamp01(sText.X);
            card.Opacity = c;
            card.IsHitTestVisible = c > 0.6;
            bar.Opacity = Clamp01(1 - c * 1.8);
            bar.IsHitTestVisible = c < 0.5;
            barText.Opacity = t;
            barArt.Width = barArt.Height = 26 + 8 * t;
            barArt.CornerRadius = new CornerRadius(13 - 4 * t);

            double v = Clamp01(sVis.X);
            win.Opacity = Clamp01(v * 2.5);
            pillShift.Y = -(1 - v) * (h + topGap + 6);     // slides down out of the top edge of the screen
            ApplyRegion();
        }

        /// <summary>
        /// The island outline. The body is f..f+w wide and h tall. f = width of the concave curve into the screen edge (0 = none),
        /// r = bottom corner radius, rt = top corner radius (0 = flat, for designs that hang from the edge).
        /// closed = the filled body (it bleeds slightly above the screen edge); otherwise just the outline to stroke.
        /// </summary>
        internal static StreamGeometry MakeShape(double w, double h, double r, double f, double rt, bool closed)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                double right = w + 2 * f;
                bool floating = rt > 0.01;
                double topY = f > 0 ? f : (floating ? rt : 0);               // where the straight sides start

                if (f > 0)
                {
                    c.BeginFigure(new Point(0, 0), closed, closed);
                    c.ArcTo(new Point(f, f), new Size(f, f), 0, false, SweepDirection.Clockwise, true, true);                // concave curve, left
                }
                else c.BeginFigure(new Point(0, topY), closed, closed || floating);

                c.LineTo(new Point(f, h - r), true, true);
                c.ArcTo(new Point(f + r, h), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);         // bottom-left
                c.LineTo(new Point(f + w - r, h), true, true);
                c.ArcTo(new Point(f + w, h - r), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);     // bottom-right
                c.LineTo(new Point(f + w, topY), true, true);

                if (f > 0)
                    c.ArcTo(new Point(right, 0), new Size(f, f), 0, false, SweepDirection.Clockwise, true, true);            // concave curve, right
                else if (floating)
                {
                    c.ArcTo(new Point(f + w - rt, 0), new Size(rt, rt), 0, false, SweepDirection.Counterclockwise, true, true); // top-right
                    c.LineTo(new Point(f + rt, 0), true, true);
                    c.ArcTo(new Point(0, rt), new Size(rt, rt), 0, false, SweepDirection.Counterclockwise, true, true);         // top-left
                }

                if (closed && !floating)
                {
                    c.LineTo(new Point(right, -3), false, false);
                    c.LineTo(new Point(0, -3), false, false);
                }
            }
            g.Freeze();
            return g;
        }

        // ------------------------------------------------------------------ position and monitors

        void ApplyBounds()
        {
            if (hwnd == IntPtr.Zero) return;
            double sc = Native.ScaleAt(sAX.X, sAY.X + 4);
            curScale = sc;
            int w = (int)Math.Ceiling(winW * sc), h = (int)Math.Ceiling(winH * sc);
            int x = (int)Math.Round(sAX.X - w / 2.0), y = (int)Math.Round(sAY.X);
            Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        /// <summary>Only the island itself takes mouse input; the rest of the fixed-size window is "not there".</summary>
        void ApplyRegion()
        {
            if (hwnd == IntPtr.Zero) return;
            double sc = curScale;
            double left = (winW - pill.Width) / 2, top = topGap + pillShift.Y;
            int l = (int)Math.Floor(left * sc) - 1, t = (int)Math.Max(0, Math.Floor(top * sc));
            int r = (int)Math.Ceiling((left + pill.Width) * sc) + 1, b = (int)Math.Ceiling((top + pill.Height) * sc) + 1;
            if (b <= t) b = t + 1;
            Native.SetWindowRgn(hwnd, Native.CreateRectRgn(l, t, r, b), false);     // Windows owns the region after this call
        }

        public void PlaceOnSavedScreen(bool animate)
        {
            var all = WF.Screen.AllScreens;
            var s = all.FirstOrDefault(x => x.DeviceName == Settings.Monitor) ?? WF.Screen.PrimaryScreen ?? all[0];
            PlaceOnScreen(s, animate);
        }

        void PlaceOnScreen(WF.Screen s, bool animate)
        {
            var wa = s.WorkingArea;
            screenBounds = s.Bounds;
            sAX.T = wa.Left + wa.Width / 2.0;
            sAY.T = wa.Top;
            if (!animate) { sAX.Snap(); sAY.Snap(); ApplyBounds(); }
            Kick();
        }

        /// <summary>Used by the tray menu.</summary>
        public void MoveToScreen(WF.Screen s)
        {
            Settings.Monitor = s.DeviceName; Settings.Save();
            PlaceOnScreen(s, true);
        }

        // ------------------------------------------------------------------ dragging

        void PillDown(object sender, MouseButtonEventArgs e)
        {
            if (e.Handled) return;
            pressed = true; dragging = false;
            Native.GetCursorPos(out startCursor);
            startAX = sAX.X; startAY = sAY.X;
            pill.CaptureMouse();
        }

        void PillMove(object sender, MouseEventArgs e)
        {
            if (!pressed) return;
            Native.GetCursorPos(out var c);
            int dx = c.X - startCursor.X, dy = c.Y - startCursor.Y;
            if (!dragging)
            {
                if (dx * dx + dy * dy < 36) return;          // ignore tiny wobbles so a click is a click
                dragging = true;
                pill.Cursor = Cursors.SizeAll;
            }
            sAX.X = sAX.T = startAX + dx; sAY.X = sAY.T = startAY + dy;
            sAX.V = sAY.V = 0;
            ApplyBounds();
        }

        void PillUp(object sender, MouseButtonEventArgs e)
        {
            if (!pressed) return;
            pill.ReleaseMouseCapture();                      // LostMouseCapture finishes the job
            if (pressed) EndDrag();
        }

        void EndDrag()
        {
            bool wasDragging = dragging;
            pressed = false; dragging = false;
            pill.Cursor = Cursors.Arrow;
            if (!wasDragging) return;
            Native.GetCursorPos(out var c);
            var s = WF.Screen.FromPoint(new System.Drawing.Point(c.X, c.Y));
            MoveToScreen(s);                                 // glide to the top centre of whichever monitor you dropped it on
        }
    }
}
