using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        string lastPoster="";
        bool settingLock;
        string cursorColor="Adaptive";
        void ClockPage()
        {
            var scene=Active;
            var sample=Banner(scene,191);
            sample.Children.Add(Shade());
            var digits=Text(o.TwentyFour?"21:47":"9:47 PM",60);
            digits.Foreground=ClockArt.Glaze(ClockArt.Accent(Tint));digits.FontWeight=FontWeights.SemiBold;
            digits.Effect=ClockArt.Shadow(8);
            var display=Stack(digits,Text("Tuesday, 29 December",15,"#E9E4F5",true));
            display.HorizontalAlignment=HorizontalAlignment.Left;
            display.LayoutTransform=new ScaleTransform(o.Scale,o.Scale);
            sample.Children.Add(Space(display,38));
            Body.Children.Add(Space(sample,0,0,0,12));
            Toggle("Desktop clock","Click the time for the calendar. Drag it to move it. Right-click to return here.",o.ShowClock,x=>o.ShowClock=x);
            Setting("Time format","Also applies to standby and the island.",Choice(new[]{"12 hour","24 hour"},o.TwentyFour?"24 hour":"12 hour",v=>o.TwentyFour=v=="24 hour"));
            Setting("Size","Scale the desktop clock and calendar.",Choice(new[]{"75%","100%","125%","150%"},Math.Round(100*o.Scale)+"%",v=>o.Scale=int.Parse(v.TrimEnd('%'))/100d));
            Setting("Accent","Auto follows the active wallpaper.",Choice(new[]{"Auto","Ice","Rose","Amber","Pearl"},o.Color,v=>o.Color=v));
            Toggle("Performance monitor","Show processor load, memory and power on the right of the desktop.",o.ShowMeter,x=>o.ShowMeter=x);
        }
        void ShellPage()
        {
            var scene=Active;
            var banner=Banner(scene,229);
            var demo=new IslandCard(ClockArt.Accent(Tint),o.Glass,delegate{}){Expanded=true,IsHitTestVisible=false,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            demo.SetClock(o.TwentyFour?"21:47":"9:47 PM","Tue, 29 Dec","86% AC");
            demo.SetMedia("Crimson Skyline","VantaGlass",true,true,true,true);demo.SetVolume(.62,false);
            banner.Children.Add(demo);
            var badge=Box(Text("PREVIEW",10,ink,true),"#CE101017",7,8);
            badge.VerticalAlignment=VerticalAlignment.Bottom;badge.HorizontalAlignment=HorizontalAlignment.Left;
            banner.Children.Add(Space(badge,14,0,0,14));
            Body.Children.Add(Space(banner,0,0,0,12));
            Toggle("Dynamic island","Hover or click at the top of your screen for apps, media, volume and battery.",o.ShowIsland,x=>o.ShowIsland=x);
            Setting("Island surface","The accent follows your clock.",Choice(new[]{"Glass","Solid"},o.Glass?"Glass":"Solid",v=>o.Glass=v=="Glass"));
            Toggle("Floating app dock","Pin apps in App library. Keep your Windows taskbar available below the dock.",o.ShowDock,x=>o.ShowDock=x);
            Setting("Windows taskbar","Applies while the desktop runs. Some Windows builds ignore or reset the effect.",
                Choice(new[]{"Windows","Clear","Frost","Tint"},o.Taskbar,v=>o.Taskbar=v));
            Setting("App shortcuts","Use Ctrl+D to pin or unpin the selected app.",Btn("App library",()=>Command("apps")));
        }
        string PointerTint()
        {
            switch(cursorColor){
                case "Crimson":return "#FF284D";case "Ice":return "#5ECCFF";case "Lilac":return "#BE99FF";case "Mint":return "#2EE4BA";case "Gold":return "#FFBB37";
                default:return Tint;
            }
        }
        void Pointers()
        {
            string tint=PointerTint();
            var samples=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            string[] roles={"Arrow","Link","Text","Precision","Busy","Working","Blocked"};
            for(int i=0;i<roles.Length;i++){
                var image=new Image{Source=PointerKit.Preview(i,tint),Width=53,Height=53};
                var caption=Text(roles[i],13,"#EBDDE4",true);caption.HorizontalAlignment=HorizontalAlignment.Center;
                var group=Stack(image,Space(caption,0,15));group.Width=111;
                samples.Children.Add(group);
            }
            var tile=Box(samples);tile.Height=174;
            tile.Background=new LinearGradientBrush(Paint("#23232F").Color,ClockArt.Mix(ClockArt.Ink,ClockArt.Accent(tint),.16),37);
            Body.Children.Add(Space(tile,0,0,0,12));
            Setting("Color","Adaptive samples the current accent.",Choice(new[]{"Adaptive","Crimson","Ice","Lilac","Mint","Gold"},cursorColor,v=>cursorColor=v));
            Setting(style.PointersActive?"Custom pointers active":"Windows pointers","Applies seven roles for this session. Use Restore or exit to reload your Windows scheme.",
                Row(Btn("Restore",delegate{Say(style.SetPointers(null));Navigate(4);}),Space(Btn("Apply pointers",delegate{Say(style.SetPointers(tint));Navigate(4);},true),8)));
            Section("Save a set");
            Setting("32, 48 and 64 pixels","Export the set, then use the Pointers tab of Mouse Properties to save a permanent scheme.",Btn("Mouse Properties",()=>Process.Start("control.exe","main.cpl,,1")));
            Setting("Personalization","Change the size or system color of your Windows pointer.",Btn("Pointer settings",()=>Process.Start("ms-settings:easeofaccess-mousepointer")));
        }
        void ExportPointers()
        {
            using(var folder=new Forms.FolderBrowserDialog{Description="Where should VantaGlass create the new pointer folder?"}){
                if(folder.ShowDialog()!=Forms.DialogResult.OK)return;
                var dir=PointerKit.Export(folder.SelectedPath,PointerTint());
                Say("Exported seven pointers in "+dir+".");Process.Start("explorer.exe","\""+dir+"\"");
            }
        }
        async void ApplyLock(Scene s)
        {
            if(test || settingLock)return;
            lastPoster=s.Poster;settingLock=true;
            try{
                await Platform.SetLockPoster(s.Poster);
                Say("Windows accepted the "+s.Name+" lock image.");
            } catch(Exception){
                Say("Windows could not apply the image. Open Lock screen settings and choose the still manually.");
                if(o.SyncLock){o.SyncLock=false;Save();if(page==6)Navigate(6,true);}
            } finally {settingLock=false;}
        }
        bool ConfirmLock(string text)
        {
            return MessageBox.Show(win,text+" The picture stays after exit. Change it in Windows Personalization at any time.",
                "Change Windows lock screen",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;
        }
        void Settings()
        {
            Section("Performance");
            Setting("On battery","Half runs the video at half speed. Pause holds a frame.",Choice(new[]{"Normal","Half","Pause"},o.Battery,v=>o.Battery=v));
            Toggle("Pause behind apps","Save power when the desktop is covered or a full-screen app is active.",o.PauseCovered,x=>o.PauseCovered=x);
            Toggle("Still images only","Use each scene’s poster and skip video decoding.",o.AlwaysStill,x=>o.AlwaysStill=x);
            Setting("Wallpaper recovery","The player retries stalled playback. Reload if the picture looks wrong.",Btn("Reload",delegate{
                if(!o.Enabled){Say("Start desktop before reloading.");return;}
                player.Reload();Say("Wallpaper surface reloaded.");
            }));
            Section("Windows and shortcuts");
            Toggle("Start at sign-in","Open in the tray if the desktop was running. Turn this off before moving the app.",!test&&Platform.Login,x=>Platform.Login=x);
            Toggle("Global shortcuts","Ctrl + Alt with Space for wheel, P for play or pause, L for standby and I for island. Active while the desktop runs.",o.Keys,x=>o.Keys=x);
            Section("Standby and lock screen");
            Setting("Standby after inactivity (minutes)","Visual display only. Use Win + L to secure Windows.",Choice(new[]{"Off","5","10","15","30","60"},o.IdleMinutes==0?"Off":o.IdleMinutes.ToString(),v=>o.IdleMinutes=v=="Off"?0:int.Parse(v)));
            var s=Selection;
            Setting("Still image  /  "+s.Name,"Pick a scene on Wallpapers. Windows may restrict lock images.",
                Row(Btn("Preview",()=>Standby(s)),Space(Btn("Set lock image",delegate{if(ConfirmLock("Use "+s.Name+" as your Windows lock image?"))ApplyLock(s);}),8)));
            Toggle("Match lock screen","Use the active scene’s still when the desktop starts and when scenes change.",o.SyncLock,x=>{
                if(!x||ConfirmLock("Keep the Windows lock picture in sync with your desktop?"))o.SyncLock=x;
            });
            Setting("Windows Personalization","Change the lock image manually or choose Spotlight.",Btn("Lock screen settings",()=>Process.Start("ms-settings:lockscreen")));
            Section("Your data");
            Setting("Share a look","Save colors, widgets and a built-in scene schedule. Your tasks, files, pins and system settings stay private.",
                Row(Btn("Load look",LoadLook),Space(Btn("Save look",Share),8)));
            Setting("Local preferences","Tasks, app pins, scene paths and preferences stay on this PC.",Btn("Open folder",delegate{Directory.CreateDirectory(Store.Root);Process.Start("explorer.exe","\""+Store.Root+"\"");}));
        }
    }
}
