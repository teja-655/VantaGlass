using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("2.6.0.0")]
[assembly:System.Reflection.AssemblyTitle("VantaGlass")]
[assembly:System.Reflection.AssemblyProduct("VantaGlass")]
namespace VantaGlass
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool testing=args.Contains("--test-web-site") || args.Contains("--test-web") || args.Contains("--test-standalone") || args.Contains("--test-controls") || args.Contains("--test-effects") || args.Contains("--test-videos") || args.Contains("--self-test") || args.Contains("--screenshots");
            try {
                System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
                var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
                if(WindowsScreenSaver.IsSaver)return WindowsScreenSaver.Run(app,args);
                if(testing)return BundledScenes.Test(args);
                bool first,firstAtVersion;
                using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\VantaGlass.Studio.1",out first)) {
                    using(var revision=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\VantaGlass.Studio."+typeof(Program).Assembly.GetName().Version,out firstAtVersion)){
                    if(!first) {
                        signal.Set();
                        if(firstAtVersion && !args.Contains("--tray"))
                            MessageBox.Show("Another version of VantaGlass is running. Choose Exit and restore in its tray menu, then open this file again. If you use Start at sign-in, turn it on in the new version.",
                                "Finish switching versions",MessageBoxButton.OK,MessageBoxImage.Information);
                        return 0;
                    }
                    BundledScenes.Prepare(Store.Root);
                    using(var studio=new Studio(Store.Load(),false)) {
                        var activate=ThreadPool.RegisterWaitForSingleObject(signal,delegate {
                            if(!app.Dispatcher.HasShutdownStarted) app.Dispatcher.BeginInvoke(new Action(studio.Open));
                        },null,Timeout.Infinite,false);
                        try {
                            app.SessionEnding+=delegate {studio.Dispose();};
                            app.Exit+=delegate {studio.Dispose();};
                            studio.Start(args.Contains("--tray"),args.Contains("--windows"),args.Contains("--styles"));
                            return app.Run();
                        } finally {activate.Unregister(null);}
                    }
                    }
                }
            } catch(Exception e) {
                if(testing) Console.WriteLine(e.ToString());
                else MessageBox.Show(e.Message,"VantaGlass",MessageBoxButton.OK,MessageBoxImage.Warning);
                return 1;
            }
        }
    }

    internal sealed partial class Studio:IDisposable
    {
        readonly Options o;
        readonly bool test;
        readonly Window win;
        readonly WallpaperEngine player=new WallpaperEngine();
        readonly ShellStyle shell=new ShellStyle();
        readonly Personalization style=new Personalization();
        readonly DispatcherTimer pulse=new DispatcherTimer(DispatcherPriority.Background);
        Forms.NotifyIcon tray;
        System.Drawing.Icon icon;
        GlassClock clock;
        Meter meter;
        AppDock dock;
        Launcher library;
        LiveStandby standby;
        IntPtr handle;
        bool quitting,paused,idleShown;
        string activeId="",palette="";
        DateTime? finish;
        TimeSpan remaining;
        readonly List<int> registered=new List<int>();
        readonly string[] keyActions={"wheel","pause","standby","island","mute","previous","next","apps","focus","studio","dashboard"};
        readonly uint[] keyCodes={0x20,0x50,0x4c,0x49,0x4d,0x25,0x27,0x41,0x46,0x56,0x44};
        Scene Find(string id) {if(folderCurrent!=null && folderCurrent.Id==id)return folderCurrent;var list=Store.Library(o);return list.FirstOrDefault(s=>s.Id==id)??list[0];}
        Scene Active {get{return Find(CurrentId(DateTime.Now));}}
        Scene Selection {get{return Find(o.Selected);}}
        string Tint {get{return o.Tint(Active);}}
        internal Studio(Options options,bool testing)
        {
            test=testing;o=options;o.UpdateDate(DateTime.Now);
            using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("Studio.xaml"))
                win=(Window)XamlReader.Load(stream);
            using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("VantaGlass.ico"))
                icon=new System.Drawing.Icon(stream,32,32);
            win.Icon=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            if(!test) {
                win.AllowDrop=true;
                win.PreviewDragOver+=delegate(object sender,DragEventArgs e){
                    if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;}
                };
                win.Drop+=async delegate(object sender,DragEventArgs e){
                    var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                    if(paths!=null && paths.Length==1 && String.Equals(Path.GetExtension(paths[0]),".vglasspack",StringComparison.OrdinalIgnoreCase)){
                        Navigate(17);await LoadDesktopPack(paths[0]);
                    } else if(paths!=null)await ImportFiles(paths);
                };
                var area=SystemParameters.WorkArea;
                double factor=Math.Min(1,Math.Min((area.Width-16)/win.Width,(area.Height-16)/win.Height));
                win.Width*=factor; win.Height*=factor;
            }
            Setup();
            if(test)Navigate(2);
            win.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e) {
                if(quitting) return;
                e.Cancel=true;
                if(packBusy){Say("Finish transferring the desktop before closing.");return;}
                if(o.LockAlbumEnabled || shapes.Active || startGlass.Running || o.RunEdges || TryingEdges || TryingMaterial || previewActive || busyVideo || o.ClockOnly || o.Enabled || finish.HasValue || remaining>TimeSpan.Zero || style.PointersActive) {EndPreview();win.Hide();}
                else Quit();
            };
            win.StateChanged+=delegate {if(win.WindowState==WindowState.Minimized)EndPreview();};
        }
        internal void Start(bool background,bool windows,bool styles)
        {
            handle=new WindowInteropHelper(win).EnsureHandle();
            HwndSource.FromHwnd(handle).AddHook(OnMessage);
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("Open VantaGlass",null,delegate{Open();});
            menu.Items.Add("Dashboard",null,delegate{ShowCommandDeck();});
            menu.Items.Add("App library",null,delegate{Command("apps");});
            menu.Items.Add("Quick controls",null,delegate{OpenDashboard();});
            menu.Items.Add("Action wheel",null,delegate{Command("wheel");});
            menu.Items.Add("Play / pause",null,delegate{Command("pause");});
            menu.Items.Add("Start / stop desktop",null,delegate{ToggleDesktop();});
            menu.Items.Add("Restore taskbar shape and Start effects",null,delegate{ReleaseNativeStyles();});
            menu.Items.Add("Stop shell styles",null,delegate{StopEdges();});
            menu.Items.Add("Exit and restore",null,delegate{Quit();});
            tray=new Forms.NotifyIcon {Text="VantaGlass",Icon=icon,ContextMenuStrip=menu,Visible=true};
            tray.DoubleClick+=delegate {Open();};
            bool blocked=o.Enabled && o.Wallpaper && Platform.OtherWallpaper();
            if(blocked) {
                HoldForPlayer();
                background=false;
            }
            Navigate(styles?16:windows?15:17);
            if(!background || (!o.LockAlbumEnabled&&!o.Enabled&&!o.ClockOnly&&!o.RunEdges&&o.SavedStartOpacity==0)) Open();
            RefreshDesktop();
            SurfaceBoot();
            if(blocked)Say("Another player is active. Exit it and select Start desktop. Your saved schedule is intact.");
            else if(!styles && !windows && !o.Enabled && !o.ClockOnly && Store.Warning=="")Say("Start desktop runs your schedule. Select a scene to play it immediately.");
            if(Store.Warning!="") Say(Store.Warning);
            RecoverWindows();
            StartNativeStyles();
            pulse.Interval=TimeSpan.FromSeconds(1);
            pulse.Tick+=delegate{Tick();};
            pulse.Start();
        }
        internal void Open()
        {
            if(test||quitting)return;
            if(!win.IsVisible)win.Show();
            win.WindowState=WindowState.Normal;
            win.Activate();
        }
        void Quit()
        {
            if(test||quitting)return;
            if(packBusy){Open();Say("Finish transferring the desktop before exiting.");return;}
            Dispose();
            Application.Current.Shutdown();
        }
        public void Dispose()
        {
            if(quitting)return;
            quitting=true;
            pulse.Stop();DisposeNativeStyles();DisposeAlbum();CloseCommandDeck();CloseDashboard();surfaces.Dispose();EndWindowsTrial();StopPointerSample();
            if(glow!=null)glow.Close();
            foreach(var p in extras)p.Dispose();
            otherAudio.Dispose();
            if(!test)CloseWidgets();
            EndPreview();
            if(!test) {
                ClearKeys();
                if(clock!=null)clock.Close();
                if(meter!=null)meter.Close();
                if(dock!=null)dock.Close();
                if(standby!=null)standby.Close();
                if(library!=null)library.Close();
            }
            style.Dispose();shell.Dispose();player.Dispose();
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}
            icon.Dispose();
        }
        void ClearKeys()
        {
            foreach(int i in registered)Platform.UnregisterHotKey(handle,i);
            registered.Clear();
        }
        void Keys()
        {
            ClearKeys();
            if(!o.Enabled || !o.Keys)return;
            for(int i=0;i<keyCodes.Length;i++)
                if(Platform.RegisterHotKey(handle,610+i,0x4003,keyCodes[i]))registered.Add(610+i);
            if(registered.Count<keyCodes.Length) Say("Some shortcuts are in use by another app. The tray menu is always available.");
        }
        IntPtr OnMessage(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled)
        {
            if(msg==0x312 && registered.Contains(w.ToInt32())){
                handled=true; Command(keyActions[w.ToInt32()-610]);
            }
            return IntPtr.Zero;
        }
        void Save()
        {
            if(test)return;
            try{SaveSession();}
            catch(Exception ex){Say("Could not save preferences. "+ex.Message);}
        }
        bool forceDesktopRefresh;
        void ChangeDesktop()
        {
            forceDesktopRefresh=true;
            try{Change();}finally{forceDesktopRefresh=false;}
        }
        void ToggleDesktop()
        {
            if(test)return;
            if(!o.Enabled && o.Wallpaper && Platform.OtherWallpaper()){
                Open();
                if(MessageBox.Show(win,"Another wallpaper player is active. Start only VantaGlass widgets, clock and desktop tools? You can enable the wallpaper player later in Settings.","Keep current wallpaper",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                o.Wallpaper=false;
            }
            deferredStart=false;
            o.Enabled=!o.Enabled;paused=false;
            Say(o.Enabled?"Desktop on. Close the studio to keep it running in the tray.":"Desktop stopped. Windows is back in control.");
            if(!o.Enabled && style.PointersActive){Say(style.SetPointers(null));currentPointer="";}
            ChangeDesktop();
        }
        void Change()
        {
            Save();
            if(page==2 && !forceDesktopRefresh){RefreshClock();RefreshDashboard();}
            else RefreshDesktop();
            Navigate(page,true);
        }
        void Policy()
        {
            bool hold=paused || (finish.HasValue && o.PauseForFocus);
            player.SetPolicy(o.Battery,o.PauseCovered,hold);
            foreach(var engine in extras)engine.SetPolicy(o.Battery,o.PauseCovered,hold);
        }
        void RefreshDesktop()
        {
            if(test || quitting)return;
            var scene=Active;
            var tint=o.Tint(scene);
            bool newColor=palette!=tint;
            palette=tint;activeId=scene.Id;
            if(newColor)surfaces.ChangeTint(tint);
            Keys();
            ConfigureIsland();
            ConfigureWidgets();
            if(meter!=null){meter.Close();meter=null;}
            if(o.Enabled && o.ShowMeter && meter==null){meter=new Meter(o,tint,Command);meter.Show();}
            UpdateLockSource(DateTime.Now,true);
            ApplyPlayers(scene);
            RefreshDashboard();
            UpdateTaskbarMaterial(newColor);
            RefreshClock();
            if(dock!=null){dock.Close();dock=null;}
            if(o.Enabled && o.ShowDock){dock=new AppDock(o,Command);dock.Show();}
            if(o.Enabled && o.PointerStartup && currentPointer!=PointerKey)ApplyPointer(true);
            else PointerEffects();
            AlbumTick();
            UpdateStatus();
        }
        void RefreshClock()
        {
            if(test || quitting)return;
            if((o.Enabled && o.ShowClock)||(!o.Enabled && o.ClockOnly)) {
                bool create=clock==null;
                if(create)clock=new GlassClock(Command,delegate(double x,double y){o.X=x;o.Y=y;Save();});
                ClockUpdate();
                if(create)clock.Show();
            } else if(clock!=null){clock.Close();clock=null;}
        }
        void ClockUpdate()
        {
            if(clock!=null)clock.Configure(o,palette,finish.HasValue?"Focus  ·  "+Countdown():"");
        }
        void Tick()
        {
            var now=DateTime.Now;
            WindowsTick();
            ShapeTick();
            MaterialTick();
            if(page==17 && win.IsVisible)UpdateHome();
            if(TryingEdges || page==16)SurfaceStatus();
            SessionTick(now);
            if(CurrentId(now)!=activeId || (o.Override!="" && now.Ticks>=o.Until)) {
                if(o.Until<=now.Ticks)o.Resume();
                Save(); RefreshDesktop();
                if(page==0 || page==2 || page==9 || page==13 || page==11 || page==12 || page==17)Navigate(page,true);
            }
            if(o.FolderMode && ((o.Enabled && o.SyncLock) || page==9))UpdateLockSource(now,false);
            AlbumTick();
            int done=o.Completed;o.UpdateDate(now);
            if(done!=o.Completed){Save();if(page==5)Navigate(5);}
            if(finish.HasValue) {
                if(finish.Value<=DateTime.UtcNow) {
                    finish=null; remaining=TimeSpan.Zero;o.Completed++;Save();Policy();
                    if(tray!=null)tray.ShowBalloonTip(4000,"Focus complete","Take a moment away from the screen.",Forms.ToolTipIcon.Info);
                    if(page==5)Navigate(5);
                }
                ClockUpdate();
                if(countdown!=null)countdown.Text=Countdown();
            }
            if(o.Enabled && o.IdleMinutes>0){
                bool idle=Platform.Idle(o.IdleMinutes);
                if(idle && !idleShown)Command("standby");
                idleShown=idle;
            }
            WidgetTick();DashboardTick();
            if(win.IsVisible)UpdateStatus();
        }
        void Command(string cmd)
        {
            if(test||quitting)return;
            try {
                switch(cmd){
                    case "studio": Open();break;
                    case "dashboard": ShowCommandDeck();break;
                    case "stats": Open();Navigate(13);break;
                    case "clock": Open();Navigate(2);break;
                    case "focus": Open();Navigate(5);break;
                    case "wheel": shell.Wheel(); break;
                    case "island": shell.ToggleIsland();Say(shell.Status);break;
                    case "search":case "apps":
                        if(library==null) {
                            library=new Launcher(o,delegate(List<string> pins) { o.Pins=pins; Save(); if(dock!=null)dock.RefreshPins(pins); });
                            library.Closed+=delegate{library=null;};library.Show();
                        } else library.Activate();
                        if(cmd=="search" && library!=null)library.FocusSearch();
                        break;
                    case "files": Process.Start("explorer.exe");break;
                    case "videos": Process.Start("explorer.exe","\""+Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)+"\"");break;
                    case "day":case "night": Choose(cmd=="day"?o.Day:o.Night);break;
                    case "previous":case "next": Advance(cmd=="next"?1:-1);break;
                    case "mute": o.Muted=!o.Muted;ChangeDesktop();Say(o.Muted?"Wallpaper audio muted.":"Wallpaper audio on.");break;
                    case "pause":
                        if(!o.Enabled){Open();Navigate(0);Say("Start the desktop first to control playback.");break;}
                        paused=!paused;Policy();UpdateStatus();if(page==0 || page==17)Navigate(page,true);break;
                    case "standby": Standby(LockScene);break;
                }
            } catch(Exception ex){Open();Say(ex.Message);}
        }
        string lockSourceId;
        string LockId(DateTime now){return o.LockId(now,CurrentId(now),folderCurrent==null?null:folderCurrent.Id);}
        Scene LockScene {get{return Find(LockId(DateTime.Now));}}
        void UpdateLockSource(DateTime now,bool refresh)
        {
            if(settingLock || test || quitting)return;
            string id=LockId(now);
            if(!refresh && id==lockSourceId)return;
            lockSourceId=id;
            if(!refresh && page==9)Navigate(9,true);
            if(!o.Enabled || !o.SyncLock){lastPoster="";return;}
            var scene=Find(id);
            if(lastPoster!=scene.Poster && File.Exists(scene.Poster))ApplyLock(scene);
        }
        void Standby(Scene s)
        {
            EndPreview();
            if(standby!=null){standby.Activate();return;}
            standby=new LiveStandby(s,o);
            standby.Closed+=delegate{standby=null;};
            standby.Show();
        }
        void Choose(string id)
        {
            var s=Find(id);
            if(!s.Available){Say("Choose a scene with a local file.");return;}
            if(test){o.Selected=id;return;}
            if((!o.Enabled||!o.Wallpaper) && Platform.OtherWallpaper()){
                Open();Say("Another wallpaper player is running. Exit it and select the scene again. Preview is available now.");return;
            }
            if(s.Moving && o.AlwaysStill){
                if(MessageBox.Show(win,"Still images only is on. Turn it off to play this live scene?", "Play live wallpaper",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                o.AlwaysStill=false;
            }
            deferredStart=false;o.PlayScene(id,DateTime.Now);paused=false;
            EndPreview();
            ChangeDesktop();
            Say(s.Name+" selected until "+o.Next(DateTime.Now).ToString("HH:mm")+". Minimize the studio to see your desktop.");
        }
    }
}
