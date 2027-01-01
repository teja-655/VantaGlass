using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        string lockTab="Standby";
        void OpenLockTab(string tab)
        {
            lockTab=tab;
            Navigate(9);
        }
        void LockPage()
        {
            var scenes = Store.Library(o);
            var chosen = scenes.FirstOrDefault(x => x.Id == o.LockChoice);
            var scene = LockScene;
            var tabs=Row();
            foreach(string tab in new[]{"Standby","Windows","Screen saver"}){
                var button=Btn(tab=="Windows"?"Windows lock screen":tab,()=>OpenLockTab(tab),false,lockTab==tab);
                tabs.Children.Add(Space(button,0,0,8));
            }
            Body.Children.Add(Space(Pair(tabs,Text(lockTab=="Windows"?"PICTURES   /   WINDOWS":"VIDEO   /   BEFORE LOCK",11,mute,true)),0,0,0,12));
            if(lockTab=="Windows"){
                var header=Banner(scene,112);
                header.Children.Add(new Border{Background=Paint("#72130919")});
                var title=Text(scene.Name,21,ink,true);title.MaxWidth=560;
                var overview=Stack(Text("LOCK SCREEN SOURCE",11,"#FFADBA",true),Space(title,0,4),
                    Space(Text("Windows chooses the slide timing. Video plays in standby or the screen saver.",13,ink),0,5));
                header.Children.Add(Space(Pair(overview,Btn("Edit standby",()=>OpenLockTab("Standby"))),18,0,18));
                Body.Children.Add(Space(header,0,0,0,10));
                WindowsPictures(scene);
                return;
            }
            var sample = new StandbyArt(scene, o, Poster(scene)) { Width = 460, Height = 259 };
            bool onBattery;
            sample.Update(DateTime.Now, test?"86%   ·   Plugged in":LiveStandby.CurrentPower(out onBattery));
            sample.Clip = new RectangleGeometry(new Rect(0, 0, 460, 259), 12, 12);
            var tip = Text("Move the pointer or press a key to exit. Use Win + L to lock Windows.", 13, mute);
            tip.TextWrapping = TextWrapping.Wrap;
            bool live = !o.StillLock && scene.Video && scene.Available;
            string format = live ? "Silent video" : "Still image";
            var name = Text(scene.Name, 22, ink, true);
            name.ToolTip = scene.Name;
            var info = Stack(Text("STANDBY   /   PREVIEW", 11, "#FF9EB0", true),
                Space(name, 0, 8), Space(Text(format + "   ·   " + o.LockFace, 13, mute), 0, 4),
                Space(tip, 0, 17), Space(Row(Btn("Full screen", delegate { if (!test) { EndPreview(); Standby(scene); } }, true),
                    Space(MotionButton(sample,scene,live),7)),0,18));
            info.Width = 304;
            Body.Children.Add(Space(Box(Pair(sample, Space(info, 26, 0, 7))), 0, 0, 0, 12));

            if(lockTab=="Screen saver"){
                ScreenSaverPanel();
                Setting("Standby appearance","The saver uses the same clock, motion and scene. Windows controls activation and sign-in.",
                    Btn("Edit standby",()=>OpenLockTab("Standby")));
                return;
            }
            Setting("Scene source", o.FolderMode ? "Follow uses the schedule during folder playback." : "Choose one picture or video, or follow the active wallpaper.",
                Choice(new[] { "Follow", "Fixed" }, o.LockSource, value => {
                    o.LockSource = value;
                    if (value == "Fixed" && chosen == null) o.LockChoice = scenes[0].Id;
                }));
            if (o.LockSource == "Fixed")
            {
                var library = new WrapPanel();
                foreach (var item in scenes)
                {
                    var candidate = item;
                    var chip = Btn(candidate.Name, delegate { o.LockChoice = candidate.Id; Change(); }, false, candidate.Id == scene.Id);
                    var thumbnail = new Border { Width = 70, Height = 46, Background = Poster(candidate), CornerRadius = new CornerRadius(7) };
                    var description = Stack(Text(candidate.Name, 14, ink, true),
                        Space(Text(!candidate.Available ? "Missing file" : candidate.Video ? "Video" : "Picture", 12, mute), 0, 2));
                    description.Width = 158;
                    chip.Content = Row(thumbnail, Space(description, 12));
                    chip.Width = 275;
                    chip.Padding = new Thickness(9);
                    chip.ToolTip = candidate.Name;
                    library.Children.Add(Space(chip, 0, 0, 8, 8));
                }
                Body.Children.Add(library);
                Setting("Add another scene", "Import your own image or a video with a still cover from Wallpapers.",
                    Btn("Open Wallpapers", () => Navigate(0)));
            }
            Section("Decorative standby");
            Setting("Open after inactivity", "Minutes of inactivity while VantaGlass is running. Windows sleep and lock settings still apply.",
                Choice(new[] { "Off", "5", "10", "15", "30", "60" }, o.IdleMinutes == 0 ? "Off" : o.IdleMinutes.ToString(),
                    x => o.IdleMinutes = x == "Off" ? 0 : Int32.Parse(x)));
            Toggle("Play video scenes", "Silent loops follow your battery policy. Still images and unsupported videos use the cover.",
                !o.StillLock, x => o.StillLock = !x);
            Setting("Atmosphere", "Add motion over a photo or video in standby. Battery pause and AC-only mode stop all motion.",
                Choice(Options.Atmospheres, o.StandbyAtmosphere, x => o.StandbyAtmosphere = x));
            Setting("Clock layout", "The clock follows your 12- or 24-hour preference.",
                Choice(new[] { "Cinema", "Minimal", "Stack", "Classic" }, o.LockFace, x => o.LockFace = x));
            Track("Clock size", "Scales the time, date and battery together.", o.LockSize, 50, 200, 5, "%",
                x => o.LockSize = x, () => sample.Tune(o));
            Track("Dim background", "Darken the scene behind the clock.", o.LockShade, 0, 85, 1, "%",
                x => o.LockShade = x, () => sample.Tune(o));
            Toggle("Time", "Show the current local time.", o.LockTime, x => o.LockTime = x);
            Toggle("Date", "Show the local weekday and date.", o.LockDate, x => o.LockDate = x);
            Toggle("Battery", "Show remaining charge on laptops.", o.LockPower, x => o.LockPower = x);

        }

        void WindowsPictures(Scene scene)
        {
            var chooseFrame = Btn("Choose frame", delegate { if (!test) EditLockFrames(scene); }, true);
            chooseFrame.IsEnabled = scene.Video && scene.Available;
            Setting("Windows lock picture & slideshow", chooseFrame.IsEnabled ?
                "Choose a video frame or export 12 pictures for Windows Slideshow. Video plays before lock." :
                "Choose a local video to extract frames. For this scene, use the still image controls below.", chooseFrame);


            AlbumPanel();
            Section("Windows lock screen");
            bool poster = File.Exists(scene.Poster);
            var apply = Btn("Set lock image", delegate {
                if (!test && ConfirmLock("Use the still from " + scene.Name + " as the Windows lock picture?")) ApplyLock(scene);
            });
            apply.IsEnabled = poster && !o.LockAlbumEnabled;
            Setting("Windows still image", o.LockAlbumEnabled ? "Turn off automatic slideshow updates before setting a single picture." : poster ? "Only the scene’s cover is applied. Windows controls its clock, sign-in and security." :
                "This scene’s cover is missing. Choose a scene with a local image.", apply);
            Toggle("Sync the Windows picture", "Update the lock picture when this source changes while the desktop runs. Turning sync off leaves the last picture in place.",
                o.SyncLock, x => {
                    if (!x) { o.SyncLock = false; return; }
                    if (!poster) { Say("Choose a scene with an available cover before starting sync."); return; }
                    if (!test && ConfirmLock("Let VantaGlass update your Windows lock picture when the selected source changes?" +
                        (o.LockAlbumEnabled ? " This stops automatic slideshow updates." : ""))) {
                        o.LockAlbumEnabled = false;
                        o.SyncLock = true;
                    }
                });
            Setting("Windows Personalization", "To use exported pictures, turn sync off and choose Slideshow in Windows. Add the exported folder.",
                Btn("Lock screen settings", delegate { if (!test) Process.Start("ms-settings:lockscreen"); }));
        }
    }
}
