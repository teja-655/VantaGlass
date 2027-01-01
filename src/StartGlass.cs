using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace VantaGlass
{
    // Apply to a single verified, visible Start menu. No new windows,
    // hooks or replacement surfaces. Readback confirms a
    // Windows attribute, not the pixels drawn by the Windows compositor.
    internal sealed class StartGlass : IDisposable
    {
        readonly StartGlassHost host;
        readonly Func<long> now;
        long deadline, nextDiagnostic;
        string declined;
        bool armed, disposed;
        IntPtr target;
        uint pid, thread;
        byte alpha;
        bool confirmed;
        internal bool Running {get{return armed || target!=IntPtr.Zero;}}
        internal bool Applied {get{return target!=IntPtr.Zero && confirmed;}}
        internal bool Verified {get;private set;}
        internal bool Previewing {get{return armed && deadline!=0;}}
        internal bool CanKeep {get{return Previewing && Verified && Seconds>0;}}
        internal int Opacity {get;private set;}
        internal int Seconds {get{return Previewing?(int)Math.Max(0,(deadline-now()+999)/1000):0;}}
        internal string Status {get;private set;}
        internal bool SystemGlassOnly {get;private set;}
        internal bool CheckRenderer()
        {
            if(!Running)SystemGlassOnly=host.NeedsSystemGlass();
            return SystemGlassOnly;
        }

        internal StartGlass():this(new StartGlassHost(),()=>(long)(Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency)){}
        internal StartGlass(StartGlassHost host,Func<long> milliseconds)
        {
            this.host=host;
            now=milliseconds;
            Opacity=88;
            Status="Start opacity is off. Windows controls the menu.";
        }

        internal string Preview(int opacityPercent)
        {
            if(disposed)return Status="Start opacity is closed.";
            if(opacityPercent<75 || opacityPercent>99)return Status="Choose 75 to 99% opacity.";
            if(Running){Stop();if(Running)return Status;}
            try {
                string conflict=host.Conflict();
                if(conflict!=null)return Status=conflict;
            }
            catch(Exception){return Status="Could not check for other stylers. Start is unchanged.";}
            Opacity=opacityPercent;
            alpha=(byte)((Opacity*255+50)/100);
            deadline=now()+30000;
            nextDiagnostic=0;
            declined=null;
            armed=true;
            Status="Open Start within 30 seconds to try "+Opacity+"% opacity.";
            return Status;
        }

        internal string Keep()
        {
            Tick();
            if(CanKeep){
                deadline=0;
                Status="Start opacity "+Opacity+"% for this session. Stop to turn it off.";
            }
            else if(Previewing)Status="Open Start first. Keep needs a verified opacity reading.";
            return Status;
        }

        // Only an explicit local choice can resume a previously tested effect.
        // Each new Start window is still checked before applying any style.
        internal string Resume(int percent)
        {
            if(Running || disposed)return Status;
            Preview(percent);
            if(!Previewing)return Status;
            deadline=0;
            return Status="Ready for Start at "+Opacity+"% opacity. Stop to forget this setting.";
        }

        internal string Stop(){return Finish("Start opacity is off.");}
        public void Dispose()
        {
            disposed=true;
            Stop();
            if(Running)Stop(); // one last retry for a transient read or reset failure
        }

        string Finish(string reason)
        {
            armed=Verified=false;
            deadline=0;
            string warning=Release();
            return Status=warning??reason;
        }

        void Explain(IntPtr foreground)
        {
            if(!Previewing || Verified || now()<nextDiagnostic)return;
            nextDiagnostic=now()+1000;
            string reason=host.Diagnose(foreground);
            if(reason!=null){
                if(host.NeedsSystemGlass()){
                    SystemGlassOnly=true;
                    Finish(StartGlassHost.SystemGlass);
                }else Status=declined=reason;
            }
        }

        bool SameWindow()
        {
            uint owner;
            return target!=IntPtr.Zero && StartGlassHost.WindowThread(target,out owner)==thread &&
                owner==pid && host.CorrectClass(target);
        }

        // Only remove the WS_EX_LAYERED bit we added. Never replace the full
        // extended style with a stale snapshot. Respect another writer's alpha.
        string Release()
        {
            if(target==IntPtr.Zero)return null;
            bool done=false;
            try {
                if(!SameWindow()){done=true;return "Start closed or changed windows. The previous window is gone.";}
                uint style=StartGlassHost.ReadStyle(target);
                if((style&StartGlassHost.Layered)==0){done=true;return null;}
                if(confirmed && !host.Matches(target,alpha)){
                    done=true;
                    return "Windows or another app changed Start opacity. Its current effect was left alone.";
                }
                if(!SameWindow()){done=true;return "Start changed windows. The new window was left alone.";}
                host.WriteStyle(target,style&~StartGlassHost.Layered);
                if((StartGlassHost.ReadStyle(target)&StartGlassHost.Layered)!=0)
                    throw new InvalidOperationException();
                done=true;
                if(SameWindow())StartGlassHost.Repaint(target);
                return null;
            }
            catch(Exception){
                return "Windows could not confirm the Start reset. Try Stop again. Signing out clears temporary window styles.";
            }
            finally {
                if(done){target=IntPtr.Zero;confirmed=false;}
            }
        }

        internal void Tick()
        {
            if(!Running)return;
            try {
                if(!armed){Stop();return;}
                if(Previewing && Seconds==0){
                    Finish(Verified?"Start preview ended.":declined??"No eligible Start menu appeared during the trial.");
                    return;
                }
                IntPtr h=host.VisibleStart();
                if(target!=IntPtr.Zero){
                    if(!SameWindow()){Finish("Start restarted. Preview again to apply to the new menu.");return;}
                    if(h==target && host.Visible(h)){
                        if(!host.Matches(h,alpha))Finish("Start reset the opacity. Preview stopped.");
                        else if(host.HighContrast())Finish("High contrast is on. Start opacity stopped.");
                        return;
                    }
                    string warning=Release();
                    if(warning!=null){Finish(warning);return;}
                    Status=Previewing?"Windows confirmed "+Opacity+"%. Keep only if Start looked right.":
                        "Ready for the next Start menu at "+Opacity+"% opacity.";
                    return;
                }

                if(h==IntPtr.Zero || !host.Visible(h)){Explain(h);return;}
                uint owner;
                uint tid=StartGlassHost.WindowThread(h,out owner);
                if(tid==0 || owner==0 || !host.IsStart(h,owner)){Explain(h);return;}
                string conflict=host.Conflict();
                if(conflict!=null){Finish(conflict);return;}
                uint style=StartGlassHost.ReadStyle(h);
                string blocked=StartGlassHost.Incompatible(style,StartGlassHost.ReadClassStyle(h));
                if(blocked!=null){SystemGlassOnly=(StartGlassHost.ReadClassStyle(h)&0x60)!=0;Finish(blocked);return;}
                uint check;
                if(!host.Visible(h) || h!=host.VisibleStart() ||
                    tid!=StartGlassHost.WindowThread(h,out check) || owner!=check ||
                    !host.IsStart(h,owner) || StartGlassHost.ReadStyle(h)!=style || (Previewing && Seconds==0))return;

                // Save the lease immediately after the successful style write,
                // before the alpha call or any other operation that may fail.
                host.WriteStyle(h,style|StartGlassHost.Layered);
                target=h;pid=owner;thread=tid;
                if(!SameWindow() || h!=host.VisibleStart() || !host.Visible(h) ||
                    StartGlassHost.ReadStyle(h)!=(style|StartGlassHost.Layered) ||
                    !host.SetAlpha(h,alpha) || !SameWindow()){
                    Finish("Windows did not confirm Start opacity. Preview stopped.");
                    return;
                }
                if(!host.Matches(h,alpha)){
                    // A successful read found different attributes. Never
                    // revert a competing styler's settings, even on first use.
                    target=IntPtr.Zero;
                    Finish("Start did not retain the requested opacity. Its current effect was left alone.");
                    return;
                }
                confirmed=Verified=true;
                Status="Windows reports "+Opacity+"% Start opacity. Check the visible effect.";
            }
            catch(Exception ex){Finish("Start opacity unavailable. "+ex.Message);}
        }
    }

    internal class StartGlassHost
    {
        internal const uint Layered=0x00080000;
        const int Extended=-20;
        const uint AlphaOnly=2;
        [StructLayout(LayoutKind.Sequential)]
        struct Rect {internal int Left,Top,Right,Bottom;}
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll",EntryPoint="GetWindowThreadProcessId")]
        internal static extern uint WindowThread(IntPtr h,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int length);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(
            IntPtr parent,IntPtr after,string type,string caption);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint flag);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(uint pid,out uint session);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(
            SafeProcessHandle process,uint flags,StringBuilder path,ref int size);
        [DllImport("kernel32.dll")] static extern void SetLastError(uint value);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW",SetLastError=true)] static extern uint GetLong(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="GetClassLongW",SetLastError=true)] static extern uint GetClassLong(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)] static extern uint SetLong(IntPtr h,int index,uint value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h,out uint key,out byte alpha,out uint flags);
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h,IntPtr rect,IntPtr region,uint flags);

        internal virtual bool HighContrast(){return System.Windows.Forms.SystemInformation.HighContrast;}
        internal virtual string Conflict()
        {
            if(Environment.OSVersion.Version.Build<22000)return "Start opacity requires Windows 11.";
            return new NativeStyle().Conflict(true);
        }

        static readonly string[] Classes={"Windows.UI.Core.CoreWindow","XamlExplorerHostIslandWindow"};
        internal static bool KnownClass(string name)
        {
            return Array.IndexOf(Classes,name)>=0;
        }

        internal static bool KnownImage(string path)
        {
            string expected=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe");
            return String.Equals(expected,path,StringComparison.OrdinalIgnoreCase);
        }

        // On recent builds Search can have keyboard focus while the real Start
        // panel is open. Never target Search. Check window class, visibility,
        // bounds, ownership, session and executable, and reject ambiguity.
        internal virtual IntPtr VisibleStart()
        {
            IntPtr visible=IntPtr.Zero;
            foreach(string type in Classes){
                IntPtr h=IntPtr.Zero;
                for(int i=0;i<64;i++){
                    h=FindWindowEx(IntPtr.Zero,h,type,null);
                    if(h==IntPtr.Zero)break;
                    if(i==63)throw new InvalidOperationException("Could not verify a single Start menu.");
                    if(!IsWindowVisible(h) || IsIconic(h))continue;
                    uint owner;
                    if(WindowThread(h,out owner)==0 || !Visible(h) || !IsStart(h,owner))continue;
                    if(visible!=IntPtr.Zero)throw new InvalidOperationException("Several Start panels are visible.");
                    visible=h;
                }
            }
            return visible;
        }
        static string ClassName(IntPtr h)
        {
            var name=new StringBuilder(128);
            return GetClassName(h,name,name.Capacity)>0?name.ToString():null;
        }
        internal virtual bool CorrectClass(IntPtr h){return KnownClass(ClassName(h));}
        // Read-only capability check. A hidden Start host is useful for choosing
        // controls, but never establishes eligibility for a window style write.
        internal const string SystemGlass="Start does not support opacity on this window. Use a Windows glass finish.";
        internal virtual bool NeedsSystemGlass()
        {
            try {
                foreach(string type in Classes){
                    IntPtr h=IntPtr.Zero;
                    for(int i=0;i<32;i++){
                        h=FindWindowEx(IntPtr.Zero,h,type,null);
                        if(h==IntPtr.Zero)break;
                        uint owner;
                        if(WindowThread(h,out owner)==0 || !IsStart(h,owner))continue;
                        if((ReadClassStyle(h)&0x60)!=0)return true;
                    }
                }
            }catch(Exception){ /* Let the visible-window trial do its own checks. */ }
            return false;
        }
        internal virtual bool Visible(IntPtr h)
        {
            return CorrectClass(h) && VisibilityIssue(h)==null;
        }
        static string VisibilityIssue(IntPtr h)
        {
            Rect rect;int cloak;
            if(GetAncestor(h,2)!=h)return "Start focus is on a child window.";
            if(GetWindow(h,4)!=IntPtr.Zero)return "Start is owned by another window.";
            if(!IsWindowVisible(h) || IsIconic(h))return "Start is hidden or minimized.";
            if(!GetWindowRect(h,out rect))return "Windows did not return Start bounds.";
            if(rect.Right-rect.Left<190 || rect.Bottom-rect.Top<150)return "Start is too small to verify.";
            if(DwmGetWindowAttribute(h,14,out cloak,4)!=0)return "Windows could not verify Start visibility.";
            return cloak==0?null:"Windows has cloaked the Start window.";
        }

        // Only a diagnosis. This path never supplies a handle for style changes.
        // While waiting for a first trial, check for an actual visible Start
        // window behind a different foreground surface at most once per second.
        // No titles, user paths, other window contents or identities are logged.
        internal virtual string Diagnose(IntPtr candidate)
        {
            IntPtr foreground=GetForegroundWindow();
            uint activePid=0;
            if(foreground!=IntPtr.Zero)WindowThread(foreground,out activePid);
            var processes=Process.GetProcessesByName("StartMenuExperienceHost");
            try {
                foreach(var process in processes){
                    uint id=(uint)process.Id;
                    if(id==activePid)return Reason(foreground,id,true);
                    foreach(string type in Classes){
                        IntPtr h=IntPtr.Zero;
                        for(int i=0;i<32;i++){
                            h=FindWindowEx(IntPtr.Zero,h,type,null);
                            if(h==IntPtr.Zero)break;
                            uint sizeOwner;int cloak;
                            if(WindowThread(h,out sizeOwner)==0 || sizeOwner!=id || !IsWindowVisible(h) ||
                                IsIconic(h) || DwmGetWindowAttribute(h,14,out cloak,4)!=0 || cloak!=0)continue;
                            return Reason(h,id,false);
                        }
                    }
                }
            }
            finally {foreach(var process in processes)process.Dispose();}
            return null;
        }

        string Reason(IntPtr h,uint id,bool foreground)
        {
            if(!IsStart(h,id))return "Windows could not verify the Start host path or session.";
            string name=ClassName(h);
            if(name==null)return "Windows could not identify the Start window class.";
            string issue=!KnownClass(name)?"Unsupported Start window class "+name+".":
                VisibilityIssue(h)??(foreground?null:"Start is visible but another window has focus.");
            string renderer=Incompatible(ReadStyle(h),ReadClassStyle(h));
            if(renderer!=null)return issue==null?renderer:issue+" "+renderer;
            return issue;
        }

        internal virtual bool IsStart(IntPtr h,uint pid)
        {
            uint ours,theirs;
            if(!ProcessIdToSessionId(GetCurrentProcessId(),out ours) ||
                !ProcessIdToSessionId(pid,out theirs) || ours!=theirs)return false;
            using(var process=OpenProcess(0x1000,false,pid)){ // PROCESS_QUERY_LIMITED_INFORMATION
                var path=new StringBuilder(1024);
                int length=path.Capacity;
                return !process.IsInvalid && QueryFullProcessImageName(process,0,path,ref length) && KnownImage(path.ToString());
            }
        }

        internal static string Incompatible(uint style,uint classStyle)
        {
            if((style&Layered)!=0)return "Start already uses layered rendering. Its opacity was left alone.";
            // Preserve WS_EX_NOREDIRECTIONBITMAP. It describes where the
            // app renders, and does not exclude a whole-window alpha trial.
            if((style&0x20)!=0 || (classStyle&0x60)!=0)
                return "This Start window is incompatible with whole-window opacity.";
            return null;
        }

        internal static uint ReadStyle(IntPtr h)
        {
            SetLastError(0);
            uint value=GetLong(h,Extended);
            if(value==0 && Marshal.GetLastWin32Error()!=0)throw new InvalidOperationException("Cannot verify Start window style.");
            return value;
        }
        internal static uint ReadClassStyle(IntPtr h)
        {
            SetLastError(0);
            uint value=GetClassLong(h,-26);
            if(value==0 && Marshal.GetLastWin32Error()!=0)throw new InvalidOperationException("Cannot verify Start class style.");
            return value;
        }
        internal virtual void WriteStyle(IntPtr h,uint style)
        {
            SetLastError(0);
            uint previous=SetLong(h,Extended,style);
            if(previous==0 && Marshal.GetLastWin32Error()!=0)throw new InvalidOperationException("Windows refused the Start style change.");
        }
        internal virtual bool SetAlpha(IntPtr h,byte value)
        {
            return SetLayeredWindowAttributes(h,0,value,AlphaOnly);
        }
        internal virtual bool Matches(IntPtr h,byte value)
        {
            uint key,flags;byte read;
            if((ReadStyle(h)&Layered)==0)return false;
            // A read error is not evidence of another writer. During initial
            // apply, roll back immediately. During reset, retain for a retry.
            if(!GetLayeredWindowAttributes(h,out key,out read,out flags))
                throw new InvalidOperationException("Windows could not read back Start opacity.");
            return flags==AlphaOnly && read==value;
        }
        internal static void Repaint(IntPtr h)
        {
            RedrawWindow(h,IntPtr.Zero,IntPtr.Zero,0x485); // invalidate, erase, frame and children
        }
    }
}
