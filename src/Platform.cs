using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace VantaGlass
{
    internal static class Platform
    {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static bool Login
        {
            get {
                using(var k=Registry.CurrentUser.OpenSubKey(RunKey))
                    return k!=null && String.Equals(k.GetValue("VantaGlass") as string,Command,StringComparison.OrdinalIgnoreCase);
            }
            set {
                using(var k=Registry.CurrentUser.CreateSubKey(RunKey)) {
                    if(value) k.SetValue("VantaGlass",Command);
                    else if(Login) k.DeleteValue("VantaGlass",false);
                }
            }
        }
        internal static bool PreviousLogin
        {
            get{
                using(var k=Registry.CurrentUser.OpenSubKey(RunKey)){
                    string current=k==null?null:k.GetValue("VantaGlass") as string;
                    return !String.IsNullOrEmpty(current) && !String.Equals(current,Command,StringComparison.OrdinalIgnoreCase);
                }
            }
        }
        static string Command {get{return "\""+typeof(Program).Assembly.Location+"\" --tray";}}
        internal static async Task SetLockPoster(string file)
        {
            var image=await GetStorageFile(file);
            var op=Windows.System.UserProfile.LockScreen.SetImageFileAsync(image);
            await WaitFor((Windows.Foundation.IAsyncInfo)op);
            op.GetResults();
        }
        internal static async Task<Windows.Storage.StorageFile> GetStorageFile(string file)
        {
            var op=Windows.Storage.StorageFile.GetFileFromPathAsync(Path.GetFullPath(file));
            await WaitFor((Windows.Foundation.IAsyncInfo)op);
            return op.GetResults();
        }
        internal static async Task WaitFor(Windows.Foundation.IAsyncInfo op)
        {
            for(int i=0;op.Status==Windows.Foundation.AsyncStatus.Started;i++)
            {
                if(i>=200) { op.Cancel(); throw new TimeoutException("Windows took too long to respond."); }
                await Task.Delay(50);
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct LastInput {public uint Size; public uint Tick;}
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput input);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        internal static bool Idle(int minutes)
        {
            if(minutes<=0) return false;
            int state;
            if(SHQueryUserNotificationState(out state)!=0 || state!=5) return false;
            var data=new LastInput {Size=8};
            return GetLastInputInfo(ref data) && unchecked((uint)Environment.TickCount-data.Tick)>=minutes*60000u;
        }
        internal static bool OtherWallpaper()
        {
            int session;
            using(var current=Process.GetCurrentProcess())session=current.SessionId;
            bool running=false;
            foreach(string name in new[]{"LiteWallpaper.Runtime","wallpaper32","wallpaper64","Lively"}){
                foreach(var p in Process.GetProcessesByName(name))using(p){
                    try{running|=p.SessionId==session;}catch(InvalidOperationException){}
                }
                if(running)return true;
            }
            return running;
        }
    }
}
