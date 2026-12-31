using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public string DeckColor="Crimson", DeckPosition="Right", DeckSize="Standard";
        public bool DeckPins=true;
        public string[] DeckActions={"apps","files","clock","stats","studio"};
        internal static readonly string[] DeckTools={"apps","files","clock","stats","studio","search","focus","widgets","island","windows","schedule","wallpapers"};
        internal static readonly string[] DeckLabels={"Apps","Files","Clock","Stats","Studio","Search","Tasks","Widgets","Island","Windows","Schedule","Scenes"};
        internal static readonly string[] DeckIcons={"\uECA5","\uE8B7","\uE823","\uE9D9","\uE713","\uE721","\uE9D5","\uE74C","\uE7F4","\uE782","\uE787","\uE91B"};

        internal void ValidateDeck()
        {
            if(!RemoteColors.Contains(DeckColor))DeckColor="Crimson";
            if(!RemoteSizes.Contains(DeckSize))DeckSize="Standard";
            if(!RemotePositions.Contains(DeckPosition))DeckPosition="Right";
            if(DeckActions==null || DeckActions.Length!=5 || DeckActions.Distinct().Count()!=5 ||
               !DeckActions.All(DeckTools.Contains))DeckActions=DeckTools.Take(5).ToArray();
        }

        internal void AssignDeck(int slot,string key)
        {
            ValidateDeck();
            if(slot<0||slot>=DeckActions.Length||!DeckTools.Contains(key))return;
            int existing=Array.IndexOf(DeckActions,key);
            if(existing>=0)DeckActions[existing]=DeckActions[slot];
            DeckActions[slot]=key;
        }
    }

    // A one-shot control surface. Opening it never starts a second wallpaper
    // decoder, reads a pin as a command, or replaces the Windows taskbar.
    internal sealed class CommandDeck : Border
    {
        internal readonly Dictionary<string,Button> Actions=new Dictionary<string,Button>();
        readonly Brush white=Brushes.White, muted=ColorOf("#C1BCC9"), faint=ColorOf("#11FFFFFF");
        readonly Brush accent,soft;
        readonly Color tint;
        readonly Action<string> dispatch;
        readonly StackPanel stack=new StackPanel();
        readonly bool editing;
        readonly Options prefs;
        TextBlock battery,clock,focusTime,focusLabel,sceneState,track,artist,notice;
        Border meter;
        StackPanel transport;
        const double Inside=420;
        static readonly FontFamily GlyphFont=new FontFamily("Segoe MDL2 Assets");

        static SolidColorBrush ColorOf(string value)
        {return ClockArt.Brush((Color)ColorConverter.ConvertFromString(value));}

        static TextBlock Label(string text,double size,Brush color,bool bold=false)
        {
            return new TextBlock{Text=text,FontSize=size,FontFamily=ClockArt.UI,Foreground=color,
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
        }
        static TextBlock Icon(string code,double size,Brush color)
        {var t=Label(code,size,color);t.FontFamily=GlyphFont;return t;}
        static FrameworkElement ToolGlyph(int index,double size,Brush color)
        {
            // Avoid system-font versions with missing Windows and folder glyphs.
            string tool=Options.DeckTools[index];
            if(tool!="windows"&&tool!="files")return Icon(Options.DeckIcons[index],size,color);
            if(tool=="windows")return new Path{Width=size,Height=size,Stretch=Stretch.Uniform,Fill=color,
                Data=Geometry.Parse("M0 0 H9 V9 H0 Z M11 0 H20 V9 H11 Z M0 11 H9 V20 H0 Z M11 11 H20 V20 H11 Z")};
            return new Path{Width=size,Height=size,Stretch=Stretch.Uniform,Stroke=color,StrokeThickness=1.4,
                StrokeLineJoin=PenLineJoin.Round,Data=Geometry.Parse("M1 17 V3 Q1 2 2 2 H8 L10 5 H18 Q19 5 19 6 V17 Q19 18 18 18 H2 Q1 18 1 17 Z M1 7 H19")};
        }
        static T At<T>(T item,double x,double y=0,double r=0,double b=0) where T:FrameworkElement
        {item.Margin=new Thickness(x,y,r,b);return item;}
        static StackPanel Row(params UIElement[] children)
        {
            var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            foreach(var c in children)p.Children.Add(c);
            return p;
        }
        static StackPanel Col(params UIElement[] children)
        {
            var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            foreach(var c in children)p.Children.Add(c);
            return p;
        }
        static Grid Pair(FrameworkElement first,FrameworkElement second)
        {
            var g=new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            Grid.SetColumn(second,1);
            second.VerticalAlignment=VerticalAlignment.Center;
            g.Children.Add(first);g.Children.Add(second);return g;
        }
        Button Key(string id,string name,object content,double w,double h,Brush fill=null,double radius=11)
        {
            var button=ShellStyle.ActionButton(name,content,()=>dispatch(id),fill??faint,radius);
            button.Width=w;button.Height=h;button.Tag=id;
            Actions.Add(id,button);return button;
        }
        Button Symbol(string id,string name,string glyph,double size=34,bool emphasis=false)
        {
            var text=Icon(glyph,16,white);
            var button=Key(id,name,text,size,size,emphasis?accent:faint,size/2);
            if(emphasis){
                text.ClearValue(TextBlock.ForegroundProperty);
                var style=new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(TextBlock.ForegroundProperty,ColorOf("#191017")));
                foreach(string property in new[]{"IsMouseOver","IsKeyboardFocused"}){
                    var trigger=new DataTrigger{Binding=new Binding(property){Source=button},Value=true};
                    trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty,white));style.Triggers.Add(trigger);
                }
                text.Style=style;
            }
            return button;
        }
        void Rename(string id,string name,string glyph)
        {
            Button b;
            if(!Actions.TryGetValue(id,out b) || AutomationProperties.GetName(b)==name)return;
            b.ToolTip=name;AutomationProperties.SetName(b,name);
            ((TextBlock)b.Content).Text=glyph;
        }
        Border Card(UIElement content)
        {
            return new Border{CornerRadius=new CornerRadius(17),Background=ColorOf("#B8202029"),
                BorderBrush=ColorOf("#1FFFFFFF"),BorderThickness=new Thickness(1),Padding=new Thickness(15,13,15,13),
                Child=content};
        }
        internal CommandDeck(Options o,Scene scene,Brush art,IList<LaunchEntry> pins,Action<string> run,bool edit,int slot)
        {
            prefs=o;dispatch=run;editing=edit;o.ValidateDeck();
            tint=ClockArt.Accent(o.DeckColor=="Ice"?"#69D6FF":o.DeckColor=="Amber"?"#FFB04E":
                o.DeckColor=="Scene"?o.Tint(scene):"#FF3458");
            accent=ClockArt.Brush(ClockArt.Mix(tint,Colors.White,.32));
            soft=ClockArt.Brush(ClockArt.Mix(tint,ClockArt.Ink,.58,206));
            Width=458;Padding=new Thickness(18);CornerRadius=new CornerRadius(27);BorderThickness=new Thickness(1);
            Background=new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink,tint,.105,250),Color.FromArgb(244,13,13,19),72);
            BorderBrush=new LinearGradientBrush(ClockArt.Mix(tint,Colors.White,.35,156),Color.FromArgb(53,255,255,255),35);
            Child=stack;KeyboardNavigation.SetTabNavigation(this,KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(this,KeyboardNavigationMode.Cycle);
            Header();
            if(edit)Editor(slot);
            else{
                Wallpaper(scene,art);
                Cards();
                Shortcuts(pins);
            }
            notice=Label("",12,accent,true);notice.Visibility=Visibility.Collapsed;
            stack.Children.Add(At(notice,2,9));
        }
        void Header()
        {
            var title=Label(editing?"Edit dashboard":"Dashboard",20,white,true);
            clock=Label("",13,muted,true);battery=Label("",12,muted,true);
            meter=new Border{Height=5,CornerRadius=new CornerRadius(2),Background=accent,
                HorizontalAlignment=HorizontalAlignment.Left};
            var charge=new Border{Width=35,Height=11,Child=meter,BorderBrush=muted,BorderThickness=new Thickness(1),
                Padding=new Thickness(2),CornerRadius=new CornerRadius(3),VerticalAlignment=VerticalAlignment.Center};
            var right=Row(clock,At(charge,12),At(battery,6),At(Symbol("edit",editing?"Save dashboard layout":"Edit dashboard",
                editing?"\uE73E":"\uE70F",31,editing),13),At(Symbol("close","Close dashboard","\uE8BB",31),6));
            stack.Children.Add(At(Pair(title,right),2,0,1,15));
        }

        void Wallpaper(Scene s,Brush art)
        {
            bool playing=prefs.Enabled&&prefs.Wallpaper;
            var hero=new Grid{Width=Inside,Height=156,Background=art,Clip=new RectangleGeometry(new Rect(0,0,Inside,156),17,17)};
            var blend=new LinearGradientBrush{StartPoint=new Point(0,.3),EndPoint=new Point(1,.55)};
            blend.GradientStops.Add(new GradientStop(Color.FromArgb(244,10,8,17),0));
            blend.GradientStops.Add(new GradientStop(Color.FromArgb(178,13,9,17),.48));
            blend.GradientStops.Add(new GradientStop(Color.FromArgb(9,13,9,17),1));
            hero.Children.Add(new Border{Background=blend});
            var title=Label(s.Name,23,white,true);title.MaxWidth=308;title.ToolTip=s.Name;
            title.HorizontalAlignment=HorizontalAlignment.Left;
            sceneState=Label("",12,ColorOf("#E3DFE8"));
            sceneState.Width=278;sceneState.HorizontalAlignment=HorizontalAlignment.Left;
            var controls=Row();
            if(playing){
                controls.Children.Add(Symbol("previous","Previous scene","\uE892"));
                controls.Children.Add(At(s.Moving&&!prefs.AlwaysStill?
                    Symbol("pause","Pause wallpaper","\uE769",38,true):
                    Symbol("gallery","Choose wallpaper","\uE91B",38,true),7));
                controls.Children.Add(At(Symbol("next","Next scene","\uE893"),7));
                if(s.Video&&!prefs.AlwaysStill)controls.Children.Add(At(Symbol("mute","Mute wallpaper","\uE767"),7));
            }else{
                controls.Children.Add(Key("activate","Start wallpaper",Row(Icon("\uE768",14,white),
                    At(Label("Start wallpaper",13,white,true),8)),153,35,soft));
            }
            var lines=Col(Label(playing?"WALLPAPER":"WALLPAPER OFF",10,accent,true),At(title,0,5),
                At(sceneState,0,2),At(controls,0,13));lines.HorizontalAlignment=HorizontalAlignment.Left;
            hero.Children.Add(At(lines,18));
            var choose=Key("browse","Browse wallpapers",Row(Icon("\uE91B",14,white),At(Label("Gallery",12,white,true),7)),90,32,ColorOf("#C5111019"),16);
            choose.HorizontalAlignment=HorizontalAlignment.Right;choose.VerticalAlignment=VerticalAlignment.Bottom;
            hero.Children.Add(At(choose,0,0,13,15));
            stack.Children.Add(hero);
        }

        void Cards()
        {
            focusLabel=Label("FOCUS",11,accent,true);focusTime=Label("",27,white,true);
            Typography.SetNumeralAlignment(focusTime,FontNumeralAlignment.Tabular);
            var start=Symbol("timer","Start focus","\uE768",31,true);
            var reset=Symbol("reset","Reset focus","\uE72C",31);
            var board=Key("tasks","Open focus board",Row(Icon("\uE9D5",13,muted),
                At(Label("Focus board",12,muted,true),8)),113,27,Brushes.Transparent);
            board.HorizontalAlignment=HorizontalAlignment.Left;
            var left=Card(Col(At(focusLabel,0,2),At(Pair(focusTime,Row(start,At(reset,5))),0,10),At(board,0,7)));
            left.Width=204;
            track=Label("",14,white,true);artist=Label("",12,muted);
            transport=Row(Symbol("track-previous","Previous track","\uE892",31),
                At(Symbol("track-toggle","Play Windows media","\uE768",31),8),
                At(Symbol("track-next","Next track","\uE893",31),8));
            var controls=new Grid();
            controls.Children.Add(transport);
            var library=Key("player-apps","Choose an app from the library",Row(Icon("\uECA5",14,white),At(Label("Open apps",12,white,true),7)),115,31);
            library.HorizontalAlignment=HorizontalAlignment.Left;
            controls.Children.Add(library);
            var right=Card(Col(Label("WINDOWS MEDIA",11,accent,true),At(track,0,6),At(artist,0,1),At(controls,0,11)));
            right.Width=204;
            stack.Children.Add(At(Row(left,At(right,12)),0,12));
            Media("No active player","Start a supported app",false,false,false,false);
        }
        internal void Media(string title,string detail,bool playing,bool toggle,bool previous,bool next)
        {
            if(editing)return;
            track.Text=title;artist.Text=detail;track.ToolTip=title;artist.ToolTip=detail;
            Rename("track-toggle",playing?"Pause Windows media":"Play Windows media",playing?"\uE769":"\uE768");
            Enable("track-toggle",toggle);Enable("track-previous",previous);Enable("track-next",next);
            bool any=toggle||previous||next;
            transport.Visibility=any?Visibility.Visible:Visibility.Collapsed;
            Actions["player-apps"].Visibility=any?Visibility.Collapsed:Visibility.Visible;
        }
        void Enable(string action,bool value)
        {
            var button=Actions[action];button.IsEnabled=value;button.Opacity=value?1:.42;
        }
        void Shortcuts(IList<LaunchEntry> pins)
        {
            var row=Row();
            foreach(string tool in prefs.DeckActions){
                int i=Array.IndexOf(Options.DeckTools,tool);
                var glyph=ToolGlyph(i,19,accent);glyph.HorizontalAlignment=HorizontalAlignment.Center;
                glyph.VerticalAlignment=VerticalAlignment.Center;
                var label=Label(Options.DeckLabels[i],12,white,true);label.HorizontalAlignment=HorizontalAlignment.Center;
                row.Children.Add(At(Key("tool-"+tool,"Open "+Options.DeckLabels[i],Col(glyph,At(label,0,7)),76,65,
                    ColorOf("#BA23222B"),14),row.Children.Count==0?0:10));
            }
            stack.Children.Add(At(row,0,12));
            if(!prefs.DeckPins || pins==null || pins.Count==0)return;
            var apps=Row();
            for(int i=0;i<Math.Min(pins.Count,6);i++){
                var item=pins[i];
                var glyph=new Grid{Width=26,Height=26};
                var initial=Label(item.Initial,14,accent,true);initial.HorizontalAlignment=HorizontalAlignment.Center;
                var image=new Image{Width=25,Height=25};
                image.SetBinding(Image.SourceProperty,new Binding("Icon"){Source=item});
                var style=new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(VisibilityProperty,Visibility.Collapsed));
                var missing=new DataTrigger{Binding=new Binding("Icon"){Source=item},Value=null};
                missing.Setters.Add(new Setter(VisibilityProperty,Visibility.Visible));style.Triggers.Add(missing);
                initial.Style=style;
                glyph.Children.Add(initial);glyph.Children.Add(image);
                apps.Children.Add(At(Key("pin-"+i,"Launch "+item.Name,glyph,39,36),i==0?0:6));
            }
            stack.Children.Add(At(Pair(Label("PINNED APPS",11,muted,true),apps),3,13,1));
        }
        void Choices(string label,string group,string[] choices,string value)
        {
            var row=Row();
            foreach(string item in choices){
                bool chosen=item==value;
                row.Children.Add(At(Key(group+item,label+" "+item,Label(item,12,chosen?white:muted,true),
                    73,32,chosen?soft:faint),5));
            }
            stack.Children.Add(At(Pair(Label(label,13,white,true),row),1,10));
        }
        void Editor(int slot)
        {
            stack.Children.Add(At(Label("SHORTCUTS",11,accent,true),2,2));
            stack.Children.Add(At(Label("Pick a slot, then an action. Duplicates swap places.",13,muted),2,5));
            var slots=Row();
            for(int i=0;i<5;i++){
                int action=Array.IndexOf(Options.DeckTools,prefs.DeckActions[i]);
                string label=Options.DeckLabels[action];
                slots.Children.Add(At(Key("slot-"+i,"Edit shortcut "+(i+1)+" "+label,Label(label,12,white,true),
                    76,37,i==slot?soft:faint),i==0?0:10));
            }
            stack.Children.Add(At(slots,0,13));
            var list=new WrapPanel{Width=420,HorizontalAlignment=HorizontalAlignment.Left};
            for(int i=0;i<Options.DeckTools.Length;i++){
                string tool=Options.DeckTools[i],label=Options.DeckLabels[i];
                var action=Row(ToolGlyph(i,14,accent),At(Label(label,12,white),8));
                list.Children.Add(At(Key("set-"+tool,"Assign "+label,action,99,36,tool==prefs.DeckActions[slot]?soft:faint),0,0,i%4==3?0:8,8));
            }
            stack.Children.Add(At(list,0,13));
            Choices("Color","tone-",Options.RemoteColors,prefs.DeckColor);
            Choices("Size","scale-",Options.RemoteSizes,prefs.DeckSize);
            Choices("Position","place-",Options.RemotePositions,prefs.DeckPosition);
            stack.Children.Add(At(Pair(Label("Pinned apps from your library",13,white,true),
                Key("pins",prefs.DeckPins?"Hide pinned apps":"Show pinned apps",
                Label(prefs.DeckPins?"Shown":"Hidden",12,white,true),76,32,prefs.DeckPins?soft:faint)),1,10));
            stack.Children.Add(At(Pair(Key("defaults","Restore dashboard defaults",Label("Reset layout",13,muted,true),120,36),
                Key("done","Done",Label("Done",13,white,true),87,36,soft)),0,18));
        }
        internal void Notify(string text)
        {
            notice.Text=text;notice.ToolTip=text;
            notice.Visibility=String.IsNullOrEmpty(text)?Visibility.Collapsed:Visibility.Visible;
        }
        internal void Update(DateTime time,string power,double charge,string status,bool paused,string focus,bool active,bool held)
        {
            clock.Text=time.ToString(prefs.TwentyFour?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
            battery.Text=power;meter.Width=Math.Round(Math.Max(0,Math.Min(1,charge))*29);
            if(editing)return;
            sceneState.Text=prefs.Enabled&&prefs.Wallpaper?status:"Start this scene or browse your library";
            sceneState.ToolTip=sceneState.Text;
            Rename("pause",paused?"Resume wallpaper":"Pause wallpaper",paused?"\uE768":"\uE769");
            Rename("mute",prefs.Muted?"Unmute wallpaper":"Mute wallpaper",prefs.Muted?"\uE74F":"\uE767");
            focusTime.Text=focus;focusLabel.Text=active?"IN FOCUS":held?"FOCUS PAUSED":"FOCUS TIMER";
            Rename("timer",active?"Pause focus":held?"Resume focus":"Start focus",active?"\uE769":"\uE768");
            Enable("reset",active||held);
        }
        internal static Rect Place(Rect area,Size desired,Options o)
        {
            if(area.IsEmpty||area.Width<=0||area.Height<=0||desired.Width<=0||desired.Height<=0)return Rect.Empty;
            double m=Math.Min(16,Math.Min(area.Width,area.Height)/10);
            double reserved=o.Enabled&&o.ShowDock&&o.DockEdge=="Bottom"?
                DockAppearance.Size(o)+30+(o.DockFloat?o.DockGap:0):0;
            reserved=Math.Min(reserved,area.Height/2);
            double scale=o.DeckSize=="Large"?1.18:o.DeckSize=="Small"?.85:1;
            scale=Math.Min(scale,Math.Min((area.Width-2*m)/desired.Width,(area.Height-2*m-reserved)/desired.Height));
            double w=desired.Width*scale,h=desired.Height*scale;
            double left=o.DeckPosition=="Left"?area.Left+m:
                o.DeckPosition=="Center"?area.Left+(area.Width-w)*.5:area.Right-m-w;
            return new Rect(left,area.Bottom-m-reserved-h,w,h);
        }
    }
}
