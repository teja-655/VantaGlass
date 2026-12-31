using System;
using System.Collections.Generic;
using System.IO;

namespace VantaGlass
{
    // Explicit, temporary changes only. No work runs on construction or on a timer.
    internal sealed class Personalization : IDisposable
    {
        sealed class Snapshot
        {
            internal uint Owner;
            internal TaskbarAccent? Before,After;
        }

        readonly Dictionary<IntPtr,Snapshot> snapshots=new Dictionary<IntPtr,Snapshot>();
        readonly NativeStyle shell;
        bool disposed;
        internal string TaskbarStyle {get; private set;}
        internal bool LastMaterialApplied {get; private set;}
        internal bool PointersActive {get; private set;}

        internal Personalization() : this(new NativeStyle()) {}
        internal Personalization(NativeStyle shell)
        {
            this.shell=shell;
            TaskbarStyle="Windows";
        }

        internal string SetTaskbar(string style,string accent,int strength=-1)
        {
            LastMaterialApplied=false;
            if(disposed)return "This session has ended.";
            try
            {
                if(style=="Windows")return RestoreTaskbar();
                TaskbarAccent next=TaskbarAccent.Create(style,accent,strength);
                string conflict=shell.Conflict(true);
                if(conflict!=null)return conflict;
                if(snapshots.Count!=0)
                {
                    string result=RestoreTaskbar();
                    if(snapshots.Count!=0)return result;
                }
                var bars=shell.Taskbars();
                if(bars.Count==0)return "No Windows Explorer taskbar found.";
                foreach(var bar in bars)
                {
                    var saved=new Snapshot { Owner=bar.Value,Before=shell.Read(bar.Key) };
                    if(!shell.Write(bar.Key,next))continue;
                    snapshots.Add(bar.Key,saved);
                    TaskbarStyle=style;
                    saved.After=shell.Read(bar.Key);
                }
                if(snapshots.Count==0)return "Windows declined this taskbar effect.";
                LastMaterialApplied=true;
                string coverage=snapshots.Count==bars.Count?"":" on "+snapshots.Count+" of "+bars.Count+" taskbars";
                return style+" requested"+coverage+". Windows 11 may hide or reset this effect.";
            }
            catch(Exception ex){return "Taskbar • "+ex.Message;}
        }

        string RestoreTaskbar()
        {
            if(snapshots.Count==0)return "Windows controls the taskbar.";
            var bars=shell.Taskbars();
            foreach(var key in new List<IntPtr>(snapshots.Keys))
            {
                Snapshot saved=snapshots[key];
                uint owner;
                // Explorer may have restarted, or another app may have changed the theme.
                if(bars.TryGetValue(key,out owner) && owner==saved.Owner)
                {
                    TaskbarAccent? now=shell.Read(key);
                    bool changed=now.HasValue && saved.After.HasValue && !now.Value.Equals(saved.After.Value);
                    if(!changed)
                    {
                        // Some builds expose only the setter. Ask Explorer to repaint
                        // its own theme if the original policy cannot be replayed.
                        bool restored=saved.Before.HasValue && shell.Write(key,saved.Before.Value);
                        if(!restored && !shell.Refresh(key))continue;
                    }
                }
                snapshots.Remove(key);
            }
            if(snapshots.Count!=0)return "Explorer did not respond. Try restoring the taskbar again.";
            TaskbarStyle="Windows";
            return "Taskbar released to Windows.";
        }

        internal Options Scheme=new Options();
        void Prepare(string accent,Dictionary<uint,IntPtr> handles)
        {
            string dir=PointerKit.Pack(Path.GetTempPath(),Scheme,accent);
            try{
                for(int i=0;i<PointerKit.Names.Length;i++){
                    var file=PointerKit.RoleFile(dir,i,Scheme);
                    handles.Add(PointerKit.Ids[i],NativeStyle.PrepareCursor(file,Scheme.PointerSize));
                }
            }
            finally{
                for(int i=0;i<PointerKit.Names.Length;i++)File.Delete(PointerKit.RoleFile(dir,i,Scheme));
                Directory.Delete(dir);
            }
        }
        internal string SetPointers(string accent)
        {
            if(disposed)return "This session has ended.";
            var handles=new Dictionary<uint,IntPtr>();
            bool started=false;
            try
            {
                if(accent==null)return RestorePointers();
                TaskbarAccent.Parse(accent);
                string conflict=shell.Conflict(false);
                if(conflict!=null)return conflict;
                Prepare(accent,handles);
                foreach(uint id in PointerKit.Ids)
                {
                    IntPtr handle=handles[id];
                    handles.Remove(id); // Ownership passes to SetSystemCursor.
                    if(!shell.Replace(handle,id))
                        return "Windows declined a pointer. "+(started?RestorePointers():"No changes made.");
                    started=PointersActive=true;
                }
                return "17 pointers applied for this session. Your saved Windows scheme is unchanged.";
            }
            catch(Exception ex)
            {
                return "Pointers • "+ex.Message+(started?" "+RestorePointers():"");
            }
            finally {foreach(IntPtr handle in handles.Values)NativeStyle.DestroyCursor(handle);}
        }

        string RestorePointers()
        {
            if(!PointersActive)return "Windows controls the pointers.";
            if(!shell.Reload())return "Could not reload pointers. Reapply your saved scheme in Mouse Properties.";
            PointersActive=false;
            return "Saved Windows pointers restored.";
        }

        public void Dispose()
        {
            if(disposed)return;
            SetTaskbar("Windows",null);
            SetPointers(null);
            disposed=true;
        }
    }
}
