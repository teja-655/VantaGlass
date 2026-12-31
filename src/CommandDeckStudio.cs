using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        Window deckWindow;
        CommandDeck deckView;
        CommandDeckMedia deckMedia;
        bool deckEditing;
        int deckSlot;
        string deckKey;
        List<LaunchEntry> deckPins=new List<LaunchEntry>();

        // Pin keys are only matched against the local, verified launcher index.
        // A saved path never becomes an executable command in the dashboard.
        internal static List<LaunchEntry> ResolveDeckPins(Options o,IList<LaunchEntry> entries)
        {
            var matches=new List<LaunchEntry>();
            if(!o.DeckPins)return matches;
            foreach(string key in o.Pins.Distinct(LaunchCatalog.ById)){
                var app=entries.FirstOrDefault(item=>LaunchCatalog.ById.Equals(item.Key,key));
                if(app!=null)matches.Add(app);
                if(matches.Count==6)break;
            }
            return matches;
        }
        void ShowCommandDeck()
        {
            if(test||quitting||packBusy)return;
            if(standby!=null){Say("Exit standby to open the dashboard.");return;}
            if(deckWindow!=null){deckWindow.Activate();return;}
            deckEditing=false;deckSlot=0;
            var window=new Window{Title="VantaGlass  ·  Dashboard",AllowsTransparency=true,
                WindowStyle=WindowStyle.None,ShowInTaskbar=false,ShowActivated=true,Topmost=true,
                ResizeMode=ResizeMode.NoResize,UseLayoutRounding=true,WindowStartupLocation=WindowStartupLocation.Manual,
                Background=Brushes.Transparent};
            deckWindow=window;
            window.KeyDown+=delegate(object sender,KeyEventArgs args){
                if(args.Key!=Key.Escape)return;
                args.Handled=true;
                if(deckEditing){deckEditing=false;DrawCommandDeck("edit");}else CloseCommandDeck();
            };
            window.Deactivated+=delegate{if(window==deckWindow)CloseCommandDeck();};
            window.Closed+=delegate{if(window==deckWindow)ReleaseCommandDeck();};
            try{
                if(remote!=null&&remote.IsVisible)remote.Hide();
                LaunchCatalog.Updated+=DeckIndexReady;
                DrawCommandDeck(null);
                if(o.DeckPins&&o.Pins.Count>0)LaunchCatalog.Load(window.Dispatcher,false);
                window.Show();window.Activate();
            }catch(Exception e){
                CloseCommandDeck();Open();Say("Could not open the dashboard. "+e.Message);
            }
        }
        void DeckIndexReady()
        {
            if(deckWindow==null||quitting||deckEditing||!o.DeckPins||o.Pins.Count==0)return;
            var next=ResolveDeckPins(o,LaunchCatalog.Entries);
            if(!next.SequenceEqual(deckPins))DrawCommandDeck(null);
        }
        void ReleaseCommandDeck()
        {
            LaunchCatalog.Updated-=DeckIndexReady;
            if(deckMedia!=null)deckMedia.Dispose();
            deckMedia=null;deckView=null;deckWindow=null;deckPins.Clear();deckKey=null;
        }
        void CloseCommandDeck()
        {
            Window window=deckWindow;
            if(window==null)return;
            ReleaseCommandDeck();
            window.Close();
        }
        string CommandDeckKey(Scene scene)
        {
            return scene.Id+"|"+scene.Poster+"|"+scene.Name+"|"+o.Enabled+"|"+o.Wallpaper+"|"+o.AlwaysStill;
        }
        void DrawCommandDeck(string focus)
        {
            if(deckWindow==null||quitting)return;
            var old=Keyboard.FocusedElement as Button;
            if(focus==null && old!=null && deckWindow.IsKeyboardFocusWithin)focus=old.Tag as string;
            if(deckMedia!=null){deckMedia.Dispose();deckMedia=null;}
            var scene=Active;
            deckKey=CommandDeckKey(scene);
            deckPins=deckEditing?new List<LaunchEntry>():ResolveDeckPins(o,LaunchCatalog.Entries);
            foreach(var item in deckPins)LaunchCatalog.Request(deckWindow.Dispatcher,item);
            deckView=new CommandDeck(o,scene,Poster(scene),deckPins,DeckAction,deckEditing,deckSlot);
            deckWindow.Content=new Viewbox{Child=deckView,Stretch=Stretch.Uniform};
            if(!deckEditing)deckMedia=new CommandDeckMedia(deckView);
            TickCommandDeck();
            Button button;
            if(focus!=null&&deckView!=null&&deckView.Actions.TryGetValue(focus,out button)&&button.IsEnabled)
                button.Focus();
        }
        void TickCommandDeck()
        {
            if(deckWindow==null || deckView==null || quitting)return;
            if(standby!=null||packBusy){CloseCommandDeck();return;}
            if(deckKey!=CommandDeckKey(Active)){DrawCommandDeck(null);return;}
            var power=Forms.SystemInformation.PowerStatus;
            bool hasBattery=power.BatteryChargeStatus!=Forms.BatteryChargeStatus.Unknown&&
                (power.BatteryChargeStatus&Forms.BatteryChargeStatus.NoSystemBattery)==0&&
                power.BatteryLifePercent>=0&&power.BatteryLifePercent<=1;
            string powerText=hasBattery?Math.Round(power.BatteryLifePercent*100)+"%":
                power.PowerLineStatus==Forms.PowerLineStatus.Online?"AC":"—";
            deckView.Update(DateTime.Now,powerText,hasBattery?power.BatteryLifePercent:0,player.Status,
                paused,Countdown(),finish.HasValue,remaining>TimeSpan.Zero);
            if(deckMedia!=null)deckMedia.Tick();
            if(!deckView.IsMeasureValid || deckView.DesiredSize.Width==0)
                deckView.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            Rect bounds=CommandDeck.Place(SystemParameters.WorkArea,deckView.DesiredSize,o);
            if(bounds.IsEmpty)return;
            if(deckWindow.Width!=bounds.Width)deckWindow.Width=bounds.Width;
            if(deckWindow.Height!=bounds.Height)deckWindow.Height=bounds.Height;
            if(deckWindow.Left!=bounds.Left)deckWindow.Left=bounds.Left;
            if(deckWindow.Top!=bounds.Top)deckWindow.Top=bounds.Top;
        }
        static bool ChangeDeckLayout(Options opts,string key,ref int slot)
        {
            int i;
            if(key.StartsWith("slot-",StringComparison.Ordinal)&&Int32.TryParse(key.Substring(5),out i)&&i>=0&&i<5){
                slot=i;return true;
            }
            if(key.StartsWith("set-",StringComparison.Ordinal)&&Options.DeckTools.Contains(key.Substring(4)))
                opts.AssignDeck(slot,key.Substring(4));
            else if(key.StartsWith("tone-",StringComparison.Ordinal)&&Options.RemoteColors.Contains(key.Substring(5)))
                opts.DeckColor=key.Substring(5);
            else if(key.StartsWith("scale-",StringComparison.Ordinal)&&Options.RemoteSizes.Contains(key.Substring(6)))
                opts.DeckSize=key.Substring(6);
            else if(key.StartsWith("place-",StringComparison.Ordinal)&&Options.RemotePositions.Contains(key.Substring(6)))
                opts.DeckPosition=key.Substring(6);
            else if(key=="pins")opts.DeckPins=!opts.DeckPins;
            else if(key=="defaults"){
                opts.DeckColor="Crimson";opts.DeckPosition="Right";opts.DeckSize="Standard";
                opts.DeckPins=true;opts.DeckActions=Options.DeckTools.Take(5).ToArray();slot=0;
            }
            else return false;
            return true;
        }
        // Recheck on the click, not just on opening. A second player may have
        // appeared or a background command may have stopped our desktop.
        internal static string DeckPlaybackProblem(string key,Options settings,bool busy,bool other,bool available)
        {
            if(busy)return "Finish transferring your desktop first.";
            if(other)return "Exit the other wallpaper player in its tray, then try again.";
            bool active=settings.Enabled&&settings.Wallpaper;
            if(key=="activate"){
                if(active)return "Your VantaGlass wallpaper is already running.";
                if(!available)return "This file is missing. Open Gallery to choose another scene.";
            }else if(!active)return "Start your VantaGlass wallpaper first.";
            return null;
        }
        void DeckAction(string key)
        {
            if(test||deckWindow==null||quitting)return;
            try{
                if(key=="close"){CloseCommandDeck();return;}
                if(key=="edit"||key=="done"){
                    deckEditing=!deckEditing;
                    if(!deckEditing&&o.DeckPins&&o.Pins.Count>0)LaunchCatalog.Load(deckWindow.Dispatcher,false);
                    DrawCommandDeck("edit");return;
                }
                if(deckEditing){
                    if(ChangeDeckLayout(o,key,ref deckSlot)){
                        if(!key.StartsWith("slot-",StringComparison.Ordinal))Save();
                        DrawCommandDeck(key);
                    }
                    return;
                }
                if(key.StartsWith("track-",StringComparison.Ordinal)){
                    if(deckMedia!=null)deckMedia.Send(key);
                    return;
                }
                if(key.StartsWith("pin-",StringComparison.Ordinal)){
                    int pos;
                    if(Int32.TryParse(key.Substring(4),out pos)&&pos>=0&&pos<deckPins.Count){
                        var app=deckPins[pos];
                        if(!LaunchCatalog.Entries.Contains(app)||!o.Pins.Contains(app.Key,LaunchCatalog.ById)){
                            DeckIndexReady();return;
                        }
                        app.Open();CloseCommandDeck();
                    }
                    return;
                }
                if(key=="timer"||key=="reset"){
                    int oldPage=page;
                    SetTimer(key=="reset");
                    if(oldPage!=5)Navigate(oldPage,true);
                    TickCommandDeck();return;
                }
                if(key=="activate"||key=="pause"||key=="mute"||key=="next"||key=="previous"){
                    string problem=DeckPlaybackProblem(key,o,packBusy,Platform.OtherWallpaper(),key!="activate"||Active.Available);
                    if(problem!=null){
                        deckView.Notify(problem);TickCommandDeck();return;
                    }
                    if(key=="activate"){
                        CloseCommandDeck();
                        // Start through the same path as Home. Selecting the scene
                        // manually would mask the current playlist until tomorrow.
                        if(o.AlwaysStill)Open();
                        StartHome();
                        if(!o.Enabled||!o.Wallpaper)Open();
                        return;
                    }
                    deckView.Notify(null);Command(key);TickCommandDeck();
                    return;
                }
                CloseCommandDeck();
                if(key.StartsWith("tool-",StringComparison.Ordinal))key=key.Substring(5);
                switch(key){
                    case "browse":case "gallery":case "wallpapers":Open();Navigate(0);return;
                    case "tasks":case "focus":Open();Navigate(5);return;
                    case "schedule":Open();Navigate(1);return;
                    case "widgets":Open();Navigate(8);return;
                    case "windows":Open();Navigate(15);return;
                    case "player-apps":Command("apps");return;
                    case "island":shell.ToggleIsland(true);Say(shell.Status);return;
                    default:Command(key);return;
                }
            }catch(Exception){
                if(deckView!=null){deckView.Notify("Could not open this item. Check the app library.");TickCommandDeck();}
                else{Open();Say("Dashboard action unavailable. Refresh the app library and try again.");}
            }
        }
    }
}
