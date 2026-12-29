using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal sealed partial class WidgetView
    {
        void Goals()
        {
            Readout(true);
            bool daily=w.Kind=="daily" || w.Kind=="water";
            if(daily || w.Kind=="save"){Counter();return;}
            if(w.Kind=="sessions")Buttons(Key("Open focus board",()=>command("focus")));
            if(w.Kind=="streak"){
                Buttons(Key("Check in",delegate{
                    string today=Stamp(DateTime.Today);
                    if(w.Stamp==today)return;
                    w.Count=w.Stamp==Stamp(DateTime.Today.AddDays(-1))?w.Count+1:1;
                    w.Stamp=today;save();
                }));
            }
            cadence=10;
            update=n=>{
                DateTime a=n.Date,b=a.AddDays(1);
                switch(w.Kind){
                    case "sessions":
                        int done=options.Today==Stamp(n)?options.Completed:0;
                        Show(done+" / "+w.Goal,"Focus sessions today"); Ratio((double)done/w.Goal);return;
                    case "streak":
                        bool checkedIn=w.Stamp==Stamp(n);
                        int run=checkedIn||w.Stamp==Stamp(n.AddDays(-1))?w.Count:0;
                        Show(run+(run==1?" day":" days"),checkedIn?"Checked in today":"Ready to check in");
                        Ratio(checkedIn?1:0);return;
                    case "weekbar":a=a.AddDays(-((int)a.DayOfWeek+6)%7);b=a.AddDays(7);break;
                    case "monthbar":a=new DateTime(a.Year,a.Month,1);b=a.AddMonths(1);break;
                    case "year":a=new DateTime(a.Year,1,1);b=a.AddYears(1);break;
                    case "work":a=a.AddHours(9);b=a.AddHours(8);break;
                }
                double part=Math.Max(0,Math.Min(1,(n-a).TotalSeconds/(b-a).TotalSeconds));
                var left=b-n;
                string label=n<a?"Starts at 09:00":n>=b?"Day complete":
                    (left.Days>0?left.Days+"d ":"")+left.Hours+"h "+left.Minutes+"m left";
                Ratio(part); Show((part*100).ToString("0.0")+"%",label);
            };
        }
        void Counter()
        {
            bool daily=w.Kind=="daily" || w.Kind=="water";
            bool raw=w.Kind=="count" || w.Kind=="distance" || w.Kind=="celsius";
            Action sync=delegate{
                if(daily && w.Stamp!=Stamp(DateTime.Today)){w.Stamp=Stamp(DateTime.Today);w.Count=0;}
            };
            Action<int> change=delta=>{
                sync();w.Count=delta==0?0:Math.Min(100000000,Math.Max(w.Kind=="celsius"?-273:0,w.Count+delta));save();
            };
            Buttons(Key("−1",()=>change(-1)),Key("Reset",()=>change(0)),Key("+1",()=>change(1)),
                Key(w.Kind=="save"?"+100":"+10",()=>change(w.Kind=="save"?100:10)));
            cadence=10;
            update=n=>{
                if(!preview)sync();
                switch(w.Kind){
                    case "distance":Show(w.Count+" km",(w.Count*.621371192).ToString("N2")+" miles");break;
                    case "celsius":Show(w.Count+" °C",(w.Count*1.8+32).ToString("0.0")+" °F");break;
                    case "count":Show(w.Count.ToString("N0"),"Running total");break;
                    default:Show(w.Count+" / "+w.Goal,w.Count>=w.Goal?"Goal reached":w.Kind=="water"?"Glasses today":daily?"Today":"Saved toward goal");break;
                }
                if(!raw)Ratio((double)w.Count/w.Goal);
            };
        }
        internal static string[] Lines(string text)
        {
            return text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                .Select(s=>s.Trim()).Where(s=>s.Length>0).ToArray();
        }
        void Personal()
        {
            string[] lines=Lines(w.Body);
            switch(w.Kind){
                case "weather":Weather();return;
                case "photo":
                    if(WidgetLibrary.Local(w.Body,true) && File.Exists(w.Body)){
                        try{
                            var img=new BitmapImage();
                            using(var stream=File.OpenRead(w.Body)){
                                img.BeginInit();img.DecodePixelWidth=448;img.StreamSource=stream;
                                img.CacheOption=BitmapCacheOption.OnLoad;img.EndInit();img.Freeze();
                            }
                            content.Children.Add(new Border {Height=151,CornerRadius=new CornerRadius(12),
                                Background=new ImageBrush(img){Stretch=Stretch.UniformToFill}});
                            return;
                        }catch(Exception){ }
                    }
                    content.Children.Add(Line("Choose a local photo",14,false));return;
                case "note":
                    var note=Line(w.Body,16,false);note.TextWrapping=TextWrapping.Wrap;
                    content.Children.Add(new ScrollViewer{Content=note,MaxHeight=215,
                        VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});return;
                case "list":
                    for(int i=0;i<Math.Min(8,lines.Length);i++){
                        int bit=1<<i; string label=lines[i];
                        var b=Key(lines[i],delegate{});
                        var text=Line(lines[i],13,false);
                        b.Content=text;b.ToolTip=lines[i];b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                        Action paint=delegate{
                            bool done=(w.Count&bit)!=0;
                            text.Text=(done?"✓   ":"○   ")+label;
                            text.TextDecorations=done?TextDecorations.Strikethrough:null;
                            text.Foreground=done?accent:Brushes.White;
                        };
                        paint();b.Click+=delegate{if(!preview){w.Count^=bit;paint();save();}};
                        content.Children.Add(b);
                    }return;
                case "quote":
                    var thoughts=new[]{"Begin with the part you can finish.","Give the next ten minutes one job.",
                        "Leave enough room for a second look.","Make one quiet hour your own.",
                        "Choose the question before you chase the answer.","A small promise kept is a fine beginning.",
                        "Close the day with a place to start tomorrow."};
                    value.FontSize=18;value.TextWrapping=TextWrapping.Wrap;content.Children.Add(value);
                    cadence=60;update=n=>value.Text=thoughts[(int)n.DayOfWeek];return;
                case "cards":
                    if(lines.Length==0){Fail("Add a question and answer.");return;}
                    int pos=0;bool flipped=false;
                    value.FontSize=18;value.MaxHeight=140;value.TextWrapping=TextWrapping.Wrap;
                    Readout();Buttons(Key("Flip",()=>flipped=!flipped),Key("Next",delegate{pos=(pos+1)%lines.Length;flipped=false;}));
                    update=n=>{
                        var pair=lines[pos].Split(new[]{'|'},2);
                        Show(pair[flipped?pair.Length-1:0].Trim(),(flipped?"Answer":"Question")+"   /   "+(pos+1)+" of "+lines.Length);
                    };cadence=60;return;
                case "tasks":
                    detail.FontSize=14;detail.MaxHeight=138;Readout();Buttons(Key("Open focus board",()=>command("focus")));
                    cadence=3;update=n=>{
                        var tasks=options.Tasks.Where(t=>!t.Done).ToArray();
                        Show(tasks.Length+" open",tasks.Length==0?"Nothing pending":String.Join("\n",tasks.Take(4).Select(t=>"•  "+t.Title)));
                    };return;
                case "scene":
                    value.FontSize=19;Readout();
                    Buttons(Key("Day",()=>command("day")),Key("Night",()=>command("night")));
                    cadence=5;update=n=>{
                        var scene=Store.Library(options).Find(s=>s.Id==options.At(n));
                        Show(scene==null?"Unavailable":scene.Name,"Next switch   /   "+options.Next(n).ToString("HH:mm"));
                    };return;
            }
        }
        void Tools()
        {
            switch(w.Kind){
                case "swatch":
                    if(!System.Text.RegularExpressions.Regex.IsMatch(w.Body,"^#[0-9a-fA-F]{6}$")){Fail("Use a colour like #FF4963.");return;}
                    var c=Solid(w.Body);
                    content.Children.Add(new Border{Height=55,CornerRadius=new CornerRadius(9),Background=c});
                    Readout();Show(w.Body.ToUpperInvariant(),"RGB    "+c.Color.R+"   "+c.Color.G+"   "+c.Color.B);return;
                case "words":
                    Readout();Show(w.Body.Split((char[])null,StringSplitOptions.RemoveEmptyEntries).Length+" words",
                        w.Body.Length+" characters   /   "+Lines(w.Body).Length+" nonempty lines");return;
                case "calc":Calculator();return;
                case "distance":case "count":case "celsius":Readout();Counter();return;
                case "breath":
                    Readout(true);long begin=0;
                    Buttons(Key("Start",()=>begin=DateTime.UtcNow.Ticks),Key("Stop",()=>begin=0));
                    update=n=>{
                        if(begin==0){Show("Ready","Four seconds in, four seconds out");Ratio(0);return;}
                        int phase=(int)((DateTime.UtcNow.Ticks-begin)/TimeSpan.TicksPerSecond%8);
                        Show(phase<4?"Inhale":"Exhale",(4-phase%4)+" seconds");
                        Ratio(phase<4?phase/4.0:(8-phase)/4.0);
                    };return;
                case "pick":case "dice":case "coin":
                    var items=Lines(w.Body);
                    value.TextWrapping=TextWrapping.Wrap;value.MaxHeight=150;
                    if(w.Kind=="pick")value.FontSize=18;
                    content.Children.Add(value);value.Text=w.Kind=="dice"?w.Goal+" sides":w.Kind=="coin"?"Heads or tails":items.Length+" choices";
                    Buttons(Key(w.Kind=="dice"?"Roll":w.Kind=="coin"?"Flip":"Choose",delegate{
                        value.Text=w.Kind=="dice"?Rng.Next(1,w.Goal+1).ToString():w.Kind=="coin"?(Rng.Next(2)==1?"Heads":"Tails"):
                            items.Length==0?"Add choices":items[Rng.Next(items.Length)];
                    }));return;
            }
        }
        void Calculator()
        {
            string number="0",pending="";
            bool replace=true;
            decimal memory=0;
            value.Text="0";value.TextAlignment=TextAlignment.Right;value.FontSize=22;
            content.Children.Add(value);
            var keys=new UniformGrid{Columns=4,Margin=new Thickness(-2,6,-2,0)};
            foreach(string key in new[]{"AC","±","⌫","÷","7","8","9","×","4","5","6","−","1","2","3","+","0",".","=", "%"}) {
                string k=key;
                keys.Children.Add(Key(k,delegate{
                    try{
                        if(k=="AC"){memory=0;pending="";number="0";replace=true;}
                        else if(k=="⌫"){number=number.Length<2 || (number.Length==2&&number[0]=='-')?"0":number.Substring(0,number.Length-1);replace=false;}
                        else if(Char.IsDigit(k[0]) || k=="."){
                            if(replace)number="0";
                            replace=false;
                            if(k=="." && !number.Contains("."))number+=".";
                            else if(k!="." && number.Length<13)number=(number=="0"?"":number)+k;
                        }else{
                            decimal operand=Decimal.Parse(number,CultureInfo.InvariantCulture);
                            if(k=="±" || k=="%"){
                                number=(k=="±"?-operand:operand/100).ToString(CultureInfo.InvariantCulture);
                            }else{
                                if(!replace || pending=="")
                                    memory=pending=="+"?memory+operand:pending=="−"?memory-operand:pending=="×"?memory*operand:pending=="÷"?memory/operand:operand;
                                number=Decimal.Round(memory,9).ToString(CultureInfo.InvariantCulture);
                                pending=k=="="?"":k;replace=true;
                            }
                        }
                        value.Text=number;value.ToolTip=number;
                    }catch(ArithmeticException){number="0";value.Text="Error";pending="";replace=true;memory=0;}
                }));
            }
            content.Children.Add(keys);
        }
        static void Folder(string path)
        {
            if(!WidgetLibrary.Local(path,false) || !Directory.Exists(path))throw new DirectoryNotFoundException("Choose an available local folder.");
            Process.Start(new ProcessStartInfo{FileName=Path.GetFullPath(path),UseShellExecute=true,Verb="open"});
        }
        void Shortcuts()
        {
            switch(w.Kind){
                case "folder":
                    var name=Line(w.Body,12,false);name.ToolTip=w.Body;content.Children.Add(name);
                    Buttons(Key("Open folder",()=>Folder(w.Body)));break;
                case "places":
                    Buttons(Key("Docs",()=>Folder(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))),
                        Key("Pictures",()=>Folder(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures))),
                        Key("Videos",()=>Folder(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos))));break;
                case "controls":
                    Buttons(Key("Play / pause",()=>command("pause")),Key("Island",()=>command("island")),Key("Studio",()=>command("studio")));break;
                default:Buttons(Key("Open "+WidgetLibrary.Find(w.Kind).Name.ToLowerInvariant(),()=>command(w.Kind)));break;
            }
        }
    }
}
