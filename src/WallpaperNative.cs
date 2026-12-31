using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Interop;

namespace VantaGlass
{
    // Explorer does not publish a stable live wallpaper API. Recognize two specific
    // arrangements and refuse every other one. Only our own HWND is ever repositioned.
    internal sealed class WallpaperNative
    {
        readonly IntPtr shell;
        readonly IntPtr parent;
        readonly IntPtr icons;
        readonly IntPtr backdrop;
        readonly bool raised, isolated;
        readonly uint pid;
        internal bool Composited { get; private set; }

        WallpaperNative(IntPtr shellWindow, IntPtr iconView, IntPtr worker, uint shellPid, bool layered)
        {
            shell = shellWindow;
            raised = layered;
            parent = raised ? shell : worker;
            pid = shellPid;
            icons = iconView;
            backdrop = worker;
        }

        // The standalone check can use only an invisible window owned by this process.
        // It never sends a shell request, even if the window closes during the test.
        WallpaperNative(IntPtr hiddenParent)
        {
            pid=GetCurrentProcessId();
            parent=hiddenParent;
            isolated=raised=true;
        }
        internal static WallpaperNative Preview(IntPtr hiddenParent)
        {
            var target=new WallpaperNative(hiddenParent);
            return target.Valid?target:null;
        }

        [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr handle);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr handle,uint direction);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr handle, ref Point point);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr handle, out Rect rect);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle, out Rect rect);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string title);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetStyle(IntPtr handle, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr target, uint message, IntPtr wParam, IntPtr lParam,
            uint flags, uint timeout, out UIntPtr result);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after,
            int x, int y, int width, int height, uint flags);

        static uint Owner(IntPtr window)
        {
            uint owner;
            return window != IntPtr.Zero && GetWindowThreadProcessId(window, out owner) != 0 ? owner : 0;
        }

        // A clock is a separate non-activating window, even when live wallpaper
        // is off. Locating its anchor must never request new Explorer layers.
        internal static IntPtr IconHost()
        {
            var desk=GetShellWindow();
            uint owner=Owner(desk);
            if(owner==0)return IntPtr.Zero;
            if(IsWindowVisible(desk) && Owner(FindWindowEx(desk,IntPtr.Zero,"SHELLDLL_DefView",null))==owner)
                return desk;
            IntPtr previous=IntPtr.Zero;
            for(int n=0;n<64;n++){
                var worker=FindWindowEx(IntPtr.Zero,previous,"WorkerW",null);
                if(worker==IntPtr.Zero || worker==previous)break;
                previous=worker;
                if(Owner(worker)==owner && IsWindowVisible(worker) &&
                   Owner(FindWindowEx(worker,IntPtr.Zero,"SHELLDLL_DefView",null))==owner)return worker;
            }
            return IntPtr.Zero;
        }

        // Read only. An inactive desktop need not have a backing WorkerW yet.
        internal static string Layout()
        {
            var desk=GetShellWindow();
            var owner=Owner(desk);
            var found=owner==0?null:Inspect(desk,owner);
            return found==null || !found.Valid?"No active wallpaper surface detected":
                (found.raised?"Raised Progman":"Classic WorkerW");
        }

        public static WallpaperNative Locate(ref IntPtr requestedShell)
        {
            // The registered shell is authoritative. An unrelated window can use
            // the same class name, or a stale Progman may survive an Explorer restart.
            IntPtr desk = GetShellWindow();
            uint owner = Owner(desk);
            if (owner == 0) return null;
            IntPtr candidate=IntPtr.Zero;
            for(int n=0;n<32;n++){
                candidate=FindWindowEx(IntPtr.Zero,candidate,"Progman",null);
                if(candidate==IntPtr.Zero || candidate==desk)break;
            }
            if(candidate!=desk)return null;
            var found = Inspect(desk, owner);
            if (found != null || requestedShell == desk) return found;

            // Bounded, one-time request to Explorer to separate its wallpaper and icon
            // layers. Never hide WorkerW, patch Explorer, or change the Windows wallpaper.
            // A sign-in before Explorer is ready must not consume this request.
            UIntPtr ignored;
            const uint abortIfHung = 2, makeLayers = 0x052c;
            if (SendMessageTimeout(desk, makeLayers, new IntPtr(13), IntPtr.Zero,
                    abortIfHung, 250, out ignored) != IntPtr.Zero && Owner(desk)==owner &&
                SendMessageTimeout(desk, makeLayers, new IntPtr(13), new IntPtr(1),
                    abortIfHung, 250, out ignored) != IntPtr.Zero)
                requestedShell = desk;
            return Inspect(desk, owner);
        }

        static WallpaperNative Inspect(IntPtr desk, uint owner)
        {
            if (owner != Owner(desk)) return null;
            IntPtr view = FindWindowEx(desk, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (Owner(view) == owner)
            {
                // Recent Windows 11 builds keep the icons and wallpaper as siblings.
                IntPtr background = BackingWorker(desk, IntPtr.Zero, owner);
                if (background != IntPtr.Zero && Below(view,background) &&
                    ((GetStyle(desk, -20) & 0x00200000) != 0 || (GetStyle(view, -20) & 0x00080000) != 0))
                    return new WallpaperNative(desk, view, background, owner, true);
            }

            // Classic Explorer keeps the icon host and its backing surface as ordered
            // top-level windows. Search only Explorer's own WorkerW windows in Z order.
            IntPtr previous = IntPtr.Zero;
            for (int count = 0; count < 64; count++)
            {
                IntPtr worker = FindWindowEx(IntPtr.Zero, previous, "WorkerW", null);
                if (worker == IntPtr.Zero || worker == previous) break;
                previous = worker;
                if (Owner(worker) != owner || !IsWindowVisible(worker)) continue;
                IntPtr classicView = FindWindowEx(worker, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (Owner(classicView) != owner) continue;
                IntPtr next = BackingWorker(IntPtr.Zero, worker, owner);
                if (next != IntPtr.Zero)
                    return new WallpaperNative(desk, classicView, next, owner, false);
            }
            return null;
        }

        // Transitional shell layouts can contain hidden WorkerW siblings. Never
        // choose another app's window or a second icon host as the parent.
        static IntPtr BackingWorker(IntPtr root, IntPtr previous, uint owner)
        {
            for(int n=0;n<32;n++){
                IntPtr candidate=FindWindowEx(root,previous,"WorkerW",null);
                if(candidate==IntPtr.Zero || candidate==previous)break;
                previous=candidate;
                if(Owner(candidate)!=owner || !IsWindowVisible(candidate))continue;
                if(FindWindowEx(candidate,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return IntPtr.Zero;
                return candidate;
            }
            return IntPtr.Zero;
        }

        static bool Below(IntPtr top,IntPtr lower)
        {
            // Bounded walk, permitting several monitor surfaces between these siblings.
            for(int i=0;i<64 && top!=IntPtr.Zero;i++){
                var next=GetWindow(top,2); // GW_HWNDNEXT
                if(next==lower)return true;
                if(next==top)break;
                top=next;
            }
            return false;
        }

        public bool Valid
        {
            get
            {
                if(isolated)return Owner(parent)==pid && !IsWindowVisible(parent);
                return shell == GetShellWindow() && Owner(shell) == pid &&
                    Owner(backdrop) == pid && Owner(icons) == pid &&
                    IsWindowVisible(parent) && IsWindowVisible(backdrop) &&
                    (raised ? GetParent(icons) == parent && GetParent(backdrop) == parent && Below(icons,backdrop)
                            : Owner(GetParent(icons)) == pid && GetParent(icons) != parent &&
                              BackingWorker(IntPtr.Zero,GetParent(icons),pid)==parent);
            }
        }

        public HwndSource Create(bool web=false)
        {
            if (!Valid) throw new InvalidOperationException("Desktop changed.");
            var config = new HwndSourceParameters("VantaGlass.Wallpaper", 1, 1)
            {
                ParentWindow = parent,
                WindowStyle = 0x40000000 | 0x04000000 | 0x02000000, // child, clip siblings and children
                ExtendedWindowStyle = 0x08000000 | 0x00000004,       // no activation or parent notification
                AcquireHwndFocusInMenuMode = false,
                // Declare the composition mode before WPF creates the HwndTarget.
                // Changing WS_EX_LAYERED after creation cannot switch that target.
                // WebView2 requires a regular parent HWND for its own renderer.
                // The WPF pane remains available for its offline fallback poster.
                UsesPerPixelTransparency = raised && !web
            };
            var source = new HwndSource(config);
            source.AddHook(PreventFocus);
            Composited=raised && (GetStyle(source.Handle,-20)&0x00080000)!=0 &&
                source.CompositionTarget.UsesPerPixelOpacity;
            return source;
        }

        static IntPtr PreventFocus(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x0021) { handled = true; return new IntPtr(3); }  // MA_NOACTIVATE
            if (message == 0x0084) { handled = true; return new IntPtr(-1); } // HTTRANSPARENT
            return IntPtr.Zero;
        }

        internal static bool Fits(int x,int y,int width,int height,int parentWidth,int parentHeight)
        {
            return x>=-1 && y>=-1 && width>0 && height>0 && parentWidth>0 && parentHeight>0 &&
                (long)x+width<=(long)parentWidth+1 && (long)y+height<=(long)parentHeight+1;
        }

        public bool Present(IntPtr child,int monitorIndex=0)
        {
            if (!Valid || child == IntPtr.Zero || GetParent(child) != parent || Owner(child)!=GetCurrentProcessId()) return false;
            const uint showWithoutActivation = 0x0040 | 0x0010 | 0x0200;
            if(isolated){
                Rect client;
                return GetClientRect(parent,out client) && client.Right>0 && client.Bottom>0 &&
                    SetWindowPos(child,IntPtr.Zero,0,0,client.Right,client.Bottom,showWithoutActivation);
            }
            var screens=Screen.AllScreens;
            var monitor = monitorIndex>=0 && monitorIndex<screens.Length ? screens[monitorIndex] : Screen.PrimaryScreen;
            if (monitor == null) return false;
            var area = monitorIndex==-1?SystemInformation.VirtualScreen:monitor.Bounds;
            var origin = new Point { X = area.Left, Y = area.Top };
            Rect bounds;
            if (!ScreenToClient(parent, ref origin) || !GetClientRect(parent, out bounds) ||
                !Fits(origin.X,origin.Y,area.Width,area.Height,bounds.Right,bounds.Bottom))return false;
            Rect current;
            if(IsWindowVisible(child) && GetWindowRect(child,out current) &&
               Math.Abs((long)current.Left-area.Left)<=1 && Math.Abs((long)current.Top-area.Top)<=1 &&
               Math.Abs((long)current.Right-area.Right)<=1 && Math.Abs((long)current.Bottom-area.Bottom)<=1 &&
               (!raised || (Below(icons,child) && Below(child,backdrop))))return true;
            if(!SetWindowPos(child, raised ? icons : IntPtr.Zero, origin.X, origin.Y,
                area.Width, area.Height, showWithoutActivation))return false;
            // A successful move can race Explorer recreating its sibling windows.
            return IsWindowVisible(child) && (!raised || (Below(icons,child) && Below(child,backdrop)));
        }

        bool ViewingDesktop(IntPtr foreground)
        {
            return foreground == GetDesktopWindow() || foreground == shell || foreground == parent ||
                   foreground == icons || foreground == GetParent(icons) || foreground == backdrop;
        }

        // A notification "busy" response alone does not mean video is hidden.
        // Require a foreground window covering the actual output. In span mode
        // a full-screen app on one monitor must not stop all the other monitors.
        internal bool Covered(int monitorIndex,out bool full)
        {
            full=false;
            if(isolated)return false;
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || ViewingDesktop(foreground) ||
                IsIconic(foreground) || !IsWindowVisible(foreground)) return false;
            var screens=Screen.AllScreens;
            var monitor = monitorIndex>=0 && monitorIndex<screens.Length ? screens[monitorIndex] : Screen.PrimaryScreen;
            Rect box;
            if (monitor == null || !GetWindowRect(foreground, out box)) return false;
            if(monitorIndex==-1){
                foreach(var s in screens)if(!Covers(box,s.WorkingArea))return false;
                full=Covers(box,SystemInformation.VirtualScreen);
                return true;
            }
            full=Covers(box,monitor.Bounds);
            return Covers(box,monitor.WorkingArea);
        }

        static bool Covers(Rect box,System.Drawing.Rectangle work)
        {
            const int tolerance = 3;
            return box.Left <= work.Left + tolerance && box.Top <= work.Top + tolerance &&
                   box.Right >= work.Right - tolerance && box.Bottom >= work.Bottom - tolerance;
        }
    }
}
