using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public bool FolderMode,IncludeSubfolders;
        public string WallpaperFolder="";
        public string FolderFilter="All media";

        internal string LockId(DateTime now,string active,string folderId)
        {
            if(LockSource=="Fixed")return LockChoice;
            return FolderMode && folderId!=null && active==folderId?Slot(now):active;
        }

        internal void ValidateFolder()
        {
            WallpaperFolder=FolderIndex.Canonical(WallpaperFolder);
            FolderFilter=Safe(FolderFilter,"All media","Images","Videos");
            if(WallpaperFolder=="")FolderMode=IncludeSubfolders=false;
            if(FolderMode)Cycle=ByTheme=false;
        }
    }

    // The only persisted reference is the folder. A scan never changes the gallery,
    // copies media, follows directory links or attempts to download cloud files.
    internal sealed class FolderIndex
    {
        internal sealed class Item
        {
            internal string Path,Poster;
            internal long Stamp,Length;
            internal bool Matches(Item other)
            {
                return other!=null && Path==other.Path && Stamp==other.Stamp && Length==other.Length && Poster==other.Poster;
            }
            internal Scene Create()
            {
                return new Scene{Id="folder-"+Guid.NewGuid().ToString("N"),Name=System.IO.Path.GetFileNameWithoutExtension(Path),
                    FileName=Path,Cover=Poster,Accent="#FF6983",Tag="Watched folder"};
            }
        }
        internal const int Maximum=2000, MaxDirectories=256, MaxEntries=10000;
        const FileAttributes Ignore=FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint|FileAttributes.Offline;
        internal static bool Skip(FileAttributes attrs){return (attrs & Ignore)!=0;}
        internal readonly List<Item> Files=new List<Item>();
        internal string Problem="";
        internal bool Limited;
        internal static string Canonical(string dir)
        {
            if(String.IsNullOrWhiteSpace(dir)||dir.Length<4||!Char.IsLetter(dir[0])||dir[1]!=':'||dir[2]!='\\')return "";
            try {
                var full=Path.GetFullPath(dir).TrimEnd('\\');
                return full.Length>3 && full.IndexOf(':',2)<0?full:"";
            } catch(Exception){return "";}
        }
        internal static bool Local(string dir)
        {
            if(String.IsNullOrEmpty(dir))return false;
            var drive=new DriveInfo(Path.GetPathRoot(dir));
            if(drive.DriveType!=DriveType.Fixed && drive.DriveType!=DriveType.Removable && drive.DriveType!=DriveType.Ram)return false;
            var info=new DirectoryInfo(dir);
            var ancestors=new Stack<DirectoryInfo>();
            for(var part=info;part!=null;part=part.Parent)ancestors.Push(part);
            foreach(var part in ancestors)
                if(!part.Exists || (part.Attributes & (FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)return false;
            return true;
        }
        // Visit a folder before its children. Count all entries (even unsupported files)
        // so a large source cannot monopolize a refresh. Queuing is bounded as well.
        internal static FolderIndex Read(string path,string filter,bool recursive=false,Func<bool> cancel=null,
            int maxDirectories=MaxDirectories,int maxEntries=MaxEntries)
        {
            var result=new FolderIndex();
            try {
                var dir=Canonical(path);
                if(!Local(dir)){result.Problem="Folder unavailable. Choose an ordinary local folder on this PC.";return result;}
                var files=new List<Item>();
                var pending=new Queue<DirectoryInfo>();
                pending.Enqueue(new DirectoryInfo(dir));
                int visited=0,admitted=1;
                while(pending.Count!=0){
                    if(cancel!=null && cancel())return result;
                    var part=pending.Dequeue();
                    try {
                        // Recheck before traversing a queued folder. A directory may
                        // have been moved, replaced with a junction or gone offline.
                        part.Refresh();
                        if(!part.Exists || Skip(part.Attributes) || (part.FullName!=dir && !Local(part.FullName)))continue;
                        using(var items=part.EnumerateFileSystemInfos().GetEnumerator())
                        while(true){
                            if(cancel!=null && cancel())return result;
                            if(visited>=maxEntries){result.Limited=true;pending.Clear();break;}
                            if(!items.MoveNext())break;
                            visited++;
                            var entry=items.Current;
                            try {
                                if(Skip(entry.Attributes))continue;
                                var child=entry as DirectoryInfo;
                                if(child!=null){
                                    if(!recursive)continue;
                                    if(admitted>=maxDirectories){result.Limited=true;continue;}
                                    pending.Enqueue(child);admitted++;continue;
                                }
                                var file=entry as FileInfo;
                                if(file==null || !Store.ValidLocal(file.FullName) || file.Length<1)continue;
                                if(files.Count==Maximum){result.Limited=true;pending.Clear();break;}
                                files.Add(new Item{Path=file.FullName,Length=file.Length,Stamp=file.LastWriteTimeUtc.Ticks});
                            } catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
                        }
                    } catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
                }
                files.Sort((a,b)=>StringComparer.OrdinalIgnoreCase.Compare(a.Path,b.Path));
                var covers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                var movies=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(var x in files){
                    string stem=Path.ChangeExtension(x.Path,null);
                    if(WallpaperEngine.IsVideo(x.Path))movies.Add(stem);
                    else if(!covers.ContainsKey(stem))covers.Add(stem,x.Path);
                }
                foreach(var x in files){
                    string stem=Path.ChangeExtension(x.Path,null);
                    if(WallpaperEngine.IsVideo(x.Path)){
                        if(filter=="Images")continue;
                        if(!covers.TryGetValue(stem,out x.Poster))x.Poster=Path.Combine(Store.Media,"Sakura-Crossing.png");
                    } else {
                        if(filter=="Videos" || (filter=="All media" && movies.Contains(stem)))continue;
                        x.Poster=x.Path;
                    }
                    result.Files.Add(x);
                }
                if(result.Files.Count==0)result.Problem="No matching media yet. Add files or switch the filter.";
            } catch(Exception){result.Files.Clear();result.Problem="Cannot read this folder. Check its location and permissions.";}
            return result;
        }
        internal int Find(string path){return Files.FindIndex(x=>String.Equals(x.Path,path,StringComparison.OrdinalIgnoreCase));}
        internal int Step(int current,int direction,bool shuffle,Random random)
        {
            int count=Files.Count;
            if(count==0)return -1;
            if(current<0 || current>=count)return direction<0?count-1:0;
            int step=direction==0?(shuffle&&count>1?random.Next(1,count):1):direction;
            return (current+step+count)%count;
        }
        internal bool Matches(FolderIndex other)
        {
            return Problem==other.Problem && Limited==other.Limited && Files.Count==other.Files.Count &&
                Files.Zip(other.Files,(a,b)=>a.Matches(b)).All(x=>x);
        }
        internal static bool Hold(Options o,bool battery,bool paused,bool focus,bool blocked)
        {
            return paused || (focus && o.PauseForFocus) || blocked || (battery && (o.OnlyPlugged || o.Battery=="Pause"));
        }
    }

    internal sealed partial class Studio
    {
        FolderIndex folderItems=new FolderIndex();
        Scene folderCurrent;
        DateTime nextScan,folderDue;
        volatile int scanVersion;
        bool scanning;
        string folderState="Waiting for the first scan.";
        void ResetFolder()
        {
            ++scanVersion;scanning=false;
            folderCurrent=null;folderItems=new FolderIndex();
            folderState="Waiting for the first scan.";nextScan=DateTime.MinValue;
        }
        void PickFolder()
        {
            if(test)return;
            using(var dialog=new Forms.FolderBrowserDialog{
                Description="Choose a local folder of wallpapers. You can include subfolders afterward.",
                ShowNewFolderButton=false,SelectedPath=o.WallpaperFolder}){
                if(dialog.ShowDialog()!=Forms.DialogResult.OK)return;
                string path=FolderIndex.Canonical(dialog.SelectedPath);
                if(path==""){Say("Select a folder inside a local drive.");return;}
                if(!String.Equals(path,o.WallpaperFolder,StringComparison.OrdinalIgnoreCase))o.IncludeSubfolders=false;
                o.WallpaperFolder=path;
            }
            ResetFolder();o.Resume();o.Cycle=o.ByTheme=false;o.FolderMode=true;
            Change();ScanFolder();
        }
        async void ScanFolder()
        {
            if(test||quitting||scanning||!o.FolderMode||o.WallpaperFolder=="")return;
            string path=o.WallpaperFolder,filter=o.FolderFilter;
            bool recursive=o.IncludeSubfolders;
            int version=++scanVersion;
            scanning=true;
            var found=await Task.Run(()=>FolderIndex.Read(path,filter,recursive,()=>version!=scanVersion));
            if(quitting||version!=scanVersion)return;
            scanning=false;
            if(!o.FolderMode || path!=o.WallpaperFolder || filter!=o.FolderFilter || recursive!=o.IncludeSubfolders)return;
            nextScan=DateTime.UtcNow.AddSeconds(30);
            bool changed=!found.Matches(folderItems);
            var old=folderCurrent;
            int before=old==null?-1:folderItems.Find(old.Media);
            int after=old==null?-1:found.Find(old.Media);
            bool replaced=before>=0 && after>=0 && !found.Files[after].Matches(folderItems.Files[before]);
            folderItems=found;
            string detail=found.Problem!=""?found.Problem+" Using your schedule.":found.Files.Count+" scene(s)   ·   Checked every 30 seconds";
            if(found.Limited)detail+="   ·   Scan limit reached. Choose a smaller folder to see more.";
            bool redraw=folderState!=detail || changed;
            folderState=detail;
            if(found.Files.Count==0)folderCurrent=null;
            else if(after<0 || replaced){
                if(replaced){
                    cache.Remove(old.Poster);
                    if(o.Enabled && o.Wallpaper && o.Override==""){
                        player.Stop();
                        if(o.Monitors=="Mirror")foreach(var engine in extras)engine.Stop();
                    }
                }
                SelectFolderScene(after<0?0:after);
            }
            if(old!=folderCurrent)RefreshDesktop();
            if(redraw && page==12)Navigate(12,true);
        }
        void SelectFolderScene(int index)
        {
            folderCurrent=folderItems.Files[index].Create();
            folderDue=DateTime.UtcNow.AddMinutes(o.Interval);
        }
        void NextFolder(int direction)
        {
            int i=folderCurrent==null?-1:folderItems.Find(folderCurrent.Media);
            int index=folderItems.Step(i,direction,o.Shuffle,random);
            if(index<0){ScanFolder();Say("Waiting for a matching file. The schedule is still available.");return;}
            if(index==i && direction==0){folderDue=DateTime.UtcNow.AddMinutes(o.Interval);return;}
            o.Resume();SelectFolderScene(index);ChangeDesktop();
        }
        void FolderTick(DateTime now)
        {
            if(!o.FolderMode || test || o.WallpaperFolder=="")return;
            bool live=o.Enabled && o.Wallpaper;
            bool browsing=page==12 && win.IsVisible && win.WindowState!=WindowState.Minimized;
            if(!live && !browsing)return;
            bool mobile=Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
            bool hold=FolderIndex.Hold(o,mobile,paused,finish.HasValue,appBlocked);
            if((browsing || !hold || folderCurrent==null) && DateTime.UtcNow>=nextScan)ScanFolder();
            if(live && !hold && folderCurrent!=null && !scanning && DateTime.UtcNow>=folderDue &&
                (o.Override=="" || o.Until<=now.Ticks)) NextFolder(0);
        }
        void FolderPanel()
        {
            bool chosen=o.WallpaperFolder!="";
            var select=Btn(chosen?"Change folder":"Choose folder",PickFolder,true);
            var controls=Row(select);
            if(chosen){
                controls.Children.Add(Space(Btn("Rescan",delegate{ScanFolder();Say("Refreshing the folder list.");}),7));
                controls.Children.Add(Space(Btn("Forget",delegate{
                    ResetFolder();o.WallpaperFolder="";o.FolderMode=o.IncludeSubfolders=false;
                    Change();Say("Back on schedule. Folder files are unchanged.");
                }),7));
            }
            var title=Text(chosen?Path.GetFileName(o.WallpaperFolder):"Watch a local folder",16,ink,true);
            title.MaxWidth=456;title.HorizontalAlignment=HorizontalAlignment.Left;
            title.ToolTip=o.WallpaperFolder;
            var line=Text(chosen?folderState:"New files join the rotation automatically. Your files stay in place.",13,mute);
            line.TextWrapping=TextWrapping.Wrap;
            Body.Children.Add(Space(Box(Pair(Space(Stack(title,Space(line,0,5)),0,0,12),controls)),0,0,0,9));
            if(!chosen)return;
            Toggle("Include subfolders","Add local wallpapers inside this folder and its subfolders. Hidden folders and links are skipped.",
                o.IncludeSubfolders,v=>{o.IncludeSubfolders=v;ResetFolder();ScanFolder();});
            Setting("Media filter","A picture with the same name in the same folder becomes the video poster.",
                Choice(new[]{"All media","Images","Videos"},o.FolderFilter,v=>{if(o.FolderFilter!=v){o.FolderFilter=v;ResetFolder();ScanFolder();}}));
            var next=Btn("Next scene",()=>NextFolder(1));
            var previous=Btn("Previous",()=>NextFolder(-1));
            previous.IsEnabled=next.IsEnabled=folderCurrent!=null;
            string note=folderCurrent==null?"Your schedule covers missing or empty folders.":folderCurrent.Name;
            if(o.Override!="" && o.Until>DateTime.Now.Ticks)note="Manual scene active. Choose Next scene to return to the folder.";
            else if(!o.Enabled||!o.Wallpaper)note+="   ·   Enable wallpaper playback and start the desktop to rotate.";
            Setting("Folder rotation",note,Row(previous,Space(next,7)));
            var tips=Text("Each scan checks up to 256 folders and 10,000 entries for up to 2,000 media files. Offline files and links are skipped. Videos without a matching poster use Sakura Crossing for still playback. Lock and standby keep the scheduled or fixed scene.",13,mute);
            tips.TextWrapping=TextWrapping.Wrap;Body.Children.Add(Space(tips,2,6,0,12));
        }
    }
}
