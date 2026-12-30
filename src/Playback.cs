using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;
using Microsoft.Win32;

namespace VantaGlass
{
    internal static class Foreground
    {
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int process);
        [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
        internal static bool Full()
        {
            int state;
            return SHQueryUserNotificationState(out state)==0 && (state==2||state==3||state==4);
        }
        internal static bool Blocked(string rules)
        {
            if(String.IsNullOrWhiteSpace(rules))return false;
            int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
            if(id<=0)return false;
            try{
                using(var p=Process.GetProcessById(id)){
                    var name=p.ProcessName;
                    return rules.Split(',',';','\n').Any(x=>String.Equals(x.Trim(),name,StringComparison.OrdinalIgnoreCase)||
                        String.Equals(x.Trim(),name+".exe",StringComparison.OrdinalIgnoreCase));
                }
            }catch(Exception){return false;}
        }
        internal static bool Light()
        {
            using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return k!=null && Convert.ToInt32(k.GetValue("AppsUseLightTheme",0))==1;
        }
    }
    internal sealed partial class Studio
    {
        readonly List<WallpaperEngine> extras=new List<WallpaperEngine>();
        readonly Random random=new Random();
        readonly AudioPolicy otherAudio=new AudioPolicy();
        int quiet;
        bool autoMuted;
        Image adjustmentImage;
        bool busyVideo,cancelVideo,appBlocked;
        string playingItem="";
        bool light=Foreground.Light();
        int sample;
        DateTime cycleAt;
        string CurrentId(DateTime now)
        {
            if(o.Override!="" && o.Until>now.Ticks)return o.Override;
            if(o.FolderMode && folderCurrent!=null)return folderCurrent.Id;
            if(o.Cycle && playingItem!="" && o.Queue.Contains(playingItem))return playingItem;
            return o.ByTheme?(light?o.Day:o.Night):o.Slot(now);
        }
        void Advance(int direction)
        {
            if(o.FolderMode){NextFolder(direction);return;}
            var ids=o.Cycle?o.Queue.Where(id=>Store.Library(o).Any(x=>x.Id==id && x.Available)).ToList():Store.Library(o).Where(x=>x.Available).Select(x=>x.Id).ToList();
            if(ids.Count==0){o.Cycle=false;playingItem="";ChangeDesktop();return;}
            int pos=ids.IndexOf(Active.Id);
            int step=direction==0?(o.Shuffle&&ids.Count>1?random.Next(1,ids.Count):1):direction;
            string chosen=ids[(pos+step+ids.Count)%ids.Count];
            if(o.Cycle){
                o.Resume();playingItem=chosen;cycleAt=DateTime.Now.AddMinutes(o.Interval);o.Selected=chosen;ChangeDesktop();
            }else Choose(chosen);
        }
        void SessionTick(DateTime now)
        {
            FolderTick(now);
            if(o.ByTheme && sample%10==0)light=Foreground.Light();
            if(o.Enabled && o.Cycle && (o.Override=="" || o.Until<=now.Ticks) && now>=cycleAt)Advance(0);
            if(o.Enabled&&o.Wallpaper){
                if(sample%10==0 && extras.Count!=(o.Monitors=="Mirror"||o.Monitors=="Separate"?Forms.Screen.AllScreens.Length-1:0))RefreshDesktop();
                bool mute=o.MuteOthers&&!o.Muted&&otherAudio.OtherAudio();
                if(mute)quiet=0;else quiet=Math.Min(3,quiet+1);
                if(mute!=autoMuted && (mute || quiet>=3)){
                    autoMuted=mute;player.Configure(o,o.Monitors=="Span"?-1:Math.Max(0,Array.FindIndex(Forms.Screen.AllScreens,s=>s.Primary)),mute,appBlocked);
                }
                bool hold=Foreground.Blocked(o.PausedApps);
                if(hold!=appBlocked){appBlocked=hold;ApplyPlayers(Active);}
            }
            sample=(sample+1)%1000;
        }
        void ApplyPlayers(Scene scene)
        {
            if(o.Cycle && (playingItem==""||!o.Queue.Contains(playingItem))){
                playingItem=o.Queue.FirstOrDefault(x=>Store.Library(o).Any(v=>v.Id==x))??"";
                cycleAt=DateTime.Now.AddMinutes(o.Interval);scene=Active;
            }
            bool run=o.Enabled&&o.Wallpaper;
            var displays=Forms.Screen.AllScreens;
            int primary=Math.Max(0,Array.FindIndex(displays,x=>x.Primary));
            bool extend=run && (o.Monitors=="Mirror"||o.Monitors=="Separate");
            int needed=extend?Math.Max(0,displays.Length-1):0;
            while(extras.Count>needed){extras[0].Dispose();extras.RemoveAt(0);}
            while(extras.Count<needed)extras.Add(new WallpaperEngine());
            if(!run){player.Stop();return;}
            Policy();
            PlayAt(player,scene,o.Monitors=="Span"?-1:primary,false);
            if(extend){
                int other=0;
                for(int i=0;i<displays.Length;i++)if(i!=primary)
                    PlayAt(extras[other++],o.Monitors=="Mirror"?scene:Find(o.OtherScene),i,true);
            }
        }
        void PlayAt(WallpaperEngine engine,Scene scene,int monitor,bool mute)
        {
            string source=o.AlwaysStill?scene.Poster:scene.Media;
            if(!File.Exists(source)){
                if(File.Exists(scene.Poster)){
                    engine.Configure(o,monitor,true,appBlocked);engine.Play(scene.Poster,scene.Poster);
                    Say("Video missing. Showing the cover for "+scene.Name+".");return;
                }
                engine.Stop();Say("Missing source for "+scene.Name+". Choose another scene.");return;
            }
            engine.Configure(o,monitor,mute||(autoMuted&&o.MuteOthers),appBlocked);
            engine.Play(source,scene.Poster);
        }
        void AdjustPreview()
        {
            ColorGrade.Apply(adjustmentImage,o,851,480);
            if(preview!=null){ColorGrade.Apply(preview,o,1920,1080);preview.SpeedRatio=o.Speed/100d;}
            if(ColorGrade.Unsupported)Say("Windows could not compile the color filter. Framing and speed are still available.");
        }
        void ResetAdjustments()
        {
            o.Brightness=o.Saturation=o.Contrast=o.Sharpen=o.Hue=o.Rotation=0;
            o.Speed=100;o.Fit="Fill";o.FadeTime=500;Change();
        }
        void DisplayPage()
        {
            var s=Selection;
            var hero=Banner(s,215);
            var art=hero.Background as ImageBrush;hero.Background=Brushes.Black;
            adjustmentImage=new Image{Source=art==null?null:art.ImageSource};
            hero.Children.Add(adjustmentImage);
            AdjustPreview();
            var controls=Row();
            controls.HorizontalAlignment=HorizontalAlignment.Left;controls.VerticalAlignment=VerticalAlignment.Bottom;
            var name=Box(Text(s.Name,13,ink,true),"#D10D0C13",8,10);controls.Children.Add(name);
            if(s.Video){
                play=Btn("▶   Preview",delegate{Preview(s,hero);AdjustPreview();});
                controls.Children.Add(Space(play,9));
            }
            hero.Children.Add(Space(controls,15,0,0,15));Body.Children.Add(Space(hero,0,0,0,10));
            Setting("Framing","Fill crops the edges. Fit keeps the full picture.",Choice(Options.Fits,o.Fit,v=>o.Fit=v));
            Setting("Rotation","Rotate the image or video in 90° steps.",Choice(new[]{"0°","90°","180°","270°"},o.Rotation+"°",v=>o.Rotation=int.Parse(v.TrimEnd('°'))));
            Track("Speed","100% is the original speed.",o.Speed,10,400,5,"%",v=>o.Speed=v,AdjustPreview);
            Setting("Fade in","Ease into the next scene.",Choice(new[]{"Off","300 ms","500 ms","1000 ms"},o.FadeTime==0?"Off":o.FadeTime+" ms",v=>o.FadeTime=v=="Off"?0:int.Parse(v.Split(' ')[0])));
            Section("Color and detail   /   live preview");
            foreach(string title in new[]{"Brightness","Contrast","Saturation","Hue","Sharpness"}){
                int val=title=="Brightness"?o.Brightness:title=="Contrast"?o.Contrast:title=="Saturation"?o.Saturation:title=="Hue"?o.Hue:o.Sharpen;
                var range=RangeControl(title,val,title=="Sharpness"?0:title=="Hue"?-180:-100,title=="Hue"?180:100,1,title=="Hue"?"°":"%",x=>{
                    switch(title){case "Brightness":o.Brightness=x;break;case "Contrast":o.Contrast=x;break;case "Saturation":o.Saturation=x;break;case "Hue":o.Hue=x;break;default:o.Sharpen=x;break;}
                },AdjustPreview,505);
                Body.Children.Add(Space(Box(Pair(Text(title,14,ink,true),range),panel,11,14),0,0,0,8));
            }
            Section("Displays");
            Setting("Wallpaper layout",Forms.Screen.AllScreens.Length+" display(s) detected. Mirror and Separate use extra decoders.",Choice(new[]{"Primary","Mirror","Span","Separate"},o.Monitors,v=>o.Monitors=v));
            if(o.Monitors=="Separate")Setting("Secondary displays",Find(o.OtherScene).Name,Btn("Next scene",delegate{
                var list=Store.Library(o);o.OtherScene=list[(list.FindIndex(x=>x.Id==o.OtherScene)+1)%list.Count].Id;Change();
            }));
            Section("Wallpaper audio   /   primary display");
            Toggle("Mute","The two included live scenes are silent. This applies to imported videos.",o.Muted,v=>o.Muted=v);
            Track("Volume","Independent of system volume.",o.Volume,0,100,1,"%",x=>o.Volume=x);
            Toggle("Mute in full screen","Silence wallpaper audio when gaming or presenting.",o.MuteFull,v=>o.MuteFull=v);
            Toggle("Mute under other audio","Silence the wallpaper when another app plays sound through the default output.",o.MuteOthers,x=>o.MuteOthers=x);
            Section("Local video optimizer");
            var selected=Selection;
            if(selected.Video)Setting(selected.Name,"Make a 30 fps MP4 copy with a maximum size. The original stays intact.",busyVideo?
                (FrameworkElement)Btn("Cancel",()=>cancelVideo=true):Row(Btn("720p",()=>Optimize(selected,720)),Space(Btn("1080p",()=>Optimize(selected,1080)),8)));
            else Setting("Select a video","Pick a video in Wallpapers to create a lighter copy.",Btn("Wallpapers",()=>Navigate(0)));
        }
        async void Optimize(Scene scene,int height)
        {
            if(busyVideo||test)return;
            busyVideo=true;cancelVideo=false;Navigate(page,true);
            try{
                var file=await MediaTools.Optimize(scene.Media,height,Say,()=>cancelVideo||quitting);
                var item=new Scene{Id=Guid.NewGuid().ToString("N"),Name=scene.Name+" · "+height+"p max",FileName=file,Cover=scene.Poster,Accent=scene.Accent,Tag="H.264  /  30 fps"};
                o.Imports.Add(item);o.Selected=item.Id;Save();Say("Optimized copy added to Wallpapers. Select it to apply.");
            }catch(OperationCanceledException){Say("Video conversion cancelled.");}
            catch(Exception e){Say("Video conversion unavailable. "+e.Message);}
            finally{busyVideo=false;if(!quitting && (page==11||page==0))Navigate(page,true);}
        }
        void RulesPage()
        {
            Section("Power and visibility");
            Toggle("Pause in full screen","Pause the wallpaper while gaming or presenting.",o.PauseFull,v=>o.PauseFull=v);
            Toggle("Pause behind a window","Hold the video when another window fills the work area.",o.PauseCovered,v=>o.PauseCovered=v);
            Toggle("Play only on AC","Hold all wallpaper motion when using the battery.",o.OnlyPlugged,v=>o.OnlyPlugged=v);
            Toggle("Pause during focus sessions","Resume when the focus timer ends or pauses.",o.PauseForFocus,v=>o.PauseForFocus=v);
            Section("Pause for selected apps");
            var input=Input("Executable names separated by commas",o.PausedApps,624,1024);
            Body.Children.Add(Space(Box(Stack(Text("When any of these apps has focus, the wallpaper pauses.",15,ink,true),
                Space(Text("Enter executable names separated by commas, such as Code.exe, obs64.exe",13,mute),0,6),
                Space(Row(input,Space(Btn("Save rules",delegate{
                    o.PausedApps=input.Text.Trim();Save();Say("App rules saved.");
                },true),10)),0,15))),0,0,0,10));
            Setting("Add an app","Select an EXE to add its name. The file will stay closed.",Btn("Browse",delegate{
                var d=new OpenFileDialog{Filter="Applications|*.exe"};
                if(d.ShowDialog(win)!=true)return;
                input.Text=(input.Text.Trim().TrimEnd(',')+", "+Path.GetFileName(d.FileName)).TrimStart(',',' ');
                o.PausedApps=input.Text;Save();Say("App added to your pause rules.");
            }));
        }
    }
}
