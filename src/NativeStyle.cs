using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace VantaGlass
{
    // WCA_ACCENT_POLICY is an optional compatibility feature. The modern XAML
    // taskbar may accept the attribute without using it for its background.
    [StructLayout(LayoutKind.Sequential)]
    internal struct TaskbarAccent
    {
        internal uint State, Flags, Color, Animation;

        internal static uint Parse(string accent)
        {
            uint rgb;
            if(accent==null || accent.Length!=7 || accent[0]!='#' ||
               !UInt32.TryParse(accent.Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb))
                throw new ArgumentException("Choose a six-digit color such as #DC2349.");
            return rgb;
        }

        internal static TaskbarAccent Create(string style,string accent,int strength=-1)
        {
            const uint Transparent=2, Acrylic=4, UseColor=2;
            if(strength < -1 || strength>100)throw new ArgumentOutOfRangeException("strength");
            uint alpha=(uint)Math.Max(1,(strength*255+50)/100)<<24;
            switch(style)
            {
                case "Clear": return new TaskbarAccent { State=Transparent,Flags=UseColor };
                case "Frost": return new TaskbarAccent { State=Acrylic,Flags=UseColor,Color=(strength<0?0x85000000:alpha)|0x181110 };
                case "Tint":
                    uint rgb=Parse(accent);
                    // Darken the selected color for light taskbar labels. Win32 uses AABBGGRR.
                    uint r=8+(rgb>>16)/3, g=8+((rgb>>8)&255)/3, b=12+(rgb&255)/3;
                    return new TaskbarAccent { State=Transparent,Flags=UseColor,Color=(strength<0?0xCD000000:alpha)|(b<<16)|(g<<8)|r };
                default: throw new ArgumentException("Choose Windows, Clear, Frost or Tint.");
            }
        }
    }

    // Keep all desktop writes behind this boundary so tests can use an in-memory shell.
    internal class NativeStyle
    {
        [StructLayout(LayoutKind.Sequential)]
        struct AttributeData { public int Attribute; public IntPtr Data; public UIntPtr Size; }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent,IntPtr previous,string name,string title);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("user32.dll")] static extern bool GetWindowCompositionAttribute(IntPtr window,ref AttributeData data);
        [DllImport("user32.dll")] static extern bool SetWindowCompositionAttribute(IntPtr window,ref AttributeData data);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr window,uint message,IntPtr w,IntPtr l,uint flags,uint timeout,out UIntPtr result);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr LoadImage(IntPtr instance,string path,uint type,int width,int height,uint flags);
        [DllImport("user32.dll",SetLastError=true)]
        static extern IntPtr CopyImage(IntPtr original,uint type,int width,int height,uint flags);
        [DllImport("user32.dll")] internal static extern bool DestroyCursor(IntPtr cursor);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetSystemCursor(IntPtr cursor,uint id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool SystemParametersInfo(uint action,uint parameter,IntPtr data,uint flags);

        internal virtual string Conflict(bool taskbar)
        {
            if(System.Windows.Forms.SystemInformation.HighContrast)
                return "High contrast is enabled. Windows keeps control of this appearance.";
            int session;
            using(var current=Process.GetCurrentProcess())session=current.SessionId;
            var names=new List<string>{"LiteWallpaper.Runtime","LiteWallpaper"};
            if(taskbar)names.AddRange(new[]{"TranslucentTB","TaskbarX"});
            foreach(string name in names)
            {
                bool active=false;
                foreach(var p in Process.GetProcessesByName(name))
                using(p)
                {
                    try { if(p.SessionId==session)active=true; }
                    catch(InvalidOperationException) { } // The other program exited.
                }
                if(active)return "Exit "+(name.StartsWith("LiteWallpaper",StringComparison.Ordinal)?"Lite Wallpaper":name)+
                    " before applying this effect. Two apps could overwrite each other.";
            }
            return null;
        }

        internal virtual Dictionary<IntPtr,uint> Taskbars()
        {
            var bars=new Dictionary<IntPtr,uint>();
            uint shell;
            if(GetWindowThreadProcessId(GetShellWindow(),out shell)==0 || shell==0)return bars;
            foreach(string name in new[]{"Shell_TrayWnd","Shell_SecondaryTrayWnd"})
            {
                IntPtr bar=IntPtr.Zero;
                for(int i=0;i<32;i++)
                {
                    bar=FindWindowEx(IntPtr.Zero,bar,name,null);
                    if(bar==IntPtr.Zero || bars.ContainsKey(bar))break;
                    uint owner;
                    if(GetWindowThreadProcessId(bar,out owner)!=0 && owner==shell)bars.Add(bar,owner);
                }
            }
            return bars;
        }

        static bool Policy(IntPtr bar,bool write,ref TaskbarAccent value)
        {
            int size=Marshal.SizeOf(typeof(TaskbarAccent));
            var data=new AttributeData { Attribute=19,Size=(UIntPtr)size,Data=Marshal.AllocHGlobal(size) };
            IntPtr buffer=data.Data;
            try
            {
                Marshal.StructureToPtr(value,buffer,false);
                if(write)return SetWindowCompositionAttribute(bar,ref data);
                if(!GetWindowCompositionAttribute(bar,ref data))return false;
                value=(TaskbarAccent)Marshal.PtrToStructure(buffer,typeof(TaskbarAccent));
                return true;
            }
            catch(EntryPointNotFoundException){return false;}
            finally {Marshal.FreeHGlobal(buffer);}
        }
        internal virtual TaskbarAccent? Read(IntPtr bar)
        {
            var value=new TaskbarAccent();
            if(Policy(bar,false,ref value))return value;
            return null;
        }
        internal virtual bool Write(IntPtr bar,TaskbarAccent value) {return Policy(bar,true,ref value);}
        internal virtual bool Refresh(IntPtr bar)
        {
            const uint ThemeChanged=0x031A,AbortIfHung=2,Block=1;
            UIntPtr result;
            return SendMessageTimeout(bar,ThemeChanged,IntPtr.Zero,IntPtr.Zero,AbortIfHung|Block,200,out result)!=IntPtr.Zero;
        }

        internal static IntPtr PrepareCursor(string file,int size=0)
        {
            const uint Cursor=2,FromFile=0x10,DefaultSize=0x40;
            IntPtr source=LoadImage(IntPtr.Zero,file,Cursor,size,size,FromFile|(size>0?0u:DefaultSize));
            if(source==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"Windows could not read "+Path.GetFileName(file)+".");
            if(size>0)return source;
            try
            {
                // No LR_COPYRETURNORG. SetSystemCursor consumes its own private copy.
                IntPtr copy=CopyImage(source,Cursor,0,0,0);
                if(copy==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"Windows could not copy a pointer.");
                return copy;
            }
            finally {DestroyCursor(source);}
        }
        internal virtual bool Replace(IntPtr cursor,uint id) {return SetSystemCursor(cursor,id);}
        internal virtual bool Reload()
        {
            const uint SetCursors=0x0057;
            return SystemParametersInfo(SetCursors,0,IntPtr.Zero,0);
        }
    }
}
