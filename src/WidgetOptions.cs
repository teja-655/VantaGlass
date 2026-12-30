using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;

namespace VantaGlass
{
    // The kind identifies the renderer. Repeated kinds are independent instances.
    public sealed class WidgetSetting
    {
        public string Kind, Title, Body="", Zone="UTC", Tone="Scene", Stamp="";
        public double X=-1, Y=-1, Scale=1, Opacity=.90;
        public bool Hidden, Locked, WeatherOptIn;
        public bool Scheduled;
        public int FromMinute=420, UntilMinute=1200;
        public string Power="Always", SecondZone="Tokyo Standard Time";
        public int Goal=10, Count;
        public long Mark, Held;

        internal WidgetSetting Copy() {return (WidgetSetting)MemberwiseClone();}
        internal bool VisibleAt(int minute,System.Windows.Forms.PowerLineStatus power)
        {
            if(Hidden || (Power=="Plugged in" && power!=System.Windows.Forms.PowerLineStatus.Online) ||
                (Power=="Battery" && power!=System.Windows.Forms.PowerLineStatus.Offline))return false;
            if(!Scheduled)return true;
            return FromMinute<UntilMinute ? minute>=FromMinute && minute<UntilMinute :
                minute>=FromMinute || minute<UntilMinute;
        }
        internal void Reset()
        {
            Count=0; Stamp=""; Mark=Held=0;
        }
        internal void Validate()
        {
            if(String.IsNullOrWhiteSpace(Title)) Title=WidgetLibrary.Find(Kind).Name;
            if(Title.Length>48) Title=Title.Substring(0,48);
            Body=Body??"";
            if(Body.Length>1500)Body=Body.Substring(0,1500);
            if(!WidgetLibrary.Tones.Contains(Tone)) Tone="Scene";
            if(!WidgetLibrary.PowerModes.Contains(Power))Power="Always";
            if(FromMinute<0 || FromMinute>=1440 || UntilMinute<0 || UntilMinute>=1440 || FromMinute==UntilMinute){
                Scheduled=false;FromMinute=420;UntilMinute=1200;
            }
            if(!(Scale>=.7 && Scale<=1.5)) Scale=1;
            if(!(Opacity>=.1 && Opacity<=1)) Opacity=.9;
            if(!(X>=-1 && X<100000 && Y>=-1 && Y<100000)) X=Y=-1;
            if(Goal<=0 || Goal>999999) Goal=10;
            if(Count<(Kind=="celsius"?-273:0) || Count>100000000) Count=0;
            if(Mark<0 || Mark>DateTime.MaxValue.Ticks) Mark=0;
            if(Held<0 || Held>TimeSpan.FromDays(3650).Ticks) Held=0;
            if(Kind=="zone" || Kind=="meeting") Zone=WidgetLibrary.Zone(Zone).Id;
            if(Kind=="meeting") SecondZone=WidgetLibrary.Zone(SecondZone).Id;
            if((Kind=="photo" || Kind=="folder") && !WidgetLibrary.Local(Body,Kind=="photo")) Body="";
        }
    }

    public sealed partial class Options
    {
        public List<WidgetSetting> Widgets=new List<WidgetSetting>();
        internal void ValidateWidgets()
        {
            if(Widgets==null) Widgets=new List<WidgetSetting>();
            Widgets.RemoveAll(w=>w==null || WidgetLibrary.Find(w.Kind)==null);
            if(Widgets.Count>WidgetLibrary.Limit) Widgets.RemoveRange(WidgetLibrary.Limit,Widgets.Count-WidgetLibrary.Limit);
            foreach(var w in Widgets) w.Validate();
        }
    }

    internal sealed class WidgetKind
    {
        internal readonly string Group, Id, Name, Note;
        internal WidgetKind(string group,string id,string name,string note)
        {Group=group;Id=id;Name=name;Note=note;}
        internal WidgetSetting Create()
        {
            var w=new WidgetSetting {Kind=Id,Title=Name};
            switch(Id) {
                case "note": w.Body="Make room for what matters.";break;
                case "list": w.Body="Plan today\nPick one priority\nTake a break";break;
                case "pick": w.Body="Read\nWalk\nSketch";break;
                case "cards": w.Body="Bonjour | Hello\nMerci | Thank you";break;
                case "until": case "since":
                    w.Body=DateTime.Today.AddDays(Id=="until"?30:-30).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);break;
                case "timer":w.Goal=5;break;
                case "water":w.Goal=8;break;
                case "sessions":w.Goal=4;break;
                case "save":w.Goal=100;break;
                case "dice":w.Goal=6;break;
                case "celsius":w.Count=20;break;
                case "zone":w.Title="World clock";break;
                case "meeting":w.Zone="Eastern Standard Time";break;
                case "swatch":w.Body="#FF4963";break;
                case "words":w.Body="Every word counts.";break;
            }
            return w;
        }
    }

    internal sealed class WidgetPack
    {
        internal readonly string Name;
        internal readonly string[] Kinds;
        internal WidgetPack(string name,params string[] kinds){Name=name;Kinds=kinds;}
        internal string[] Missing(Options owner)
        {
            return Kinds.Where(id=>!owner.Widgets.Any(w=>w.Kind==id)).ToArray();
        }
    }

    internal static class WidgetLibrary
    {
        internal const int Limit=64;
        internal static readonly WidgetPack[] Packs={
            new WidgetPack("Essentials","month","tasks","apps"),
            new WidgetPack("Study desk","timer","cards","sessions"),
            new WidgetPack("Remote work","meeting","week","note"),
            new WidgetPack("System monitor","cpu","ram","battery"),
            new WidgetPack("Quick access","places","wheel","controls")
        };
        internal static readonly string[] PowerModes={"Always","Plugged in","Battery"};
        internal static readonly string[] Tones={"Scene","Rose","Ice","Mint","Amber","Pearl"};
        internal static readonly string[] Groups={"Time","Goals","Personal","Tools","System","Shortcuts"};
        internal static readonly WidgetKind[] Items={
            new WidgetKind("Time","local","Digital clock","Local time with seconds and date"),
            new WidgetKind("Time","zone","World clock","Time zone and UTC offset"),
            new WidgetKind("Time","meeting","Meeting planner","Compare local time with two zones and step through the day"),
            new WidgetKind("Time","analog","Dial clock","An analog face with minute marks"),
            new WidgetKind("Time","month","Calendar","Browse months and jump to today"),
            new WidgetKind("Time","week","Week planner","Monday to Sunday with today marked"),
            new WidgetKind("Time","until","Days left","Count down to a date"),
            new WidgetKind("Time","since","Days since","Track time since a milestone"),
            new WidgetKind("Time","timer","Timer","Start, pause and reset a countdown"),
            new WidgetKind("Time","watch","Stopwatch","Measure elapsed time across restarts"),
            new WidgetKind("Time","utc","Universal time","UTC and Unix timestamp"),
            new WidgetKind("Goals","day","Day progress","Time until midnight"),
            new WidgetKind("Goals","weekbar","Week progress","Monday through Sunday"),
            new WidgetKind("Goals","monthbar","Month progress","Time left this month"),
            new WidgetKind("Goals","year","Year progress","A running count to New Year"),
            new WidgetKind("Goals","work","Working hours","Track the 9 am to 5 pm window"),
            new WidgetKind("Goals","daily","Daily habit","A counter that resets at midnight"),
            new WidgetKind("Goals","water","Water tracker","Count glasses toward your own goal"),
            new WidgetKind("Goals","save","Savings goal","Keep a manual running total"),
            new WidgetKind("Goals","streak","Daily streak","Check in once a day"),
            new WidgetKind("Goals","sessions","Focus goal","See completed focus sessions today"),
            new WidgetKind("Personal","note","Sticky note","Keep a reminder in view"),
            new WidgetKind("Personal","list","Checklist","Tick off a small independent list"),
            new WidgetKind("Personal","photo","Photo frame","Display a local picture"),
            new WidgetKind("Personal","weather","Weather","Optional city forecast from Open-Meteo"),
            new WidgetKind("Personal","quote","Thought of the day","Original lines for a quieter desk"),
            new WidgetKind("Personal","tasks","Task board","Open tasks from the focus board"),
            new WidgetKind("Personal","cards","Flash cards","Reveal answers and cycle through cards"),
            new WidgetKind("Personal","scene","Scene switcher","Day and night wallpaper controls"),
            new WidgetKind("Tools","calc","Calculator","Basic arithmetic with decimals"),
            new WidgetKind("Tools","pick","Decision picker","Draw from your own list"),
            new WidgetKind("Tools","dice","Dice roller","Roll a die with your choice of sides"),
            new WidgetKind("Tools","coin","Coin toss","Choose between heads and tails"),
            new WidgetKind("Tools","breath","Breathing guide","A quiet four-beat visual rhythm"),
            new WidgetKind("Tools","celsius","Temperature","Convert Celsius to Fahrenheit"),
            new WidgetKind("Tools","distance","Distance","Convert kilometres to miles"),
            new WidgetKind("Tools","count","Tally","A counter with manual reset"),
            new WidgetKind("Tools","swatch","Colour sample","See a hex colour and its RGB values"),
            new WidgetKind("Tools","words","Writing stats","Count words, characters and lines"),
            new WidgetKind("System","cpu","CPU load","Processor usage across the system"),
            new WidgetKind("System","ram","Memory","Used and available physical RAM"),
            new WidgetKind("System","drive","System drive","Free space on the Windows volume"),
            new WidgetKind("System","battery","Battery","Charge level and power source"),
            new WidgetKind("System","uptime","Uptime","Time since Windows started"),
            new WidgetKind("System","net","Network speed","Traffic on active physical adapters"),
            new WidgetKind("System","screen","Display","Primary screen size and scale"),
            new WidgetKind("System","process","App memory","VantaGlass working set"),
            new WidgetKind("Shortcuts","folder","Pinned folder","Open a local directory you choose"),
            new WidgetKind("Shortcuts","places","Quick folders","Documents, pictures and videos"),
            new WidgetKind("Shortcuts","apps","App library","Launch your VantaGlass app drawer"),
            new WidgetKind("Shortcuts","wheel","Action wheel","Show the radial action menu"),
            new WidgetKind("Shortcuts","standby","Standby","Enter the full-screen clock"),
            new WidgetKind("Shortcuts","focus","Focus board","Open focus tools and tasks"),
            new WidgetKind("Shortcuts","files","File Explorer","Open the Windows file browser"),
            new WidgetKind("Shortcuts","controls","Desktop controls","Playback, island and studio"),
        };

        internal static WidgetKind Find(string id){return Array.Find(Items,k=>k.Id==id);}
        internal static TimeZoneInfo Zone(string id)
        {
            try {return TimeZoneInfo.FindSystemTimeZoneById(id??"UTC");}
            catch(TimeZoneNotFoundException) {} catch(InvalidTimeZoneException) {} catch(ArgumentException) {}
            return TimeZoneInfo.Utc;
        }
        internal static bool Local(string path,bool photo)
        {
            if(String.IsNullOrWhiteSpace(path)||path.Length<3||path[1]!=':'||path[2]!='\\'||!Char.IsLetter(path[0]))return false;
            try {
                if(new DriveInfo(path.Substring(0,3)).DriveType!=DriveType.Fixed) return false;
                return !photo || new[]{".jpg",".jpeg",".png",".bmp"}.Contains(Path.GetExtension(path).ToLowerInvariant());
            } catch(Exception){return false;}
        }
    }
}
