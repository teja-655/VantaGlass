using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public bool ShowDashboard;
        public string DashboardColor="Crimson", DashboardAnchor="Right", DashboardSize="Standard";
        public string DashboardSource="Wallpaper", DashboardFirst="Focus", DashboardSecond="Apps";
        internal static readonly string[] RemoteColors={"Scene","Crimson","Ice","Amber"};
        internal static readonly string[] RemotePositions={"Left","Center","Right"};
        internal static readonly string[] RemoteSizes={"Small","Standard","Large"};
        internal static readonly string[] RemoteSources={"Wallpaper","Windows media"};
        internal static readonly string[] RemoteTools={"Apps","Focus","Files","Stats","Studio"};

        internal void ValidateDashboard()
        {
            ValidateDeck();
            if(!RemoteColors.Contains(DashboardColor))DashboardColor="Crimson";
            if(!RemotePositions.Contains(DashboardAnchor))DashboardAnchor="Right";
            if(!RemoteSizes.Contains(DashboardSize))DashboardSize="Standard";
            if(!RemoteSources.Contains(DashboardSource))DashboardSource="Wallpaper";
            if(!RemoteTools.Contains(DashboardFirst))DashboardFirst="Focus";
            if(!RemoteTools.Contains(DashboardSecond)||DashboardFirst==DashboardSecond)
                DashboardSecond=DashboardFirst=="Apps"?"Focus":"Apps";
        }

        internal void AssignRemote(bool first,string action)
        {
            if(!RemoteTools.Contains(action))return;
            if(first){
                if(DashboardSecond==action)DashboardSecond=DashboardFirst;
                DashboardFirst=action;
            }else{
                if(DashboardFirst==action)DashboardFirst=DashboardSecond;
                DashboardSecond=action;
            }
        }
    }

    // A small remote, also used for the editor preview. It owns no window or timer.
    internal sealed class DashboardCard : Border
    {
        readonly TextBlock time, detail;
        readonly Action<string> dispatch;
        readonly bool media;
        readonly Brush accent;
        internal readonly Dictionary<string,Button> KeysByAction=new Dictionary<string,Button>();
        static readonly FontFamily icons=new FontFamily("Segoe MDL2 Assets");
        static readonly string[] toolIcons={"\uECA5","\uE9D5","\uE8B7","\uE9D9","\uE713"};

        static TextBlock Label(string text,double size,Brush brush)
        {
            return new TextBlock{Text=text,FontFamily=ClockArt.UI,FontSize=size,Foreground=brush,
                FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis};
        }
        Button Add(StackPanel row,string key,string name,TextBlock text,double width,double height,Brush fill)
        {
            var b=ShellStyle.ActionButton(name,text,()=>dispatch(key),fill,Math.Min(13,height/2));
            b.Width=width;b.Height=height;b.Margin=new Thickness(2,0,2,0);
            b.Tag=key;KeysByAction.Add(key,b);row.Children.Add(b);
            return b;
        }
        Button Icon(StackPanel row,string key,string name,string glyph,bool primary=false)
        {
            var symbol=Label(glyph,primary?18:16,primary?Brushes.Black:Brushes.White);
            symbol.FontFamily=icons;symbol.FontWeight=FontWeights.Normal;
            return Add(row,key,name,symbol,44,38,primary?accent:ClockArt.Brush(Color.FromArgb(16,255,255,255)));
        }
        void UpdateIcon(string key,string name,string glyph)
        {
            Button b;
            if(!KeysByAction.TryGetValue(key,out b)||AutomationProperties.GetName(b)==name)return;
            AutomationProperties.SetName(b,name);b.ToolTip=name;((TextBlock)b.Content).Text=glyph;
        }
        internal DashboardCard(Options o,Scene scene,bool useMedia,Action<string> run)
        {
            o.ValidateDashboard();
            dispatch=run;
            media=useMedia||!o.Enabled||!o.Wallpaper;
            var c=ClockArt.Accent(o.DashboardColor=="Ice"?"#6CD7FF":o.DashboardColor=="Amber"?"#FFBE57":
                o.DashboardColor=="Scene"?o.Tint(scene):"#FF345F");
            accent=ClockArt.Brush(ClockArt.Mix(c,Colors.White,.3));
            Background=new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink,c,.2,249),ClockArt.Mix(ClockArt.Ink,c,.02,239),28);
            BorderBrush=new LinearGradientBrush(ClockArt.Mix(c,Colors.White,.35,157),Color.FromArgb(42,255,255,255),35);
            BorderThickness=new Thickness(1);CornerRadius=new CornerRadius(22);Padding=new Thickness(11,9,11,12);
            var stack=new StackPanel();
            var top=new StackPanel{Orientation=Orientation.Horizontal};
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            Child=stack;stack.Children.Add(top);
            var source=Label(media?"WINDOWS MEDIA":"WALLPAPER",11,accent);
            string switchLabel=(!o.Enabled||!o.Wallpaper)?"Open wallpaper setup":
                (media?"Switch to wallpaper controls":"Switch to Windows media controls");
            Add(top,"source",switchLabel,source,119,28,
                ClockArt.Brush(ClockArt.Mix(c,ClockArt.Ink,.3,50)));
            time=Label("",14,Brushes.White);
            Add(top,"clock","Open glass clock settings",time,133,28,Brushes.Transparent);
            var close=Label("\uE8BB",12,Brushes.White);close.FontFamily=icons;
            Add(top,"close",o.ShowDashboard&&o.Enabled?"Unpin and close quick controls":"Close quick controls",
                close,32,28,Brushes.Transparent);
            detail=Label("",13,ClockArt.Brush(Color.FromRgb(225,221,230)));
            detail.Width=277;detail.Height=20;
            detail.Margin=new Thickness(0,5,0,10);
            stack.Children.Add(detail);stack.Children.Add(row);
            if(media){
                Icon(row,"track-previous","Previous track","\uE892");
                Icon(row,"track-toggle","Play or pause Windows media","\uE768",true);
                Icon(row,"track-next","Next track","\uE893");
                Icon(row,"system-mute","Toggle system mute","\uE74F");
            }else{
                Icon(row,"previous","Previous wallpaper","\uE892");
                if(scene.Moving&&!o.AlwaysStill)Icon(row,"pause","Pause wallpaper","\uE769",true);
                else Icon(row,"wallpapers","Open wallpapers","\uE91B",true);
                Icon(row,"next","Next wallpaper","\uE893");
                if(scene.Video&&!o.AlwaysStill)Icon(row,"mute","Mute wallpaper audio","\uE767");
                else Icon(row,"audio","Display and audio settings","\uE7F8");
            }
            row.Children.Add(new Border{Width=1,Height=20,Margin=new Thickness(5,0,5,0),
                Background=ClockArt.Brush(Color.FromArgb(62,255,255,255))});
            foreach(string tool in new[]{o.DashboardFirst,o.DashboardSecond})
                Icon(row,tool.ToLowerInvariant(),tool,toolIcons[Array.IndexOf(Options.RemoteTools,tool)]);
            KeyboardNavigation.SetTabNavigation(this,KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(this,KeyboardNavigationMode.Cycle);
        }
        internal void Update(Options o,DateTime now,string name,string state,bool paused,string focus)
        {
            string clock=now.ToString(o.TwentyFour?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
            if(!String.IsNullOrEmpty(focus))clock+="   ·   "+focus;
            if(time.Text!=clock)time.Text=clock;
            string text=media?"Controls the active Windows player":name+"   ·   "+state;
            if(detail.Text!=text){detail.Text=text;detail.ToolTip=text;}
            if(media)return;
            UpdateIcon("pause",paused?"Resume wallpaper":"Pause wallpaper",paused?"\uE768":"\uE769");
            UpdateIcon("mute",o.Muted?"Unmute wallpaper audio":"Mute wallpaper audio",o.Muted?"\uE74F":"\uE767");
        }
        // WPF reports the primary work area in device-independent units. Do not scale twice.
        internal static Rect Place(Rect area,Size desired,Options o)
        {
            if(area.IsEmpty||area.Width<=0||area.Height<=0||desired.Width<=0||desired.Height<=0)return Rect.Empty;
            double margin=Math.Min(16,Math.Min(area.Width,area.Height)/10);
            double reserved=o.Enabled&&o.ShowDock&&o.DockEdge=="Bottom"?
                DockAppearance.Size(o)+30+(o.DockFloat?o.DockGap:0):0;
            reserved=Math.Min(reserved,area.Height/2);
            double scale=o.DashboardSize=="Large"?1.2:o.DashboardSize=="Small"?.85:1;
            scale=Math.Min(scale,Math.Min((area.Width-2*margin)/desired.Width,
                (area.Height-2*margin-reserved)/desired.Height));
            double w=desired.Width*scale,h=desired.Height*scale;
            double x=o.DashboardAnchor=="Left"?area.Left+margin:
                o.DashboardAnchor=="Center"?area.Left+(area.Width-w)/2:area.Right-margin-w;
            return new Rect(x,area.Bottom-margin-reserved-h,w,h);
        }
    }
}
