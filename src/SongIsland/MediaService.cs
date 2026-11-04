using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace SongIsland
{
    /// <summary>What is playing right now.</summary>
    sealed class MediaInfo
    {
        public bool HasTrack, Playing, Stopped, CanPrev, CanNext, CanSeek;
        public string Title = "", Artist = "", AppId = "";
        public ImageSource Art;
        public TimeSpan Duration, BasePosition;
        public DateTimeOffset Stamp = DateTimeOffset.UtcNow;
        public double Rate = 1.0;

        public string Key => AppId + "|" + Title + "|" + Artist;

        /// <summary>Current position, extrapolated from the last update while playing.</summary>
        public TimeSpan Position()
        {
            var p = BasePosition;
            if (Playing) p += TimeSpan.FromSeconds(Math.Max(0, (DateTimeOffset.UtcNow - Stamp).TotalSeconds) * Rate);
            if (p < TimeSpan.Zero) p = TimeSpan.Zero;
            if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
            return p;
        }
    }

    /// <summary>
    /// Wraps the Windows "System Media Transport Controls" - the same thing the volume flyout and lock screen use.
    /// Spotify, Apple Music, browsers, VLC and most players publish themselves there.
    /// </summary>
    sealed class MediaService
    {
        static readonly string[] BrowserApps =
            { "chrome", "msedge", "edge", "brave", "firefox", "opera", "vivaldi", "arc", "zen", "chromium", "iexplore", "yandex", "duckduckgo" };

        enum Kind { Spotify, Apple, Browser, Other }

        static Kind Classify(GlobalSystemMediaTransportControlsSession s)
        {
            string id = (s.SourceAppUserModelId ?? "").ToLowerInvariant();
            if (id.Contains("spotify")) return Kind.Spotify;
            if (id.Contains("applemusic") || id.Contains("itunes")) return Kind.Apple;
            if (BrowserApps.Any(id.Contains)) return Kind.Browser;
            return Kind.Other;
        }

        readonly Dispatcher disp;
        GlobalSystemMediaTransportControlsSessionManager mgr;
        GlobalSystemMediaTransportControlsSession cur;
        readonly HashSet<object> hooked = new HashSet<object>();
        int pending, gen, artRetries;
        string lastKey = "";
        ImageSource lastArt;

        MediaInfo real = new MediaInfo();
        MediaInfo previewInfo;
        DateTime previewUntil;

        /// <summary>What is shown: the real song, or a pretend one while Settings is previewing a design.</summary>
        public MediaInfo Info => previewInfo != null && DateTime.UtcNow < previewUntil ? previewInfo : real;
        public bool IsDemo { get; private set; }
        /// <summary>True when a real music app has a song loaded (as opposed to the pretend preview song).</summary>
        public bool HasRealTrack => real.HasTrack;
        public event Action Changed;

        /// <summary>Shows a pretend song for a few seconds so a design can be judged with nothing playing.</summary>
        public void BeginPreview(double seconds)
        {
            previewInfo = MakeDemoInfo(false);
            previewUntil = DateTime.UtcNow.AddSeconds(seconds);
            Changed?.Invoke();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds + 0.3) };
            t.Tick += (s, e) => { t.Stop(); if (DateTime.UtcNow >= previewUntil) { previewInfo = null; Changed?.Invoke(); } };
            t.Start();
        }

        public MediaService(Dispatcher d) { disp = d; }

        // ---------------------------------------------------------------- real sessions

        public async void Start()
        {
            try
            {
                mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                mgr.SessionsChanged += (a, b) => Queue();
                mgr.CurrentSessionChanged += (a, b) => Queue();
                Queue();
            }
            catch (Exception ex) { Log.Write("Media session manager failed: " + ex); }
        }

        void Queue()
        {
            if (Interlocked.Exchange(ref pending, 1) == 1) return;
            disp.BeginInvoke(new Action(async () =>
            {
                await Task.Delay(120);                      // apps fire a burst of events on every track change
                Interlocked.Exchange(ref pending, 0);
                await RefreshAsync();
            }));
        }

        void Hook()
        {
            foreach (var s in mgr.GetSessions())
            {
                if (!hooked.Add(s)) continue;
                s.MediaPropertiesChanged += (a, b) => Queue();
                s.PlaybackInfoChanged += (a, b) => Queue();
                s.TimelinePropertiesChanged += (a, b) => Queue();
            }
        }

        /// <summary>Which kinds of apps the user wants to see (Settings → What to show).</summary>
        static bool IsSupported(GlobalSystemMediaTransportControlsSession s)
        {
            switch (Classify(s))
            {
                case Kind.Spotify: return Settings.SrcSpotify;
                case Kind.Apple: return Settings.SrcApple;
                case Kind.Browser: return Settings.SrcBrowsers;
                default: return Settings.SrcOthers;
            }
        }

        static int Priority(GlobalSystemMediaTransportControlsSession s) => Classify(s) == Kind.Spotify || Classify(s) == Kind.Apple ? 0 : 1;

        GlobalSystemMediaTransportControlsSession Pick()
        {
            // music apps win over browsers and other players when several are active
            var all = mgr.GetSessions().Where(IsSupported).OrderBy(Priority).ToList();
            if (all.Count == 0) return null;

            var playing = all.FirstOrDefault(s => s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
            if (playing != null) return playing;

            var c = mgr.GetCurrentSession();
            if (c != null && all.Contains(c)) return c;
            return all[0];
        }

        /// <summary>Settings changed (e.g. which apps to show): look again.</summary>
        public void Reselect() { if (!IsDemo) Queue(); }

        async Task RefreshAsync()
        {
            if (IsDemo || mgr == null) return;
            int my = ++gen;
            try
            {
                Hook();
                var s = Pick();
                cur = s;
                var info = new MediaInfo();
                if (s != null)
                {
                    var pb = s.GetPlaybackInfo();
                    var tl = s.GetTimelineProperties();
                    var st = pb.PlaybackStatus;
                    info.AppId = s.SourceAppUserModelId ?? "";
                    info.Playing = st == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                    info.Stopped = st == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped || st == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;
                    info.CanPrev = pb.Controls.IsPreviousEnabled;
                    info.CanNext = pb.Controls.IsNextEnabled;
                    info.CanSeek = pb.Controls.IsPlaybackPositionEnabled;
                    info.Rate = pb.PlaybackRate ?? 1.0;
                    info.Duration = tl.EndTime - tl.StartTime;
                    info.BasePosition = tl.Position - tl.StartTime;
                    info.Stamp = tl.LastUpdatedTime;

                    var p = await s.TryGetMediaPropertiesAsync();
                    info.Title = (p.Title ?? "").Trim();
                    info.Artist = string.IsNullOrWhiteSpace(p.Artist) ? (p.AlbumArtist ?? "").Trim() : p.Artist.Trim();
                    info.HasTrack = info.Title.Length > 0;

                    string key = info.Key;
                    if (key == lastKey && lastArt != null) info.Art = lastArt;
                    else
                    {
                        if (key != lastKey) artRetries = 0;
                        ImageSource art = null;
                        if (p.Thumbnail != null)
                        {
                            try { art = await LoadArt(p.Thumbnail); } catch { }
                        }
                        lastKey = key; lastArt = art; info.Art = art;
                        // Some apps publish the cover a moment after the title: look again shortly.
                        if (art == null && info.HasTrack && artRetries++ < 3)
                            _ = Task.Delay(1500).ContinueWith(_ => Queue());
                    }
                }
                if (my != gen) return;                      // a newer refresh is already running
                real = info;
                Changed?.Invoke();
            }
            catch (Exception ex) { Log.Write("Refresh failed: " + ex.Message); }
        }

        static async Task<ImageSource> LoadArt(IRandomAccessStreamReference r)
        {
            using (var ras = await r.OpenReadAsync())
            {
                var ms = new MemoryStream();
                using (var s = ras.AsStreamForRead()) await s.CopyToAsync(ms);
                if (ms.Length == 0) return null;
                ms.Position = 0;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 256;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }

        /// <summary>One line per media session; used by --probe to see what Windows knows about.</summary>
        public async Task<string> DescribeAsync()
        {
            var sb = new StringBuilder();
            try
            {
                if (mgr == null) mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                var list = mgr.GetSessions();
                sb.AppendLine("Sessions: " + list.Count);
                foreach (var s in list)
                {
                    var pb = s.GetPlaybackInfo();
                    string t = "?";
                    try { var p = await s.TryGetMediaPropertiesAsync(); t = p.Title + " - " + p.Artist + (p.Thumbnail != null ? " [art]" : " [no art]"); } catch { }
                    sb.AppendLine($"  {s.SourceAppUserModelId}  {pb.PlaybackStatus}  {t}  supported={IsSupported(s)}");
                }
            }
            catch (Exception ex) { sb.AppendLine("Failed: " + ex); }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- commands

        public async void TogglePlayPause()
        {
            if (IsDemo)
            {
                Info.BasePosition = Info.Position(); Info.Stamp = DateTimeOffset.UtcNow; Info.Playing = !Info.Playing;
                Changed?.Invoke();
                return;
            }
            var s = cur; if (s == null) return;
            try
            {
                // Update the screen right away; the app's confirmation arrives a moment later.
                Info.BasePosition = Info.Position(); Info.Stamp = DateTimeOffset.UtcNow; Info.Playing = !Info.Playing;
                Changed?.Invoke();
                await s.TryTogglePlayPauseAsync();
            }
            catch (Exception ex) { Log.Write("Play/pause failed: " + ex.Message); }
        }

        public async void Next()
        {
            if (IsDemo) return;
            try { if (cur != null) await cur.TrySkipNextAsync(); } catch (Exception ex) { Log.Write("Next failed: " + ex.Message); }
        }

        public async void Previous()
        {
            if (IsDemo) return;
            try { if (cur != null) await cur.TrySkipPreviousAsync(); } catch (Exception ex) { Log.Write("Previous failed: " + ex.Message); }
        }

        public async void SeekTo(TimeSpan pos)
        {
            Info.BasePosition = pos; Info.Stamp = DateTimeOffset.UtcNow;
            if (IsDemo) return;
            try { if (cur != null) await cur.TryChangePlaybackPositionAsync(pos.Ticks); } catch (Exception ex) { Log.Write("Seek failed: " + ex.Message); }
        }

        // ---------------------------------------------------------------- demo (for screenshots and trying the look)

        public void StartDemo(bool paused = false)
        {
            IsDemo = true;
            real = MakeDemoInfo(paused);
            Changed?.Invoke();
        }

        static MediaInfo MakeDemoInfo(bool paused) => new MediaInfo
        {
            HasTrack = true, Playing = !paused, CanPrev = true, CanNext = true, CanSeek = true,
            Title = "Midnight City", Artist = "M83", AppId = "demo",
            Duration = TimeSpan.FromSeconds(243), BasePosition = TimeSpan.FromSeconds(72), Stamp = DateTimeOffset.UtcNow,
            Art = MakeDemoArt(),
        };

        static ImageSource MakeDemoArt()
        {
            const int n = 256;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var bg = new LinearGradientBrush(Color.FromRgb(88, 28, 135), Color.FromRgb(251, 113, 133), 45);
                bg.GradientStops.Insert(1, new GradientStop(Color.FromRgb(219, 39, 119), 0.5));
                dc.DrawRectangle(bg, null, new Rect(0, 0, n, n));
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, 255, 214, 102)), null, new Point(190, 70), 70, 70);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)), null, new Point(60, 200), 90, 90);
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(120, 20, 8, 40)), null, new Rect(0, 170, n, 86));
            }
            var rtb = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }
    }
}
