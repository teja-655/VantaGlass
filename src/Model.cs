using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace VantaGlass
{
    public sealed class Scene
    {
        public string Id, Name, FileName, Cover, Accent, Tag;
        public bool BuiltIn;
        public bool Moving {get{return Video || WebScene.IsWeb(FileName) || String.Equals(Path.GetExtension(FileName),".gif",StringComparison.OrdinalIgnoreCase);}}
        public bool Video { get { return WallpaperEngine.IsVideo(FileName); } }
        public string Media { get { return BuiltIn ? Path.Combine(Store.Media,FileName) : FileName; } }
        public string Poster { get { return BuiltIn ? Path.Combine(Store.Media,Cover) : Cover; } }
        public bool Available { get { return File.Exists(Media); } }
    }
    public sealed class WorkItem
    {
        public string Title;
        public bool Done;
    }
    public sealed partial class Options
    {
        public int StartDay=420, StartNight=1200, WeekendDay=540, WeekendNight=1260;
        public string Day="sakura", Night="eclipse", Selected="eclipse", Override="";
        public long Until;
        public bool Weekends, Enabled, ShowClock=true, ShowDock, TwentyFour=true, PauseCovered=true;
        public bool Keys, PauseForFocus=true, AlwaysStill, ShowIsland=true, Glass=true;
        public string Taskbar="Windows";
        public int TaskbarStrength=-1;
        public string TaskbarTint="Scene";
        public bool ShowMeter, SyncLock;
        public int IdleMinutes, FocusMinutes=25, Completed;
        public string Today="", Battery="Half", Color="Auto";
        public double Scale=1.5, X=-1, Y=-1;
        public List<Scene> Imports=new List<Scene>();
        public List<WorkItem> Tasks=new List<WorkItem>();
        public List<string> Pins=new List<string>();
        public int SavedStartOpacity;
        public void Validate()
        {
            if (StartDay<0 || StartDay>=StartNight || StartNight>1439 || WeekendDay<0 ||
                WeekendDay>=WeekendNight || WeekendNight>1439) throw new InvalidDataException("Invalid scene hours.");
            if(!new[]{"Windows","Clear","Frost","Tint"}.Contains(Taskbar))Taskbar="Windows";
            if(TaskbarStrength>100 || TaskbarStrength< -1)TaskbarStrength=-1;
            if(!ValidClockTint(TaskbarTint))TaskbarTint="Scene";
            if(!new[]{"Half","Pause","Normal"}.Contains(Battery)) Battery="Half";
            if(!new[]{"Auto","Ice","Rose","Amber","Pearl"}.Contains(Color)) Color="Auto";
            if(SyncLock)LockAlbumEnabled=false;
            if(SavedStartOpacity<75 || SavedStartOpacity>99)SavedStartOpacity=0;
            ValidateClock();
            ValidateIsland();
            ValidateWidgets();
            if(Edges==null)Edges=new SurfaceLook();
            Edges.Validate();if(!Edges.Any)RunEdges=false;
            ValidateStudio();
            ValidateDashboard();
            ValidateFolder();
            if(!new[]{0,5,10,15,30,60}.Contains(IdleMinutes)) IdleMinutes=0;
            if(!new[]{15,25,45,60,90}.Contains(FocusMinutes)) FocusMinutes=25;
            if(Tasks==null || Pins==null || Imports==null) throw new InvalidDataException("Unsupported settings.");
            Tasks.RemoveAll(t=>t==null || String.IsNullOrWhiteSpace(t.Title));
            Pins.RemoveAll(String.IsNullOrWhiteSpace);
            Imports.RemoveAll(s=>s==null || !Store.ValidLocal(s.FileName) || String.IsNullOrWhiteSpace(s.Name) || !Store.ValidId(s.Id));
            foreach(var s in Imports) {
                s.BuiltIn=false;
                if(!Store.ValidLocal(s.Cover)||WallpaperEngine.IsVideo(s.Cover)) s.Cover=s.Video?"":s.FileName;
                if(!System.Text.RegularExpressions.Regex.IsMatch(s.Accent??"", "^#[a-fA-F0-9]{6}$")) s.Accent="#FF4665";
            }
            var known=new HashSet<string>(Store.Library(this).Select(v=>v.Id));
            Queue.RemoveAll(x=>!known.Contains(x));
            if(Queue.Count==0)Cycle=false;
            if(!known.Contains(Day))Day="sakura";
            if(!known.Contains(Night))Night="eclipse";
            if(!known.Contains(Selected))Selected="eclipse";
            if(!known.Contains(Override) || Until<0 || Until>DateTime.MaxValue.Ticks)Resume();
        }
        public DateTime Boundary(DateTime d, bool isDay)
        {
            var weekend=Weekends && (d.DayOfWeek==DayOfWeek.Saturday || d.DayOfWeek==DayOfWeek.Sunday);
            int minute=weekend ? (isDay?WeekendDay:WeekendNight) : (isDay?StartDay:StartNight);
            return d.Date.AddMinutes(minute);
        }
        public DateTime Next(DateTime d)
        {
            var day=Boundary(d,true); var night=Boundary(d,false);
            if(d<day) return day;
            return d<night ? night : Boundary(d.AddDays(1),true);
        }
        public string Slot(DateTime d) { return d>=Boundary(d,true) && d<Boundary(d,false) ? Day : Night; }
        public string At(DateTime d) { return Until>d.Ticks && !String.IsNullOrEmpty(Override) ? Override : Slot(d); }
        public void Choose(string id,DateTime now) { Selected=id; Override=id; Until=Next(now).Ticks; }
        internal void PlayScene(string id,DateTime now)
        {
            Wallpaper=Enabled=true;
            Choose(id,now);
        }
        public void Resume() { Override=""; Until=0; }
        public string Tint(Scene s)
        {
            switch(Color) {
                case "Ice": return "#86DCFF"; case "Rose":return "#FF5575";
                case "Amber":return "#FFB962";case "Pearl":return "#E6E3F2";
                default:return s.Accent;
            }
        }
        public void UpdateDate(DateTime now) {
            string date=now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
            if(Today!=date) { Completed=0; Today=date; }
        }
    }
    internal static class Store
    {
        internal static string Media=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"media");
        internal static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VantaGlass");
        internal static string PathName {get{return Path.Combine(Root,"settings.json");}}
        internal static string Warning="";
        internal static bool ValidId(string id){Guid g;return Guid.TryParseExact(id,"N",out g);}
        internal static bool ValidLocal(string path)
        {
            if(String.IsNullOrEmpty(path) || path.Length<4 || path[1]!=':' || path[2]!='\\' || !Char.IsLetter(path[0])) return false;
            if(WebScene.IsWeb(path))return WebScene.ValidFile(path);
            try {return new[]{".jpg",".jpeg",".png",".bmp",".mp4",".wmv",".m4v",".mov",".mkv",".webm",".avi",".gif"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
            catch(ArgumentException){return false;}
        }
        internal static List<Scene> Library(Options o)
        {
            var all=new List<Scene>{
                new Scene{Id="eclipse",Name="Crimson Eclipse",FileName="Crimson-Eclipse-Live.mp4",Cover="Crimson-Eclipse.png",Accent="#FF435D",Tag="1080p  /  20 fps  /  18 s",BuiltIn=true},
                new Scene{Id="sakura",Name="Midnight Sakura",FileName="Midnight-Sakura-Live.mp4",Cover="Midnight-Sakura.png",Accent="#ABADFF",Tag="1080p  /  20 fps  /  18 s",BuiltIn=true},
                new Scene{Id="crossing",Name="Sakura Crossing",FileName="Sakura-Crossing.png",Cover="Sakura-Crossing.png",Accent="#7CD3FF",Tag="Still image  /  Low power",BuiltIn=true}
            };
            all.AddRange(o.Imports);
            return all;
        }
        internal static Options Load()
        {
            if(!File.Exists(PathName)) return new Options();
            try {
                var saved=File.ReadAllText(PathName);
                var data=new JavaScriptSerializer().Deserialize<Options>(saved);
                // 1.x had one fixed compact face. Preserve explicit zoom levels.
                if(!saved.Contains("\"ClockFace\"") && data.Scale==1)data.Scale=1.5;
                data.Validate(); return data;
            } catch(Exception) {
                Warning="Settings could not be read. Defaults loaded. Your previous file is retained.";
                try { File.Copy(PathName,Path.Combine(Root,"unreadable-"+DateTime.UtcNow.Ticks+".json")); }
                catch(IOException) {} catch(UnauthorizedAccessException) {}
                return new Options();
            }
        }
        internal static void Save(Options o)
        {
            Directory.CreateDirectory(Root);
            var tmp=Path.Combine(Root,Guid.NewGuid().ToString("N")+".tmp");
            // The document contains local preferences only. No posters or videos are serialized.
            try {
                var json=new JavaScriptSerializer().Serialize(o);
                File.WriteAllText(tmp,json,new UTF8Encoding(false));
                if(File.Exists(PathName)) File.Replace(tmp,PathName,PathName+".bak"); else File.Move(tmp,PathName);
            } finally {if(File.Exists(tmp)) File.Delete(tmp);}
        }
    }
}
