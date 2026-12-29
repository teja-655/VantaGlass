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
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyTitle("VantaGlass")]
[assembly:System.Reflection.AssemblyProduct("VantaGlass")]
namespace VantaGlass
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool testing=args.Contains("--test-videos") || args.Contains("--self-test") || args.Contains("--screenshots");
            try {
                var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
                if(args.Contains("--test-videos")) return PlaybackChecks.Run();
                if(testing) return Checks.Run(args.Contains("--screenshots"));
                bool first;
                using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\VantaGlass.Studio.1",out first)) {
                    if(!first) {signal.Set();return 0;}
                    using(var studio=new Studio(Store.Load(),false)) {
                        var activate=ThreadPool.RegisterWaitForSingleObject(signal,delegate {
                            if(!app.Dispatcher.HasShutdownStarted) app.Dispatcher.BeginInvoke(new Action(studio.Open));
                        },null,Timeout.Infinite,false);
                        try {
                            app.SessionEnding+=delegate {studio.Dispose();};
                            app.Exit+=delegate {studio.Dispose();};
                            studio.Start(args.Contains("--tray"));
                            return app.Run();
                        } finally {activate.Unregister(null);}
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
        StandbyWindow standby;
        IntPtr handle;
        bool quitting,paused,idleShown;
        string activeId="",palette="";
        DateTime? finish;
        TimeSpan remaining;
        readonly List<int> registered=new List<int>();
        readonly string[] keyActions={"wheel","pause","standby","island"};
        readonly uint[] keyCodes={0x20,0x50,0x4c,0x49};
        Scene Find(string id) {var list=Store.Library(o);return list.FirstOrDefault(s=>s.Id==id)??list[0];}
        Scene Active {get{return Find(o.At(DateTime.Now));}}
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
                var area=SystemParameters.WorkArea;
                double factor=Math.Min(1,Math.Min((area.Width-16)/win.Width,(area.Height-16)/win.Height));
                win.Width*=factor; win.Height*=factor;
            }
            Setup();
            Navigate(0);
            win.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e) {
                if(quitting) return;
                e.Cancel=true;
                if(o.Enabled || finish.HasValue || remaining>TimeSpan.Zero || style.PointersActive) {EndPreview();win.Hide();}
                else Quit();
            };
            win.StateChanged+=delegate {if(win.WindowState==WindowState.Minimized)EndPreview();};
        }
        internal void Start(bool background)
        {
            handle=new WindowInteropHelper(win).EnsureHandle();
            HwndSource.FromHwnd(handle).AddHook(OnMessage);
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("Open VantaGlass",null,delegate{Open();});
            menu.Items.Add("App library",null,delegate{Command("apps");});
            menu.Items.Add("Action wheel",null,delegate{Command("wheel");});
            menu.Items.Add("Play / pause",null,delegate{Command("pause");});
            menu.Items.Add("Start / stop desktop",null,delegate{ToggleDesktop();});
            menu.Items.Add("Exit and restore",null,delegate{Quit();});
            tray=new Forms.NotifyIcon {Text="VantaGlass",Icon=icon,ContextMenuStrip=menu,Visible=true};
            tray.DoubleClick+=delegate {Open();};
            if(o.Enabled && Platform.OtherWallpaper()) {
                o.Enabled=false;
                Say("Another wallpaper player is running. Exit it before clicking Start desktop.");
                background=false;
            }
            if(!background || !o.Enabled) Open();
            RefreshDesktop();
            Navigate(0);
            if(Store.Warning!="") Say(Store.Warning);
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
            Dispose();
            Application.Current.Shutdown();
        }
        public void Dispose()
        {
            if(quitting)return;
            quitting=true;
            pulse.Stop();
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
            try{Store.Save(o);}
            catch(Exception ex){Say("Could not save preferences. "+ex.Message);}
        }
        void ToggleDesktop()
        {
            if(test)return;
            if(!o.Enabled && Platform.OtherWallpaper()){
                Open();Say("Exit Lite Wallpaper, Lively or Wallpaper Engine before starting this desktop.");return;
            }
            o.Enabled=!o.Enabled;paused=false;
            Say(o.Enabled?"Desktop on. Close the studio to keep it running in the tray.":"Desktop stopped. Windows is back in control.");
            if(!o.Enabled && style.PointersActive)Say(style.SetPointers(null));
            Change();
        }
        void Change()
        {
            Save();RefreshDesktop();Navigate(page,true);
        }
        void Policy()
        {
            player.SetPolicy(o.Battery,o.PauseCovered,paused || (finish.HasValue && o.PauseForFocus));
        }
        void RefreshDesktop()
        {
            if(test || quitting)return;
            var scene=Active;
            var tint=o.Tint(scene);
            bool newColor=palette!=tint;
            palette=tint;activeId=scene.Id;
            Keys();
            shell.Configure(o.Enabled&&o.ShowIsland,tint,o.Glass,Command,o.TwentyFour);
            if(meter!=null && (!o.Enabled || !o.ShowMeter || newColor)){meter.Close();meter=null;}
            if(o.Enabled && o.ShowMeter && meter==null){meter=new Meter(tint,Command);meter.Show();}
            if(o.Enabled && o.SyncLock && lastPoster!=scene.Poster)ApplyLock(scene);
            if(!o.Enabled || !o.SyncLock)lastPoster="";
            if(o.Enabled) {
                Policy();
                string source=o.AlwaysStill ? scene.Poster : scene.Media;
                if(!File.Exists(source)) {
                    player.Stop();
                    Say("The source for "+scene.Name+" is missing. Select another scene or check the file.");
                } else player.Play(source,scene.Poster);
                if(style.TaskbarStyle!=o.Taskbar || (newColor && o.Taskbar!="Windows"))
                    Say(style.SetTaskbar(o.Taskbar,tint));
            } else {
                player.Stop();
                if(style.TaskbarStyle!="Windows")Say(style.SetTaskbar("Windows",null));
            }
            if(o.Enabled && o.ShowClock) {
                bool create=clock==null;
                if(create)clock=new GlassClock(Command,delegate(double x,double y){o.X=x;o.Y=y;Save();});
                ClockUpdate();
                if(create)clock.Show();
            } else if(clock!=null){clock.Close();clock=null;}
            if(o.Enabled && o.ShowDock) {
                if(dock==null){dock=new AppDock(o.Pins,Command);dock.Show();}
            } else if(dock!=null){dock.Close();dock=null;}
            UpdateStatus();
        }
        void ClockUpdate()
        {
            if(clock!=null)clock.Configure(palette,o.TwentyFour,o.Scale,o.X,o.Y,finish.HasValue?"Focus  ·  "+Countdown():"");
        }
        void Tick()
        {
            var now=DateTime.Now;
            if(o.At(now)!=activeId || (o.Override!="" && now.Ticks>=o.Until)) {
                if(o.Until<=now.Ticks)o.Resume();
                Save(); RefreshDesktop();
                if(page==0 || page==2)Navigate(page,true);
            }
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
            if(win.IsVisible)UpdateStatus();
        }
        void Command(string cmd)
        {
            if(test||quitting)return;
            try {
                switch(cmd){
                    case "studio": Open();break;
                    case "focus": Open();Navigate(5);break;
                    case "wheel": shell.Wheel(); break;
                    case "island": shell.ToggleIsland();break;
                    case "apps":
                        if(library==null) {
                            library=new Launcher(o.Pins,delegate(List<string> pins) { o.Pins=pins; Save(); if(dock!=null)dock.RefreshPins(pins); });
                            library.Closed+=delegate{library=null;};library.Show();
                        } else library.Activate();
                        break;
                    case "files": Process.Start("explorer.exe");break;
                    case "videos": Process.Start("explorer.exe","\""+Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)+"\"");break;
                    case "day":case "night": Choose(cmd=="day"?o.Day:o.Night);break;
                    case "pause":
                        if(!o.Enabled){Open();Navigate(0);Say("Start the desktop first to control playback.");break;}
                        paused=!paused;Policy();UpdateStatus();if(page==0)Navigate(0,true);break;
                    case "standby": Standby(Active);break;
                }
            } catch(Exception ex){Open();Say(ex.Message);}
        }
        void Standby(Scene s)
        {
            if(standby!=null){standby.Activate();return;}
            standby=new StandbyWindow(s.Poster,o.Tint(s),o.TwentyFour);
            standby.Closed+=delegate{standby=null;};
            standby.Show();
        }
        void Choose(string id)
        {
            var s=Find(id);
            if(!s.Available){Say("Choose a scene with a local file.");return;}
            if(!o.Enabled && Platform.OtherWallpaper()){
                Open();Say("Exit the other wallpaper player before applying a scene.");return;
            }
            o.Choose(id,DateTime.Now);paused=false;
            Say(s.Name+" selected until "+o.Next(DateTime.Now).ToString("HH:mm")+".");
            if(!o.Enabled) ToggleDesktop();else Change();
        }
    }
}
