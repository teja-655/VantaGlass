using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Collections.Generic;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        const string ink="#FAF9FB", mute="#B2AFBC",red="#FF627C",edge="#2D2C35", panel="#19191F";
        readonly string[] pages={"Wallpapers","Schedule","Glass clock","Dynamic island","Mouse pointers","Focus board","Settings","Dock & launcher","Widgets","Lock & standby","Action wheel","Display & audio","Playlists","Live stats","App rules","Taskbar & Start","Shell styles","Desktop setup"};
        readonly string[] symbols={"\uE91B","\uE787","\uE823","\uE7F4","\uE962","\uE9D5","\uE713","\uE7F4","\uECA5","\uE72E","\uE91C","\uE7F8","\uE8FD","\uE9D9","\uE9D2","\uE782","\uE790","\uE7F8"};
        readonly Dictionary<string,BitmapImage> cache=new Dictionary<string,BitmapImage>();
        int page;
        TextBlock countdown;
        T Get<T>(string name) where T:class {return win.FindName(name) as T;}
        StackPanel Body {get{return Get<StackPanel>("Page");}}
        StackPanel Tools {get{return Get<StackPanel>("Actions");}}
        static SolidColorBrush Paint(string hex){return ClockArt.Brush((Color)ColorConverter.ConvertFromString(hex));}
        static TextBlock Text(string text,double size=14,string color=ink,bool bold=false)
        {
            return new TextBlock{Text=text,Foreground=Paint(color),FontSize=size,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis};
        }
        static StackPanel Row(params UIElement[] children)
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            foreach(var child in children)row.Children.Add(child);
            return row;
        }
        static StackPanel Stack(params UIElement[] children)
        {
            var col=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            foreach(var child in children)col.Children.Add(child);
            return col;
        }
        static T Space<T>(T item,double left=0,double top=0,double right=0,double bottom=0) where T:FrameworkElement
        {item.Margin=new Thickness(left,top,right,bottom);return item;}
        static Border Box(UIElement child,string color=panel,int radius=13,int padding=17)
        {return new Border{Child=child,CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),Background=Paint(color),BorderBrush=Paint(edge),BorderThickness=new Thickness(1)};}
        static Grid Pair(UIElement left,FrameworkElement right)
        {
            var g=new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            right.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(right,1);
            g.Children.Add(left);g.Children.Add(right);return g;
        }
        void Setting(string title,string note,FrameworkElement control)
        {
            var hint=Text(note,13,mute);hint.TextWrapping=TextWrapping.Wrap;
            Body.Children.Add(Space(Box(Pair(Space(Stack(Text(title,15,ink,true),Space(hint,0,4)),0,0,15),control)),0,0,0,9));
        }
        void Section(string label)
        {Body.Children.Add(Space(Text(label.ToUpperInvariant(),11,mute,true),1,10,0,11));}
        Button Btn(string label,Action click,bool primary=false,bool selected=false)
        {
            var b=new Button{Content=label,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center};
            AutomationProperties.SetName(b,label);
            if(primary){b.Background=Paint("#E13956");b.BorderBrush=Paint("#F75067");}
            else if(selected){b.Background=Paint("#3C202B");b.Foreground=Paint("#FFADB9");b.BorderBrush=Paint("#A3374E");}
            b.Click+=delegate {try{click();}catch(Exception e){Say(e.Message);}};
            return b;
        }
        Button Nav(string label,string glyph,Action action,bool selected=false)
        {
            var b=Btn(label,action);
            var symbol=Text(glyph,16,selected?red:mute);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");
            b.Content=Row(Space(glyph=="\uE782"?Panes(selected?red:mute):symbol,0,0,12),Text(label,14,selected?"#FF96A6":"#D3D0D8",selected));
            b.Background=Paint(selected?"#381D27":"#00141419");b.BorderThickness=new Thickness(0);
            b.Padding=new Thickness(11,0,0,0);b.Height=26;b.HorizontalContentAlignment=HorizontalAlignment.Left;
            return Space(b,0,0,0,2);
        }
        StackPanel Choice(string[] values,string current,Action<string> update)
        {
            var row=Row();
            foreach(var value in values) {
                var btn=Btn(value,delegate{update(value);Change();},false,value==current);
                btn.Padding=new Thickness(12,7,12,7);
                row.Children.Add(Space(btn,5));
            }
            return row;
        }
        Button Switch(string name,bool value,Action<bool> update)
        {
            var b=Btn(value?"On":"Off",delegate {update(!value);Change();},false,value);
            var dot=new System.Windows.Shapes.Ellipse{Width=9,Height=9,Fill=Paint(value?red:"#85838D")};
            b.Content=Row(dot,Space(Text(value?"On":"Off",13,value?"#FFADB9":mute,true),7));
            b.Width=79;AutomationProperties.SetName(b,name+(value?" on":" off"));
            return b;
        }
        void Toggle(string title,string note,bool value,Action<bool> update)
        {Setting(title,note,Switch(title,value,update));}
        void Setup()
        {
            Get<StackPanel>("Brand").MouseLeftButtonDown+=delegate{win.DragMove();};
            Get<DockPanel>("TitleBar").MouseLeftButtonDown+=delegate{win.DragMove();};
            var quick=Get<StackPanel>("Quick");
            quick.Children.Add(Nav("Dashboard","\uE80F",ShowCommandDeck));
            quick.Children.Add(Nav("App library","\uE71D",()=>Command("apps")));
            quick.Children.Add(Nav("Action wheel","\uE91C",()=>Command("wheel")));
            quick.Children.Add(Nav("Standby","\uE708",()=>Command("standby")));
            foreach(Button item in quick.Children){item.Height=29;item.Padding=new Thickness(9,0,12,0);}
            foreach(var name in new[]{"Minimize","Maximize","Close"}){
                var b=Btn(name,delegate{if(name=="Minimize")win.WindowState=WindowState.Minimized;else if(name=="Maximize")win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else win.Close();});
                b.Content=name=="Close"?"\uE8BB":name=="Maximize"?"\uE922":"\uE921";b.FontFamily=new FontFamily("Segoe MDL2 Assets");
                b.FontSize=12;b.ToolTip=name;b.Padding=new Thickness(12,8,12,8);
                b.Background=Brushes.Transparent;b.BorderThickness=new Thickness(0);
                Get<StackPanel>("WindowButtons").Children.Add(b);
            }
            Say("Choose a scene to preview. Start desktop follows your schedule.");
        }
        void Say(string message)
        {
            var line=Get<TextBlock>("Message");line.Text=message;line.ToolTip=message;
        }
        void UpdateStatus()
        {
            Get<TextBlock>("Status").Text=o.Enabled?(o.Wallpaper?Active.Name:"Widgets on"):o.ClockOnly?"Clock running":deferredStart?"Player paused":"Desktop off";
            string status=o.Enabled?(o.Wallpaper?player.Status:"Player off"):o.ClockOnly?"Independent mode":deferredStart?"Another player is running":"Ready to start";
            var e=Get<TextBlock>("Engine");e.Text=status;e.ToolTip=status;
            Get<System.Windows.Shapes.Ellipse>("Dot").Fill=Paint(o.Enabled?"#56E4B8":"#9895A5");
        }
        void Header(string label,Action action,bool primary=false)
        {Tools.Children.Add(Space(Btn(label,action,primary),9));}
        void Navigate(int next,bool retain=false)
        {
            var scroll=Get<ScrollViewer>("Scroll");double offset=retain?scroll.VerticalOffset:0;
            StopPointerSample();EndPreview();play=null;countdown=null;
            adjustmentImage=null;
            if(!retain && page!=next) {
                string[] hints={"Click a scene to play it. For a private preview first, switch to Browse.",
                    "All times follow your Windows time zone. Night continues across midnight.",
                    "Try Edit full screen, then Clock only to keep your existing wallpaper.",
                    "Show island opens the live controls. The picture below is a preview.",
                    "The temporary set returns to your saved Windows scheme when you exit.",
                    "Start a session to show its countdown on your desktop clock.",
                    "Changes save locally. Exit and restore stops the app and releases temporary effects.",
                    "Customize your floating dock, app launcher and the Windows taskbar separately.",
                    "Add a widget to place it on your desktop. Keep your wallpaper by turning off playback in Settings.",
                    "Use Win + L for a secure Windows lock. Standby is a decorative display.",
                    "Choose actions or local targets for your wheel.",
                    "Preview your changes here before starting the wallpaper player.",
                    "Select a list of wallpapers and choose when to advance them.",
                    "Show live readings in a small desktop panel.",
                    "Choose how playback reacts to the foreground app.",
                    "Use Remember to restore Start opacity on launch. Windows preferences have separate preview and undo controls.",
                    "Optional frames add outlines. Windows finishes are in Taskbar & Start.",
                    "Start desktop follows your schedule. Play either scene to override it until the next switch."};
                Say(hints[next]);
            }
            page=next;Body.Children.Clear();Tools.Children.Clear();
            var nav=Get<StackPanel>("Nav");nav.Children.Clear();
            foreach(int n in new[]{17,0,2,3,15,7,8,1,12,11,14,4,9,10,13,5,16,6}){
                var item=Nav(pages[n],symbols[n],()=>Navigate(n),n==page);
                nav.Children.Add(item);
            }
            Get<TextBlock>("Heading").Text=pages[page];
            if(page==0){Header("Web",OpenWebScenes);Header("From URL",ImportLink);Header("+   Import",Import);}
            if(page==1)Header("Resume schedule",Resume);
            if(page==2){Header("Reset clock",ResetClock);Header("Edit full screen",EditClockLayout);}
            if(page==3)Header("Show island",()=>{if(!test){shell.ToggleIsland(true);Say(shell.Status);}});
            if(page==4)Header("Export pack",ExportPointers);
            if(page==6)Header("Exit and restore",Quit);
            if(page==7)Header("Open launcher",()=>Command("apps"));
            if(page==9)Header("Try standby",()=>Command("standby"));
            if(page==10)Header("Open wheel",()=>Command("wheel"));
            if(page==11)Header("Reset adjustments",ResetAdjustments);
            if(page!=15 && page!=16 && page!=17){
                Header(o.Enabled?"Stop desktop":"Start desktop",ToggleDesktop,!o.Enabled);
            }
            switch(page){
                case 0: Wallpapers();break;
                case 1: Schedule();break;
                case 2: ClockPage();break;
                case 3: IslandPage();break;
                case 4: Pointers();break;
                case 5: Focus();break;
                case 6: Settings();break;
                case 7: DockPage();break;
                case 8: WidgetPage();break;
                case 9: LockPage();break;
                case 10: WheelPage();break;
                case 11: DisplayPage();break;
                case 12: PlaylistPage();break;
                case 13: StatsPage();break;
                case 14: RulesPage();break;
                case 15: WindowsPage();break;
                case 16: EdgePage();break;
                case 17: DesktopSetup();break;
            }
            scroll.ScrollToVerticalOffset(offset);
            UpdateStatus();
        }
        Brush Poster(Scene s)
        {
            try{
                if(!File.Exists(s.Poster))return Paint("#221C28");
                BitmapImage img;
                if(!cache.TryGetValue(s.Poster,out img)) {
                    if(cache.Count>=15)cache.Clear();
                    img=new BitmapImage();
                    img.BeginInit();img.DecodePixelWidth=1000;img.CacheOption=BitmapCacheOption.OnLoad;
                    img.UriSource=new Uri(s.Poster,UriKind.Absolute);img.EndInit();img.Freeze();
                    cache[s.Poster]=img;
                }
                return new ImageBrush(img){Stretch=Stretch.UniformToFill};
            } catch(Exception) {return Paint("#221C28");}
        }
        Grid Banner(Scene s,double height)
        {
            var grid=new Grid {Height=height,Clip=new RectangleGeometry(new Rect(0,0,851,height),16,16),Background=Poster(s)};
            return grid;
        }
        static Border Shade()
        {
            var fade=new LinearGradientBrush();
            fade.StartPoint=new Point(0,0);fade.EndPoint=new Point(.8,0);
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(227,9,8,15),0));
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(158,9,8,15),.52));
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(0,9,8,15),1));
            return new Border{Background=fade};
        }
    }
}
