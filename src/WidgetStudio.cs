using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using Microsoft.Win32;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        string widgetGroup="Time";
        WidgetSetting removedWidget;
        WidgetSetting[] addedPack;
        void WidgetPacks()
        {
            Section("Starter packs   /   Add only the widgets you don’t already own");
            foreach(var pack in WidgetLibrary.Packs){
                var missing=pack.Missing(o);
                bool fits=o.Widgets.Count+missing.Length<=WidgetLibrary.Limit;
                var names=String.Join("   ·   ",pack.Kinds.Select(id=>WidgetLibrary.Find(id).Name));
                var add=Btn(!fits?"No room":missing.Length==0?"Already added":"Add "+missing.Length,delegate{
                    var current=pack.Missing(o);
                    if(current.Length==0 || current.Length+o.Widgets.Count>WidgetLibrary.Limit)return;
                    addedPack=current.Select(id=>WidgetLibrary.Find(id).Create()).ToArray();
                    o.Widgets.AddRange(addedPack);
                    widgetGroup="Mine";
                    Save();ConfigureWidgets();Navigate(8);
                    Say(pack.Name+" added. Existing widgets kept their settings.");
                },fits && missing.Length>0);
                add.IsEnabled=fits && missing.Length>0;
                AutomationProperties.SetName(add,"Add "+pack.Name+" pack");
                Setting(pack.Name,names,add);
            }
            var help=Text("Existing widgets count even when hidden. Use My widgets to edit a visibility rule or show a hidden card. You can undo the latest pack before editing its cards.",13,mute);
            help.TextWrapping=TextWrapping.Wrap;
            Body.Children.Add(Space(help,2,9));
        }
        Style WidgetButtons {get{return win.TryFindResource(typeof(Button)) as Style;}}
        WidgetView PreviewWidget(WidgetSetting widget)
        {
            return new WidgetView(widget,o,o.Tint(Active),WidgetButtons,delegate{},delegate{},delegate{},true);
        }
        void WidgetPage()
        {
            var tabs=Row();
            foreach(string group in new[]{"Mine","Packs"}.Concat(WidgetLibrary.Groups)){
                string tab=group;
                var b=Btn(group=="Mine"?"My widgets  "+o.Widgets.Count:group,delegate{
                    widgetGroup=tab;Navigate(8);
                },false,group==widgetGroup);
                b.Padding=new Thickness(10,8,10,8);tabs.Children.Add(Space(b,0,0,6));
            }
            Body.Children.Add(tabs);
            if(widgetGroup=="Packs"){WidgetPacks();return;}
            if(widgetGroup=="Mine"){
                Section(o.Enabled?"Drag an unlocked title to move a widget":"Start desktop to display saved widgets");
                if(addedPack!=null){
                    Setting("Added "+addedPack.Length+" from a pack",String.Join("   ·   ",addedPack.Select(w=>w.Title)),Btn("Undo pack",delegate{
                        foreach(var created in addedPack)o.Widgets.Remove(created);
                        addedPack=null;SaveWidgets();
                    }));
                }
                if(removedWidget!=null) {
                    var last=removedWidget;
                    Setting("Removed "+last.Title,"Restore its position and settings.",Btn("Undo",delegate{
                        if(o.Widgets.Count>=WidgetLibrary.Limit)throw new InvalidOperationException("Remove another widget first.");
                        o.Widgets.Add(last);removedWidget=null;SaveWidgets();
                    }));
                }
                if(o.Widgets.Count==0)Setting("Choose a widget","Start with a clock, a note or a system reading.",Btn("Browse",delegate{widgetGroup="Time";Navigate(8);},true));
                foreach(var widget in o.Widgets){
                    var w=widget;
                    string state=WidgetLibrary.Find(w.Kind).Name+"   /   "+(w.Hidden?"Hidden":w.Locked?"Locked":"Movable")+"   /   "+w.Scale.ToString("0.##")+"×";
                    if(w.Scheduled)state+="   /   "+Format(w.FromMinute)+"–"+Format(w.UntilMinute);
                    if(w.Power!="Always")state+="   /   "+w.Power;
                    var actions=Row(
                        Btn(w.Hidden?"Show":"Hide",delegate{w.Hidden=!w.Hidden;SaveWidgets();}),
                        Space(Btn("Edit",()=>EditWidget(w,w.Copy())),6),
                        Space(Btn("Duplicate",delegate{
                            var next=w.Copy();next.X=next.Y=-1;next.Hidden=false;next.WeatherOptIn=false;
                            EditWidget(null,next);
                        }),6),
                        Space(Btn("Remove",delegate{
                            if(addedPack!=null && addedPack.Contains(w))addedPack=null;
                            o.Widgets.Remove(w);removedWidget=w;SaveWidgets();
                        }),6));
                    Setting(w.Title,state,actions);
                }
                return;
            }
            Section(WidgetLibrary.Items.Length+" widgets   /   Add multiple copies and style each one");
            var gallery=new WrapPanel();
            foreach(var spec in WidgetLibrary.Items.Where(k=>k.Group==widgetGroup)){
                var kind=spec;
                var item=kind.Create();
                var sample=new Viewbox{Child=PreviewWidget(item),Width=151,Height=107,Stretch=Stretch.Uniform};
                var scene=new Border{Background=Paint("#101016"),CornerRadius=new CornerRadius(12),
                    Width=166,Height=129,Child=sample};
                var note=Text(spec.Note,12,mute);note.TextWrapping=TextWrapping.Wrap;
                var add=Btn("+   Add",()=>EditWidget(null,kind.Create()));
                add.HorizontalAlignment=HorizontalAlignment.Left;
                var info=Stack(Text(spec.Name,16,ink,true),Space(note,0,5,0,13),add);
                info.Width=203;
                var card=Box(Row(scene,Space(info,14)),panel,16,13);
                gallery.Children.Add(Space(card,0,0,10,10));
            }
            Body.Children.Add(gallery);
        }
        void SaveWidgets()
        {
            Save();ConfigureWidgets();Navigate(8,true);
        }
        void EditWidget(WidgetSetting original,WidgetSetting draft)
        {
            if(test)return;
            if(original==null && o.Widgets.Count>=WidgetLibrary.Limit){Say("Remove a widget to make room for another.");return;}
            var kind=WidgetLibrary.Find(draft.Kind);
            var dialog=new Window{Owner=win,WindowStyle=WindowStyle.None,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Title="Customize "+kind.Name,Background=Paint("#101015"),
                FontFamily=win.FontFamily,Width=Math.Min(815,SystemParameters.WorkArea.Width),
                Height=Math.Min(625,SystemParameters.WorkArea.Height)};
            dialog.Resources[typeof(Button)]=WidgetButtons;
            var fields=Stack();
            var preview=new Viewbox{Height=333,Width=270,StretchDirection=StretchDirection.DownOnly};
            var hint=Text("",12,"#FFABB6");hint.TextWrapping=TextWrapping.Wrap;hint.Width=264;hint.Height=57;
            var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};
            Action refresh=delegate{delay.Stop();delay.Start();};
            delay.Tick+=delegate{
                delay.Stop();
                try{
                    var sample=draft.Copy();sample.Validate();
                    var card=PreviewWidget(sample);
                    card.LayoutTransform=new ScaleTransform(sample.Scale,sample.Scale);
                    preview.Child=card;
                }catch(Exception ex){hint.Text=ex.Message;}
            };
            Action<string,FrameworkElement> field=(label,input)=>{
                fields.Children.Add(Space(Text(label,12,mute,true),0,10,0,5));
                input.HorizontalAlignment=HorizontalAlignment.Left;
                fields.Children.Add(input);
            };
            var title=Input("Widget title",draft.Title,417,48);
            title.TextChanged+=delegate{draft.Title=title.Text.Trim();refresh();};
            field("Title",title);

            string id=draft.Kind;
            Action<string,string,Action<string>> zonePicker=(label,current,set)=>{
                var zones=new ListBox{Width=417,Height=114,DisplayMemberPath="DisplayName",Background=Paint("#191920"),
                    Foreground=Brushes.White,BorderBrush=Paint(edge),FontSize=12};
                var list=TimeZoneInfo.GetSystemTimeZones();
                zones.ItemsSource=list;
                zones.SelectedItem=list.FirstOrDefault(z=>z.Id==current);
                zones.Loaded+=delegate{if(zones.SelectedItem!=null)zones.ScrollIntoView(zones.SelectedItem);};
                zones.SelectionChanged+=delegate{
                    var selected=zones.SelectedItem as TimeZoneInfo;
                    if(selected!=null){set(selected.Id);refresh();}
                };
                AutomationProperties.SetName(zones,label);
                field(label,zones);
            };
            if(id=="zone"){
                zonePicker("Windows time zone",draft.Zone,zone=>{
                    if(title.Text=="World clock" || title.Text==WidgetLibrary.Zone(draft.Zone).StandardName)
                        title.Text=WidgetLibrary.Zone(zone).StandardName;
                    draft.Zone=zone;
                });
            }else if(id=="meeting"){
                zonePicker("First time zone",draft.Zone,zone=>draft.Zone=zone);
                zonePicker("Second time zone",draft.SecondZone,zone=>draft.SecondZone=zone);
            }
            string dataLabel=null;
            switch(id){
                case "note":dataLabel="Note";break;
                case "list":dataLabel="Up to 8 items, one per line";break;
                case "pick":dataLabel="Choices, one per line";break;
                case "cards":dataLabel="One pair per line, written as question | answer";break;
                case "photo":dataLabel="Photo on a fixed local drive";break;
                case "folder":dataLabel="Folder on a fixed local drive";break;
                case "words":dataLabel="Text to count";break;
                case "swatch":dataLabel="Hex colour, for example #FF4963";break;
                case "weather":dataLabel="City name";break;
                case "since":case "until":dataLabel="Date   /   YYYY-MM-DD";break;
            }
            if(dataLabel!=null){
                bool path=id=="photo" || id=="folder";
                var data=Input(dataLabel,draft.Body,path?315:417,id=="weather"?80:1500);
                if(new[]{"note","cards","words","list","pick"}.Contains(id)){
                    data.Height=103;data.AcceptsReturn=true;data.TextWrapping=TextWrapping.Wrap;
                    data.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;data.VerticalContentAlignment=VerticalAlignment.Top;
                }
                data.TextChanged+=delegate{draft.Body=data.Text.Trim();refresh();};
                if(path){
                    var browse=Btn("Browse",delegate{
                        if(id=="photo"){
                            var file=new OpenFileDialog{Title="Choose a photo",Filter="Local images|*.png;*.jpg;*.jpeg;*.bmp"};
                            if(file.ShowDialog(dialog)==true)data.Text=file.FileName;
                        }else{
                            using(var folder=new System.Windows.Forms.FolderBrowserDialog{ShowNewFolderButton=false,Description="Select a local folder"})
                                if(folder.ShowDialog()==System.Windows.Forms.DialogResult.OK)data.Text=folder.SelectedPath;
                        }
                    });
                    field(dataLabel,Row(data,Space(browse,8)));
                }else field(dataLabel,data);
            }
            if(id=="weather"){
                var privacy=Text("When visible, this widget sends the city to geocoding-api.open-meteo.com and its coordinates to api.open-meteo.com every 30 minutes. No device location access. Noncommercial use only.",12,mute);
                privacy.TextWrapping=TextWrapping.Wrap;privacy.Width=414;
                fields.Children.Add(Space(privacy,0,9));
                var consent=new CheckBox{Content="Allow city lookups with Open-Meteo",IsChecked=draft.WeatherOptIn,Foreground=Brushes.White};
                consent.Click+=delegate{draft.WeatherOptIn=consent.IsChecked==true;refresh();};
                fields.Children.Add(Space(consent,0,10));
                fields.Children.Add(Space(Row(Btn("Provider terms",()=>Process.Start("https://open-meteo.com/en/terms")),
                    Space(Btn("Privacy",()=>Process.Start("https://open-meteo.com/en/terms#privacy")),8)),0,8));
            }

            TextBox goal=null;
            if(new[]{"daily","water","save","timer","sessions","dice"}.Contains(id)){
                goal=Input("Goal",draft.Goal.ToString(),140,6);
                goal.TextChanged+=delegate{int num;if(Int32.TryParse(goal.Text,out num)){draft.Goal=num;refresh();}};
                field(id=="timer"?"Duration in minutes":id=="dice"?"Sides":"Target",goal);
            }
            var tones=Row();
            Action repaint=delegate{
                tones.Children.Clear();
                foreach(var tone in WidgetLibrary.Tones){
                    string next=tone;
                    var b=Btn(next,delegate{draft.Tone=next;refresh();},false,next==draft.Tone);
                    b.Padding=new Thickness(10,6,10,6);tones.Children.Add(Space(b,0,0,4));
                }
            };
            repaint();
            tones.AddHandler(Button.ClickEvent,new RoutedEventHandler(delegate{repaint();}));
            field("Accent",tones);
            Action<string,double,double,double,Action<double>> slider=(label,min,max,initial,set)=>{
                var s=new Slider{Minimum=min,Maximum=max,TickFrequency=5,IsSnapToTickEnabled=true,Value=initial*100,Width=331};
                var number=Text(Math.Round(s.Value)+"%",13,ink,true);
                s.ValueChanged+=delegate{set(s.Value/100);number.Text=Math.Round(s.Value)+"%";refresh();};
                AutomationProperties.SetName(s,label);field(label,Row(s,Space(number,18)));
            };
            slider("Scale",70,150,draft.Scale,n=>draft.Scale=n);
            slider("Background opacity",10,100,draft.Opacity,n=>draft.Opacity=n);
            var visible=new CheckBox{Content="Show on desktop",IsChecked=!draft.Hidden,Foreground=Brushes.White};
            var locked=new CheckBox{Content="Lock position",IsChecked=draft.Locked,Foreground=Brushes.White};
            field("Visibility",Row(visible,Space(locked,27)));
            var power=Row();
            Action showPower=delegate{
                power.Children.Clear();
                foreach(string mode in WidgetLibrary.PowerModes){
                    var button=Btn(mode,()=>draft.Power=mode,false,draft.Power==mode);
                    power.Children.Add(Space(button,0,0,6));
                }
            };
            showPower();
            power.AddHandler(Button.ClickEvent,new RoutedEventHandler(delegate{showPower();}));
            field("Power source",power);
            var hours=new CheckBox{Content="Limit hours",IsChecked=draft.Scheduled,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
            var from=Input("Widget start time",Format(draft.FromMinute),83,5);
            var until=Input("Widget end time",Format(draft.UntilMinute),83,5);
            from.IsEnabled=until.IsEnabled=draft.Scheduled;
            hours.Click+=delegate{from.IsEnabled=until.IsEnabled=hours.IsChecked==true;};
            field("Local time   /   24-hour format, overnight ranges allowed",
                Row(hours,Space(from,16),Space(Text("to",13,mute),8),Space(until,8)));
            var x=Input("X position",Math.Round(draft.X).ToString(),95,6);
            var y=Input("Y position",Math.Round(draft.Y).ToString(),95,6);
            field("Position   /   X and Y in Windows units",Row(x,Space(y,8),Space(Btn("Automatic",delegate{x.Text=y.Text="-1";}),10)));

            var confirm=Btn(original==null?"Add widget":"Save widget",delegate{
                try{
                    int gx,gy,amount;
                    if(!Int32.TryParse(x.Text,out gx)||!Int32.TryParse(y.Text,out gy)||gx< -1||gy< -1||gx>99999||gy>99999)
                        throw new InvalidDataException("Use whole numbers for X and Y or select Automatic.");
                    draft.X=gx;draft.Y=gy;draft.Hidden=visible.IsChecked!=true;draft.Locked=locked.IsChecked==true;
                    draft.Scheduled=hours.IsChecked==true;
                    if(draft.Scheduled){
                        draft.FromMinute=Parse(from.Text);draft.UntilMinute=Parse(until.Text);
                        if(draft.FromMinute==draft.UntilMinute)
                            throw new InvalidDataException("Choose different hours or clear Limit hours.");
                    }
                    if(goal!=null){
                        if(!Int32.TryParse(goal.Text,out amount)||amount<(id=="dice"?2:1)||amount>999999)
                            throw new InvalidDataException("Choose a positive whole number. Dice need at least two sides.");
                        draft.Goal=amount;
                    }
                    if(id=="timer" && original!=null && original.Goal!=draft.Goal)draft.Reset();
                    if(id=="list" && original!=null && draft.Body!=original.Body)draft.Reset();
                    CheckWidgetInput(draft);
                    draft.Validate();
                    dialog.DialogResult=true;
                }catch(Exception ex){hint.Text=ex.Message;}
            },true);
            var cancel=Btn("Cancel",delegate{dialog.DialogResult=false;});
            var controls=Row(cancel,Space(confirm,9));controls.HorizontalAlignment=HorizontalAlignment.Right;
            var right=Stack(Text("PREVIEW",11,mute,true),Space(preview,0,9),Space(hint,0,8),controls);
            right.Width=278;
            var scroll=new ScrollViewer{Width=450,Height=493,Content=fields,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            var heading=Text(kind.Name,24,ink,true);heading.MouseLeftButtonDown+=delegate{dialog.DragMove();};
            var layout=Stack(heading,Space(Row(scroll,Space(Box(right,panel,16,13),16)),0,16));
            var shell=new Border{Width=815,Height=625,Child=layout,Padding=new Thickness(21),BorderThickness=new Thickness(1),BorderBrush=Paint(edge)};
            dialog.Content=new Viewbox{Child=shell,StretchDirection=StretchDirection.DownOnly};
            dialog.PreviewKeyDown+=delegate(object sender,KeyEventArgs args){if(args.Key==Key.Escape)dialog.DialogResult=false;};
            dialog.Closed+=delegate{delay.Stop();};
            refresh();
            if(dialog.ShowDialog()!=true)return;
            if(original==null)o.Widgets.Add(draft);
            else {
                int index=o.Widgets.IndexOf(original);
                if(index<0)return;
                if(addedPack!=null && addedPack.Contains(original))addedPack=null;
                o.Widgets[index]=draft;
            }
            widgetGroup="Mine";SaveWidgets();
            Say(o.Enabled?"Saved. Drag the widget by its title or edit it here.":"Saved. Start desktop to see your widgets.");
        }

        static void CheckWidgetInput(WidgetSetting draft)
        {
            var id=draft.Kind;
            if(id=="weather" && draft.WeatherOptIn && String.IsNullOrWhiteSpace(draft.Body))
                throw new InvalidDataException("Enter a city or turn off online lookup.");
            if(id=="folder" && (!WidgetLibrary.Local(draft.Body,false)||!Directory.Exists(draft.Body)))
                throw new InvalidDataException("Choose a folder on a fixed local drive.");
            if(id=="photo" && (!WidgetLibrary.Local(draft.Body,true)||!File.Exists(draft.Body)))
                throw new InvalidDataException("Choose an available PNG, JPEG or BMP on a fixed local drive.");
            if(id=="until" || id=="since") {
                var date=WidgetView.Date(draft.Body);
                if(id=="until" && date<DateTime.Today)throw new InvalidDataException("Choose today or a future date.");
                if(id=="since" && date>DateTime.Today)throw new InvalidDataException("Choose today or an earlier date.");
            }
            if(id=="swatch" && !System.Text.RegularExpressions.Regex.IsMatch(draft.Body,"^#[0-9A-Fa-f]{6}$"))
                throw new InvalidDataException("Use a six-digit hex colour like #FF4963.");
            var lines=WidgetView.Lines(draft.Body);
            if(id=="list" && (lines.Length<1||lines.Length>8))throw new InvalidDataException("Enter between one and eight items.");
            if(id=="pick" && lines.Length<2)throw new InvalidDataException("Enter at least two choices.");
            if(id=="cards" && (lines.Length==0 || lines.Any(s=>s.Split('|').Length!=2 || s.Split('|').Any(String.IsNullOrWhiteSpace))))
                throw new InvalidDataException("Use one question | answer pair per line.");
        }
    }
}
