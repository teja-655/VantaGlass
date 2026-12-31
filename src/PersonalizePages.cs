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
        async void ApplyLock(Scene s)
        {
            if(test || settingLock)return;
            lastPoster=s.Poster;settingLock=true;
            try{
                await Platform.SetLockPoster(s.Poster);
                Say("Windows accepted the "+s.Name+" lock image.");
            } catch(Exception){
                Say("Windows could not apply the image. Open Lock screen settings and choose the still manually.");
                if(o.SyncLock){o.SyncLock=false;Save();if(page==9)Navigate(9,true);}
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
            Toggle("Wallpaper player","Turn this off to use the clock, widgets and dock over your existing wallpaper.",o.Wallpaper,x=>{
                if(x && o.Enabled && Platform.OtherWallpaper()){Say("Close the other wallpaper player first.");return;}
                o.Wallpaper=x;
            });
            Setting("On battery","Half runs the video at half speed. Pause holds a frame.",Choice(new[]{"Normal","Half","Pause"},o.Battery,v=>o.Battery=v));
            Toggle("Pause behind apps","Save power when the desktop is covered or a full-screen app is active.",o.PauseCovered,x=>o.PauseCovered=x);
            Toggle("Still images only","Use each scene’s poster and skip video decoding.",o.AlwaysStill,x=>o.AlwaysStill=x);
            Setting("Wallpaper recovery","The player retries stalled playback. Reload if the picture looks wrong.",Btn("Reload",delegate{
                if(!o.Enabled){Say("Start desktop before reloading.");return;}
                player.Reload();foreach(var engine in extras)engine.Reload();Say("Wallpaper surface reloaded.");
            }));
            Section("Windows and shortcuts");
            Toggle("Start at sign-in",!test&&Platform.PreviousLogin?"Another VantaGlass file is registered. Turn this on to use this copy at sign-in.":"Open in the tray if the desktop was running. Turn this off before moving the app.",!test&&Platform.Login,x=>{if(!test)Platform.Login=x;});
            Toggle("Global shortcuts","Ctrl + Alt with D for Dashboard, Space for wheel, P for pause, M for mute, Left or Right to change scene, I for island, A for apps, F for focus, V for Studio, L for standby.",o.Keys,x=>o.Keys=x);
            Setting("Lock and standby","Select a separate scene and a full-screen clock style.",Btn("Customize",()=>Navigate(9)));
            Section("Your data");
            Setting("Share a look","Save colors, widgets and a built-in scene schedule. Your tasks, files, pins and system settings stay private.",
                Row(Btn("Load look",LoadLook),Space(Btn("Save look",Share),8)));
            Setting("Local preferences","Tasks, app pins, scene paths and preferences stay on this PC.",Btn("Open folder",delegate{Directory.CreateDirectory(Store.Root);Process.Start("explorer.exe","\""+Store.Root+"\"");}));
        }
    }
}
