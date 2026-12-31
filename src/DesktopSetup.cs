using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        bool packBusy,deferredStart;
        TextBlock homeState;
        const string PackFilter="VantaGlass desktop|*.vglasspack";
        void HoldForPlayer()
        {
            deferredStart=o.Enabled && o.Wallpaper;
            if(deferredStart)o.Enabled=false;
        }
        void SaveSession()
        {
            bool running=o.Enabled;
            try{
                if(deferredStart && o.Wallpaper)o.Enabled=true;
                Store.Save(o);
            }finally{o.Enabled=running;}
        }
        void UpdateHome()
        {
            if(homeState==null || page!=17)return;
            string state=packBusy?"Transferring your desktop…":
                deferredStart?"Another player is active. Exit it before starting this desktop.":
                !o.Enabled?"Ready to start":!o.Wallpaper?"Clock and tools only":player.Status;
            if(homeState.Text!=state)homeState.Text=state;
        }
        void StartHome()
        {
            if(test||packBusy)return;
            if(o.Enabled && o.Wallpaper){ToggleDesktop();return;}
            if(Platform.OtherWallpaper()){
                Say("Another player is running. Exit it before starting VantaGlass. You can preview the scene here.");
                MessageBox.Show(win,"Close the other wallpaper player from its tray menu, then select Start desktop again. Your current desktop has not changed.",
                    "Another wallpaper is running",MessageBoxButton.OK,MessageBoxImage.Information);
                return;
            }
            var scene=Active;
            if(!scene.Available){Say("The scheduled file is missing. Select an available scene or edit the schedule.");return;}
            if(scene.Moving && o.AlwaysStill){
                if(MessageBox.Show(win,"Turn off Still images only for live playback?","Start desktop",
                    MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                o.AlwaysStill=false;
            }
            paused=false;deferredStart=false;
            o.Wallpaper=o.Enabled=true;o.Selected=scene.Id;
            ChangeDesktop();
            Say("Desktop started. Close this window to keep it running in the tray.");
        }
        void RestoreSchedule()
        {
            if(test||packBusy)return;
            if(Platform.OtherWallpaper() && !(o.Enabled && o.Wallpaper)){
                Say("Exit the other player first. Your schedule is saved.");return;
            }
            var scene=Find(o.Slot(DateTime.Now));
            if(!scene.Available){Say("Choose an available scene in Schedule.");return;}
            o.Resume();o.ByTheme=o.Cycle=o.FolderMode=false;ResetFolder();
            o.AlwaysStill=false;paused=false;deferredStart=false;o.Wallpaper=o.Enabled=true;o.Selected=scene.Id;
            ChangeDesktop();
            if(player.IsActive)player.Reload();
            Say("Reloaded "+scene.Name+". Your next scheduled change is at "+FormatNext()+".");
        }
        string FormatNext(){return o.Next(DateTime.Now).ToString("HH:mm");}
        FrameworkElement HomeScene(bool day)
        {
            var scene=Find(day?o.Day:o.Night);
            var name=Text(scene.Name,17,ink,true);name.MaxWidth=180;name.HorizontalAlignment=HorizontalAlignment.Left;name.ToolTip=scene.Name;
            var label=Text((day?"DAY":"NIGHT")+"    /    "+o.Boundary(DateTime.Now,day).ToString("HH:mm"),11,"#FFC2CE",true);
            var poster=new Border{Background=Poster(scene),CornerRadius=new CornerRadius(9),Width=99,Height=70};
            var button=Btn("Play",()=>Choose(scene.Id));
            button.IsEnabled=scene.Available;
            button.ToolTip="Use this scene until the next scheduled switch";
            AutomationProperties.SetName(button,day?"Play day":"Play night");
            return Box(Pair(Row(poster,Space(Stack(label,Space(name,0,4)),13)),button),panel,13,12);
        }
        Button HomeShortcut(string name,string detail,string glyph,Action claim)
        {
            var b=Btn(name,claim);
            var icon=Text(glyph,19,"#FF8098");icon.FontFamily=new FontFamily("Segoe MDL2 Assets");
            b.Padding=new Thickness(15,12,15,12);
            b.Content=Row(icon,Space(Stack(Text(name,14,ink,true),Space(Text(detail,12,"#CAC6D1"),0,3)),13));
            b.Background=Paint(panel);b.HorizontalContentAlignment=HorizontalAlignment.Left;
            return b;
        }
        void DesktopSetup()
        {
            bool running=o.Enabled && o.Wallpaper;
            var scene=test?Find("eclipse"):Active;
            WindowsHeader("Transfer guide",TransferHelp,!packBusy);
            WindowsHeader("Import desktop",ImportDesktop,!packBusy);
            WindowsHeader("Export desktop",ExportDesktop,!packBusy);
            var hero=Banner(scene,216);
            hero.Children.Add(Shade());
            string tag=scene.Moving?"LIVE":"STILL";
            if(WebScene.IsWeb(scene.FileName))tag="WEB";
            var band=Text("VANTAGLASS     /     "+tag+" WALLPAPER",11,"#FFACBE",true);
            var title=Text(scene.Name,34,ink,true);title.MaxWidth=460;title.HorizontalAlignment=HorizontalAlignment.Left;title.ToolTip=scene.Name;
            homeState=Text("",14,"#F4EAF0");homeState.MaxWidth=465;homeState.HorizontalAlignment=HorizontalAlignment.Left;
            UpdateHome();
            var on=Btn(running?"Stop desktop":"Start desktop",StartHome,true);on.IsEnabled=!packBusy;
            var controls=Row(on);
            if(running && scene.Moving && !o.AlwaysStill){
                controls.Children.Add(Space(Btn(paused?"Resume":"Pause",()=>Command("pause")),8));
            }else if(scene.Video && !o.AlwaysStill){
                play=Btn("Preview",()=>Preview(scene,hero));controls.Children.Add(Space(play,8));
            }
            controls.Children.Add(Space(Btn("Browse wallpapers",()=>Navigate(0)),8));
            var intro=Stack(band,Space(title,0,6),Space(homeState,0,3),Space(controls,0,20));
            intro.HorizontalAlignment=HorizontalAlignment.Left;
            hero.Children.Add(Space(intro,27));
            Body.Children.Add(hero);
            var schedule=Row(Text("Day & night",17,ink,true),Space(Text(o.FolderMode?"Folder active":o.Cycle?"Playlist active":o.ByTheme?"Windows theme":
                o.Until>DateTime.Now.Ticks?"Manual until "+FormatNext():"Next switch at "+FormatNext(),13,mute),14));
            Body.Children.Add(Space(Pair(schedule,Row(Btn("Reload schedule",RestoreSchedule),Space(Btn("Edit times",()=>Navigate(1)),8))),0,13,0,10));
            var pair=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            pair.Children.Add(Space(HomeScene(true),0,0,5));pair.Children.Add(Space(HomeScene(false),5));
            Body.Children.Add(pair);
            var tools=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
            tools.Children.Add(Space(HomeShortcut("Dashboard","Media and shortcuts","\uE80F",ShowCommandDeck),0,0,6));
            tools.Children.Add(Space(HomeShortcut("Browser wallpaper","Web scenes and URLs","\uE774",OpenWebScenes),3,0,3));
            tools.Children.Add(Space(HomeShortcut("Taskbar & Start","Windows colors and glass","\uE790",OpenWindowsFinishes),6));
            Body.Children.Add(Space(tools,0,10,0,10));
            var toggles=Row(Text("Glass clock",14,ink,true),Space(Switch("Desktop clock",o.ShowClock,x=>o.ShowClock=x),10),
                Space(Text("Dynamic island",14,ink,true),25),Space(Switch("Desktop island",o.ShowIsland,x=>o.ShowIsland=x),10),
                Space(Text("Start at sign-in",14,ink,true),25),Space(Switch("Sign-in",!test&&Platform.Login,x=>{if(!test)Platform.Login=x;}),10));
            Body.Children.Add(Space(Box(Pair(toggles,Btn("Settings",()=>Navigate(6))),panel,13,11),0,0,0,10));
            Body.Children.Add(Space(Pair(Text("Playback and power",14,mute),Row(Btn("Display & audio",()=>Navigate(11)),Space(Btn("App rules",()=>Navigate(14)),8))),2,0,2));
        }
        void TransferHelp()
        {
            if(!test)MessageBox.Show(win,"1. Choose day and night scenes under Schedule.\n2. Select Export desktop. Review any original files before sharing.\n3. Open VantaGlass on the other PC and select Import desktop.\n4. Review the schedule, then select Start desktop.\n\nOnly transfer files you have permission to share. Browser addresses, local shortcuts, system settings and startup choices stay on this computer.",
                "Move a desktop",MessageBoxButton.OK,MessageBoxImage.Information);
        }
        void TransferBusy(bool value)
        {
            packBusy=value;
            if(quitting)return;
            ((FrameworkElement)win.Content).IsEnabled=!value;
            win.Cursor=value?System.Windows.Input.Cursors.Wait:null;
            UpdateHome();
        }
        async void ExportDesktop()
        {
            if(test||packBusy)return;
            if(o.Imports.Any(s=>WebScene.IsWeb(s.FileName)&&(s.Id==o.Day||s.Id==o.Night))){
                Say("Use video or still scenes in both slots before exporting. Web scenes stay local.");return;
            }
            var serializer=new JavaScriptSerializer();
            var options=serializer.Deserialize<Options>(serializer.Serialize(o));
            var media=DesktopPack.NeedsMedia(options);
            if(media && MessageBox.Show(win,"Include your original local media and posters? They can contain identifying information and metadata. Only share files you have permission to distribute.\n\n"+
                Find(options.Day).Name+"\n"+Find(options.Night).Name,"Include these files?",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            var dialog=new SaveFileDialog{Title="Export desktop",Filter=PackFilter,DefaultExt="vglasspack",FileName="My desktop.vglasspack"};
            if(dialog.ShowDialog(win)!=true)return;
            string path=dialog.FileName;
            TransferBusy(true);
            try{await Task.Run(()=>DesktopPack.Export(options,path,media));Say("Saved "+Path.GetFileName(path)+". On the second PC, select Import desktop.");}
            catch(Exception e){Say("Could not export. "+e.Message);}
            finally{TransferBusy(false);}
        }
        async void ImportDesktop()
        {
            if(test||packBusy)return;
            var dialog=new OpenFileDialog{Title="Import desktop",Filter=PackFilter,CheckFileExists=true};
            if(dialog.ShowDialog(win)==true)await LoadDesktopPack(dialog.FileName);
        }
        async Task LoadDesktopPack(string file)
        {
            if(test||packBusy)return;
            TransferBusy(true);
            try{
                var pack=await Task.Run(()=>DesktopPack.Read(file));
                if(quitting)return;
                if(MessageBox.Show(win,pack.Summary+"\n\nReplace your schedule, playback, clock and island settings? This stops folder rotation, playlists and temporary overrides. Only import media you trust."+
                    (o.Enabled&&o.SyncLock?" Lock screen sync is on and can change your Windows lock picture.":""),
                    "Import desktop",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                var install=await Task.Run(()=>pack.Prepare());
                if(quitting)return;
                install(o);ResetFolder();Array.Clear(timeDraft,0,timeDraft.Length);paused=false;
                ChangeDesktop();
                Say(o.Enabled && o.Wallpaper?"Desktop imported. Your new schedule is active.":"Desktop imported. Select Start desktop to run your schedule.");
            }catch(Exception e){Say("Could not import. "+e.Message);}
            finally{TransferBusy(false);if(!quitting && page==17)Navigate(17,true);}
        }
    }
}
