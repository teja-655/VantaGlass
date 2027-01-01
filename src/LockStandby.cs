using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    public sealed partial class Options
    {
        internal static readonly string[] Atmospheres = { "None", "Embers", "Snow", "Fireflies" };
        string atmosphere = "None";
        public string StandbyAtmosphere { get { return atmosphere; } set { atmosphere = Safe(value, Atmospheres); } }
    }

    // The seeded preview only moves during playback or a timed editor preview.
    internal sealed class StandbyParticles : FrameworkElement
    {
        struct Particle { internal double X, Y, Rate, Phase, Radius; }
        readonly Particle[] points;
        readonly bool snow, fireflies;
        readonly Brush glow, core;
        double seconds;

        internal StandbyParticles(string kind, Color tint)
        {
            IsHitTestVisible = false;
            ClipToBounds = true;
            snow = kind == "Snow";
            fireflies = kind == "Fireflies";
            Color color = snow ? Color.FromRgb(200, 228, 255) :
                fireflies ? ClockArt.Mix(tint, Color.FromRgb(255, 236, 148), .68) : Color.FromRgb(255, 101, 54);
            glow = new RadialGradientBrush(Color.FromArgb(134, color.R, color.G, color.B),
                Color.FromArgb(0, color.R, color.G, color.B));
            glow.Freeze();
            core = ClockArt.Brush(ClockArt.Mix(color, Colors.White, .43));
            var generator = new Random(2679);
            points = new Particle[fireflies ? 38 : 86];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Particle { X = generator.NextDouble(), Y = generator.NextDouble(),
                    Phase = generator.NextDouble() * 2 * Math.PI, Rate = .5 + generator.NextDouble(),
                    Radius = .65 + 1.65 * generator.NextDouble() };
        }

        internal void Advance(double time) { seconds = time; InvalidateVisual(); }

        protected override void OnRender(DrawingContext drawing)
        {
            double scale = Math.Min(ActualWidth / 1280, ActualHeight / 720);
            if (scale <= 0) return;
            foreach (var p in points)
            {
                double t = p.Rate * seconds, wave = t + p.Phase;
                double y = fireflies ? .34 + p.Y * .64 + .034 * Math.Cos(wave * .6) :
                    p.Y + t * (snow ? .034 : -.055);
                y -= Math.Floor(y);
                double x = p.X + Math.Sin(wave * .64) * (fireflies ? .038 : .015);
                double fade = Math.Min(1, Math.Min(y, 1 - y) * 11);
                if (!snow && !fireflies) fade *= .26 + y * .74;
                double radius = p.Radius * scale;
                var center = new Point(x * ActualWidth, y * ActualHeight);
                drawing.PushOpacity(fade * (snow ? .65 : .57 + .39 * Math.Sin(wave * 1.7)));
                double halo = radius * (fireflies ? 7 : snow ? 2.7 : 4);
                drawing.DrawEllipse(glow, null, center, halo, halo);
                drawing.DrawEllipse(core, null, center, radius * (snow || fireflies ? 1 : .64), radius);
                drawing.Pop();
            }
        }
    }

    internal sealed class StandbyPlayback
    {
        int failures, waiting, stalled, healthy;
        TimeSpan previous;
        internal static double Rate(Options o, bool battery)
        {
            if (!battery) return 1;
            if (o.OnlyPlugged || o.Battery == "Pause") return 0;
            return o.Battery == "Half" ? .5 : 1;
        }
        internal void Reset() { failures = waiting = stalled = healthy = 0; previous = TimeSpan.Zero; }
        internal bool Ready()
        {
            if (waiting > 0) { waiting--; return false; }
            return failures < 4;
        }
        internal void Failed()
        {
            failures++;
            waiting = failures == 1 ? 2 : failures == 2 ? 6 : 18;
            previous = TimeSpan.Zero;
            healthy = stalled = 0;
        }
        internal bool Stalled(TimeSpan position)
        {
            if (position == previous) return ++stalled >= 8;
            previous = position;
            stalled = 0;
            if (++healthy >= 15) failures = 0;
            return false;
        }
    }

    // The editor and the full-screen standby display use the same 16:9 layout.
    // These layers belong to the app and never replace Windows sign-in controls.
    internal sealed class StandbyArt : Grid
    {
        readonly Border shade = new Border { Background = Brushes.Black };
        readonly StackPanel group = new StackPanel();
        readonly TextBlock main, minutes, calendar, battery;
        readonly bool twentyFour, stack;
        internal readonly StandbyParticles Particles;

        internal StandbyArt(Scene scene, Options options, Brush image)
        {
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            UseLayoutRounding = false;
            Background = image;
            ClipToBounds = true;
            Color tint = ClockArt.Accent(options.Tint(scene));
            if (options.StandbyAtmosphere != "None")
            {
                Particles = new StandbyParticles(options.StandbyAtmosphere, tint);
                Children.Add(Particles);
            }
            Children.Add(shade);
            var signal = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .57));
            var accent = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .25));
            twentyFour = options.TwentyFour;
            stack = options.LockFace == "Stack";
            bool cinema = options.LockFace == "Cinema", classic = options.LockFace == "Classic";
            bool left = stack || classic;
            var face = new Grid { Width = 1280, Height = 720 };
            var frame = new Viewbox { Stretch = Stretch.Uniform, Child = face };
            Children.Add(frame);
            var alignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            var position = cinema ? VerticalAlignment.Top : classic ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            var safe = new Viewbox { HorizontalAlignment = alignment, VerticalAlignment = position,
                Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
                Margin = left ? new Thickness(86, 55, 80, 88) : new Thickness(55, 78, 55, 72), Child = group };
            face.Children.Add(safe);
            group.Effect = ClockArt.Shadow(14);
            main = ClockArt.Label("", cinema ? 114 : stack ? 106 : classic ? 93 : 82, Brushes.White);
            main.FontWeight = cinema ? FontWeights.SemiBold : stack ? FontWeights.Bold : FontWeights.Light;
            if (cinema) main.Foreground = ClockArt.Brush(ClockArt.Mix(Colors.White, tint, .05));
            minutes = ClockArt.Label("", 106, accent);
            minutes.FontWeight = FontWeights.Bold;
            minutes.Margin = new Thickness(0, -43, 0, 0);
            calendar = ClockArt.Label("", cinema ? 21 : 24, cinema ? signal : Brushes.White);
            battery = ClockArt.Label("", 16, signal);
            battery.Margin = new Thickness(0, 13, 0, 0);
            foreach (var text in new[] { main, minutes, calendar, battery })
                text.HorizontalAlignment = alignment;
            if (cinema && options.LockDate) group.Children.Add(calendar);
            if (options.LockTime)
            {
                group.Children.Add(main);
                if (stack) group.Children.Add(minutes);
            }
            if (!cinema && options.LockDate) group.Children.Add(calendar);
            if (options.LockPower) group.Children.Add(battery);
            if (classic && group.Children.Count != 0)
            {
                group.Children.Insert(0, new Border { Width = 52, Height = 4, Margin = new Thickness(0, 0, 0, 5),
                    Background = accent, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2) });
            }
            Tune(options);
        }

        internal void Tune(Options options)
        {
            shade.Opacity = options.LockShade / 100.0;
            double amount = options.LockSize / 100.0;
            group.LayoutTransform = new ScaleTransform(amount, amount);
        }

        internal void Update(DateTime now, string power)
        {
            var culture = CultureInfo.CurrentCulture;
            main.Text = now.ToString(stack ? (twentyFour ? "HH" : "hh") : (twentyFour ? "HH:mm" : "h:mm tt"), culture);
            minutes.Text = now.ToString(twentyFour ? "mm" : "mm tt", culture);
            calendar.Text = now.ToString("dddd, d MMMM", culture);
            battery.Text = power;
            battery.Visibility = String.IsNullOrEmpty(power) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    internal sealed class LiveStandby : Window
    {
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer motion = new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch elapsed = new Stopwatch();
        readonly StandbyPlayback playback = new StandbyPlayback();
        readonly Scene scene;
        readonly Options preferences;
        readonly StandbyArt art;
        MediaElement video;
        Point origin;
        double rate, animationTime;
        bool closed, listening;

        internal LiveStandby(Scene s, Options o)
        {
            scene = s;
            preferences = o;
            Title = "VantaGlass standby";
            WindowStyle = WindowStyle.None;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ResizeMode = ResizeMode.NoResize;
            Left = Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
            ShowInTaskbar = false;
            Topmost = true;
            Cursor = Cursors.None;
            Background = ClockArt.Brush(ClockArt.Ink);
            Content = art = new StandbyArt(scene, o, ReadPoster(s.Poster));
            art.Update(DateTime.Now, "");
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Refresh;
            motion.Tick += Animate;
            Loaded += delegate {
                origin = Mouse.GetPosition(this);
                SystemEvents.SessionSwitch += SessionChanged;
                SystemEvents.PowerModeChanged += PowerChanged;
                listening = true;
                Refresh(null, EventArgs.Empty);
                timer.Start();
            };
            Closed += delegate {
                closed = true;
                timer.Stop();
                timer.Tick -= Refresh;
                motion.Stop();
                motion.Tick -= Animate;
                if (listening)
                {
                    SystemEvents.SessionSwitch -= SessionChanged;
                    SystemEvents.PowerModeChanged -= PowerChanged;
                }
                StopVideo();
            };
            Deactivated += delegate { if (IsLoaded) Dismiss(); };
            PreviewMouseMove += delegate(object sender, MouseEventArgs args) {
                if (IsLoaded && (args.GetPosition(this) - origin).Length > 4) Dismiss();
            };
            PreviewMouseDown += delegate { Dismiss(); };
            PreviewMouseWheel += delegate { Dismiss(); };
            PreviewTouchDown += delegate { Dismiss(); };
            PreviewKeyDown += delegate { Dismiss(); };
        }

        static Brush ReadPoster(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 1920;
                    image.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    return new ImageBrush(image) { Stretch = Stretch.UniformToFill };
                }
            }
            catch (Exception) { /* A removed drive or unsupported picture leaves the dark clock visible. */ }
            return ClockArt.Brush(ClockArt.Ink);
        }

        void SessionChanged(object sender, SessionSwitchEventArgs args)
        {
            if (args.Reason == SessionSwitchReason.SessionLock || args.Reason == SessionSwitchReason.SessionLogoff)
                Dispatcher.BeginInvoke(new Action(Dismiss));
        }

        void Dismiss() { if (!closed) { closed = true; Close(); } }

        void PowerChanged(object sender, PowerModeChangedEventArgs args)
        {
            if (args.Mode != PowerModes.Resume) return;
            Dispatcher.BeginInvoke(new Action(delegate {
                if (closed) return;
                elapsed.Restart();
                StopVideo();
                playback.Reset();
                Refresh(null, EventArgs.Empty);
            }));
        }

        void Animate(object sender, EventArgs args)
        {
            animationTime += elapsed.Elapsed.TotalSeconds * rate;
            elapsed.Restart();
            art.Particles.Advance(animationTime);
        }

        void Refresh(object sender, EventArgs e)
        {
            if (closed) return;
            bool onBattery;
            string power = CurrentPower(out onBattery);
            RefreshPower(onBattery, power);
        }
        internal static string CurrentPower(out bool onBattery)
        {
            var info = Forms.SystemInformation.PowerStatus;
            onBattery = info.PowerLineStatus == Forms.PowerLineStatus.Offline;
            var flags = info.BatteryChargeStatus;
            var value = info.BatteryLifePercent;
            bool battery = flags != Forms.BatteryChargeStatus.Unknown &&
                (flags & Forms.BatteryChargeStatus.NoSystemBattery) == 0 && value >= 0 && value <= 1;
            return battery ? Math.Round(value * 100) + (onBattery ? "%   ·   Battery" : "%   ·   Plugged in") : "";
        }

        // The media check can feed a power transition without touching the machine's power plan.
        internal void RefreshPower(bool onBattery, string power)
        {
            if (closed) return;
            art.Update(DateTime.Now, power);
            rate = StandbyPlayback.Rate(preferences, onBattery);
            if (art.Particles != null)
            {
                if (rate == 0) { motion.Stop(); elapsed.Reset(); }
                else
                {
                    motion.Interval = TimeSpan.FromMilliseconds(onBattery ? 85 : 42);
                    if (!motion.IsEnabled) { elapsed.Restart(); motion.Start(); }
                }
            }
            if (preferences.StillLock || !scene.Video || rate == 0)
            {
                playback.Reset();
                StopVideo();
                return;
            }
            if (video == null && playback.Ready()) StartVideo();
            try
            {
                if (video != null && video.SpeedRatio != rate) video.SpeedRatio = rate;
                if (video != null && playback.Stalled(video.Position)) Recover();
            }
            catch (InvalidOperationException) { Recover(); }
        }

        void Recover()
        {
            playback.Failed();
            StopVideo();
        }

        void StartVideo()
        {
            if (!scene.Available) { playback.Failed(); return; }
            try
            {
                video = new MediaElement {
                    IsMuted = true, Volume = 0, IsHitTestVisible = false, Opacity = 0,
                    Stretch = Stretch.UniformToFill, LoadedBehavior = MediaState.Manual,
                    UnloadedBehavior = MediaState.Close
                };
                video.MediaFailed += Failed;
                video.MediaEnded += Loop;
                video.MediaOpened += ShowFrame;
                art.Children.Insert(0, video);
                video.Source = new Uri(Path.GetFullPath(scene.Media), UriKind.Absolute);
                video.Play();
            }
            catch (Exception) { Recover(); }
        }

        void ShowFrame(object sender, RoutedEventArgs e)
        {
            if (video == null || sender != video) return;
            if (!video.HasVideo) { Recover(); return; }
            video.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) {
                BeginTime = TimeSpan.FromMilliseconds(120) });
        }

        void Loop(object sender, RoutedEventArgs e)
        {
            if (video == null || sender != video) return;
            try { video.Position = TimeSpan.Zero; video.Play(); }
            catch (Exception) { Recover(); }
        }

        void Failed(object sender, ExceptionRoutedEventArgs e)
        {
            if (sender == video) Recover();
        }

        void StopVideo()
        {
            if (video == null) return;
            var old = video;
            video = null;
            old.MediaOpened -= ShowFrame;
            old.MediaFailed -= Failed;
            old.MediaEnded -= Loop;
            try { old.Close(); }
            catch (InvalidOperationException) { /* Decoder has already closed after a media failure. */ }
            art.Children.Remove(old);
        }
    }
}
