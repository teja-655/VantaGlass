using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    // The editor and the full-screen standby display use the same 16:9 layout.
    // These layers belong to the app and never replace Windows sign-in controls.
    internal sealed class StandbyArt : Grid
    {
        readonly Border shade = new Border { Background = Brushes.Black };
        readonly StackPanel group = new StackPanel();
        readonly TextBlock main, minutes, calendar, battery;
        readonly bool twentyFour, stack;

        internal StandbyArt(Scene scene, Options options, Brush image)
        {
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            UseLayoutRounding = false;
            Background = image;
            ClipToBounds = true;
            Children.Add(shade);
            Color tint = ClockArt.Accent(options.Tint(scene));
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
        readonly Scene scene;
        readonly Options preferences;
        readonly StandbyArt art;
        MediaElement video;
        Point origin;
        bool closed, unavailable, listening;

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
            Loaded += delegate {
                origin = Mouse.GetPosition(this);
                SystemEvents.SessionSwitch += SessionChanged;
                listening = true;
                Refresh(null, EventArgs.Empty);
                timer.Start();
            };
            Closed += delegate {
                closed = true;
                timer.Stop();
                timer.Tick -= Refresh;
                if (listening) SystemEvents.SessionSwitch -= SessionChanged;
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

        void Refresh(object sender, EventArgs e)
        {
            if (closed) return;
            var info = Forms.SystemInformation.PowerStatus;
            bool onBattery = info.PowerLineStatus == Forms.PowerLineStatus.Offline;
            var flags = info.BatteryChargeStatus;
            var value = info.BatteryLifePercent;
            bool battery = flags != Forms.BatteryChargeStatus.Unknown &&
                (flags & Forms.BatteryChargeStatus.NoSystemBattery) == 0 && value >= 0 && value <= 1;
            string power = battery ? Math.Round(value * 100) + (onBattery ? "%   ·   Battery" : "%   ·   Plugged in") : "";
            art.Update(DateTime.Now, power);
            if (unavailable || preferences.StillLock || !scene.Video ||
                (onBattery && preferences.Battery == "Pause"))
            {
                StopVideo();
                return;
            }
            if (video == null) StartVideo();
            double rate = onBattery && preferences.Battery == "Half" ? .5 : 1;
            if (video != null && video.SpeedRatio != rate) video.SpeedRatio = rate;
        }

        void StartVideo()
        {
            if (!scene.Available) { unavailable = true; return; }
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
            catch (Exception) { unavailable = true; StopVideo(); }
        }

        void ShowFrame(object sender, RoutedEventArgs e)
        {
            if (video != null && sender == video) video.Opacity = 1;
        }

        void Loop(object sender, RoutedEventArgs e)
        {
            if (video == null || sender != video) return;
            try { video.Position = TimeSpan.Zero; video.Play(); }
            catch (Exception) { unavailable = true; StopVideo(); }
        }

        void Failed(object sender, ExceptionRoutedEventArgs e)
        {
            if (sender == video) { unavailable = true; StopVideo(); }
        }

        void StopVideo()
        {
            if (video == null) return;
            var old = video;
            video = null;
            old.MediaOpened -= ShowFrame;
            old.MediaFailed -= Failed;
            old.MediaEnded -= Loop;
            old.Close();
            art.Children.Remove(old);
        }
    }
}
