using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    // Owns one child of Explorer on the primary display. All WPF state stays on
    // the creating dispatcher. A stopped engine has no timer or static event hooks.
    internal sealed class WallpaperEngine : IDisposable
    {
        readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        readonly DispatcherTimer check = new DispatcherTimer(DispatcherPriority.Background);
        WallpaperNative desktop;
        HwndSource host;
        MediaElement player;
        Grid canvas;
        string file, poster;
        int screenIndex;
        Options settings=new Options();
        GifLoop gif;
        bool secondary,forcedPause,still;
        internal void Configure(Options value,int monitor,bool silent,bool blocked)
        {
            bool reattach=screenIndex!=monitor || (still!=value.AlwaysStill && String.Equals(Path.GetExtension(file),".gif",StringComparison.OrdinalIgnoreCase));
            still=value.AlwaysStill;
            settings=value;screenIndex=monitor;secondary=silent;forcedPause=blocked;
            if(reattach && file!=null){Reload();return;}
            if(canvas!=null)
                foreach(FrameworkElement layer in canvas.Children)ColorGrade.Apply(layer,value,(int)canvas.ActualWidth,(int)canvas.ActualHeight);
            ApplyPolicy();
        }
        string battery = "Half";
        bool pauseCovered = true, paused, locked, sleeping, disposed, subscribed;
        bool hasImage, opened, playing, retriedStall;
        int hostAttempts, stalledSamples;
        IntPtr requestedShell;
        TimeSpan previous;

        public string Status { get; private set; }
        public bool IsActive
        {
            get { return host != null && !host.IsDisposed && host.Handle != IntPtr.Zero; }
        }

        public WallpaperEngine()
        {
            Status = "Off";
            check.Interval = TimeSpan.FromSeconds(2);
            check.Tick += OnTick;
        }

        public static bool IsVideo(string path)
        {
            switch ((Path.GetExtension(path) ?? "").ToLowerInvariant())
            {
                case ".mp4": case ".m4v": case ".wmv": case ".mov": case ".avi": case ".webm": case ".mkv": return true;
                default: return false;
            }
        }

        public void Play(string mediaPath, string posterPath)
        {
            dispatcher.VerifyAccess();
            if (disposed) throw new ObjectDisposedException("WallpaperEngine");
            if (String.IsNullOrEmpty(mediaPath) || !File.Exists(mediaPath))
            {
                Status = IsActive ? "File missing. Previous wallpaper kept." : "File missing";
                return;
            }
            string full = Path.GetFullPath(mediaPath);
            if (IsActive && file == full && poster == posterPath) return;
            file = full;
            poster = posterPath;
            Subscribe();
            hostAttempts = 0;
            retriedStall = false;
            requestedShell = IntPtr.Zero;
            Attach();
        }

        public void Stop()
        {
            dispatcher.VerifyAccess();
            Unsubscribe();
            ReleaseSurface();
            file = poster = null;
            locked = sleeping = false;
            Status = "Off";
        }

        public void Reload()
        {
            dispatcher.VerifyAccess();
            if (disposed || file == null) return;
            hostAttempts = 0;
            retriedStall = false;
            requestedShell = IntPtr.Zero;
            Attach();
        }

        public void SetPolicy(string battery, bool pauseCovered, bool userPaused)
        {
            dispatcher.VerifyAccess();
            this.battery = battery;
            this.pauseCovered = pauseCovered;
            paused = userPaused;
            ApplyPolicy();
        }

        void Subscribe()
        {
            if (subscribed) return;
            SystemEvents.SessionSwitch += OnSession;
            SystemEvents.PowerModeChanged += OnPower;
            SystemEvents.DisplaySettingsChanged += OnDisplay;
            subscribed = true;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            SystemEvents.SessionSwitch -= OnSession;
            SystemEvents.PowerModeChanged -= OnPower;
            SystemEvents.DisplaySettingsChanged -= OnDisplay;
            subscribed = false;
        }

        void Send(Action action)
        {
            if (!dispatcher.HasShutdownStarted)
                dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate {
                    if (!disposed && subscribed) action();
                }));
        }

        void OnSession(object sender, SessionSwitchEventArgs e)
        {
            Send(delegate {
                switch (e.Reason)
                {
                    case SessionSwitchReason.SessionLock:
                    case SessionSwitchReason.ConsoleDisconnect:
                    case SessionSwitchReason.RemoteDisconnect: locked = true; break;
                    case SessionSwitchReason.SessionUnlock:
                    case SessionSwitchReason.ConsoleConnect:
                    case SessionSwitchReason.RemoteConnect: locked = false; break;
                }
                ApplyPolicy();
            });
        }

        void OnPower(object sender, PowerModeChangedEventArgs e)
        {
            Send(delegate {
                if (e.Mode == PowerModes.Suspend) sleeping = true;
                if (e.Mode == PowerModes.Resume) sleeping = false;
                ApplyPolicy();
            });
        }

        void OnDisplay(object sender, EventArgs e)
        {
            Send(delegate {
                if (file == null) return;
                if (!IsActive || !desktop.Present(host.Handle,screenIndex)) Reload();
                else ApplyPolicy();
            });
        }

        void Attach()
        {
            ReleaseSurface();
            try
            {
                desktop = WallpaperNative.Locate(ref requestedShell);
                if (desktop == null) { WaitForExplorer(); return; }
                host = desktop.Create();
                host.SizeToContent = SizeToContent.Manual;
                canvas = new Grid { ClipToBounds = true, Background = Brushes.Black, IsHitTestVisible = false };
                host.RootVisual = canvas;
                if (!desktop.Present(host.Handle,screenIndex)) { WaitForExplorer(); return; }
                hostAttempts = 0;
                bool video = IsVideo(file);
                hasImage = PutImage(video ? poster : file);
                if(hasImage && settings.Fade && settings.FadeTime>0){
                    canvas.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.12,1,TimeSpan.FromMilliseconds(settings.FadeTime)));
                }
                if (!video && !hasImage)
                {
                    ReleaseSurface();
                    Status = "Unable to open image";
                    return;
                }
                Status = "Still image";
                if(video)LoadMovie();
                else if(Path.GetExtension(file).ToLowerInvariant()==".gif"&&!settings.AlwaysStill){
                    try{
                        gif=new GifLoop(file,(Image)canvas.Children[0]);ApplyPolicy();
                    }catch(Exception){Status="GIF unavailable. Showing still.";}
                }
                if (IsActive) check.Start();
            }
            catch (Exception)
            {
                // A host may disappear between discovery and child creation.
                if (player != null) VideoUnavailable();
                else WaitForExplorer();
            }
        }

        bool PutImage(string path)
        {
            if (String.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            try
            {
                var source = new BitmapImage();
                source.BeginInit();
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                source.UriSource = new Uri(Path.GetFullPath(path));
                source.EndInit();
                source.Freeze();
                var image=new Image{Source=source};
                ColorGrade.Apply(image,settings,source.PixelWidth,source.PixelHeight);
                canvas.Children.Add(image);
                return true;
            }
            catch (Exception) { return false; }
        }

        void LoadMovie()
        {
            player = new MediaElement {
                LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close,
                Stretch = Stretch.UniformToFill, IsMuted = true, Volume = 0,
                // Put the outermost decoder rows just beyond the desktop edge.
                // This masks thin edge artifacts without inspecting the screen.
                Margin = new Thickness(-3), Opacity = 0, ScrubbingEnabled = true
            };
            player.MediaOpened += Opened;
            player.MediaFailed += Failed;
            player.MediaEnded += Ended;
            ColorGrade.Apply(player,settings,1920,1080);
            canvas.Children.Add(player);
            player.Source = new Uri(file);
            Status = "Opening video";
            // Pause at frame zero while the decoder opens, then honor the current policy.
            player.Pause();
        }

        void Opened(object sender, RoutedEventArgs args)
        {
            if (sender != player) return;
            if (!player.HasVideo) { VideoUnavailable(); return; }
            opened = true;
            ApplyPolicy();
        }

        void Failed(object sender, ExceptionRoutedEventArgs args)
        {
            args.Handled = true;
            if (sender == player) VideoUnavailable();
        }

        void Ended(object sender, RoutedEventArgs args)
        {
            if (sender != player) return;
            try
            {
                player.Position = TimeSpan.Zero;
                playing = false;
                stalledSamples = 0;
                ApplyPolicy();
            }
            catch (Exception) { VideoUnavailable(); }
        }

        void VideoUnavailable()
        {
            if (hasImage)
            {
                ClosePlayer();
                Status = "Video unavailable. Showing poster.";
                if (IsActive) check.Start();
            }
            else
            {
                ReleaseSurface();
                Status = "Unable to play this video. Try H.264 MP4.";
            }
        }

        internal static string HoldReason(bool manual, bool inactive, bool onBattery, string mode, bool covered)
        {
            if (manual) return "Paused";
            if (inactive) return "Paused while locked or asleep";
            if (onBattery && mode == "Pause") return "Paused on battery";
            return covered ? "Paused while covered" : null;
        }

        internal static double PlaybackRate(bool onBattery, string mode)
        {
            return onBattery && mode == "Half" ? 0.5 : 1.0;
        }

        void ApplyPolicy()
        {
            if(!IsActive || (gif==null && (!opened||player==null)))return;
            try
            {
                bool mobile = Forms.SystemInformation.PowerStatus.PowerLineStatus == Forms.PowerLineStatus.Offline;
                bool hidden=desktop.Covered(screenIndex);
                bool full=Foreground.Full();
                string hold = HoldReason(paused, sleeping || locked, mobile, battery,pauseCovered && hidden);
                if(hold==null && forcedPause)hold="Paused for app";
                if(hold==null && settings.PauseFull && full)hold="Paused in full screen";
                if(hold==null && settings.OnlyPlugged && mobile)hold="Waiting for AC";
                double speed=PlaybackRate(mobile,battery)*settings.Speed/100d;
                if(gif!=null){
                    gif.Set(hold==null,speed);Status=hold??"Playing GIF";return;
                }
                player.Volume=settings.Volume/100d;
                player.IsMuted=settings.Muted||secondary||(settings.MuteFull&&full);
                if (hold != null)
                {
                    if (playing) player.Pause();
                    // A paused, newly opened video may have no presentable frame yet.
                    // Leave the poster visible until the first playback request.
                    if (!hasImage) player.Opacity = 1;
                    playing = false;
                    stalledSamples = 0;
                    Status = hold;
                    return;
                }
                if (player.SpeedRatio != speed) player.SpeedRatio = speed;
                if (!playing)
                {
                    player.Play();
                    player.Opacity = 1;
                }
                playing = true;
                Status = speed == 1.0 ? "Playing" : "Playing   "+speed.ToString("0.##")+"×";
            }
            catch (Exception) { VideoUnavailable(); }
        }

        void WaitForExplorer()
        {
            ReleaseSurface();
            if (++hostAttempts <= 4)
            {
                Status = "Waiting for desktop";
                check.Start();
            }
            else Status = "Desktop host unavailable. Reload after Explorer is ready.";
        }

        void OnTick(object sender, EventArgs args)
        {
            if (disposed || file == null || sleeping || locked) return;
            if (!IsActive || !desktop.Valid)
            {
                // The original WorkerW can be replaced without a new Explorer process.
                if (desktop != null) requestedShell = IntPtr.Zero;
                Attach();
                return;
            }
            if(player==null && gif==null)return;
            ApplyPolicy();
            if (player == null || (opened && !playing)) return;
            try
            {
                TimeSpan now = player.Position;
                if (opened && now != previous) stalledSamples = 0;
                else if (++stalledSamples >= 8)
                {
                    // Never restart a paused player. If a running presentation
                    // stops advancing for 16 s, try its decoder once per scene.
                    if (!opened || retriedStall) VideoUnavailable();
                    else
                    {
                        retriedStall = true;
                        ClosePlayer();
                        LoadMovie();
                    }
                    return;
                }
                previous = now;
            }
            catch (Exception) { VideoUnavailable(); }
        }

        void ClosePlayer()
        {
            var old = player;
            player = null;
            playing = opened = false;
            previous = TimeSpan.Zero;
            stalledSamples = 0;
            if (old == null) return;
            old.MediaOpened -= Opened;
            old.MediaFailed -= Failed;
            old.MediaEnded -= Ended;
            old.Close();
            canvas.Children.Remove(old);
        }

        void ReleaseSurface()
        {
            check.Stop();
            if(gif!=null){gif.Dispose();gif=null;}
            ClosePlayer();
            if (host != null && !host.IsDisposed) host.Dispose();
            host = null;
            canvas = null;
            desktop = null;
            hasImage = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            Stop();
            check.Tick -= OnTick;
            disposed = true;
        }
    }
}
