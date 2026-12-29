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

    // A non-activating, bottom-of-Z-order desktop window. No Explorer process access.
    internal sealed class GlassClock : Window
    {
        const double FaceWidth=360, FaceHeight=183, FocusHeight=36, CalendarHeight=425;
        const int ExStyle=-20, ToolWindow=0x80, NoActivate=0x08000000;
        const uint NoSize=1, NoMove=2, DontActivate=0x10;
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        static extern int GetStyle(IntPtr window,int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongW")]
        static extern int SetStyle(IntPtr window,int index,int value);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);

        readonly Action<string> command;
        readonly Action<double,double> moved;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly Canvas surface=new Canvas { Width=FaceWidth };
        readonly Canvas face=new Canvas { Width=FaceWidth };
        readonly Border calendar=new Border { Width=FaceWidth, Height=CalendarHeight-10,
            CornerRadius=new CornerRadius(22), BorderThickness=new Thickness(1), Padding=new Thickness(15,10,15,11) };
        readonly Border strip=new Border { Width=FaceWidth-8, Height=46,
            BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(23), Padding=new Thickness(6,2,6,2) };
        readonly System.Windows.Shapes.Path hours=new System.Windows.Shapes.Path();
        readonly System.Windows.Shapes.Path minutes=new System.Windows.Shapes.Path();
        readonly TextBlock colon=ClockArt.Label(":",78,Brushes.White);
        readonly TextBlock meridiem=ClockArt.Label("",13,Brushes.White);
        readonly TextBlock date=ClockArt.Label("",16,Brushes.White);
        readonly TextBlock title=ClockArt.Label("",18,Brushes.White);
        readonly TextBlock distance=ClockArt.Label("",13,Brushes.White);
        readonly TextBlock counter=ClockArt.Label("",14,Brushes.White);
        readonly Border focusBar=new Border { CornerRadius=new CornerRadius(15), Height=31, Width=200 };
        readonly System.Windows.Shapes.Path arrow=ClockArt.Icon("M1,1 L7,7 L13,1",12);
        readonly Button[] days=new Button[42];
        readonly SolidColorBrush tint=new SolidColorBrush(Colors.White);
        readonly SolidColorBrush softAccent=new SolidColorBrush(Colors.White);
        readonly SolidColorBrush hover=ClockArt.Brush(Color.FromArgb(44,255,255,255));
        readonly SolidColorBrush selected=new SolidColorBrush(Colors.White);
        readonly ControlTemplate buttonTemplate;
        DateTime today=DateTime.Today, month, chosen;
        DateTime lastTick=DateTime.MinValue;
        Color color;
        bool is24=true, expanded, hasFocus, pressed, dragging, configured, closed;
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
            timer.Interval=TimeSpan.FromSeconds(1);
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
            if (closed || !IsVisible) return;
            IntPtr hwnd=new WindowInteropHelper(this).Handle;
            if(hwnd!=IntPtr.Zero)
                SetWindowPos(hwnd,new IntPtr(1),0,0,0,0,NoSize|NoMove|DontActivate);
        }

        void ScreenChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e)
        {
            if(e.PropertyName=="WorkArea" || String.IsNullOrEmpty(e.PropertyName))
                Dispatcher.BeginInvoke(new Action(delegate { if(!closed) ArrangeClock(); }));
        }

        // The anchor is always the top-left of the time, independent of the flyout.
        internal void Configure(string accent,bool hour24,double scale,double x,double y,string focus)
        {
            if (closed) return;
            Color next=ClockArt.Accent(accent);
            bool paletteChanged=!configured || color!=next;
            if (paletteChanged) ApplyColor(next);
            bool formatChanged=!configured || is24!=hour24;
            bool running=!String.IsNullOrWhiteSpace(focus);
            counter.Text=running?focus:"";
            var area=SystemParameters.WorkArea;
            double left=Finite(x) && x>=0 ? x : area.Left+24;
            double top=Finite(y) && y>=0 ? y : area.Top+26;
            double newZoom=Finite(scale)?Clamp(scale,.75,1.5):1;
            bool relayout=!configured || zoom!=newZoom || hasFocus!=running ||
                (!dragging && (left!=anchorX || top!=anchorY));
            if(!dragging){anchorX=left;anchorY=top;}
            zoom=newZoom;
            is24=hour24;
            hasFocus=running;
            configured=true;
            if(formatChanged) Tick(true);
            if(paletteChanged && expanded) DrawMonth();
            if(relayout) ArrangeClock();
        }

        static bool Finite(double x){return !Double.IsNaN(x) && !Double.IsInfinity(x);}
        static double Clamp(double x,double min,double max){return Math.Max(min,Math.Min(x,max));}
        void ArrangeClock()
        {
            var area=SystemParameters.WorkArea;
            double h=FaceHeight+(hasFocus?FocusHeight:0);
            double fullHeight=h+(expanded?CalendarHeight:0);
            double scale=Math.Min(zoom,Math.Min(area.Width/FaceWidth,area.Height/fullHeight));
            if(scale<=0)return;
            double x=Clamp(anchorX,area.Left,area.Right-FaceWidth*scale);
            double y=Clamp(anchorY,area.Top,area.Bottom-h*scale);
            bool above=expanded && (area.Bottom-y-h*scale<CalendarHeight*scale) &&
                y-area.Top>area.Bottom-y-h*scale;
            double top=Clamp(y-(above?CalendarHeight*scale:0),area.Top,area.Bottom-fullHeight*scale);
            Canvas.SetTop(face,above?CalendarHeight:0);
            Canvas.SetTop(calendar,above?0:h+10);
            face.Height=h;
            focusBar.Visibility=hasFocus?Visibility.Visible:Visibility.Collapsed;
            calendar.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
            arrow.RenderTransformOrigin=new Point(.5,.5);
            arrow.RenderTransform=new RotateTransform(expanded?180:0);
            surface.Height=fullHeight;
            surface.LayoutTransform=new ScaleTransform(scale,scale);
            Width=Math.Ceiling(FaceWidth*scale);
            Height=Math.Ceiling(fullHeight*scale);
            Left=Math.Floor(x);
            Top=Math.Floor(top);
        }

        void ApplyColor(Color c)
        {
            color=c;
            Color light=ClockArt.Mix(c,Colors.White,.56);
            tint.Color=ClockArt.Mix(c,Colors.White,.10);
            softAccent.Color=light;
            selected.Color=ClockArt.Mix(ClockArt.Ink,c,.34,250);
            minutes.Fill=hours.Fill=ClockArt.Glaze(c);
            colon.Foreground=tint;
            strip.Background=new LinearGradientBrush(
                ClockArt.Mix(ClockArt.Ink,c,.15,156),ClockArt.Mix(ClockArt.Ink,c,.06,191),90);
            strip.BorderBrush=calendar.BorderBrush=new LinearGradientBrush(
                ClockArt.Mix(Colors.White,c,.19,120),ClockArt.Mix(Colors.White,c,.55,41),47);
            calendar.Background=new LinearGradientBrush(
                ClockArt.Mix(ClockArt.Ink,c,.115,231),ClockArt.Mix(ClockArt.Ink,c,.025,244),72);
            focusBar.Background=ClockArt.Brush(ClockArt.Mix(ClockArt.Ink,c,.20,207));
        }

        void Tick(bool force)
        {
            DateTime now=DateTime.Now;
            if(!force && now.Date==lastTick.Date && now.Hour==lastTick.Hour && now.Minute==lastTick.Minute) return;
            lastTick=now;
            hours.Data=ClockArt.Digits(now.ToString(is24?"HH":"hh",CultureInfo.InvariantCulture));
            minutes.Data=ClockArt.Digits(now.ToString("mm",CultureInfo.InvariantCulture));
            meridiem.Text=is24?"":now.ToString("tt",CultureInfo.InvariantCulture);
            date.Text=now.ToString("dddd  ·  dd MMM",CultureInfo.CurrentCulture).ToUpper(CultureInfo.CurrentCulture);
            if(today!=now.Date)
            {
                bool following=chosen==today;
                today=now.Date;
                if(following){chosen=today;month=First(today);}
            }
            if(expanded) DrawMonth();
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
            var clock=new Canvas{Width=FaceWidth,Height=129,Background=Brushes.Transparent};
            dragSurface=new Border { Child=clock, Cursor=Cursors.Hand, ToolTip="Click for calendar  ·  Drag to move" };
            AutomationProperties.SetName(dragSurface,"Calendar and clock position");
            Place(face,dragSurface,0,0);
            var digits=new StackPanel{ Orientation=Orientation.Horizontal,Effect=ClockArt.Shadow(6),
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
            foreach(var path in new[]{hours,minutes})
            {
                path.Width=97;path.Height=65;path.Stretch=Stretch.Uniform;
                path.VerticalAlignment=VerticalAlignment.Center;
            }
            colon.TextTrimming=TextTrimming.None;
            colon.Margin=new Thickness(4,-8,4,0);
            digits.Children.Add(hours);
            digits.Children.Add(colon);
            digits.Children.Add(minutes);
            var line=new Grid{Width=FaceWidth,Height=124};
            line.Children.Add(digits);
            meridiem.Foreground=softAccent;
            meridiem.Effect=ClockArt.Shadow(4);
            line.Children.Add(meridiem);
            meridiem.HorizontalAlignment=HorizontalAlignment.Right;
            meridiem.Margin=new Thickness(0,44,23,0);
            Place(clock,line,0,-15);
            var dateLine=new StackPanel { Orientation=Orientation.Horizontal,
                HorizontalAlignment=HorizontalAlignment.Center, Effect=ClockArt.Shadow(4) };
            date.MaxWidth=FaceWidth-51;
            arrow.Stroke=softAccent;
            arrow.Margin=new Thickness(11,2,0,0);
            dateLine.Children.Add(date);
            dateLine.Children.Add(arrow);
            Place(clock,new Border{Width=FaceWidth,Height=32,Child=dateLine},0,92);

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
            dragSurface.MouseRightButtonUp+=delegate {command("studio");};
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
            original=new Point(Left,Top+Canvas.GetTop(face)*((ScaleTransform)surface.LayoutTransform).ScaleY);
            pressed=dragSurface.CaptureMouse();
            dragging=false;
            e.Handled=true;
        }
        void MoveClock(object sender,MouseEventArgs e)
        {
            if(!pressed || e.LeftButton!=MouseButtonState.Pressed)return;
            Vector delta=ScreenPointer(e)-pointer;
            if(!dragging && delta.Length<5)return;
            dragging=true;
            expanded=false;
            Rect bounds=SystemParameters.WorkArea;
            anchorX=Clamp(original.X+delta.X,bounds.Left,bounds.Right-FaceWidth*zoom);
            anchorY=Clamp(original.Y+delta.Y,bounds.Top,bounds.Bottom-(FaceHeight+(hasFocus?FocusHeight:0))*zoom);
            ArrangeClock();
        }
        void EndDrag(object sender,MouseButtonEventArgs e)
        {
            if(!pressed)return;
            bool save=dragging;
            dragSurface.ReleaseMouseCapture();
            if(save)
            {
                anchorX=Left; anchorY=Top;
                moved(anchorX,anchorY);
            }
            else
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
