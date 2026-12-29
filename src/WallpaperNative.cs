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
        readonly bool raised;
        readonly uint pid;

        WallpaperNative(IntPtr shellWindow, IntPtr iconView, IntPtr worker, uint shellPid, bool layered)
        {
            shell = shellWindow;
            raised = layered;
            parent = raised ? shell : worker;
            pid = shellPid;
            icons = iconView;
            backdrop = worker;
        }

        [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr handle);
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

        public static WallpaperNative Locate(ref IntPtr requestedShell)
        {
            IntPtr desk = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
            uint owner = Owner(desk);
            if (owner == 0 || owner != Owner(GetShellWindow())) return null;
            var found = Inspect(desk, owner);
            if (found != null || requestedShell == desk) return found;

            // Bounded, one-time request to Explorer to separate its wallpaper and icon
            // layers. Never hide WorkerW, patch Explorer, or change the Windows wallpaper.
            // A sign-in before Explorer is ready must not consume this request.
            requestedShell = desk;
            UIntPtr ignored;
            const uint abortIfHung = 2, makeLayers = 0x052c;
            if (SendMessageTimeout(desk, makeLayers, new IntPtr(13), IntPtr.Zero,
                    abortIfHung, 250, out ignored) != IntPtr.Zero)
                SendMessageTimeout(desk, makeLayers, new IntPtr(13), new IntPtr(1),
                    abortIfHung, 250, out ignored);
            return Inspect(desk, owner);
        }

        static WallpaperNative Inspect(IntPtr desk, uint owner)
        {
            if (owner != Owner(desk)) return null;
            IntPtr view = FindWindowEx(desk, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (Owner(view) == owner)
            {
                // Recent Windows 11 builds keep the icons and wallpaper as siblings.
                IntPtr background = FindWindowEx(desk, IntPtr.Zero, "WorkerW", null);
                if (Owner(background) == owner && IsWindowVisible(background) &&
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
                IntPtr next = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null);
                if (Owner(next) == owner && IsWindowVisible(next) &&
                    FindWindowEx(next, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero)
                    return new WallpaperNative(desk, classicView, next, owner, false);
            }
            return null;
        }

        public bool Valid
        {
            get
            {
                return Owner(shell) == pid && Owner(GetShellWindow()) == pid &&
                    Owner(backdrop) == pid && Owner(icons) == pid &&
                    IsWindowVisible(parent) && IsWindowVisible(backdrop) &&
                    (raised ? GetParent(icons) == parent && GetParent(backdrop) == parent
                            : GetParent(icons) != parent &&
                              FindWindowEx(parent, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero);
            }
        }

        public HwndSource Create()
        {
            if (!Valid) throw new InvalidOperationException("Desktop changed.");
            var config = new HwndSourceParameters("VantaGlass.Wallpaper", 1, 1)
            {
                ParentWindow = parent,
                WindowStyle = 0x40000000 | 0x04000000 | 0x02000000, // child, clip siblings and children
                ExtendedWindowStyle = 0x08000000 | 0x00000004,       // no activation or parent notification
                AcquireHwndFocusInMenuMode = false
            };
            var source = new HwndSource(config);
            source.AddHook(PreventFocus);
            return source;
        }

        static IntPtr PreventFocus(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x0021) { handled = true; return new IntPtr(3); }  // MA_NOACTIVATE
            if (message == 0x0084) { handled = true; return new IntPtr(-1); } // HTTRANSPARENT
            return IntPtr.Zero;
        }

        public bool Present(IntPtr child,int monitorIndex=0)
        {
            if (!Valid || child == IntPtr.Zero || GetParent(child) != parent) return false;
            var screens=Screen.AllScreens;
            var monitor = monitorIndex>=0 && monitorIndex<screens.Length ? screens[monitorIndex] : Screen.PrimaryScreen;
            if (monitor == null) return false;
            var area = monitorIndex==-1?SystemInformation.VirtualScreen:monitor.Bounds;
            var origin = new Point { X = area.Left, Y = area.Top };
            Rect bounds;
            if (!ScreenToClient(parent, ref origin) || !GetClientRect(parent, out bounds) ||
                origin.X < 0 || origin.Y < 0 || area.Width <= 0 || area.Height <= 0 ||
                origin.X + area.Width > bounds.Right + 1 || origin.Y + area.Height > bounds.Bottom + 1)
                return false;
            const uint showWithoutActivation = 0x0040 | 0x0010 | 0x0200;
            return SetWindowPos(child, raised ? icons : IntPtr.Zero, origin.X, origin.Y,
                area.Width, area.Height, showWithoutActivation);
        }

        public bool Covered(int monitorIndex=0)
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == GetDesktopWindow() || foreground == shell ||
                foreground == parent || foreground == GetParent(icons) || foreground == backdrop ||
                IsIconic(foreground) || !IsWindowVisible(foreground)) return false;
            var screens=Screen.AllScreens;
            var monitor = monitorIndex>=0 && monitorIndex<screens.Length ? screens[monitorIndex] : Screen.PrimaryScreen;
            Rect box;
            if (monitor == null || !GetWindowRect(foreground, out box)) return false;
            var work = monitor.WorkingArea;
            const int tolerance = 3;
            return box.Left <= work.Left + tolerance && box.Top <= work.Top + tolerance &&
                   box.Right >= work.Right - tolerance && box.Bottom >= work.Bottom - tolerance;
        }
    }
}
