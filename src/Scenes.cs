using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;
using Microsoft.Win32;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        MediaElement preview;
        Button play;
        void EndPreview()
        {
            if(preview!=null){
                var old=preview;preview=null;
                old.Stop();old.Close();
                var parent=old.Parent as Panel;
                if(parent!=null)parent.Children.Remove(old);
            }
            if(play!=null)play.Content="▶   Preview";
        }
        void Preview(Scene s,Grid target)
        {
            if(preview!=null){EndPreview();return;}
            if(!s.Available){Say("This file has moved or is unavailable.");return;}
            var movie=new MediaElement{IsMuted=true,Volume=0,Stretch=Stretch.UniformToFill,
                LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,IsHitTestVisible=false};
            preview=movie;
            movie.MediaEnded+=delegate{if(preview==movie){movie.Position=TimeSpan.Zero;movie.Play();}};
            movie.MediaFailed+=delegate{if(preview==movie){EndPreview();Say("Video preview unavailable. Check the file and your Windows media codecs.");}};
            target.Children.Insert(0,movie);play.Content="■   Stop preview";
            movie.Source=new Uri(s.Media);movie.Play();
        }
        void Resume()
        {
            o.Resume();paused=false;Say("Following the local day and night schedule.");Change();
        }
        void Wallpapers()
        {
            var s=Selection;
            var hero=Banner(s,278);
            hero.Children.Add(Shade());
            var actions=Row(Btn(o.Enabled?"Apply now":"Start with this scene",()=>Choose(s.Id),true));
            if(s.Video){
                play=Btn("▶   Preview",()=>Preview(s,hero));actions.Children.Add(Space(play,10));
            }
            if(!s.BuiltIn)
                actions.Children.Add(Space(Btn("Remove",()=>Remove(s)),10));
            var title=Text(s.Name,36,ink,true);title.MaxWidth=455;title.HorizontalAlignment=HorizontalAlignment.Left;
            var text=Stack(Text(s.Video?"●    LIVE WALLPAPER":"●    STILL WALLPAPER",11,"#FF9EAE",true),
                Space(title,0,7),Space(Text(s.Available?s.Tag:"File unavailable",14,"#E0DCE5"),0,3),Space(actions,0,27));
            text.HorizontalAlignment=HorizontalAlignment.Left;
            hero.Children.Add(Space(text,31));
            Body.Children.Add(hero);
            var line=Row();
            if(o.Override!="" && o.Until>DateTime.Now.Ticks)line.Children.Add(Btn("Resume schedule",Resume));
            if(o.Enabled && Active.Video && !o.AlwaysStill)line.Children.Add(Space(Btn(paused?"Play":"Pause",()=>Command("pause")),8));
            line.Children.Add(Space(Btn("Edit schedule",()=>Navigate(1)),8));
            string next=o.Next(DateTime.Now).ToString("HH:mm");
            string label=o.Override!="" && o.Until>DateTime.Now.Ticks?"Manual until "+next:"Auto   /   "+(Active.Id==o.Day?"Day":"Night")+"   /   Next at "+next;
            Body.Children.Add(Space(Pair(Row(Text(Active.Name,14,ink,true),Space(Text(label,13,mute),17)),line),1,12,0,12));
            var list=Store.Library(o);
            Body.Children.Add(Space(Pair(Text("Your collection",19,ink,true),Text(list.Count+" scenes",13,mute)),0,4,0,12));
            var cards=new WrapPanel();
            int i=0;
            foreach(var item in list) {
                bool selected=item.Id==s.Id;
                var art=new Border{Height=101,CornerRadius=new CornerRadius(10,10,0,0),Background=Poster(item)};
                string tag=item.Video?"LIVE":"STILL";
                var meta=Pair(Text(item.Name,14,ink,true),Space(Text(tag,10,selected?"#FFA9BA":mute,true),6));
                var content=Stack(art,Space(meta,13,12,13,13));
                var card=Btn(item.Name,delegate{o.Selected=item.Id;Save();Navigate(0);Say("Previewing "+item.Name+". Apply to use it until the next switch.");},false,selected);
                card.ToolTip=item.Name;
                card.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                card.Padding=new Thickness(0);card.Width=275;
                card.Background=Paint(selected?"#331C26":panel);card.Content=content;
                card.BorderBrush=Paint(selected?red:edge);card.BorderThickness=new Thickness(1.5);
                cards.Children.Add(Space(card,0,0,++i%3==0?0:13,12));
            }
            Body.Children.Add(cards);
        }
        void Import()
        {
            var file=new OpenFileDialog{Title="Choose a local wallpaper",Filter="Images and videos|*.jpg;*.jpeg;*.png;*.bmp;*.mp4;*.m4v;*.wmv"};
            if(file.ShowDialog(win)!=true)return;
            if(!Store.ValidLocal(file.FileName)){Say("Choose a supported file on a local drive.");return;}
            bool video=WallpaperEngine.IsVideo(file.FileName);
            string cover=file.FileName;
            if(video){
                var poster=new OpenFileDialog{Title="Choose a matching still for standby and power saving",Filter="Pictures|*.jpg;*.jpeg;*.png;*.bmp"};
                if(poster.ShowDialog(win)!=true || !Store.ValidLocal(poster.FileName)){Say("Video import needs a local still for standby.");return;}
                cover=poster.FileName;
            }
            string name=Path.GetFileNameWithoutExtension(file.FileName);
            var item=new Scene{Id=Guid.NewGuid().ToString("N"),Name=name,FileName=file.FileName,Cover=cover,
                Tag=video?"Local video  /  Silent loop":"Local image",Accent=Sample(cover)};
            o.Imports.Add(item);o.Selected=item.Id;Save();Navigate(0);
            Say("Linked "+name+". Keep the original files in place.");
        }
        static string Sample(string path)
        {
            using(var bmp=new System.Drawing.Bitmap(path))
            using(var small=new System.Drawing.Bitmap(bmp,24,14)){
                int best=-1;string result="#FF506A";
                for(int y=0;y<14;y++)for(int x=0;x<24;x++){
                    var c=small.GetPixel(x,y);
                    int hi=Math.Max(c.R,Math.Max(c.G,c.B)),lo=Math.Min(c.R,Math.Min(c.G,c.B));
                    int score=hi-lo+hi/2;
                    if(c.A>160 && score>best && hi>75) {
                        best=score;
                        result=String.Format("#{0:X2}{1:X2}{2:X2}",(c.R*3+255)/4,(c.G*3+255)/4,(c.B*3+255)/4);
                    }
                }
                return result;
            }
        }
        void Remove(Scene item)
        {
            if(item.BuiltIn || MessageBox.Show(win,"Remove this link from your collection? Any matching schedule slots will return to the built-in scenes. Your files stay in place.","VantaGlass",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            o.Imports.Remove(item);
            if(o.Day==item.Id)o.Day="sakura";if(o.Night==item.Id)o.Night="eclipse";
            if(o.Override==item.Id)o.Resume();
            o.Selected="eclipse";Change();
        }
        static TextBox Input(string label,string value,double width,int max)
        {
            var t=new TextBox{Text=value,Width=width,MaxLength=max,Background=Paint("#0F0F15"),BorderBrush=Paint("#42414F"),
                CaretBrush=Paint(red),Foreground=Brushes.White,Padding=new Thickness(10,7,10,7),VerticalContentAlignment=VerticalAlignment.Center,
                FontSize=15,ToolTip=label};
            AutomationProperties.SetName(t,label);
            return t;
        }
        static string Format(int time)
        {return (time/60).ToString("00")+":"+(time%60).ToString("00");}
        static int Parse(string value)
        {
            TimeSpan time;
            if(!TimeSpan.TryParseExact(value.Trim(),new[]{@"h\:mm",@"hh\:mm"},System.Globalization.CultureInfo.InvariantCulture,out time) || time.TotalHours>=24)
                throw new ArgumentException("Use a 24-hour time such as 07:00 or 20:00.");
            return (int)time.TotalMinutes;
        }
        // Preserve edits while the weekend switch or scene selection rebuilds the page.
        readonly string[] timeDraft=new string[4];
        TextBox Hour(int index,string label,int minutes)
        {
            var field=Input(label,timeDraft[index]??Format(minutes),84,5);
            field.TextChanged+=delegate{timeDraft[index]=field.Text;};
            return field;
        }
        void Schedule()
        {
            var list=Store.Library(o);
            var strip=Row();
            foreach(bool day in new[]{true,false}){
                var slot=Find(day?o.Day:o.Night);
                var image=new Border{Width=121,Height=79,CornerRadius=new CornerRadius(8),Background=Poster(slot)};
                var info=Stack(Text(day?"DAY SCENE":"NIGHT SCENE",11,day?"#B5CFFF":"#FF9FB2",true),
                    Space(Text(slot.Name,17,ink,true),0,4),Space(Text("From "+Format(day?o.StartDay:o.StartNight),13,mute),0,4));
                info.Width=186;
                var cycle=Btn("›",delegate{
                    int next=(list.FindIndex(t=>t.Id==slot.Id)+1)%list.Count;
                    if(day)o.Day=list[next].Id;else o.Night=list[next].Id;
                    Change();
                });
                cycle.ToolTip=day?"Next day scene":"Next night scene";cycle.FontSize=20;
                var tile=Box(Pair(Row(image,Space(info,15)),cycle));tile.Width=419;
                strip.Children.Add(Space(tile,day?0:13));
            }
            Body.Children.Add(strip);
            Section("Local time   /   24-hour format");
            var d=Hour(0,"Day begins",o.StartDay);var n=Hour(1,"Night begins",o.StartNight);
            var wd=Hour(2,"Weekend day begins",o.WeekendDay);var wn=Hour(3,"Weekend night begins",o.WeekendNight);
            Setting("Regular hours","Night continues through midnight until day begins.",Row(Text("Day",13,mute),Space(d,10,0,17),Text("Night",13,mute),Space(n,10)));
            Toggle("Weekend hours","Give Saturday and Sunday their own switch times.",o.Weekends,x=>o.Weekends=x);
            if(o.Weekends)Setting("Saturday and Sunday","Set separate weekend boundaries.",Row(Text("Day",13,mute),Space(wd,10,0,17),Text("Night",13,mute),Space(wn,10)));
            Body.Children.Add(Space(Pair(Text("Use the arrows to cycle through your scenes. Scene changes save immediately.",13,mute),
                Btn("Save hours",delegate{
                    int a=Parse(d.Text),b=Parse(n.Text),c=o.Weekends?Parse(wd.Text):o.WeekendDay,e=o.Weekends?Parse(wn.Text):o.WeekendNight;
                    if(a>=b || c>=e){Say("The day must begin earlier than the night.");return;}
                    Array.Clear(timeDraft,0,timeDraft.Length);
                    o.StartDay=a;o.StartNight=b;o.WeekendDay=c;o.WeekendNight=e;o.Resume();
                    Say("Hours saved. Next switch at "+o.Next(DateTime.Now).ToString("HH:mm")+".");Change();
                },true)),0,7));
            Section("Manual override");
            Setting("Try a scene","The schedule returns automatically at the next switch.",Row(Btn("Use day",()=>Command("day")),Space(Btn("Use night",()=>Command("night")),8)));
        }
    }
}
