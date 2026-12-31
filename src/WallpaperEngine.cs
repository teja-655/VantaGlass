using System;
using System.IO;
using System.Threading;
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
        readonly DispatcherTimer firstFrame = new DispatcherTimer(DispatcherPriority.Background);
        readonly IntPtr hiddenParent;
        volatile int generation;
        bool preparing;
        WallpaperNative desktop;
        HwndSource host;
        MediaElement player;
        IWebSurface browser;
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr hwnd,out System.Drawing.Rectangle rect);
        System.Drawing.Rectangle BrowserArea()
        {
            System.Drawing.Rectangle area;
            if(IsActive && GetClientRect(host.Handle,out area) && area.Width>0 && area.Height>0)return area;
            return new System.Drawing.Rectangle(0,0,960,540);
        }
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
        bool hasImage, opened, playing, retriedStall, revealed, retryDecoder;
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
            firstFrame.Interval=TimeSpan.FromMilliseconds(50);
            firstFrame.Tick+=ShowFirstFrame;
        }

        // Exercise the same host, poster, decoder and timers in an invisible
        // test window. Never fall back to Explorer if this host disappears.
        internal WallpaperEngine(IntPtr hiddenPreviewParent) : this()
        {
            if(WallpaperNative.Preview(hiddenPreviewParent)==null)
                throw new ArgumentException("An invisible preview parent is required.");
            hiddenParent=hiddenPreviewParent;
        }
        internal Grid PreviewCanvas { get { return hiddenParent==IntPtr.Zero?null:canvas; } }
        internal IWebSurface PreviewWeb { get { return hiddenParent==IntPtr.Zero?null:browser; } }
        internal bool Composited { get { return desktop!=null && desktop.Composited; } }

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
            if ((IsActive || preparing || check.IsEnabled) && file == full && poster == posterPath) return;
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
            ++generation;
            preparing=false;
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
                if(!locked && !sleeping && !preparing && !EnsureHost())return;
                ApplyPolicy();
            });
        }

        void OnPower(object sender, PowerModeChangedEventArgs e)
        {
            Send(delegate {
                if (e.Mode == PowerModes.Suspend) sleeping = true;
                if (e.Mode == PowerModes.Resume) {
                    sleeping = false;
                    if(!locked && !preparing && !EnsureHost())return;
                    retriedStall=false;
                }
                ApplyPolicy();
            });
        }

        void OnDisplay(object sender, EventArgs e)
        {
            Send(delegate {
                if (file == null || preparing || locked || sleeping) return;
                if (EnsureHost())ApplyPolicy();
            });
        }

        bool EnsureHost()
        {
            if(file==null)return false;
            try{
                if(IsActive && desktop!=null && desktop.Present(host.Handle,screenIndex))return true;
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            if(desktop!=null)requestedShell=IntPtr.Zero;
            Attach();
            return false;
        }

        // Explorer may still be starting. Wait for its reply and decode the image
        // away from the WPF dispatcher, which also owns the studio and clock.
        void Attach()
        {
            int request=++generation;
            bool video=IsVideo(file);
            bool web=WebScene.IsWeb(file);
            string picture=(video||web)?poster:file;
            IntPtr lastShell=requestedShell;
            preparing=true;
            check.Stop();
            firstFrame.Stop();
            if(player!=null)player.IsMuted=true;
            if(gif!=null)gif.Set(false,1);
            Status="Preparing wallpaper";
            ThreadPool.QueueUserWorkItem(delegate {
                if(request!=generation)return;
                WallpaperNative found=null;
                BitmapSource image=null;
                try {
                    found=hiddenParent==IntPtr.Zero ? WallpaperNative.Locate(ref lastShell) : WallpaperNative.Preview(hiddenParent);
                    if(request!=generation)return;
                    if(found!=null){
                        image=ReadImage(picture);
                        if((video||web) && image==null)image=ReadImage(Path.Combine(Store.Media,"Sakura-Crossing.png"));
                    }
                } catch(Exception){found=null;}
                if(request!=generation || dispatcher.HasShutdownStarted)return;
                try {
                    dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate {
                        if(request!=generation || disposed || !subscribed)return;
                        preparing=false;
                        requestedShell=lastShell;
                        FinishAttach(found,image,video);
                    }));
                } catch(InvalidOperationException){} // Dispatcher has closed.
            });
        }

        void FinishAttach(WallpaperNative found,BitmapSource source,bool video)
        {
            try
            {
                if (found==null || !found.Valid) { WaitForExplorer(); return; }
                // Preserve the prior frame until the new wallpaper is ready.
                if(!video && source==null){
                    ReleaseSurface();
                    Status="Unable to open image";
                    return;
                }
                // Fade a new still over the prior poster, never over a black window.
                var prior=(!video && hasImage && canvas!=null && settings.Fade && settings.FadeTime>0)?
                    ((Image)canvas.Children[0]).Source:null;
                ReleaseSurface();
                desktop=found;
                host = desktop.Create(WebScene.IsWeb(file));
                host.SizeToContent = SizeToContent.Manual;
                canvas = new Grid { ClipToBounds = true, Background = Brushes.Black, IsHitTestVisible = false };
                hasImage=source!=null;
                if(hasImage){
                    var image=new Image{Source=source};
                    ColorGrade.Apply(image,settings,source.PixelWidth,source.PixelHeight);
                    canvas.Children.Add(image);
                    if(prior!=null){
                        var over=new Image{Source=prior};
                        var parent=canvas;
                        ColorGrade.Apply(over,settings,source.PixelWidth,source.PixelHeight);
                        canvas.Children.Add(over);
                        var fade=new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(settings.FadeTime));
                        fade.Completed+=delegate{parent.Children.Remove(over);};
                        over.BeginAnimation(UIElement.OpacityProperty,fade);
                    }
                }
                host.RootVisual = canvas;
                if (!desktop.Present(host.Handle,screenIndex)) { WaitForExplorer(); return; }
                hostAttempts = 0;
                check.Interval=TimeSpan.FromSeconds(2);
                Status = "Still image";
                if(WebScene.IsWeb(file))LoadWeb();
                else if(video)LoadMovie();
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

        internal static BitmapSource ReadImage(string path)
        {
            if (String.IsNullOrEmpty(path) || !File.Exists(path))return null;
            try {
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    var source=new BitmapImage();
                    source.BeginInit();
                    source.CacheOption=BitmapCacheOption.OnLoad;
                    // A stream has no cache URI. IgnoreImageCache would try to
                    // evict a null key on .NET Framework and discard the poster.
                    source.StreamSource=stream;
                    source.EndInit();
                    source.Freeze();
                    return source;
                }
            } catch(Exception){return null;}
        }

        async void LoadWeb()
        {
            int seq=generation;
            try{
                string source=WebScene.Read(file);
                var surface=browser=WebRuntime.Create();
                Status="Starting web scene";
                var task=surface.Open(host.Handle,BrowserArea(),source);
                ApplyPolicy();
                await task;
                if(seq==generation && surface==browser)ApplyPolicy();
            }catch(Exception){
                if(seq==generation){
                    if(browser!=null){browser.Dispose();browser=null;}
                    Status="Web scene unavailable. Showing the saved picture.";
                }
            }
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
            if(hasImage)canvas.Children[0].Opacity=1;
            player.MediaOpened += Opened;
            player.MediaFailed += Failed;
            player.MediaEnded += Ended;
            ColorGrade.Apply(player,settings,1920,1080);
            canvas.Children.Add(player);
            player.Source = new Uri(file);
            Status = "Opening video";
            // Prime muted and hidden. Some codecs delay MediaOpened on Pause
            // before the first Play. Opened will pause immediately if required.
            playing=true;
            player.Play();
        }

        // Opening the decoder does not mean that a frame is already available.
        // Keep the poster above black until the media clock has advanced.
        internal static bool CanReveal(bool ready,bool running,TimeSpan progress)
        {
            return ready && running && progress>=TimeSpan.FromMilliseconds(32);
        }

        void ShowFirstFrame(object sender,EventArgs args)
        {
            if(preparing || player==null || !playing || !opened){firstFrame.Stop();return;}
            try {
                if(!CanReveal(opened,playing,player.Position))return;
                firstFrame.Stop();
                revealed=true;
                player.Opacity=1;
                UpdatePlayingStatus();
                if(hasImage && settings.Fade && settings.FadeTime>0){
                    var movie=player;
                    var fade=new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(settings.FadeTime));
                    fade.Completed+=delegate{
                        if(movie==player && hasImage && canvas!=null)canvas.Children[0].Opacity=0;
                    };
                    player.BeginAnimation(UIElement.OpacityProperty,fade);
                }else if(hasImage)canvas.Children[0].Opacity=0;
            } catch(Exception){VideoUnavailable();}
        }

        void UpdatePlayingStatus()
        {
            if(!revealed){Status="Starting playback";return;}
            double speed=player.SpeedRatio;
            Status=speed==1.0?"Playing":"Playing   "+speed.ToString("0.##")+"×";
        }

        void Opened(object sender, RoutedEventArgs args)
        {
            if (sender != player) return;
            if (!player.HasVideo || player.NaturalVideoWidth<1 || player.NaturalVideoHeight<1) { VideoUnavailable(); return; }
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
                previous = TimeSpan.Zero;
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
                // A video driver can still be initializing just after sign-in.
                // Retry once on the next check, never loop on an unsupported file.
                retryDecoder=!retriedStall;
                Status = retryDecoder?"Retrying video. Showing poster.":"Video unavailable. Showing poster.";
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
            if(preparing || !IsActive || (browser==null && gif==null && (!opened||player==null)))return;
            try
            {
                bool mobile = Forms.SystemInformation.PowerStatus.PowerLineStatus == Forms.PowerLineStatus.Offline;
                bool full=false;
                bool hidden=(pauseCovered || settings.PauseFull || settings.MuteFull) && desktop.Covered(screenIndex,out full);
                string hold = HoldReason(paused, sleeping || locked, mobile, battery,pauseCovered && hidden);
                if(hold==null && forcedPause)hold="Paused for app";
                if(hold==null && settings.PauseFull && full)hold="Paused in full screen";
                if(hold==null && settings.OnlyPlugged && mobile)hold="Waiting for AC";
                double speed=PlaybackRate(mobile,battery)*settings.Speed/100d;
                // Respond quickly when a covering window is minimized. Keep the
                // longer idle cadence during intentional or battery holds.
                var interval=TimeSpan.FromMilliseconds(hold=="Paused while covered" || hold=="Paused in full screen"?500:2000);
                if(check.Interval!=interval)check.Interval=interval;
                if(browser!=null){
                    browser.Update(BrowserArea(),hold==null,mobile && battery=="Half");
                    Status=browser.Ready?(hold??browser.Status):browser.Status;
                    return;
                }
                if(gif!=null){
                    gif.Set(hold==null,speed);Status=hold??"Playing GIF";return;
                }
                double volume=settings.Volume/100d;
                bool mute=settings.Muted||secondary||(settings.MuteFull&&full);
                if(player.Volume!=volume)player.Volume=volume;
                if(player.IsMuted!=mute)player.IsMuted=mute;
                if (hold != null)
                {
                    firstFrame.Stop();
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
                if (!playing)player.Play();
                if(!hasImage)player.Opacity=1;
                playing = true;
                if(!revealed && !firstFrame.IsEnabled)firstFrame.Start();
                UpdatePlayingStatus();
            }
            catch (Exception) { VideoUnavailable(); }
        }

        internal static int RetrySeconds(int failures)
        {
            return failures<=2?1:failures<=4?2:failures<=6?5:failures<=8?10:30;
        }
        void WaitForExplorer()
        {
            ReleaseSurface();
            hostAttempts=Math.Min(hostAttempts+1,9);
            // Allow a second handshake if Explorer accepted the first request
            // before its surfaces existed. After that, only inspect the layout.
            if(hostAttempts==5)requestedShell=IntPtr.Zero;
            int seconds=RetrySeconds(hostAttempts);
            Status = "Waiting for desktop. Retrying in "+seconds+" s.";
            check.Interval=TimeSpan.FromSeconds(seconds);
            check.Start();
        }

        void OnTick(object sender, EventArgs args)
        {
            if (disposed || file == null || sleeping || locked || preparing) return;
            if(!EnsureHost())return;
            if(retryDecoder && !paused && !forcedPause){
                retryDecoder=false;retriedStall=true;
                try{LoadMovie();}catch(Exception){VideoUnavailable();}
                return;
            }
            if(player==null && gif==null && browser==null)return;
            ApplyPolicy();
            if (player == null || (opened && !playing)) return;
            try
            {
                TimeSpan now = player.Position;
                if (opened && now != previous) stalledSamples = 0;
                else if (++stalledSamples >= 4)
                {
                    // Never restart a paused player. If a running presentation
                    // stops advancing for 8 s, try its decoder once per scene.
                    if (retriedStall) VideoUnavailable();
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
            firstFrame.Stop();
            var old = player;
            player = null;
            playing = opened = revealed = false;
            previous = TimeSpan.Zero;
            stalledSamples = 0;
            if (old == null) return;
            old.MediaOpened -= Opened;
            old.MediaFailed -= Failed;
            old.MediaEnded -= Ended;
            try{old.Close();}catch(InvalidOperationException){}
            if(canvas!=null){
                canvas.Children.Remove(old);
                if(hasImage && canvas.Children.Count>0)canvas.Children[0].Opacity=1;
            }
        }

        void ReleaseSurface()
        {
            check.Stop();
            retryDecoder=false;
            if(browser!=null){browser.Dispose();browser=null;}
            if(gif!=null){gif.Dispose();gif=null;}
            ClosePlayer();
            if (host != null && !host.IsDisposed){
                try{host.Dispose();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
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
            firstFrame.Tick-=ShowFirstFrame;
            disposed = true;
        }
    }
}
