using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;

namespace VantaGlass
{
    // An allowlist for sharing style. Never serialize the user's Options as a theme.
    public sealed class Look
    {
        public int Version;
        public string Day, Night, Accent;
        public int StartDay,StartNight,WeekendDay,WeekendNight;
        public bool Weekends,Clock,Island,Glass,Dock,Meter,TwentyFour,Still;
        public double Scale;
        public string DayFace,NightFace,DayTint,NightTint,Font,Anchor,DateFormat,Pack,PointerAccent,DockShape,Menu;
        public bool Seconds,Shortcuts,Animate;
        public int PointerSize,DockRadius,DockOpacity;
        public double Ink;
        public IslandSettings IslandStyle;
        static readonly string[] Scenes={"sakura","eclipse","crossing"};
        static readonly string[] Accents={"Auto","Ice","Rose","Amber","Pearl"};
        internal static Look Capture(Options o)
        {
            return new Look{
                Version=2, Day=Scenes.Contains(o.Day)?o.Day:"sakura",Night=Scenes.Contains(o.Night)?o.Night:"eclipse",
                Accent=o.Color,StartDay=o.StartDay,StartNight=o.StartNight,WeekendDay=o.WeekendDay,WeekendNight=o.WeekendNight,
                Weekends=o.Weekends,Clock=o.ShowClock,Island=o.ShowIsland,Glass=o.Glass,Dock=o.ShowDock,Meter=o.ShowMeter,
                TwentyFour=o.TwentyFour,Still=o.AlwaysStill,Scale=o.Scale,
                DayFace=o.ClockFace,NightFace=o.NightFace,DayTint=o.ClockTint,NightTint=o.NightTint,Font=o.ClockFont,
                Anchor=o.ClockAnchor,DateFormat=o.ClockDate,Pack=o.PointerPack,PointerAccent=o.PointerColor,PointerSize=o.PointerSize,
                DockShape=o.DockShape,Menu=o.StartStyle,DockRadius=o.DockRadius,DockOpacity=o.DockOpacity,Ink=o.ClockOpacity,
                Seconds=o.ClockSeconds,Shortcuts=o.ClockShortcuts,Animate=o.Animated,IslandStyle=o.IslandStyle.Copy()
            };
        }
        internal string Encode(){return new JavaScriptSerializer().Serialize(this);}
        internal static Look Decode(string text)
        {
            var serializer=new JavaScriptSerializer{MaxJsonLength=4096,RecursionLimit=4};
            var v=serializer.Deserialize<Look>(text);
            if(v==null || (v.Version!=1 && v.Version!=2) || !Scenes.Contains(v.Day) || !Scenes.Contains(v.Night) || !Accents.Contains(v.Accent) ||
               !(v.Scale>=.45 && v.Scale<=2.75) || v.StartDay<0 || v.StartDay>=v.StartNight || v.StartNight>1439 ||
               v.WeekendDay<0 || v.WeekendDay>=v.WeekendNight || v.WeekendNight>1439)
                throw new InvalidDataException("Invalid look. Choose a VantaGlass look file.");
            return v;
        }
        internal void Apply(Options o)
        {
            o.Day=Day;o.Night=Night;o.StartDay=StartDay;o.StartNight=StartNight;o.Weekends=Weekends;
            o.WeekendDay=WeekendDay;o.WeekendNight=WeekendNight;o.Color=Accent;
            o.ShowClock=Clock;o.ShowIsland=Island;o.Glass=Glass;o.ShowDock=Dock;o.ShowMeter=Meter;
            o.TwentyFour=TwentyFour;o.AlwaysStill=Still;o.Scale=Scale;o.Resume();o.FolderMode=o.Cycle=o.ByTheme=false;
            if(Version==2){
                o.ClockFace=DayFace;o.NightFace=NightFace;o.ClockTint=DayTint;o.NightTint=NightTint;o.ClockFont=Font;
                o.ClockAnchor=Anchor;o.X=o.Y=-1;o.ClockDate=DateFormat;o.ClockSeconds=Seconds;o.ClockOpacity=Ink;
                o.ClockShortcuts=Shortcuts;o.PointerPack=Pack;o.PointerColor=PointerAccent;o.PointerSize=PointerSize;
                o.Animated=Animate;o.DockShape=DockShape;o.StartStyle=Menu;o.DockRadius=DockRadius;o.DockOpacity=DockOpacity;
                o.IslandStyle=IslandStyle??new IslandSettings();
                o.ValidateClock();o.ValidateIsland();o.ValidateStudio();
            }
        }
    }
    internal sealed partial class Studio
    {
        const string LookFilter="VantaGlass look|*.vglass";
        void Share()
        {
            var look=Look.Capture(o);
            if((look.Day!=o.Day || look.Night!=o.Night) &&
                MessageBox.Show(win,"The shared look will use the default scenes in place of your private imports. Continue?",
                    "Share look",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            var dialog=new SaveFileDialog{FileName="My desktop.vglass",Filter=LookFilter,DefaultExt="vglass"};
            if(dialog.ShowDialog(win)!=true)return;
            File.WriteAllText(dialog.FileName,look.Encode(),new UTF8Encoding(false));
            Say("Saved the look. You can share this file without including your desktop data.");
        }
        void LoadLook()
        {
            var dialog=new OpenFileDialog{Title="Choose a VantaGlass look",Filter=LookFilter,InitialDirectory=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"looks")};
            if(dialog.ShowDialog(win)!=true)return;
            if(new FileInfo(dialog.FileName).Length>4096)throw new InvalidDataException("Look files must be under 4 KB.");
            var look=Look.Decode(File.ReadAllText(dialog.FileName));
            string note="Replace your scene schedule and widget styling?\n\n"+
                Format(look.StartDay)+"    "+Find(look.Day).Name+"\n"+Format(look.StartNight)+"    "+Find(look.Night).Name+
                "\n"+look.Accent+" accent, "+Math.Round(look.Scale*100)+"% clock size."+
                (look.Weekends?"\nWeekend times   "+Format(look.WeekendDay)+" and "+Format(look.WeekendNight):"")+
                (o.SyncLock?"\nLock screen sync is enabled and will follow this schedule.":"")+
                "\n\nThis will end the current manual scene override.";
            if(MessageBox.Show(win,note,"Apply this look",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            look.Apply(o);ResetFolder();Array.Clear(timeDraft,0,timeDraft.Length);o.Selected=Active.Id;
            Say("Look applied. Your tasks, app pins, system preferences and power policy were kept.");Change();
        }
    }
}
