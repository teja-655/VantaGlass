using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    // The only HWNDs this component writes to are its own transparent windows.
    internal sealed class SurfaceHost:IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds {public int Left,Top,Right,Bottom;}
        [StructLayout(LayoutKind.Sequential)]
        struct Pixel {public int X,Y;}
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Bounds r);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr previous,string type,string caption);
        readonly HashSet<uint> startIds=new HashSet<uint>();
        IntPtr startHandle;
        int retry;
        bool menuHere;
        IntPtr menuSource;
        System.Threading.Tasks.Task<MenuBounds> pending;
        DateTime nextMeasure;
        Rect panel=Rect.Empty,companion=Rect.Empty;
        void RefreshStart()
        {
            startIds.Clear();startHandle=IntPtr.Zero;
            foreach(var p in Process.GetProcessesByName("StartMenuExperienceHost"))using(p)startIds.Add((uint)p.Id);
        }
        bool IsMenu(IntPtr candidate)
        {
            uint pid;
            if(candidate==IntPtr.Zero || GetWindowThreadProcessId(candidate,out pid)==0 || !startIds.Contains(pid))return false;
            Bounds rect;int cloak;
            if(!GetWindowRect(candidate,out rect)||rect.Right-rect.Left<190||rect.Bottom-rect.Top<150)return false;
            bool open=IsWindowVisible(candidate) && (DwmGetWindowAttribute(candidate,14,out cloak,4)!=0||cloak==0);

            return open;
        }
        IntPtr FindMenu(IntPtr active)
        {
            if(IsMenu(active))return startHandle=active;
            if(IsMenu(startHandle))return startHandle;
            for(int i=0;i<2;i++){
                IntPtr next=IntPtr.Zero;
                for(int n=0;n<20;n++){
                    next=FindWindowEx(IntPtr.Zero,next,i==0?"Windows.UI.Core.CoreWindow":"XamlExplorerHostIslandWindow",null);
                    if(next==IntPtr.Zero)break;
                    if(IsMenu(next))return startHandle=next;
                }
            }
            return IntPtr.Zero;
        }
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint type);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pixel p);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int max);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int id,out int value,int bytes);
        [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr GetLong(IntPtr h,int slot);
        [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] static extern IntPtr SetLong(IntPtr h,int slot,IntPtr val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int height,uint flags);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();

        sealed class Layer
        {
            internal readonly Window Window;
            internal readonly IntPtr Handle;
            internal readonly string Role;
            internal Rect Last;
            System.Threading.Tasks.Task<BarMap> scan;
            DateTime nextScan;
            internal int Count;
            internal void Fit(IntPtr source,Rect bar,bool saver)
            {
                if(scan!=null && scan.IsCompleted){
                    var map=scan.Result;
                    Count=Math.Max(0,map.Cuts.Length-1);
                    ((SurfaceArt)Window.Content).Fit(map);
                    scan=null;
                }
                if(scan==null && DateTime.UtcNow>=nextScan){
                    scan=BarMap.Measure(source,bar);
                    nextScan=DateTime.UtcNow.AddSeconds(saver?8:4);
                }
            }
            internal Layer(string role,SurfaceLook look,string scene)
            {
                Role=role;
                Window=new Window{
                    WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
                    ShowActivated=false,Focusable=false,IsHitTestVisible=false,AllowsTransparency=true,
                    Background=Brushes.Transparent,Topmost=true,Width=1,Height=1,
                    WindowStartupLocation=WindowStartupLocation.Manual,
                    Title="VantaGlass · "+role+" edge",Content=new SurfaceArt(look,scene,role)
                };
                Handle=new WindowInteropHelper(Window).EnsureHandle();
                const long required=0x08000000L|0x80L|0x20L|0x80000L; // NOACTIVATE, TOOLWINDOW, TRANSPARENT, LAYERED
                SetLong(Handle,-20,new IntPtr(GetLong(Handle,-20).ToInt64()|required));
                if((GetLong(Handle,-20).ToInt64()&required)!=required){
                    Window.Close();throw new InvalidOperationException("Could not enable click-through.");
                }
            }
            internal bool Place(Rect area)
            {
                bool moved=!Window.IsVisible||Last!=area;
                if(moved){
                    var source=HwndSource.FromHwnd(Handle);
                    var scale=source.CompositionTarget.TransformFromDevice;
                    Window.Left=area.X*scale.M11;Window.Top=area.Y*scale.M22;
                    Window.Width=area.Width*scale.M11;Window.Height=area.Height*scale.M22;
                    if(!Window.IsVisible)Window.Show();
                    Last=area;
                }
                // SWP_NOACTIVATE | SWP_NOOWNERZORDER. Keep above the returning taskbar.
                Bounds r;
                if((moved && !SetWindowPos(Handle,new IntPtr(-1),(int)area.X,(int)area.Y,(int)area.Width,(int)area.Height,0x210))
                    ||!GetWindowRect(Handle,out r))return false;
                return r.Left==area.X && r.Top==area.Y && r.Right-r.Left==area.Width && r.Bottom-r.Top==area.Height &&
                    (GetLong(Handle,-20).ToInt64()&0x08000020L)==0x08000020L;
            }
        }

        readonly NativeStyle shell=new NativeStyle();
        readonly Dictionary<IntPtr,Layer> layers=new Dictionary<IntPtr,Layer>();
        readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Background);
        readonly HashSet<string> seen=new HashSet<string>();
        readonly HashSet<IntPtr> used=new HashSet<IntPtr>();
        SurfaceLook look;
        string scene;
        IntPtr lastActive;
        uint lastOwner;
        string lastRole;
        int checks;
        internal string State="Off";
        internal int Matched;
        internal bool Running {get{return tick.IsEnabled;}}
        internal string Confirmed {get{return String.Join(", ",seen.OrderBy(v=>v));}}
        internal SurfaceHost(){tick.Tick+=delegate {Update();};}
        internal void Run(SurfaceLook value,string tint)
        {
            Stop();
            if(value==null || !value.Any)return;
            look=value.Copy();look.Validate();scene=tint;seen.Clear();Matched=0;
            retry=0;RefreshStart();checks=0;tick.Interval=TimeSpan.FromMilliseconds(220);tick.Start();Update();
        }
        internal void ChangeTint(string color)
        {
            if(Running && color!=scene && look.Accent=="Scene")Run(look,color);
        }
        internal static bool Fits(string role,Rect box,Rect monitor)
        {
            if(box.IsEmpty||monitor.IsEmpty || box.Width<=0 || box.Height<=0)return false;
            var visible=Rect.Intersect(box,monitor);
            if(visible.IsEmpty)return false;
            if(role=="Taskbar"){
                double extent=Math.Min(box.Width,box.Height);
                return extent>=18 && extent<=260 && Math.Max(box.Width,box.Height)>150 &&
                    visible.Width>=box.Width*.90 && visible.Height>=box.Height*.90;
            }
            if(box.Width<170||box.Height<96||box.Width>6000||box.Height>4000)return false;
            if(role!="Explorer" && box.Width>monitor.Width*.96 && box.Height>monitor.Height*.91)return false;
            return visible.Width>=box.Width*.94 && visible.Height>=box.Height*.94;
        }
        string Role(IntPtr h)
        {
            uint pid;
            if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out pid)==0)return "";
            if(h==lastActive && pid==lastOwner)return lastRole;

            lastActive=h;lastOwner=pid;lastRole="";
            var name=new StringBuilder(128);
            GetClassName(h,name,128);
            if(startIds.Contains(pid)&&look.Menu!="Off"){lastRole="Start";return lastRole;}
            if(look.Explorer && name.ToString()=="CabinetWClass"){
                uint owner;
                if(GetWindowThreadProcessId(GetShellWindow(),out owner)!=0 && pid==owner)lastRole="Explorer";
            }else if(name.ToString()=="Windows.UI.Core.CoreWindow" || name.ToString()=="Windows.UI.Composition.DesktopWindowContentBridge"
                || name.ToString().StartsWith("WinUIDesktopWin32WindowClass",StringComparison.Ordinal)
                || name.ToString()=="XamlExplorerHostIslandWindow" || name.ToString()=="ControlCenterWindow"){
                try {
                    using(var p=Process.GetProcessById((int)pid)){
                        if(p.ProcessName=="StartMenuExperienceHost" && look.Menu!="Off")lastRole="Start";
                        else if(look.Panels && (p.ProcessName=="ShellExperienceHost" || p.ProcessName=="ShellHost"))lastRole="Panel";
                    }
                } catch(ArgumentException){} catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){}
            }
            return lastRole;
        }
        void Track(IntPtr h,string role)
        {
            Bounds native;int hidden;
            if(!IsWindowVisible(h)||IsIconic(h)||!GetWindowRect(h,out native)||native.Right<=native.Left||native.Bottom<=native.Top)return;
            if(DwmGetWindowAttribute(h,14,out hidden,4)==0 && hidden!=0)return;
            var r=new Rect(native.Left,native.Top,native.Right-native.Left,native.Bottom-native.Top);
            var display=Forms.Screen.FromHandle(h).Bounds;
            var m=new Rect(display.Left,display.Top,display.Width,display.Height);
            if(role=="Start"){
                menuHere=true;
                if(r.Width>m.Width*.96 && r.Height>m.Height*.91){
                    if(menuSource!=h){
                        menuSource=h;pending=null;panel=companion=Rect.Empty;nextMeasure=DateTime.UtcNow.AddMilliseconds(240);
                    }
                    if(pending!=null && pending.IsCompleted){
                        var sample=pending.Result;
                        panel=sample.Content;companion=sample.Companion;
                        pending=null;
                    }
                    if(pending==null && DateTime.UtcNow>=nextMeasure){
                        nextMeasure=DateTime.UtcNow.AddMilliseconds(1750);
                        pending=MenuBounds.Measure(h,r,Math.Max(1,GetDpiForWindow(h)/96.0));
                    }
                    if(panel.IsEmpty)return;
                    r=panel;
                    if(look.Companion && Fits("Companion",companion,m)){
                        var side=companion;
                        double pad=Math.Round(4*Math.Max(1,GetDpiForWindow(h)/96.0));
                        side.Inflate(pad,pad);
                        // A zero key is reserved for this second frame of the same host.
                        PlaceLayer(IntPtr.Zero,"Companion",Rect.Intersect(m,side),native);
                    }
                }
            }
            if(!Fits(role,r,m))return;
            if(role=="Taskbar"){
                // Avoid painting over a full-screen app or a bar that is sliding out of sight.
                var pt=new Pixel{X=(int)(r.X+r.Width/2),Y=(int)(r.Y+r.Height/2)};
                if(GetAncestor(WindowFromPoint(pt),2)!=h)return;
            }
            if(role=="Explorer"){
                if(IsZoomed(h))return;
                double frame=Math.Max(3,Math.Round(7*GetDpiForWindow(h)/96.0));
                r=new Rect(r.Left+frame,r.Top,r.Width-frame*2,r.Height-frame);
            }
            double scale=Math.Max(1,GetDpiForWindow(h)/96.0);
            if(role=="Start"){
                // The privileged Windows surface may sit above normal topmost
                // windows. Leave the stroke outside the measured panel.
                double extra=Math.Round((look.Inset+4)*scale);
                r.Inflate(extra,extra);
            }
            if(role=="Taskbar"){
                double overlap=Math.Round((look.Gap+(look.Bar=="Tiles"?5:2))*scale);
                if(r.Width>r.Height){
                    if(r.Top>m.Top+m.Height*.5)r.Y-=overlap;
                    r.Height+=overlap;
                }else{
                    if(r.Left>m.Left+m.Width*.5)r.X-=overlap;
                    r.Width+=overlap;
                }
            }
            PlaceLayer(h,role,Rect.Intersect(m,r),native);
        }
        void PlaceLayer(IntPtr h,string role,Rect r,Bounds native)
        {
            if(r.IsEmpty)return;
            r=new Rect(Math.Round(r.X),Math.Round(r.Y),Math.Round(r.Width),Math.Round(r.Height));
            Layer layer;
            if(!layers.TryGetValue(h,out layer)){
                layer=new Layer(role,look,scene);
                layers.Add(h,layer);
            }
            if(role=="Taskbar" && look.FitButtons && (look.Bar=="Tiles"||look.Bar=="Islands") && r.Width>r.Height){
                layer.Fit(h,new Rect(native.Left,native.Top,native.Right-native.Left,native.Bottom-native.Top),tick.Interval.TotalMilliseconds>300);
                Matched=Math.Max(0,layer.Count);
            }
            if(layer.Place(r)){used.Add(h);seen.Add(role);}
        }
        void Update()
        {
            try {
                used.Clear();menuHere=false;
                bool paused=SystemParameters.HighContrast;
                if(++checks%12==1){
                    bool battery=Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
                    tick.Interval=TimeSpan.FromMilliseconds(battery&&look.Quiet?470:200);
                }
                if(!paused){
                    if(look.Bar!="Off")foreach(var h in shell.Taskbars().Keys)Track(h,"Taskbar");
                    var focus=GetForegroundWindow();
                    string role=Role(focus);
                    if(role!="")Track(focus,role);
                    if(look.Menu!="Off" && role!="Start"){
                        if(++retry>=90){retry=0;RefreshStart();}
                        var menu=FindMenu(focus);
                        if(menu!=IntPtr.Zero)Track(menu,"Start");
                    }
                }
                if(!menuHere){menuSource=IntPtr.Zero;panel=companion=Rect.Empty;pending=null;}
                foreach(var h in layers.Keys.Where(x=>!used.Contains(x)).ToArray()){
                    layers[h].Window.Close();layers.Remove(h);
                }
                State=paused?"Paused for high contrast":used.Count==0?"Waiting for a visible surface":
                    "Showing "+String.Join(", ",used.Select(h=>layers[h].Role));
            } catch(Exception ex){Stop();State="Paused · "+ex.Message;}
        }
        internal void Stop()
        {
            tick.Stop();pending=null;menuSource=IntPtr.Zero;panel=companion=Rect.Empty;lastActive=IntPtr.Zero;lastOwner=0;lastRole="";
            foreach(var layer in layers.Values)layer.Window.Close();
            layers.Clear();State="Off";
        }
        public void Dispose(){Stop();}
    }
}
