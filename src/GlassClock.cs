using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace VantaGlass
{
    // Shared visual primitives for the desktop clock and the on-demand standby display.
    internal static class ClockArt
    {
        internal static readonly FontFamily UI = new FontFamily("Segoe UI");
        internal static readonly Color Ink = Color.FromRgb(8, 10, 17);
        internal static Color Accent(string value)
        {
            if (value != null && value.Length == 7 && value[0] == '#')
            {
                int n;
                if (Int32.TryParse(value.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n))
                    return Color.FromRgb((byte)((n >> 16) & 255), (byte)((n >> 8) & 255), (byte)(n & 255));
            }
            return Color.FromRgb(255, 70, 101);
        }

        internal static Color Mix(Color a, Color b, double amount, byte alpha = 255)
        {
            return Color.FromArgb(alpha,
                (byte)Math.Round(a.R + (b.R-a.R) * amount),
                (byte)Math.Round(a.G + (b.G-a.G) * amount),
                (byte)Math.Round(a.B + (b.B-a.B) * amount));
        }

        internal static SolidColorBrush Brush(Color c)
        {
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            return brush;
        }

        internal static LinearGradientBrush Glaze(Color c)
        {
            var gradient = new LinearGradientBrush();
            gradient.StartPoint = new Point(.5,0);
            gradient.EndPoint = new Point(.5,1);
            gradient.GradientStops.Add(new GradientStop(Colors.White,0));
            gradient.GradientStops.Add(new GradientStop(Mix(Colors.White,c,.05,251),.37));
            gradient.GradientStops.Add(new GradientStop(Mix(Colors.White,c,.36,218),.80));
            gradient.GradientStops.Add(new GradientStop(Mix(Colors.White,c,.48,202),1));
            gradient.Freeze();
            return gradient;
        }

        internal static TextBlock Label(string text, double size, Brush brush)
        {
            return new TextBlock { Text = text, FontFamily=UI, FontSize=size, Foreground=brush,
                FontWeight=FontWeights.SemiBold, TextAlignment=TextAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis, VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center };
        }

        internal static DropShadowEffect Shadow(double amount)
        {
            return new DropShadowEffect { Color=Colors.Black, Direction=270, ShadowDepth=1.5,
                BlurRadius=amount, Opacity=.84 };
        }

        // Large digits use vector outlines so they scale and shade consistently across DPIs.
        internal static Geometry Digits(string text)
        {
            var formatted = new FormattedText(text, CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface(UI,FontStyles.Normal,FontWeights.SemiBold,
                FontStretches.Normal), 96, Brushes.White, 1.0);
            var shape=formatted.BuildGeometry(new Point(0,0));
            if(shape.CanFreeze)shape.Freeze();
            return shape;
        }

        internal static System.Windows.Shapes.Path Icon(string geometry, double size)
        {
            return new System.Windows.Shapes.Path { Data=Geometry.Parse(geometry), Width=size, Height=size,
                StrokeThickness=1.45, StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round,
                StrokeLineJoin=PenLineJoin.Round, Stretch=Stretch.Uniform, VerticalAlignment=VerticalAlignment.Center };
        }
    }

    // The studio, style tiles and desktop all render this same vector face.
    // Its dimensions contain the digits and text only. Calendar and shortcuts have
    // their own dimensions, independent of the selected type size.
    internal sealed class ClockFaceView : FrameworkElement
    {
        string mode, font, caption, date, zone;
        bool seconds, twentyFour, small;
        Color color;
        Brush highlight, accent, glass;
        double mainWidth, mainHeight;
        DateTime time;
        TimeZoneInfo secondZone;
        static readonly Brush Shade=ClockArt.Brush(Color.FromArgb(136,4,4,11));

        internal bool Configure(Options o,string tint,bool night,string sampleFace=null)
        {
            Color next=ClockArt.Accent(o.FaceTint(night,tint));
            string name=sampleFace??(night?o.NightFace:o.ClockFace);
            bool tile=sampleFace!=null;
            Opacity=tile?1:o.ClockOpacity;
            if(mode==name && font==o.ClockFont && caption==o.ClockCaption && date==o.ClockDate &&
                seconds==o.ClockSeconds && twentyFour==o.TwentyFour && color==next && zone==o.ClockZone && small==tile)
                return false;
            mode=name;font=o.ClockFont;caption=o.ClockCaption;date=o.ClockDate;
            seconds=o.ClockSeconds;twentyFour=o.TwentyFour;color=next;small=tile;
            zone=o.ClockZone;
            secondZone=small?null:SecondZone(zone);
            accent=ClockArt.Brush(ClockArt.Mix(color,Colors.White,.18));
            highlight=ClockArt.Brush(ClockArt.Mix(color,Colors.White,.69));
            glass=ClockArt.Glaze(color);
            if(mode=="Glass")
            {
                var glaze=new LinearGradientBrush {StartPoint=new Point(.48,0),EndPoint=new Point(.53,1)};
                glaze.GradientStops.Add(new GradientStop(Colors.White,0));
                glaze.GradientStops.Add(new GradientStop(ClockArt.Mix(Colors.White,color,.07,223),.44));
                glaze.GradientStops.Add(new GradientStop(ClockArt.Mix(Colors.White,color,.14,196),.48));
                glaze.GradientStops.Add(new GradientStop(ClockArt.Mix(Colors.White,color,.38,166),.84));
                glaze.GradientStops.Add(new GradientStop(ClockArt.Mix(Colors.White,color,.24,233),1));
                glaze.Freeze();
                glass=glaze;
            }
            mainWidth=608;mainHeight=194;
            if(mode=="Analog"){mainWidth=364;mainHeight=364;}
            else if(mode=="Stack"){mainWidth=338;mainHeight=374;}
            else if(mode=="Flip"){mainWidth=630;mainHeight=197;}
            Width=mainWidth+(SideText?86:0);
            Height=mainHeight;
            if(!small)
            {
                if(date!="Off")Height+=41;
                if(!String.IsNullOrWhiteSpace(caption))Height+=35;
                if(secondZone!=null)Height+=35;
            }
            SetTime(DateTime.Now,true);
            return true;
        }

        static TimeZoneInfo SecondZone(string city)
        {
            string id;
            switch(city)
            {
                case "UTC":return TimeZoneInfo.Utc;
                case "London":id="GMT Standard Time";break;
                case "New York":id="Eastern Standard Time";break;
                case "Delhi":id="India Standard Time";break;
                case "Tokyo":id="Tokyo Standard Time";break;
                default:return null;
            }
            try {return TimeZoneInfo.FindSystemTimeZoneById(id);}
            catch(TimeZoneNotFoundException){return null;}
            catch(InvalidTimeZoneException){return null;}
        }

        bool SideText {get{return !small && mode!="Analog" && (seconds || !twentyFour);}}
        internal void SetTime(DateTime next,bool force=false)
        {
            long interval=(seconds?TimeSpan.TicksPerSecond:TimeSpan.TicksPerMinute);
            if(!force && next.Ticks/interval==time.Ticks/interval)return;
            time=next;
            InvalidateVisual();
        }

        static FormattedText Format(string text,string family,FontWeight weight,double size,Brush fill)
        {
            return new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily(family),FontStyles.Normal,weight,FontStretches.Normal),
                size,fill,1.0);
        }

        // Fit localized dates and personal captions without reducing the size of the time.
        static void Label(DrawingContext dc,string text,double x,double y,double width,double size,Brush fill)
        {
            if(String.IsNullOrEmpty(text))return;
            var value=Format(text,"Segoe UI",FontWeights.SemiBold,size,fill);
            double scale=Math.Min(1,width/Math.Max(1,value.Width));
            dc.PushTransform(new TranslateTransform(x-value.Width*scale/2,y-value.Height*scale/2));
            dc.PushTransform(new ScaleTransform(scale,scale));
            var shadow=Format(text,"Segoe UI",FontWeights.SemiBold,size,Shade);
            dc.DrawText(shadow,new Point(1,2));
            dc.DrawText(value,new Point(0,0));
            dc.Pop();dc.Pop();
        }

        void Number(DrawingContext dc,string value,Rect slot,Brush fill,bool outline=false)
        {
            FontWeight weight=mode=="Glass"?FontWeights.Normal:mode=="Cinema"?FontWeights.Bold:FontWeights.SemiBold;
            Geometry geometry=Format(value,font,weight,128,fill).BuildGeometry(new Point(0,0));
            Rect b=geometry.Bounds;
            if(b.IsEmpty || b.Width<1 || b.Height<1)return;
            double scale=Math.Min(slot.Width/b.Width,slot.Height/b.Height);
            double dx=slot.X+(slot.Width-b.Width*scale)/2-b.Left*scale;
            double dy=slot.Y+(slot.Height-b.Height*scale)/2-b.Top*scale;
            dc.PushTransform(new TranslateTransform(dx,dy));
            dc.PushTransform(new ScaleTransform(scale,scale));
            dc.PushTransform(new TranslateTransform(0,2.2));
            dc.DrawGeometry(outline || mode=="Glass"?null:Shade,new Pen(Shade,outline?4:1.4),geometry);
            dc.Pop();
            var edge=new Pen(outline?glass:highlight,outline?2.65:.38);
            edge.LineJoin=PenLineJoin.Round;
            dc.DrawGeometry(outline?ClockArt.Brush(ClockArt.Mix(color,Colors.White,.2,40)):fill,edge,geometry);
            dc.Pop();dc.Pop();
        }

        void Flip(DrawingContext dc,string numbers)
        {
            for(int i=0;i<4;i++)
            {
                double x=10+i*150+(i>=2?20:0);
                var body=new Rect(x,10,140,177);
                var panel=new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink,color,.17,239),
                    ClockArt.Mix(ClockArt.Ink,color,.045,246),90);
                dc.DrawRoundedRectangle(panel,new Pen(ClockArt.Brush(Color.FromArgb(75,255,255,255)),1),body,17,17);
                Number(dc,numbers.Substring(i,1),new Rect(x+13,33,114,131),glass);
                dc.DrawRoundedRectangle(ClockArt.Brush(Color.FromArgb(14,255,255,255)),null,
                    new Rect(x+1,11,138,86),16,16);
                dc.DrawRectangle(ClockArt.Brush(Color.FromArgb(201,4,4,8)),null,new Rect(x,97,140,3));
                foreach(double offset in new[]{3d,132d})
                    dc.DrawRoundedRectangle(accent,null,new Rect(x+offset,92,5,13),2,2);
            }
            foreach(double y in new[]{78d,119d})dc.DrawEllipse(accent,null,new Point(315,y),4,4);
        }

        static Point Radial(double unit,double length)
        {
            double angle=unit*Math.PI*2;
            return new Point(182+Math.Sin(angle)*length,182-Math.Cos(angle)*length);
        }
        static void Hand(DrawingContext dc,double value,double length,double width,Brush fill)
        {
            var pen=new Pen(fill,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            dc.DrawLine(pen,Radial(value,-14),Radial(value,length));
        }
        void Dial(DrawingContext dc)
        {
            var center=new Point(182,182);
            var disk=new RadialGradientBrush(ClockArt.Mix(ClockArt.Ink,color,.08,77),ClockArt.Mix(ClockArt.Ink,color,.11,172));
            dc.DrawEllipse(disk,new Pen(glass,2),center,172,172);
            dc.DrawEllipse(null,new Pen(accent,1.5),center,166,166);
            var thick=new Pen(highlight,3.3);
            var thin=new Pen(ClockArt.Brush(ClockArt.Mix(color,Colors.White,.6,156)),1.6);
            for(int i=0;i<60;i++)
            {
                bool hour=i%5==0;
                dc.DrawLine(hour?thick:thin,Radial(i/60d,159),Radial(i/60d,hour?143:153));
                if(i%15==0)
                {
                    var p=Radial(i/60d,121);
                    Label(dc,(i==0?12:i/5).ToString(),p.X,p.Y,48,26,Brushes.White);
                }
            }
            if(!twentyFour && !small)Label(dc,time.ToString("tt",CultureInfo.InvariantCulture),182,249,82,17,highlight);
            double minute=time.Minute+(seconds?time.Second/60d:0);
            Hand(dc,(time.Hour+minute/60)/12,84,10,glass);
            Hand(dc,minute/60,129,6,highlight);
            if(seconds && !small)Hand(dc,time.Second/60d,149,2.5,accent);
            dc.DrawEllipse(accent,new Pen(Brushes.White,2),center,8,8);
        }

        protected override void OnRender(DrawingContext dc)
        {
            if(mode==null)return;
            string hours=time.ToString(twentyFour?"HH":"hh",CultureInfo.InvariantCulture);
            string minutes=time.ToString("mm",CultureInfo.InvariantCulture);
            if(mode=="Analog")Dial(dc);
            else if(mode=="Flip")Flip(dc,hours+minutes);
            else if(mode=="Stack")
            {
                Number(dc,hours,new Rect(18,10,302,165),glass);
                dc.DrawLine(new Pen(highlight,1),new Point(39,187),new Point(299,187));
                Number(dc,minutes,new Rect(18,199,302,165),accent);
            }
            else
            {
                bool outline=mode=="Outline";
                Number(dc,hours,new Rect(10,16,260,162),glass,outline);
                Number(dc,minutes,new Rect(338,16,260,162),mode=="Cinema"?highlight:glass,outline);
                if(mode=="Cinema")
                    dc.DrawRoundedRectangle(accent,null,new Rect(300,43,8,108),4,4);
                else foreach(double y in new[]{67d,127d})
                    dc.DrawEllipse(accent,new Pen(Shade,1),new Point(304,y),9,9);
            }
            if(SideText)
            {
                double y=mainHeight/2;
                if(seconds)Number(dc,time.ToString("ss",CultureInfo.InvariantCulture),
                    new Rect(mainWidth+2,y-(twentyFour?24:42),75,49),highlight);
                if(!twentyFour)Label(dc,time.ToString("tt",CultureInfo.InvariantCulture),
                    mainWidth+40,y+(seconds?34:0),76,26,accent);
            }
            if(small)return;
            double line=mainHeight;
            if(date!="Off")
            {
                string pattern=date=="Long"?"dddd   ·   d MMMM yyyy":date=="Short"?"ddd   ·   dd MMM":
                    date=="Numeric"?"yyyy-MM-dd":"dddd";
                var culture=date=="Numeric"?CultureInfo.InvariantCulture:CultureInfo.CurrentCulture;
                Label(dc,time.ToString(pattern,culture).ToUpper(culture),Width/2,line+15,Width-18,25,Brushes.White);
                line+=41;
            }
            if(!String.IsNullOrWhiteSpace(caption))
            {
                Label(dc,caption,Width/2,line+12,Width-20,22,highlight);
                line+=35;
            }
            if(secondZone!=null)
            {
                DateTime there=TimeZoneInfo.ConvertTimeFromUtc(time.ToUniversalTime(),secondZone);
                string remote=zone.ToUpperInvariant()+"    /    "+there.ToString(twentyFour?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
                if(there.Date!=time.Date)remote+=there.Date>time.Date?"   +1d":"   −1d";
                Label(dc,remote,Width/2,line+11,Width-20,21,highlight);
            }
        }
    }

    // A non-activating desktop window immediately above Explorer and below apps.
    internal sealed class GlassClock : Window
    {
        const double FaceWidth=360, CalendarHeight=425;
        const int ExStyle=-20, ToolWindow=0x80, NoActivate=0x08000000;
        const uint NoSize=1, NoMove=2, DontActivate=0x10, KeepOwnerOrder=0x200;
        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window,uint direction);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr window,int command);
        [DllImport("user32.dll")]
        static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        static extern int GetStyle(IntPtr window,int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongW")]
        static extern int SetStyle(IntPtr window,int index,int value);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);

        readonly Action<string> command;
        readonly Action<double,double> moved;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
        IntPtr anchor;
        readonly Canvas surface=new Canvas { Width=FaceWidth };
        readonly Canvas face=new Canvas { Width=FaceWidth };
        readonly Border calendar=new Border { Width=FaceWidth, Height=CalendarHeight-10,
            CornerRadius=new CornerRadius(22), BorderThickness=new Thickness(1), Padding=new Thickness(15,10,15,11) };
        readonly Border strip=new Border { Width=FaceWidth-8, Height=46,
            BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(23), Padding=new Thickness(6,2,6,2) };
        readonly TextBlock title=ClockArt.Label("",18,Brushes.White);
        readonly TextBlock distance=ClockArt.Label("",13,Brushes.White);
        readonly TextBlock counter=ClockArt.Label("",14,Brushes.White);
        readonly Border focusBar=new Border { CornerRadius=new CornerRadius(15), Height=31, Width=200 };
        readonly Button[] days=new Button[42];
        readonly SolidColorBrush softAccent=new SolidColorBrush(Colors.White);
        readonly SolidColorBrush hover=ClockArt.Brush(Color.FromArgb(44,255,255,255));
        readonly SolidColorBrush selected=new SolidColorBrush(Colors.White);
        readonly ControlTemplate buttonTemplate;
        DateTime today=DateTime.Today, month, chosen;
        Color color;
        bool expanded, hasFocus, pressed, dragging, configured, closed;
        double zoom=1, anchorX, anchorY;
        Point pointer, original;
        Border dragSurface;

        internal GlassClock(Action<string> command, Action<double,double> moved)
        {
            this.command=command ?? delegate {};
            this.moved=moved ?? delegate {};
            Title="VantaGlass clock";
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            WindowStartupLocation=WindowStartupLocation.Manual;
            ShowInTaskbar=false;
            ShowActivated=false;
            Focusable=false;
            AllowsTransparency=true;
            Background=Brushes.Transparent;
            UseLayoutRounding=true;
            SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            buttonTemplate=ButtonTemplate();
            BuildFace();
            BuildCalendar();
            surface.Children.Add(face);
            surface.Children.Add(calendar);
            Content=surface;
            SourceInitialized+=delegate {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                SetStyle(hwnd,ExStyle,GetStyle(hwnd,ExStyle)|ToolWindow|NoActivate);
            };
            IsVisibleChanged+=delegate {
                if (IsVisible && !closed)
                {
                    Tick(true);
                    ArrangeClock();
                    timer.Start();
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(SendBehindApps));
                }
                else timer.Stop();
            };
            StateChanged+=delegate {
                if(!closed && WindowState==WindowState.Minimized)
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(SendBehindApps));
            };
            timer.Tick+=delegate {Tick(false);};
            Closed+=delegate {
                closed=true;
                timer.Stop();
                SystemParameters.StaticPropertyChanged-=ScreenChanged;
            };
            SystemParameters.StaticPropertyChanged+=ScreenChanged;
            month=First(today);
            chosen=today;
            Configure("#FF4665",true,1,-1,-1,"");
        }

        void SendBehindApps()
        {
            if(closed || !IsVisible || dragging || pressed)return;
            IntPtr hwnd=new WindowInteropHelper(this).Handle;
            if(hwnd==IntPtr.Zero)return;
            // Show Desktop can minimize a tool window or raise the icon surface.
            // Restore only our clock, without taking foreground focus.
            bool restore=IsIconic(hwnd) || !IsWindowVisible(hwnd);
            if(restore)ShowWindow(hwnd,4); // SW_SHOWNOACTIVATE
            IntPtr desktop=WallpaperNative.IconHost();
            if(desktop==IntPtr.Zero){
                // Explorer is still starting. Keep the clock out of the way.
                if(anchor!=new IntPtr(1) && SetWindowPos(hwnd,new IntPtr(1),0,0,0,0,
                    NoSize|NoMove|DontActivate|KeepOwnerOrder))anchor=new IntPtr(1);
                return;
            }
            IntPtr above=GetWindow(desktop,3); // GW_HWNDPREV
            if(above==hwnd){anchor=desktop;return;}
            // Leave neighbouring desktop widgets alone when they have moved
            // between the clock and Explorer. No SetWindowPos on steady ticks.
            if(!restore && desktop==anchor){
                IntPtr other=above;
                for(int n=0;n<16 && other!=IntPtr.Zero;n++){
                    if(other==hwnd)return;
                    if(IsWindowVisible(other) && (GetStyle(other,ExStyle)&NoActivate)==0)break;
                    other=GetWindow(other,3);
                }
            }
            // Inserting after a topmost HWND would make our window topmost too.
            if(above!=IntPtr.Zero && (GetStyle(above,ExStyle)&8)!=0)above=IntPtr.Zero;
            if(SetWindowPos(hwnd,above,0,0,0,0,NoSize|NoMove|DontActivate|KeepOwnerOrder))
                anchor=desktop;
        }

        void ScreenChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e)
        {
            if(e.PropertyName=="WorkArea" || String.IsNullOrEmpty(e.PropertyName))
                Dispatcher.BeginInvoke(new Action(delegate { if(!closed){ArrangeClock();SendBehindApps();} }));
        }

        readonly ClockFaceView artwork=new ClockFaceView();
        string position="Upper left", calendarMode="Click";
        bool locked,showStrip=true;
        Options preferences;
        string sceneAccent;
        bool nightProfile;
        double faceX,faceY;

        internal void Configure(string accent,bool hour24,double scale,double x,double y,string focus)
        {
            Configure(new Options {TwentyFour=hour24,Scale=scale,X=x,Y=y},accent,focus);
        }

        internal void Configure(Options options,string accent,string focus)
        {
            if(closed)return;
            bool night=options.NightClockAt(DateTime.Now);
            preferences=options;sceneAccent=accent;nightProfile=night;
            Color next=ClockArt.Accent(options.FaceTint(night,accent));
            bool paletteChanged=!configured || color!=next;
            if(paletteChanged)ApplyColor(next);
            bool running=!String.IsNullOrWhiteSpace(focus);
            counter.Text=running?focus:"";
            bool relayout=artwork.Configure(options,accent,night) || !configured || zoom!=options.Scale ||
                position!=options.ClockAnchor || hasFocus!=running || showStrip!=options.ClockShortcuts ||
                calendarMode!=options.ClockCalendar ||
                (!dragging && (anchorX!=options.X || anchorY!=options.Y));
            if(!dragging){anchorX=options.X;anchorY=options.Y;}
            if(calendarMode!=options.ClockCalendar || !configured)
            {
                calendarMode=options.ClockCalendar;
                expanded=calendarMode=="Pinned";
                if(expanded)DrawMonth();
            }
            if(paletteChanged && expanded)DrawMonth();
            zoom=Clamp(options.Scale,.45,2.75);
            showStrip=options.ClockShortcuts;
            locked=options.ClockLocked;
            position=options.ClockAnchor;
            hasFocus=running;
            configured=true;
            dragSurface.ToolTip=(calendarMode=="Off"?"":"Click for calendar  ·  ")+
                (locked?"Position locked":"Drag to move")+"  ·  Right-click for settings";
            if(relayout)ArrangeClock();
        }

        static double Clamp(double x,double min,double max){return Math.Max(min,Math.Min(x,max));}
        static double Aligned(int slot,double start,double room)
        {
            double pad=Math.Min(25,room/2);
            return start+(slot==0?pad:slot==1?room/2:room-pad);
        }

        // Scale only the artwork. The calendar has an independent transform and
        // fits in whichever space is free around the clock. It never moves the dial.
        void ArrangeClock()
        {
            Rect area=SystemParameters.WorkArea;
            if(area.Width<1 || area.Height<1)return;
            double tail=(showStrip?54:0)+(hasFocus?36:0);
            double scale=Math.Min(zoom,Math.Min(area.Width/artwork.Width,Math.Max(1,area.Height-tail)/artwork.Height));
            double w=Math.Ceiling(Math.Max(artwork.Width*scale,showStrip?strip.Width:hasFocus?focusBar.Width:0));
            double h=Math.Ceiling(artwork.Height*scale)+tail;
            int slot=Math.Max(0,Array.IndexOf(Options.Anchors,position));
            double x=anchorX>=0?anchorX:Aligned(slot%3,area.Left,area.Width-w);
            double y=anchorY>=0?anchorY:Aligned(slot/3,area.Top,area.Height-h);
            faceX=Math.Floor(Clamp(x,area.Left,area.Right-w));
            faceY=Math.Floor(Clamp(y,area.Top,area.Bottom-h));
            artwork.LayoutTransform=new ScaleTransform(scale,scale);
            face.Width=w;face.Height=h;
            Canvas.SetLeft(dragSurface,(w-artwork.Width*scale)/2);
            strip.Visibility=showStrip?Visibility.Visible:Visibility.Collapsed;
            Canvas.SetLeft(strip,(w-strip.Width)/2);
            Canvas.SetTop(strip,Math.Ceiling(artwork.Height*scale)+4);
            focusBar.Visibility=hasFocus?Visibility.Visible:Visibility.Collapsed;
            Canvas.SetLeft(focusBar,(w-focusBar.Width)/2);
            Canvas.SetTop(focusBar,h-32);
            double left=faceX,top=faceY,right=faceX+w,bottom=faceY+h;
            calendar.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
            if(expanded)
            {
                double factor=Math.Min(1,Math.Min(area.Width/calendar.Width,area.Height/calendar.Height));
                calendar.LayoutTransform=new ScaleTransform(factor,factor);
                double cw=Math.Ceiling(calendar.Width*factor),ch=Math.Ceiling(calendar.Height*factor);
                double cx=faceX+(w-cw)/2,cy=bottom+9;
                if(cy+ch>area.Bottom)
                {
                    if(faceY-ch-9>=area.Top)cy=faceY-ch-9;
                    else
                    {
                        cy=faceY+(h-ch)/2;
                        if(right+9+cw<=area.Right)cx=right+9;
                        else if(faceX-9-cw>=area.Left)cx=faceX-9-cw;
                        else cx=area.Right-right>=faceX-area.Left?area.Right-cw:area.Left;
                    }
                }
                cx=Math.Floor(Clamp(cx,area.Left,area.Right-cw));
                cy=Math.Floor(Clamp(cy,area.Top,area.Bottom-ch));
                left=Math.Min(left,cx);top=Math.Min(top,cy);
                right=Math.Max(right,cx+cw);bottom=Math.Max(bottom,cy+ch);
                Canvas.SetLeft(calendar,cx-left);
                Canvas.SetTop(calendar,cy-top);
            }
            Canvas.SetLeft(face,faceX-left);Canvas.SetTop(face,faceY-top);
            Width=surface.Width=right-left;
            Height=surface.Height=bottom-top;
            Left=left;Top=top;
        }

        void ApplyColor(Color c)
        {
            color=c;
            Color light=ClockArt.Mix(c,Colors.White,.56);
            softAccent.Color=light;
            selected.Color=ClockArt.Mix(ClockArt.Ink,c,.34,250);
            strip.Background=new LinearGradientBrush(
                ClockArt.Mix(ClockArt.Ink,c,.15,156),ClockArt.Mix(ClockArt.Ink,c,.06,191),90);
            strip.BorderBrush=calendar.BorderBrush=new LinearGradientBrush(
                ClockArt.Mix(Colors.White,c,.19,120),ClockArt.Mix(Colors.White,c,.55,41),47);
            calendar.Background=new LinearGradientBrush(
                ClockArt.Mix(ClockArt.Ink,c,.115,231),ClockArt.Mix(ClockArt.Ink,c,.025,244),72);
            focusBar.Background=ClockArt.Brush(ClockArt.Mix(ClockArt.Ink,c,.20,207));
        }

        // Recalculate on every tick so UI contention, sleep and time corrections
        // never accumulate drift. A small margin keeps the tick past the boundary.
        internal static int NextClockDelay(DateTime now){return 1003-now.Millisecond;}

        void Tick(bool force)
        {
            if(closed)return;
            if(!force)SendBehindApps();
            DateTime now=DateTime.Now;
            timer.Interval=TimeSpan.FromMilliseconds(NextClockDelay(now));
            // Both schedule slots can use one wallpaper but different clock faces.
            if(preferences!=null && nightProfile!=preferences.NightClockAt(now))
                Configure(preferences,sceneAccent,counter.Text);
            artwork.SetTime(now,force);
            if(today!=now.Date)
            {
                bool following=chosen==today;
                today=now.Date;
                if(following){chosen=today;month=First(today);}
                if(expanded)DrawMonth();
            }
        }

        ControlTemplate ButtonTemplate()
        {
            var border=new FrameworkElementFactory(typeof(Border),"Surface");
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
            var child=new FrameworkElementFactory(typeof(ContentPresenter));
            child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(child);
            var template=new ControlTemplate(typeof(Button)){VisualTree=border};
            var highlight=new Trigger { Property=UIElement.IsMouseOverProperty,Value=true };
            highlight.Setters.Add(new Setter(Border.BackgroundProperty,hover,"Surface"));
            template.Triggers.Add(highlight);
            return template;
        }

        Button ActionButton(object content,string help,Action click)
        {
            var b=new Button { Content=content, ToolTip=help, FontFamily=ClockArt.UI, Cursor=Cursors.Hand,
                Background=Brushes.Transparent, Foreground=Brushes.White, FontWeight=FontWeights.SemiBold,
                FontSize=14, Template=buttonTemplate, Focusable=false, IsTabStop=false };
            AutomationProperties.SetName(b,help);
            b.Click+=delegate {click();};
            return b;
        }
        static void Place(Canvas canvas,FrameworkElement element,double x,double y)
        {
            Canvas.SetLeft(element,x);Canvas.SetTop(element,y);canvas.Children.Add(element);
        }

        Button Shortcut(string icon,string label,string description,string verb)
        {
            var row=new StackPanel { Orientation=Orientation.Horizontal, Effect=ClockArt.Shadow(3) };
            var glyph=ClockArt.Icon(icon,16);
            glyph.Stroke=softAccent;
            row.Children.Add(glyph);
            if(label.Length>0) {
                var text=ClockArt.Label(label,14,Brushes.White);
                text.Margin=new Thickness(7,0,0,0);
                row.Children.Add(text);
            }
            return ActionButton(row,description,delegate {command(verb);});
        }

        void BuildFace()
        {
            dragSurface=new Border { Child=artwork, Background=Brushes.Transparent, Cursor=Cursors.Hand };
            AutomationProperties.SetName(dragSurface,"Calendar and clock position");
            Place(face,dragSurface,0,0);
            var grid=new Grid();
            foreach(int w in new[]{96,100,94,44})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});
            Button[] buttons={
                Shortcut("M2,2H8V8H2Z M13,2H19V8H13Z M2,13H8V19H2Z M13,13H19V19H13Z","Apps","Find an app","apps"),
                Shortcut("M2,4H20V18H2Z M9,8L14,11 9,14Z","Videos","Open Videos","videos"),
                Shortcut("M2,4H8L11,7H20V18H2Z M2,9H20","Files","Open files","files"),
                Shortcut("M1,5H7 M11,5H21 M1,17H11 M15,17H21 M9,3A2,2 0 1 0 9,7A2,2 0 1 0 9,3 M13,15A2,2 0 1 0 13,19A2,2 0 1 0 13,15","","Open VantaGlass","studio")
            };
            for(int i=0;i<buttons.Length;i++)
            {
                Grid.SetColumn(buttons[i],i);
                grid.Children.Add(buttons[i]);
                if(i>0)
                {
                    var divider=new Border { Width=1,Height=15,HorizontalAlignment=HorizontalAlignment.Left,
                        Background=ClockArt.Brush(Color.FromArgb(46,255,255,255)),IsHitTestVisible=false };
                    Grid.SetColumn(divider,i);grid.Children.Add(divider);
                }
            }
            strip.Child=grid;
            Place(face,strip,4,132);
            counter.MaxWidth=187;
            focusBar.Child=ActionButton(counter,"Open focus timer",delegate{command("focus");});
            Place(face,focusBar,80,185);

            dragSurface.MouseLeftButtonDown+=BeginDrag;
            dragSurface.MouseMove+=MoveClock;
            dragSurface.MouseLeftButtonUp+=EndDrag;
            dragSurface.LostMouseCapture+=delegate { pressed=dragging=false; };
            dragSurface.MouseRightButtonUp+=delegate {command("clock");};
        }

        Point ScreenPointer(MouseEventArgs e)
        {
            Point p=PointToScreen(e.GetPosition(this));
            var source=PresentationSource.FromVisual(this);
            return source==null ? p : source.CompositionTarget.TransformFromDevice.Transform(p);
        }
        void BeginDrag(object sender,MouseButtonEventArgs e)
        {
            pointer=ScreenPointer(e);
            original=new Point(faceX,faceY);
            pressed=dragSurface.CaptureMouse();
            dragging=false;
            e.Handled=true;
        }
        void MoveClock(object sender,MouseEventArgs e)
        {
            if(locked || !pressed || e.LeftButton!=MouseButtonState.Pressed)return;
            Vector delta=ScreenPointer(e)-pointer;
            if(!dragging && delta.Length<5)return;
            dragging=true;
            expanded=calendarMode=="Pinned";
            Rect bounds=SystemParameters.WorkArea;
            anchorX=Clamp(original.X+delta.X,bounds.Left,bounds.Right-face.Width);
            anchorY=Clamp(original.Y+delta.Y,bounds.Top,bounds.Bottom-face.Height);
            ArrangeClock();
        }
        void EndDrag(object sender,MouseButtonEventArgs e)
        {
            if(!pressed)return;
            bool save=dragging;
            dragSurface.ReleaseMouseCapture();
            if(save)
            {
                anchorX=faceX; anchorY=faceY;
                moved(anchorX,anchorY);
            }
            else if(calendarMode!="Off")
            {
                expanded=!expanded;
                if(expanded){chosen=today;month=First(today);DrawMonth();}
                ArrangeClock();
            }
            e.Handled=true;
        }

        static DateTime First(DateTime day){return new DateTime(day.Year,day.Month,1);}
        void BuildCalendar()
        {
            var list=new StackPanel();
            var navigation=new Grid{Height=42};
            title.HorizontalAlignment=HorizontalAlignment.Left;
            title.Margin=new Thickness(7,0,0,0);
            title.MaxWidth=227;
            navigation.Children.Add(title);
            var arrows=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            foreach(int n in new[]{-1,1})
            {
                int delta=n;
                var path=ClockArt.Icon(delta<0?"M9,0L2,7 9,14":"M2,0L9,7 2,14",15);
                path.Stroke=softAccent;
                Button b=ActionButton(path,n<0?"Previous month":"Next month",delegate {
                    var next=month.AddMonths(delta);
                    if(Math.Abs(next.Year-today.Year)>100)return;
                    month=next;
                    chosen=month;
                    DrawMonth();
                });
                b.Width=42;
                arrows.Children.Add(b);
            }
            navigation.Children.Add(arrows);
            list.Children.Add(navigation);

            var weekdays=new UniformGrid{Columns=7,Rows=1,Height=25};
            DateTimeFormatInfo info=CultureInfo.CurrentCulture.DateTimeFormat;
            for(int i=0;i<7;i++) {
                string day=info.GetShortestDayName((DayOfWeek)(((int)info.FirstDayOfWeek+i)%7));
                weekdays.Children.Add(ClockArt.Label(day.ToUpper(CultureInfo.CurrentCulture),12,softAccent));
            }
            list.Children.Add(weekdays);
            var daysGrid=new UniformGrid{Columns=7,Rows=6,Height=203};
            for(int i=0;i<42;i++)
            {
                int index=i;
                days[i]=ActionButton("","Select date",delegate {
                    if(days[index].Tag is DateTime){chosen=(DateTime)days[index].Tag;DrawMonth();}
                });
                days[i].Margin=new Thickness(3,1,3,1);
                daysGrid.Children.Add(days[i]);
            }
            list.Children.Add(daysGrid);
            var footer=new Grid{Height=39};
            distance.HorizontalAlignment=HorizontalAlignment.Left;
            distance.Margin=new Thickness(7,0,0,0);
            distance.MaxWidth=235;
            footer.Children.Add(distance);
            var currentButton=ActionButton("Today","Return to today",delegate {
                chosen=today;month=First(today);DrawMonth();
            });
            currentButton.Foreground=softAccent;
            currentButton.Width=75;
            currentButton.HorizontalAlignment=HorizontalAlignment.Right;
            footer.Children.Add(currentButton);
            list.Children.Add(footer);
            var actions=new UniformGrid{Columns=2,Rows=2,Height=79};
            string[] captions={"Day scene","Night scene","Focus timer","Play / pause"};
            string[] actionsByKey={"day","night","focus","pause"};
            for(int i=0;i<captions.Length;i++)
            {
                var key=actionsByKey[i];
                var button=ActionButton(captions[i],captions[i],delegate { command(key); });
                button.Margin=new Thickness(3,2,3,2);
                button.Background=ClockArt.Brush(Color.FromArgb(21,255,255,255));
                actions.Children.Add(button);
            }
            list.Children.Add(actions);
            calendar.Child=list;
        }

        void DrawMonth()
        {
            title.Text=month.ToString("MMMM yyyy",CultureInfo.CurrentCulture);
            int start=((int)month.DayOfWeek-(int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek+7)%7;
            int count=DateTime.DaysInMonth(month.Year,month.Month);
            for(int i=0;i<days.Length;i++)
            {
                int number=i-start+1;
                var button=days[i];
                if(number<1 || number>count)
                {
                    button.Visibility=Visibility.Hidden;
                    button.Tag=null;
                    continue;
                }
                DateTime dt=month.AddDays(number-1);
                button.Tag=dt;
                button.Content=number.ToString(CultureInfo.CurrentCulture);
                string accessibleDate=dt.ToLongDateString();
                button.ToolTip=accessibleDate;
                AutomationProperties.SetName(button,accessibleDate);
                button.Visibility=Visibility.Visible;
                button.Background=dt==today?softAccent:dt==chosen?selected:Brushes.Transparent;
                button.Foreground=dt==today?Brushes.Black:Brushes.White;
            }
            int n=(chosen-today).Days;
            string unit=Math.Abs(n)==1?" day":" days";
            string delta=n==0?"Today":n>0?"In "+n+unit:(-n)+unit+" ago";
            distance.Text=chosen.ToString("ddd, dd MMM",CultureInfo.CurrentCulture)+"   ·   "+delta;
            distance.ToolTip=distance.Text;
        }
    }

    // An optional presentation overlay only. Dismissal never changes Windows lock state.
    internal sealed class StandbyWindow : Window
    {
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly System.Windows.Shapes.Path time=new System.Windows.Shapes.Path();
        string lastTime;
        readonly TextBlock date=ClockArt.Label("",23,Brushes.White);
        readonly TextBlock battery=ClockArt.Label("",15,Brushes.White);
        readonly bool is24;
        bool dismissed;
        Point? origin;
        internal StandbyWindow(string absolutePoster,string accent,bool hour24)
        {
            Title="VantaGlass standby";
            is24=hour24;
            Color color=ClockArt.Accent(accent);
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            WindowStartupLocation=WindowStartupLocation.Manual;
            ShowInTaskbar=false;
            Background=ClockArt.Brush(ClockArt.Ink);
            Left=0; Top=0;
            Width=SystemParameters.PrimaryScreenWidth;
            Height=SystemParameters.PrimaryScreenHeight;
            Cursor=Cursors.None;
            var root=new Grid();
            if(!String.IsNullOrEmpty(absolutePoster) && System.IO.File.Exists(absolutePoster))
            {
                try
                {
                    var bitmap=new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption=BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth=(int)Math.Max(1920,Math.Min(3840,Width*1.25));
                    bitmap.UriSource=new Uri(System.IO.Path.GetFullPath(absolutePoster),UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    root.Children.Add(new Image{Source=bitmap,Stretch=Stretch.UniformToFill});
                }
                catch(Exception ex)
                {
                    // Let the clock remain useful when a removable drive or image is unavailable.
                    if(!(ex is System.IO.IOException || ex is NotSupportedException || ex is ArgumentException ||
                        ex is FormatException || ex is COMException || ex is InvalidOperationException ||
                        ex is UnauthorizedAccessException))throw;
                }
            }
            var veil=new LinearGradientBrush();
            veil.StartPoint=new Point(.5,0);
            veil.EndPoint=new Point(.5,1);
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(107,4,5,10),0));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(28,4,5,10),.60));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(147,4,5,10),1));
            root.Children.Add(new Border{Background=veil});
            var display=new StackPanel { VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Center,
                Margin=new Thickness(0,Height*.115,0,0),Effect=ClockArt.Shadow(11) };
            time.Fill=ClockArt.Glaze(color);
            time.Height=Math.Min(108,Math.Min(Width/9,Height*.14));
            time.Width=Math.Min(Width*.6,time.Height*6);
            time.Stretch=Stretch.Uniform;
            time.HorizontalAlignment=HorizontalAlignment.Center;
            display.Children.Add(time);
            date.Margin=new Thickness(0,19,0,16);
            display.Children.Add(date);
            battery.Foreground=ClockArt.Brush(ClockArt.Mix(color,Colors.White,.72));
            display.Children.Add(battery);
            root.Children.Add(display);
            var hint=ClockArt.Label("Standby   ·   Move the pointer or press a key to return",15,Brushes.White);
            hint.Margin=new Thickness(25,0,25,32);
            hint.Effect=ClockArt.Shadow(4);
            hint.VerticalAlignment=VerticalAlignment.Bottom;
            root.Children.Add(hint);
            Content=root;
            UpdateTime();
            timer.Interval=TimeSpan.FromSeconds(1);
            timer.Tick+=delegate {UpdateTime();};
            Loaded+=delegate { origin=Mouse.GetPosition(this);timer.Start();};
            Closed+=delegate {dismissed=true;timer.Stop();};
            PreviewMouseMove+=delegate(object sender,MouseEventArgs e) {
                Point here=e.GetPosition(this);
                if(origin.HasValue && (here-origin.Value).Length>3) Dismiss();
                else if(!origin.HasValue)origin=here;
            };
            PreviewMouseDown+=delegate {Dismiss();};
            PreviewTouchDown+=delegate {Dismiss();};
            PreviewKeyDown+=delegate {Dismiss();};
            Deactivated+=delegate {if(IsLoaded)Dismiss();};
        }

        void Dismiss(){if(!dismissed){dismissed=true;Close();}}
        void UpdateTime()
        {
            DateTime now=DateTime.Now;
            var next=now.ToString(is24?"HH:mm":"hh:mm tt",CultureInfo.InvariantCulture);
            if(next!=lastTime){time.Data=ClockArt.Digits(next);lastTime=next;}
            date.Text=now.ToString("dddd, dd MMMM",CultureInfo.CurrentCulture);
            var status=System.Windows.Forms.SystemInformation.PowerStatus;
            float value=status.BatteryLifePercent;
            bool available=value>=0 && value<=1 &&
                (status.BatteryChargeStatus & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery)==0;
            battery.Text=available
                ? Math.Round(value*100)+"%  ·  "+(status.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online?"Plugged in":"On battery")
                : "";
        }
    }
}
