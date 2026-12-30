using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace VantaGlass
{
    internal sealed partial class WidgetView : Border
    {
        readonly WidgetSetting w;
        readonly Options options;
        readonly Action save;
        readonly Action<string> command;
        readonly Style style;
        readonly bool preview;
        readonly Brush accent;
        readonly StackPanel content=new StackPanel();
        internal readonly Grid Grip=new Grid {Height=25,Background=Brushes.Transparent};
        readonly TextBlock value=Line("",28,true), detail=Line("",12,false);
        readonly Border fill=new Border { Height=4,CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left };
        readonly TextBlock status=Line("",11,false);
        Action<DateTime> update;
        int cadence=1;
        DateTime next;
        internal static readonly Color Ink=Color.FromRgb(15,15,22);
        static readonly Brush Sub=Solid("#C9C7D3");
        static readonly Random Rng=new Random();
        static SolidColorBrush Solid(string color)
        {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            b.Freeze();return b;
        }
        static TextBlock Line(string text,double size,bool bold)
        {
            return new TextBlock {Text=text,FontSize=size,Foreground=Brushes.White,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
        }
        static Color Highlight(string tone,string scene)
        {
            string color=scene;
            switch(tone) {
                case "Rose":color="#FF5478";break; case "Pearl":color="#EBE5FF";break;
                case "Ice":color="#69BFFF";break; case "Mint":color="#52E1BC";break;
                case "Amber":color="#FFB249";break;
            }
            Color c=(Color)ColorConverter.ConvertFromString(color);
            return Color.FromRgb((byte)(61+c.R*.76),(byte)(61+c.G*.76),(byte)(61+c.B*.76));
        }
        internal WidgetView(WidgetSetting settings,Options owner,string scene,Style buttons,
            Action changed,Action<string> send,Action edit,bool sample)
        {
            w=settings;options=owner;save=changed;command=send;style=buttons;preview=sample;
            Color tint=Highlight(w.Tone,scene);
            accent=new SolidColorBrush(tint);
            Width=246;
            Padding=new Thickness(15,11,15,14);
            CornerRadius=new CornerRadius(19);BorderThickness=new Thickness(1);
            BorderBrush=new SolidColorBrush(Color.FromArgb(82,tint.R,tint.G,tint.B));
            byte alpha=(byte)Math.Round(255*w.Opacity);
            Background=new LinearGradientBrush(
                Color.FromArgb(alpha,(byte)(14+tint.R*.13),(byte)(13+tint.G*.13),(byte)(20+tint.B*.13)),
                Color.FromArgb(alpha,Ink.R,Ink.G,Ink.B),55);
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            var root=new StackPanel();
            var title=Line(w.Title,13,true);title.Foreground=accent;
            title.Margin=new Thickness(0,0,31,0);
            title.ToolTip=w.Title;
            Grip.Children.Add(title);
            Grip.Cursor=w.Locked?Cursors.Arrow:Cursors.SizeAll;
            Grip.ToolTip=w.Locked?"Position locked":"Drag to move";
            var header=new Grid();
            header.Children.Add(Grip);
            var menu=Key(w.Locked?"\uE72E":"\uE70F",edit);
            menu.FontFamily=new FontFamily("Segoe MDL2 Assets");
            menu.Width=26;menu.Height=24;menu.Padding=new Thickness(1);
            menu.Background=Brushes.Transparent;menu.BorderThickness=new Thickness(0);
            menu.HorizontalAlignment=HorizontalAlignment.Right;
            menu.ToolTip="Edit widget";AutomationProperties.SetName(menu,"Edit "+w.Title);
            header.Children.Add(menu);
            root.Children.Add(header);
            content.Margin=new Thickness(0,6,0,0);
            root.Children.Add(content);
            status.Visibility=Visibility.Collapsed;status.TextWrapping=TextWrapping.Wrap;
            status.Foreground=Solid("#FF9DAF");root.Children.Add(status);
            Child=root;
            detail.Foreground=Sub;detail.TextWrapping=TextWrapping.Wrap;
            Typography.SetNumeralAlignment(value,FontNumeralAlignment.Tabular);
            fill.Background=accent;
            Build();
            Tick(DateTime.Now,true);
            if(sample) IsHitTestVisible=false;
        }

        internal void Tick(DateTime now,bool force=false)
        {
            if(update==null || (!force && now<next && (next-now).TotalSeconds<=cadence))return;
            next=now.AddSeconds(cadence-.2);
            try{update(now);}
            catch(Exception ex){Fail(ex.Message);next=now.AddSeconds(15);}
        }
        void Fail(string text){status.Text=text;status.Visibility=Visibility.Visible;}
        void Show(string number,string note)
        {
            if(value.Text!=number)value.Text=number;
            if(detail.Text!=note)detail.Text=note;
        }
        void Readout(bool bar=false)
        {
            content.Children.Add(value);
            detail.Margin=new Thickness(0,4,0,0);content.Children.Add(detail);
            if(bar) {
                var track=new Grid{Height=4,Margin=new Thickness(0,11,0,1)};
                track.Children.Add(new Border{Background=Solid("#30FFFFFF"),CornerRadius=new CornerRadius(2)});
                track.Children.Add(fill);content.Children.Add(track);
            }
        }
        void Ratio(double fraction){fill.Width=214*Math.Max(0,Math.Min(1,fraction));}
        Button Key(string text,Action action)
        {
            var b=new Button {Content=text,Style=style,FontSize=12,MinHeight=24,
                Padding=new Thickness(4,6,4,6),Margin=new Thickness(1.5),
                HorizontalContentAlignment=HorizontalAlignment.Center};
            AutomationProperties.SetName(b,text);
            b.Click+=delegate{
                if(preview)return;
                try{status.Visibility=Visibility.Collapsed;action();Tick(DateTime.Now,true);}
                catch(Exception ex){Fail(ex.Message);}
            };
            return b;
        }
        void Buttons(params Button[] buttons)
        {
            var strip=new UniformGrid{Columns=buttons.Length,Margin=new Thickness(-2,8,-2,-1)};
            foreach(var button in buttons)strip.Children.Add(button);
            content.Children.Add(strip);
        }
        void Build()
        {
            switch(WidgetLibrary.Find(w.Kind).Group){
                case "Time": TimeCard();break;
                case "Goals": Goals();break;
                case "Personal": Personal();break;
                case "Tools": Tools();break;
                case "System": SystemCard();break;
                case "Shortcuts": Shortcuts();break;
            }
        }
        static string Human(TimeSpan span)
        {
            int sec=(int)Math.Max(0,Math.Ceiling(span.TotalSeconds));
            return String.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}:{2:00}",sec/3600,sec/60%60,sec%60);
        }
        static string Stamp(DateTime day){return day.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
        internal static DateTime Date(string input)
        {
            DateTime date;
            if(!DateTime.TryParseExact(input,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))
                throw new InvalidDataException("Enter a date as YYYY-MM-DD.");
            return date;
        }

        void TimeCard()
        {
            switch(w.Kind) {
                case "watch": case "timer":TimeCounter();return;
                case "meeting":MeetingPlanner();return;
                case "month": case "week":CalendarCard();return;
                case "analog":Analog();return;
            }
            Readout();
            var zone=WidgetLibrary.Zone(w.Zone);
            update=delegate(DateTime now){
                switch(w.Kind) {
                    case "zone":
                        var there=TimeZoneInfo.ConvertTimeFromUtc(now.ToUniversalTime(),zone);
                        var offset=zone.GetUtcOffset(now.ToUniversalTime());
                        Show(there.ToString(options.TwentyFour?"HH:mm:ss":"h:mm:ss tt"),
                            there.ToString("ddd, d MMM")+"   /   UTC"+(offset<TimeSpan.Zero?"−":"+")+offset.Duration().ToString(@"hh\:mm"));
                        break;
                    case "utc":
                        var utc=now.ToUniversalTime();
                        Show(utc.ToString("HH:mm:ss")+" Z","Unix   /   "+((utc.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond));break;
                    case "since": case "until":
                        cadence=30;
                        DateTime target=Date(w.Body);
                        int days=(target-now.Date).Days;
                        Show(days==0?"Today":Math.Abs(days).ToString("N0")+(Math.Abs(days)==1?" day":" days")+(days<0?" ago":" left"),
                            target.ToString("ddd, d MMM yyyy"));break;
                    default: Show(now.ToString(options.TwentyFour?"HH:mm:ss":"h:mm:ss tt"),now.ToString("dddd, d MMMM"));break;
                }
            };
        }
        void MeetingPlanner()
        {
            // Move the instant on the UTC timeline so stepped hours remain unambiguous at DST changes.
            var zones=new[]{TimeZoneInfo.Local,WidgetLibrary.Zone(w.Zone),WidgetLibrary.Zone(w.SecondZone)};
            var times=new TextBlock[3];
            var dates=new TextBlock[3];
            int minutes=0;
            for(int i=0;i<zones.Length;i++){
                var row=new Grid{Margin=new Thickness(0,3,0,6)};
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                var labels=new StackPanel{Margin=new Thickness(0,0,6,0)};
                var name=Line(i==0?"Local":zones[i].Id.Replace(" Standard Time",""),13,true);
                name.Foreground=i==0?accent:Brushes.White;name.ToolTip=zones[i].DisplayName;
                dates[i]=Line("",11,false);dates[i].Foreground=Sub;
                labels.Children.Add(name);labels.Children.Add(dates[i]);row.Children.Add(labels);
                times[i]=Line("",18,true);Grid.SetColumn(times[i],1);
                Typography.SetNumeralAlignment(times[i],FontNumeralAlignment.Tabular);
                row.Children.Add(times[i]);content.Children.Add(row);
            }
            detail.HorizontalAlignment=HorizontalAlignment.Center;detail.Foreground=accent;
            content.Children.Add(detail);
            var back=Key("−30 min",()=>minutes=Math.Max(-1440,minutes-30));
            var ahead=Key("+30 min",()=>minutes=Math.Min(1440,minutes+30));
            Buttons(back,Key("Now",()=>minutes=0),ahead);
            cadence=5;
            update=delegate(DateTime now){
                var instant=now.ToUniversalTime().AddMinutes(minutes);
                for(int i=0;i<zones.Length;i++){
                    var local=TimeZoneInfo.ConvertTimeFromUtc(instant,zones[i]);
                    var offset=zones[i].GetUtcOffset(instant);
                    times[i].Text=local.ToString(options.TwentyFour?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
                    dates[i].Text=local.ToString("ddd d MMM",CultureInfo.InvariantCulture)+"  "+(offset<TimeSpan.Zero?"−":"+")+offset.Duration().ToString(@"hh\:mm");
                    dates[i].ToolTip=zones[i].DisplayName;
                }
                detail.Text=minutes==0?"Current time":(minutes<0?"−":"+")+TimeSpan.FromMinutes(Math.Abs(minutes)).TotalHours.ToString("0.#")+" h from now";
                back.IsEnabled=minutes> -1440;ahead.IsEnabled=minutes<1440;
            };
        }
        void TimeCounter()
        {
            bool timer=w.Kind=="timer";
            Readout(timer);
            Func<long> ticks=()=>w.Held+(w.Mark==0?0:Math.Max(0,DateTime.UtcNow.Ticks-w.Mark));
            long limit=TimeSpan.FromMinutes(w.Goal).Ticks;
            Button start=Key("Start",delegate{
                if(w.Mark==0) {
                    if(timer && w.Held>=limit)w.Held=0;
                    w.Mark=DateTime.UtcNow.Ticks;
                } else {w.Held=ticks();w.Mark=0;}
                save();
            });
            Buttons(start,Key("Reset",delegate{w.Reset();save();}));
            update=delegate(DateTime now) {
                long elapsed=ticks();
                bool done=timer && elapsed>=limit;
                if(done && w.Mark!=0 && !preview){w.Held=limit;w.Mark=0;save();}
                Show(done?"Time’s up":Human(TimeSpan.FromTicks(timer?limit-elapsed:elapsed)),
                    timer?w.Goal+" min   /   Visual timer":"Elapsed time");
                if(timer)Ratio((double)elapsed/limit);
                start.Content=done?"Again":w.Mark!=0?"Pause":w.Held>0?"Resume":"Start";
                AutomationProperties.SetName(start,(string)start.Content);
            };
        }
        void Analog()
        {
            var face=new Canvas{Width=156,Height=156,HorizontalAlignment=HorizontalAlignment.Center};
            for(int i=0;i<60;i++){
                var mark=new Rectangle{Width=i%5==0?3:1,Height=i%5==0?9:4,Fill=i%5==0?accent:Sub};
                Canvas.SetLeft(mark,78-mark.Width/2); Canvas.SetTop(mark,5);
                mark.RenderTransform=new RotateTransform(i*6,mark.Width/2,73);
                face.Children.Add(mark);
            }
            Func<int,int,Brush,RotateTransform> hand=(length,width,tint)=>{
                var turn=new RotateTransform(0,78,78);
                face.Children.Add(new Line {X1=78,Y1=83,X2=78,Y2=78-length,Stroke=tint,
                    StrokeThickness=width,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    RenderTransform=turn});
                return turn;
            };
            var hour=hand(35,5,Brushes.White);var minute=hand(53,3,Brushes.White);var second=hand(63,1,accent);
            content.Children.Add(face);
            update=n=>{hour.Angle=(n.Hour%12)*30+n.Minute*.5;minute.Angle=n.Minute*6+n.Second*.1;second.Angle=n.Second*6;};
        }
        void CalendarCard()
        {
            bool month=w.Kind=="month";
            int shift=0;
            var labels=new UniformGrid{Columns=7};var days=new UniformGrid{Columns=7};
            for(int i=0;i<7;i++){
                var label=Line(new DateTime(2024,1,1).AddDays(i).ToString("ddd"),10,true);
                label.TextAlignment=TextAlignment.Center;label.Foreground=Sub;labels.Children.Add(label);
            }
            value.FontSize=17;value.Margin=new Thickness(0,0,0,10);content.Children.Add(value);
            content.Children.Add(labels);content.Children.Add(days);
            if(month)Buttons(Key("Back",()=>shift=Math.Max(-120,shift-1)),Key("Today",()=>shift=0),Key("Next",()=>shift=Math.Min(120,shift+1)));
            cadence=30;
            DateTime rendered=DateTime.MinValue, current=DateTime.MinValue;
            update=n=>{
                var first=month?new DateTime(n.Year,n.Month,1).AddMonths(shift):n.Date;
                first=first.AddDays(-(((int)first.DayOfWeek+6)%7));
                var target=n.AddMonths(shift);
                if(first==rendered && current==n.Date)return;
                rendered=first;current=n.Date;
                value.Text=month?target.ToString("MMMM yyyy"):first.ToString("d MMM")+" – "+first.AddDays(6).ToString("d MMM");
                days.Children.Clear();
                for(int i=0;i<(month?42:7);i++){
                    var date=first.AddDays(i);var text=Line(date.Day.ToString(),12,true);
                    text.TextAlignment=TextAlignment.Center;
                    text.Foreground=date==n.Date?Solid("#181721"):month&&date.Month!=target.Month?Solid("#9997A3"):Brushes.White;
                    days.Children.Add(new Border{CornerRadius=new CornerRadius(7),Height=25,
                        Background=date==n.Date?accent:Brushes.Transparent,Child=text});
                }
            };
        }
    }
}
