using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace VantaGlass
{
    // Coordinates are physical pixels. The journal records geometry, never arbitrary region
    // data. Only a plain (absent or exactly full-size) starting region is eligible.
    internal sealed class TaskbarShapeWindow
    {
        public long Handle,Started;
        public uint Owner;
        public int Left,Top,Width,Height,Dpi,Edge;
        public string Style;
        public bool Full,Auto;
        internal IntPtr Hwnd {get{return new IntPtr(Handle);}}
        internal int Depth {get{return Edge%2==0?Width:Height;}}
        internal int Length {get{return Edge%2==0?Height:Width;}}
        internal bool Valid()
        {
            return Owner!=0 && Started>0 && Handle!=0 && Edge>=0 && Edge<=3 &&
                Dpi>=72 && Dpi<=768 && Depth>=20 && Depth<=1024 && Length<=32768 &&
                Length>=Depth*4 && Array.IndexOf(NativeTaskbarShape.Styles,Style)>=0;
        }
        internal bool Matches(TaskbarShapeWindow w)
        {
            return w!=null && w.Left==Left && w.Top==Top && w.Width==Width &&
                w.Height==Height && w.Edge==Edge && w.Dpi==Dpi;
        }
    }

    internal class TaskbarShapeSystem:NativeStyle
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect {public int L,T,R,B;}
        [StructLayout(LayoutKind.Sequential)]
        struct Monitor {public int Size;public Rect Screen,Work;public uint Flags;}
        [StructLayout(LayoutKind.Sequential)]
        struct AppBar {public int Size;public IntPtr Window;public uint Message,Edge;public Rect Bounds;public IntPtr Param;}
        [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint action,ref AppBar bar);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
        delegate bool MonitorCallback(IntPtr screen,IntPtr dc,ref Rect bounds,IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,MonitorCallback callback,IntPtr data);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr h,ref Monitor info);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h,IntPtr target);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h,IntPtr region,bool redraw);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
        [DllImport("gdi32.dll")] static extern bool EqualRgn(IntPtr a,IntPtr b);
        [DllImport("gdi32.dll")] static extern int CombineRgn(IntPtr dest,IntPtr a,IntPtr b,int mode);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        internal override string Conflict(bool taskbar)
        {
            string warning=base.Conflict(taskbar);
            if(warning!=null)return warning;
            int session;
            using(var self=Process.GetCurrentProcess())session=self.SessionId;
            bool other=false;
            foreach(var process in Process.GetProcessesByName("RoundedTB"))
            using(process){
                try{if(process.SessionId==session)other=true;}
                catch(InvalidOperationException){}
            }
            return other?"Close RoundedTB before changing taskbar corners.":null;
        }
        internal virtual bool AutoHide()
        {
            var bar=new AppBar{Size=Marshal.SizeOf(typeof(AppBar))};
            return (SHAppBarMessage(4,ref bar).ToUInt64()&1)!=0; // ABM_GETSTATE, ABS_AUTOHIDE
        }
        internal virtual long Identity(IntPtr h,uint owner)
        {
            uint current;
            if(GetWindowThreadProcessId(h,out current)==0 || current!=owner)return 0;
            using(var p=Process.GetProcessById((int)owner))return p.StartTime.ToUniversalTime().Ticks;
        }
        internal virtual bool Ready(IntPtr h){return !IsHungAppWindow(h);}
        internal TaskbarShapeWindow Layout(IntPtr h){return Layout(h,AutoHide());}
        internal virtual TaskbarShapeWindow Layout(IntPtr h,bool auto)
        {
            if(!auto && !IsWindowVisible(h))return null;
            IntPtr prior=SetThreadDpiAwarenessContext(new IntPtr(-4));
            if(prior==IntPtr.Zero)return null;
            try{
                Rect b;
                var m=new Monitor{Size=Marshal.SizeOf(typeof(Monitor))};
                if(!GetWindowRect(h,out b))return null;
                if(auto){
                    // An auto-hidden bar may be mostly off-screen or across a monitor
                    // boundary. MonitorFromWindow alone can choose the wrong display.
                    var screens=new List<Rect>();
                    if(!EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,
                        delegate(IntPtr monitor,IntPtr dc,ref Rect bounds,IntPtr data){
                            screens.Add(bounds);return true;
                        },IntPtr.Zero))return null;
                    return AutoLayout(b,screens,(int)GetDpiForWindow(h));
                }
                if(!GetMonitorInfo(MonitorFromWindow(h,0),ref m))return null;
                int edge=Edge(b.L,b.T,b.R,b.B,m.Screen.L,m.Screen.T,m.Screen.R,m.Screen.B);
                if(edge<0)return null;
                return new TaskbarShapeWindow{Left=b.L,Top=b.T,Width=b.R-b.L,Height=b.B-b.T,
                    Dpi=(int)GetDpiForWindow(h),Edge=edge};
            }finally{SetThreadDpiAwarenessContext(prior);}
        }
        // Only the short axis can move. Normalize the motion to the fully shown
        // position so a normal reveal never needs a second SetWindowRgn.
        internal static TaskbarShapeWindow AutoLayout(Rect b,IEnumerable<Rect> screens,int dpi)
        {
            int width=b.R-b.L,height=b.B-b.T;
            if(width<=0 || height<=0)return null;
            TaskbarShapeWindow found=null;
            foreach(var s in screens){
                int edge=-1;
                if(width>height && Math.Abs(b.L-s.L)<=2 && Math.Abs(b.R-s.R)<=2){
                    bool top=b.T<=s.T+2 && b.B>=s.T-2,bottom=b.B>=s.B-2 && b.T<=s.B+2;
                    if(top!=bottom)edge=top?1:3;
                }else if(height>width && Math.Abs(b.T-s.T)<=2 && Math.Abs(b.B-s.B)<=2){
                    bool left=b.L<=s.L+2 && b.R>=s.L-2,right=b.R>=s.R-2 && b.L<=s.R+2;
                    if(left!=right)edge=left?0:2;
                }
                if(edge<0)continue;
                if(found!=null)return null; // Two displays share this edge.
                found=new TaskbarShapeWindow{Auto=true,Edge=edge,Dpi=dpi,Width=width,Height=height,
                    Left=edge==0?s.L:edge==2?s.R-width:b.L,Top=edge==1?s.T:edge==3?s.B-height:b.T};
            }
            return found;
        }
        internal static int Edge(int l,int t,int r,int b,int ml,int mt,int mr,int mb)
        {
            if(l<ml-2 || t<mt-2 || r>mr+2 || b>mb+2)return -1;
            bool left=Math.Abs(l-ml)<=2,right=Math.Abs(r-mr)<=2;
            bool top=Math.Abs(t-mt)<=2,bottom=Math.Abs(b-mb)<=2;
            if(left && right && top!=bottom)return top?1:3;
            if(top && bottom && left!=right)return left?0:2;
            return -1;
        }

        // Only the work-area corners recede. At every position along the taskbar the
        // middle, outer edge and at least 60% of its thickness remain clickable.
        // No holes between dynamic buttons. GDI rectangles exclude their far edge.
        static int Inset(TaskbarShapeWindow w,int y)
        {
            int dip=w.Style=="Soft"?6:w.Style=="Rounded"?13:w.Style=="Capsule"?24:w.Style=="Bevel"?12:8;
            int r=Math.Min(w.Depth*2/5,(dip*w.Dpi+48)/96);
            if(w.Auto){
                // Keep a continuous activation strip (at least four physical pixels,
                // four DIPs on standard taskbars) on the work-area side as well.
                // Side notches stop before the button centers and cannot split the bar.
                int strip=Math.Min(w.Depth/5,Math.Max(4,(4*w.Dpi+95)/96));
                r=Math.Min(r,w.Depth*2/5-strip);
                y-=strip;
                if(y<0 || y>=r)return 0;
                int step=Math.Min(y+1,r-y);
                if(w.Style=="Bevel")return 2*step;
                if(w.Style=="Shelf")return step<=r/4?r/2:r;
                double arc=Math.Sqrt((y+.5)*(r-y-.5));
                return (int)Math.Ceiling(arc)+(w.Style=="Capsule"?r/4:0);
            }
            if(y>=r)return 0;
            if(w.Style=="Bevel")return r-y;
            if(w.Style=="Shelf")return r-y+(y<r/2?2*r:0);
            double d=r-y-0.5;
            return (int)Math.Round(r-Math.Sqrt(r*r-d*d));
        }
        static IntPtr RectRegion(int l,int t,int r,int b)
        {
            IntPtr result=CreateRectRgn(l,t,r,b);
            if(result==IntPtr.Zero)throw new InvalidOperationException("Windows could not prepare a taskbar shape.");
            return result;
        }
        internal static IntPtr Shape(TaskbarShapeWindow w)
        {
            if(!w.Valid())throw new ArgumentException("Unsupported taskbar dimensions or style.");
            IntPtr region=RectRegion(0,0,0,0);
            try{
                for(int y=0;y<w.Depth;){
                    int x=Inset(w,y),end=y+1;
                    while(end<w.Depth && Inset(w,end)==x)end++;
                    int a=y,b=end;
                    if(w.Edge==0 || w.Edge==1){a=w.Depth-end;b=w.Depth-y;}
                    IntPtr band=w.Edge%2==0?RectRegion(a,x,b,w.Length-x):RectRegion(x,a,w.Length-x,b);
                    try{
                        if(CombineRgn(region,region,band,2)==0)throw new InvalidOperationException("Could not combine taskbar edges.");
                    }finally{DeleteObject(band);}
                    y=end;
                }
                return region;
            }catch{DeleteObject(region);throw;}
        }
        internal enum Region {None,Full,OurShape,Other}
        internal Region ReadRegion(TaskbarShapeWindow w)
        {
            IntPtr current=RectRegion(0,0,0,0);
            try{
                int kind=GetWindowRgn(w.Hwnd,current);
                if(kind==0)return Region.None;
                if(kind!=2 && kind!=3)return Region.Other;
                IntPtr reference=kind==2?RectRegion(0,0,w.Width,w.Height):Shape(w);
                try{return EqualRgn(current,reference)?(kind==2?Region.Full:Region.OurShape):Region.Other;}
                finally{DeleteObject(reference);}
            }finally{DeleteObject(current);}
        }
        internal virtual bool WriteRegion(TaskbarShapeWindow w,Region target)
        {
            IntPtr r=target==Region.OurShape?Shape(w):target==Region.Full?RectRegion(0,0,w.Width,w.Height):IntPtr.Zero;
            try{
                if(Identity(w.Hwnd,w.Owner)!=w.Started || !Ready(w.Hwnd))return false;
                if(SetWindowRgn(w.Hwnd,r,true)==0)return false;
                r=IntPtr.Zero; // Windows owns a successfully installed region.
                return true;
            }finally{if(r!=IntPtr.Zero)DeleteObject(r);}
        }
    }

    internal sealed class NativeTaskbarShape:IDisposable
    {
        internal static readonly string[] Styles={"Soft","Rounded","Capsule","Bevel","Shelf"};
        readonly TaskbarShapeSystem shell;
        readonly string journal;
        List<TaskbarShapeWindow> saved;
        DateTime nextConflict,retryUndo;
        internal bool Active {get{return saved!=null;}}
        internal bool Applied {get{return Active && retryUndo==DateTime.MinValue;}}
        internal string Current {get{return Active?saved[0].Style:"Windows";}}
        internal NativeTaskbarShape():this(new TaskbarShapeSystem(),Store.Root){}
        internal NativeTaskbarShape(TaskbarShapeSystem system,string folder)
        {
            shell=system;
            journal=Path.Combine(folder,"taskbar-shape-undo.json");
        }
        static TaskbarShapeSystem.Region Original(TaskbarShapeWindow w)
        {
            return w.Full?TaskbarShapeSystem.Region.Full:TaskbarShapeSystem.Region.None;
        }
        bool Owned(TaskbarShapeWindow w,Dictionary<IntPtr,uint> bars)
        {
            uint owner;
            return bars.TryGetValue(w.Hwnd,out owner) && owner==w.Owner && shell.Identity(w.Hwnd,owner)==w.Started;
        }
        void Save(List<TaskbarShapeWindow> windows)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(journal));
            string temp=journal+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(temp,new JavaScriptSerializer().Serialize(windows));
                File.Move(temp,journal);
            }finally{if(File.Exists(temp))File.Delete(temp);}
            saved=windows;
        }
        internal string Apply(string style)
        {
            if(Array.IndexOf(Styles,style)<0)return "Choose a taskbar shape.";
            if(Active){string undo=Restore();if(Active)return undo;}
            if(File.Exists(journal))return "Restore the previous taskbar shape first.";
            try{
                string warning=shell.Conflict(true);
                if(warning!=null)return warning;
                bool auto=shell.AutoHide();
                var bars=shell.Taskbars();
                if(bars.Count==0 || bars.Count>32)return "No supported Explorer taskbar found.";
                var windows=new List<TaskbarShapeWindow>();
                foreach(var pair in bars){
                    if(!shell.Ready(pair.Key))return "Explorer is busy. Try again in a moment.";
                    var w=shell.Layout(pair.Key,auto);
                    if(auto && (w==null || w.Depth<20))
                        return "Windows has collapsed a taskbar or its screen edge is unclear. Reveal the bar and try again.";
                    if(w==null)return "A taskbar is hidden, moving or away from its screen edge.";
                    w.Handle=pair.Key.ToInt64();w.Owner=pair.Value;
                    w.Started=shell.Identity(pair.Key,pair.Value);w.Style=style;
                    if(!w.Valid())return "Unsupported taskbar size or display scale.";
                    var region=shell.ReadRegion(w);
                    w.Full=region==TaskbarShapeSystem.Region.Full;
                    if(region!=Original(w))return "A taskbar already has a custom shape. Its edges were left alone.";
                    windows.Add(w);
                }
                Save(windows);
                foreach(var w in windows){
                    if(!Owned(w,shell.Taskbars()) || !w.Matches(shell.Layout(w.Hwnd,auto)) ||
                       shell.AutoHide()!=auto || shell.ReadRegion(w)!=Original(w) ||
                       !shell.WriteRegion(w,TaskbarShapeSystem.Region.OurShape) ||
                       shell.ReadRegion(w)!=TaskbarShapeSystem.Region.OurShape)
                        throw new InvalidOperationException("Explorer did not keep the requested shape.");
                }
                nextConflict=DateTime.UtcNow.AddSeconds(5);
                return style+(auto?" side notches":"")+" applied to "+windows.Count+" Windows taskbar"+
                    (windows.Count==1?".":"s.")+(auto?" Move to the screen edge to reveal.":"");
            }catch(Exception e){
                string reason=e is EntryPointNotFoundException?"This version of Windows cannot measure taskbar edges.":e.Message;
                return "Could not apply taskbar shape. "+reason+(Active?" "+Restore():"");
            }
        }
        internal string Tick()
        {
            if(!Active)return null;
            if(retryUndo!=DateTime.MinValue)return DateTime.UtcNow<retryUndo?null:Restore();
            try{
                if(shell.AutoHide()!=saved[0].Auto)return "Auto-hide changed. "+Restore();
                if(DateTime.UtcNow>=nextConflict){
                    nextConflict=DateTime.UtcNow.AddSeconds(5);
                    string conflict=shell.Conflict(true);
                    if(conflict!=null)return conflict+" "+Restore();
                }
                var bars=shell.Taskbars();
                if(bars.Count!=saved.Count)return "Display layout changed. "+Restore();
                foreach(var w in saved){
                    if(!Owned(w,bars) || !shell.Ready(w.Hwnd) || !w.Matches(shell.Layout(w.Hwnd,w.Auto)) ||
                        shell.ReadRegion(w)!=TaskbarShapeSystem.Region.OurShape)
                        return "Explorer changed the taskbar. "+Restore();
                }
                return null;
            }catch(Exception){return "Taskbar check interrupted. "+Restore();}
        }
        internal string Recover()
        {
            if(Active || !File.Exists(journal))return null;
            try{
                if(new FileInfo(journal).Length>32768)throw new InvalidDataException();
                var items=new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=6}
                    .Deserialize<List<TaskbarShapeWindow>>(File.ReadAllText(journal));
                if(items==null || items.Count==0 || items.Count>32)throw new InvalidDataException();
                var handles=new HashSet<long>();
                foreach(var w in items)if(w==null || !w.Valid() || !handles.Add(w.Handle))throw new InvalidDataException();
                saved=items;
            }catch(Exception){return "The saved taskbar undo record is unreadable. Windows was left alone.";}
            return Restore();
        }
        internal string Restore()
        {
            if(!Active)return Recover()??"Windows controls the taskbar shape.";
            bool pending=false,external=false;
            foreach(var w in saved){
                try{
                    var bars=shell.Taskbars();
                    if(!Owned(w,bars)){
                        // Explorer can briefly stop publishing its windows while changing
                        // display modes. Do not release our undo record until the original
                        // window is known to be gone or its shape is no longer installed.
                        if(!bars.ContainsKey(w.Hwnd) && shell.Identity(w.Hwnd,w.Owner)==w.Started &&
                           (!shell.Ready(w.Hwnd) || shell.ReadRegion(w)==TaskbarShapeSystem.Region.OurShape))pending=true;
                        external=true;continue;
                    }
                    if(!shell.Ready(w.Hwnd)){pending=true;continue;}
                    var current=shell.ReadRegion(w);
                    if(current!=TaskbarShapeSystem.Region.OurShape){external|=current!=Original(w);continue;}
                    // An old full rectangle can clip a newly enlarged taskbar. Clear
                    // clipping instead when its dimensions are no longer known to match.
                    var target=w.Full && w.Matches(shell.Layout(w.Hwnd))?Original(w):TaskbarShapeSystem.Region.None;
                    if(!shell.WriteRegion(w,target) || shell.ReadRegion(w)!=target)pending=true;
                }catch(Exception){pending=true;}
            }
            retryUndo=DateTime.UtcNow.AddSeconds(5);
            if(!pending){
                try{File.Delete(journal);saved=null;retryUndo=DateTime.MinValue;}
                catch(Exception){return "Taskbar released. Could not remove the undo record. Try Restore again.";}
            }
            if(pending)return "Explorer could not restore every taskbar. Undo saved. Try Restore again.";
            return external?"Shape released. Changed or replaced taskbars were left alone.":"Windows taskbar shape restored.";
        }
        public void Dispose(){if(Active)Restore();}
    }
}
