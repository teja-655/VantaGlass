using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public bool MuteOthers,Wallpaper=true, Muted=true, MuteFull=true, PauseFull=true, StillLock, LockTime=true, LockDate=true, LockPower=true;
        public bool DockTime=true, DockSearch=true, DockBorder=true, DockFloat=true, DockAuto, DockSmall, DockAlways, DockSolidMax, HideLocations, HideStartSearch;
        public bool Ripple, Trails, Animated=true, PointerStartup, Shuffle, Cycle, ByTheme, OnlyPlugged, Fade=true;
        public bool MeterCPU=true,MeterRAM=true,MeterPower=true,MeterGPU,MeterDisk,MeterNetwork,MeterClock;
        public int PointerSize=32,PointerSpeed=6,Volume=25,Speed=100,Rotation,Brightness,Contrast,Saturation,Hue,Sharpen;
        public int DockRadius=20,DockOpacity=80,DockGap=12,DockRim=45,DockSize=46,LauncherSize=100,LauncherOpacity=95,LauncherRadius=24;
        public int LockShade=30,LockSize=100,Interval=15,MeterRefresh=3,FadeTime=500;
        public string DockShape="Islands",DockAnchor="Center",DockColor="Scene",StartStyle="Midnight",MeterStyle="Glass",MeterAnchor="Upper right";
        public string PointerPack="Bloom",PointerColor="Scene",Fit="Fill",LockSource="Follow",LockChoice="eclipse",LockFace="Cinema";
        public string Monitors="Primary",OtherScene="crossing",PausedApps="",LibrarySort="Manual";
        public List<string> Favorites=new List<string>(),Starred=new List<string>(),Queue=new List<string>(),Ordering=new List<string>();
        internal static readonly string[] BarShapes={"Unified","Islands","Tiles","Shelf","Notch","Clear"};
        internal static readonly string[] Packs={"Blade","Bloom","Nova","Pixel","Orbit","Frost","Pulse","Rune"};
        internal static readonly string[] Fits={"Fill","Fit","Stretch","Center"};
        internal static readonly string[] Positions={"Upper left","Upper right","Lower left","Lower right"};
        internal static int Limit(int v,int min,int max){return Math.Max(min,Math.Min(max,v));}
        internal static string Safe(string v,params string[] values){return values.Contains(v)?v:values[0];}
        internal void ValidateStudio()
        {
            PointerPack=Safe(PointerPack,Packs);
            if(!ValidClockTint(PointerColor))PointerColor="Scene";
            if(!ValidClockTint(DockColor))DockColor="Scene";
            PointerSize=Limit(PointerSize,24,72);PointerSpeed=Limit(PointerSpeed,2,15);
            Speed=Limit(Speed,10,400);Volume=Limit(Volume,0,100);
            Rotation=new[]{0,90,180,270}.Contains(Rotation)?Rotation:0;
            Brightness=Limit(Brightness,-100,100);Contrast=Limit(Contrast,-100,100);Saturation=Limit(Saturation,-100,100);
            Hue=Limit(Hue,-180,180);Sharpen=Limit(Sharpen,0,100);
            Fit=Safe(Fit,Fits);Monitors=Safe(Monitors,"Primary","Mirror","Span","Separate");
            FadeTime=Limit(FadeTime,0,1800);Interval=Limit(Interval,1,1440);MeterRefresh=Limit(MeterRefresh,1,15);
            MeterStyle=Safe(MeterStyle,"Glass","Compact","Solid");MeterAnchor=Safe(MeterAnchor,Positions);
            LockSource=Safe(LockSource,"Follow","Fixed");LockFace=Safe(LockFace,"Cinema","Minimal","Stack","Classic");
            LockSize=Limit(LockSize,50,200);LockShade=Limit(LockShade,0,85);
            DockShape=Safe(DockShape,BarShapes);DockAnchor=Safe(DockAnchor,"Center","Left","Right");
            StartStyle=Safe(StartStyle,"Midnight","Crimson","Indigo","Smoke");
            LauncherSize=Limit(LauncherSize,70,135);LauncherOpacity=Limit(LauncherOpacity,65,100);LauncherRadius=Limit(LauncherRadius,0,50);
            DockSize=Limit(DockSize,32,72);DockRadius=Limit(DockRadius,0,40);DockGap=Limit(DockGap,0,50);
            DockRim=Limit(DockRim,0,100);DockOpacity=Limit(DockOpacity,10,100);
            PausedApps=PausedApps??"";
            Favorites=Clean(Favorites);Starred=Clean(Starred);Queue=Clean(Queue);Ordering=Clean(Ordering);
        }
        static List<string> Clean(List<string> a){return (a??new List<string>()).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct().ToList();}
        internal string PointerAccent(string tint){return PointerColor=="Scene"?tint:PointerColor;}
        internal string DockAccent(string tint){return DockColor=="Scene"?tint:DockColor;}
    }

    internal sealed partial class Studio
    {
        // Live feedback while moving. Commit once on release, including keyboard control.
        StackPanel RangeControl(string title,int value,int low,int high,int step,string unit,Action<int> update,Action feedback=null,int width=300)
        {
            var slider=new Slider{IsMoveToPointEnabled=true,Minimum=low,Maximum=high,Width=width,Value=value,TickFrequency=step,IsSnapToTickEnabled=true,
                SmallChange=step,LargeChange=step,VerticalAlignment=VerticalAlignment.Center,ToolTip=title};
            AutomationProperties.SetName(slider,title);
            var caption=Space(Text(value+unit,14,"#FF9EB0",true),14);caption.Width=68;
            bool pending=false;
            Action save=delegate{
                if(!pending)return;
                pending=false;Save();RefreshDesktop();
            };
            slider.ValueChanged+=delegate{
                int v=(int)Math.Round(slider.Value);caption.Text=v+unit;update(v);pending=true;
                if(feedback!=null)feedback();
                if(!slider.IsMouseCaptureWithin)save();
            };
            slider.LostMouseCapture+=delegate{save();};
            slider.LostKeyboardFocus+=delegate{save();};
            return Row(slider,caption);
        }
        void Track(string title,string note,int value,int low,int high,int step,string unit,Action<int> update,Action feedback=null)
        {Setting(title,note,RangeControl(title,value,low,high,step,unit,update,feedback));}
        StackPanel Swatches(string selected,Action<string> change)
        {
            var row=Row();
            foreach(string value in new[]{"Scene","#FF254F","#FF8ABC","#9B86FF","#44C6FF","#42DFBA","#FFB445","#EEEEFF"}){
                string hex=value=="Scene"?Tint:value;
                var b=Btn(value,delegate{change(value);Change();},false,selected==value);
                b.Content=value=="Scene"?(object)"Scene":new System.Windows.Shapes.Ellipse{Fill=Paint(hex),Width=17,Height=17};
                b.ToolTip=value;
                row.Children.Add(Space(b,6));
            }
            var custom=Btn("Custom",delegate{
                using(var d=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(selected=="Scene"?Tint:selected)}){
                    if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK){change("#"+(d.Color.ToArgb()&0xffffff).ToString("X6"));Change();}
                }
            });
            row.Children.Add(Space(custom,6));return row;
        }
    }
}
