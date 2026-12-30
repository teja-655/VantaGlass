using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace VantaGlass
{
    // Only these descriptors can cross the boundary to the Windows profile.
    // Neither imported looks nor a journal can supply a key, path or value name.
    internal sealed class ShellOption
    {
        internal const string Start="Start", Bar=@"Explorer\Advanced", Colors=@"Themes\Personalize";
        internal readonly string Group,Key,Name,Note;
        internal readonly string[] Labels;
        internal readonly int Default;
        ShellOption(string group,string key,string name,string note,int fallback,params string[] labels)
        {
            Group=group;Key=key;Name=name;Note=note;Default=fallback;Labels=labels;
        }
        internal bool Valid(int value){return value>=0 && value<Labels.Length;}
        internal string Label(int? value){return value.HasValue?Labels[value.Value]:"Windows default";}
        internal static readonly ShellOption[] All={
            new ShellOption(Start,"StartMenuSize","Start size","Choose the size of the Windows menu.",0,"Automatic","Small","Large"),
            new ShellOption(Start,"ShowPinnedSection","Pinned","Hide or reveal the section without unpinning apps.",1,"Hide","Show"),
            new ShellOption(Start,"ShowAllAppsSection","All apps","Show the full app list inside Start.",1,"Hide","Show"),
            new ShellOption(Bar,"TaskbarSize","Taskbar size","Small reduces bar height on supported horizontal taskbars.",0,"Default","Small"),
            new ShellOption(Bar,"TaskbarAl","Alignment","Move Start and the app buttons together.",1,"Left","Center"),
            new ShellOption("AppBar","AutoHide","Auto-hide","Move to the screen edge to reveal the taskbar.",0,"Off","On"),
            new ShellOption("Search","SearchboxTaskbarMode","Search","Windows can shorten the box on a narrow bar.",2,"Hide","Icon","Box","Icon + label"),
            new ShellOption(Bar,"ShowTaskViewButton","Task View","The Win + Tab shortcut stays available.",1,"Hide","Show"),
            new ShellOption(Bar,"TaskbarGlomLevel","Combine buttons","Group windows from the same app on the main bar.",0,"Always","When full","Never"),
            new ShellOption(Bar,"TaskbarBadges","Badges","Allow counters on supported app icons.",1,"Off","On"),
            new ShellOption(Bar,"TaskbarFlashing","Flashing","Allow app buttons to flash for attention.",1,"Off","On"),
            new ShellOption(Bar,"TaskbarSd","Show desktop corner","Click the far corner to reveal the desktop.",1,"Off","On"),
            new ShellOption(Colors,"SystemUsesLightTheme","Windows mode","Change Windows surfaces. App mode stays separate.",1,"Dark","Light"),
            new ShellOption(Colors,"EnableTransparency","Transparency","Affects other supported Windows surfaces too.",1,"Off","On"),
            new ShellOption(Colors,"ColorPrevalence","Use accent color","Use the Windows accent on Start and the taskbar in dark mode.",0,"Off","On")
        };
        internal static ShellOption For(string id)
        {
            var entry=All.FirstOrDefault(x=>x.Key==id);
            if(entry==null)throw new InvalidDataException("Unknown Windows option.");
            return entry;
        }
    }

    internal interface IShellProfile
    {
        int? Read(ShellOption x);
        void Write(ShellOption x,int? value);
        void Notify();
    }

    internal sealed class WindowsProfile:IShellProfile
    {
        const string Base=@"Software\Microsoft\Windows\CurrentVersion\";
        [StructLayout(LayoutKind.Sequential)]
        struct AppBarData
        {
            public uint Size;
            public IntPtr Window;
            public uint Callback,Edge;
            public int Left,Top,Right,Bottom;
            public IntPtr Param;
        }
        [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint message,ref AppBarData data);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint message,IntPtr w,string name,uint flags,uint timeout,out UIntPtr result);
        static AppBarData Bar()
        {
            var data=new AppBarData{Size=(uint)Marshal.SizeOf(typeof(AppBarData))};
            if(SHAppBarMessage(5,ref data)==UIntPtr.Zero)throw new IOException("Windows taskbar unavailable.");
            return data;
        }
        internal static string Position()
        {
            try {
                var data=Bar();
                return new[]{"Left","Top","Right","Bottom"}[data.Edge]+" edge";
            } catch{return "Explorer";}
        }
        internal static bool HasLayout()
        {
            try {
                using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")){
                    int build;
                    return Int32.TryParse(key.GetValue("CurrentBuildNumber") as string,out build)
                        && (build>=26300 || (build>=26100 && Convert.ToInt32(key.GetValue("UBR"))>=9000));
                }
            } catch{return false;}
        }
        public int? Read(ShellOption x)
        {
            if(x.Key=="AutoHide"){
                var data=Bar();
                return (int)(SHAppBarMessage(4,ref data).ToUInt64()&1);
            }
            using(var k=Registry.CurrentUser.OpenSubKey(Base+x.Group)){
                if(k==null || k.GetValue(x.Key,null,RegistryValueOptions.DoNotExpandEnvironmentNames)==null)return null;
                if(k.GetValueKind(x.Key)!=RegistryValueKind.DWord)throw new IOException("Unexpected type for "+x.Name);
                int v=(int)k.GetValue(x.Key);
                if(!x.Valid(v))throw new IOException("Unsupported value for "+x.Name);
                return v;
            }
        }
        public void Write(ShellOption x,int? value)
        {
            if(value.HasValue&&!x.Valid(value.Value))throw new InvalidDataException("Invalid choice.");
            if(x.Key=="AutoHide"){
                var data=Bar();
                long flags=(long)SHAppBarMessage(4,ref data).ToUInt64();
                data.Param=new IntPtr((flags & ~1L) | (uint)value.Value);
                if(SHAppBarMessage(10,ref data)==UIntPtr.Zero)throw new IOException("Explorer declined auto-hide.");
            } else {
                using(var k=Registry.CurrentUser.CreateSubKey(Base+x.Group)){
                    if(value.HasValue)k.SetValue(x.Key,value.Value,RegistryValueKind.DWord);
                    else k.DeleteValue(x.Key,false);
                }
            }
        }
        public void Notify()
        {
            // Hung third-party windows must not stall the preview countdown.
            ThreadPool.QueueUserWorkItem(delegate {
                UIntPtr result;
                foreach(var name in new[]{"TraySettings","ImmersiveColorSet","WindowsThemeElement"})
                    SendMessageTimeout(new IntPtr(65535),26,IntPtr.Zero,name,2,120,out result);
            });
        }
    }

    internal sealed class ShellEdit
    {
        public string Id {get;set;}
        public int? Before {get;set;}
        public int After {get;set;}
        internal ShellOption Option {get{return ShellOption.For(Id);}}
    }
    internal sealed class ShellJournal
    {
        public List<ShellEdit> Saved {get;set;}
        public List<ShellEdit> Pending {get;set;}
        public ShellJournal(){Saved=new List<ShellEdit>();Pending=new List<ShellEdit>();}
    }
    internal sealed class ShellChanges
    {
        readonly string file;
        readonly IShellProfile profile;
        internal ShellChanges(IShellProfile live,string directory)
        {
            profile=live;file=Path.Combine(directory,"windows-undo.json");
        }
        internal bool Exists {get{return File.Exists(file);}}
        internal ShellJournal Load()
        {
            if(!Exists)return new ShellJournal();
            if(new FileInfo(file).Length>16384)throw new InvalidDataException("Windows undo file is too large.");
            var j=new ShellJournal();
            Dictionary<string,object> doc;
            try {doc=new JavaScriptSerializer().DeserializeObject(File.ReadAllText(file)) as Dictionary<string,object>;}
            catch(ArgumentException){throw new InvalidDataException("Unreadable Windows undo file.");}
            catch(InvalidOperationException){throw new InvalidDataException("Unreadable Windows undo file.");}
            if(doc==null||doc.Count!=2)throw new InvalidDataException("Invalid Windows undo document.");
            foreach(string name in new[]{"Saved","Pending"}){
                object raw;
                if(!doc.TryGetValue(name,out raw)||!(raw is object[]))throw new InvalidDataException("Missing Windows undo list.");
                foreach(var item in (object[])raw){
                    var record=item as Dictionary<string,object>;
                    object id,from,to;
                    if(record==null||record.Count!=3||!record.TryGetValue("Id",out id)||!(id is string)
                        ||!record.TryGetValue("Before",out from)||(from!=null&&!(from is int))
                        ||!record.TryGetValue("After",out to)||!(to is int))
                        throw new InvalidDataException("Incomplete Windows undo entry.");
                    (name=="Saved"?j.Saved:j.Pending).Add(new ShellEdit{Id=(string)id,Before=(int?)from,After=(int)to});
                }
            }
            foreach(var batch in new[]{j.Saved,j.Pending}){
                var ids=new HashSet<string>();
                if(batch==null)throw new InvalidDataException("Missing Windows undo data.");
                foreach(var e in batch)
                    if(e==null || !ids.Add(e.Id) || !e.Option.Valid(e.After) ||
                        (e.Before.HasValue?!e.Option.Valid(e.Before.Value):e.Id=="AutoHide"))
                        throw new InvalidDataException("Invalid Windows undo data.");
            }
            return j;
        }
        void Save(ShellJournal j)
        {
            if(j.Pending.Count+j.Saved.Count==0){File.Delete(file);return;}
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(j));
                if(Exists)File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally {if(File.Exists(tmp))File.Delete(tmp);}
        }
        internal void Begin(List<ShellEdit> plan)
        {
            var j=Load();
            if(j.Pending.Count>0)throw new IOException("Restore the previous preview first.");
            if(plan.Count==0)throw new InvalidOperationException("Choose a Windows change first.");
            var seen=new HashSet<string>();
            foreach(var e in plan){
                if(!e.Option.Valid(e.After)||!seen.Add(e.Id))throw new InvalidDataException("Invalid selection.");
                if(profile.Read(e.Option)!=e.Before)throw new IOException(e.Option.Name+" changed elsewhere. Refresh first.");
            }
            // Always reveal a replacement section before hiding another.
            var ordered=plan.OrderBy(x=>x.Option.Group==ShellOption.Start && x.After==0?1:0).ToList();
            try {
                foreach(var e in ordered){
                    if(profile.Read(e.Option)!=e.Before)throw new IOException(e.Option.Name+" changed during preview.");
                    j.Pending.Add(e);
                    Save(j);
                    profile.Write(e.Option,e.After);
                    if(profile.Read(e.Option)!=e.After)throw new IOException("Could not verify "+e.Option.Name+".");
                }
                profile.Notify();
            } catch {
                Restore(true);
                throw;
            }
        }
        internal void Commit()
        {
            var j=Load();
            if(j.Pending.Count==0)throw new IOException("No preview to keep.");
            foreach(var e in j.Pending){
                if(profile.Read(e.Option)!=e.After)throw new IOException(e.Option.Name+" changed. Restore and refresh.");
                var old=j.Saved.Find(x=>x.Id==e.Id);
                if(old!=null){
                    if(old.After==e.Before)e.Before=old.Before;
                    j.Saved.Remove(old);
                }
                if(e.Before!=e.After)j.Saved.Add(e);
            }
            j.Pending.Clear();Save(j);
        }
        internal string Restore(bool preview)
        {
            var j=Load();
            if(!preview && j.Pending.Count>0)throw new IOException("Restore the preview first.");
            var batch=preview?j.Pending:j.Saved;
            int changed=0,skipped=0;
            var failures=new List<string>();
            foreach(var e in batch.OrderBy(x=>x.Option.Group==ShellOption.Start && x.Before==0?1:0).ToList()){
                try {
                    var current=profile.Read(e.Option);
                    if(current==e.After){
                        profile.Write(e.Option,e.Before);
                        if(profile.Read(e.Option)!=e.Before)throw new IOException();
                        changed++;
                    } else if(current!=e.Before)skipped++;
                    batch.Remove(e);
                } catch{failures.Add(e.Option.Name);}
            }
            if(changed>0)profile.Notify();
            Save(j);
            if(failures.Count>0)throw new IOException("Retry restore for "+String.Join(", ",failures)+". Undo data retained.");
            return "Restored "+changed+" Windows setting"+(changed==1?"":"s")+"."+(skipped>0?" Kept "+skipped+" newer changes.":"");
        }
    }
}
