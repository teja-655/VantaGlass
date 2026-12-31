using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        Window remote;
        DashboardCard remoteCard;
        string remoteScene;
        DateTime remoteExpiry,requestedRemoteUntil;
        bool remoteEditor, remoteMedia, remoteTransient;

        // Let the Windows shell route standard media commands from our own window.
        [DllImport("user32.dll",EntryPoint="DefWindowProcW")]
        static extern IntPtr RemoteWindowProc(IntPtr handle,uint message,IntPtr from,IntPtr data);
        internal static int RemoteCommand(string key)
        {
            switch(key){
                case "track-previous":return 12;
                case "track-toggle":return 14;
                case "track-next":return 11;
                case "system-mute":return 8;
                default:return 0;
            }
        }
        void DashboardAction(string key)
        {
            if(test||quitting||remote==null)return;
            TouchDashboard();
            int media=RemoteCommand(key);
            if(media!=0){
                IntPtr h=new WindowInteropHelper(remote).Handle;
                RemoteWindowProc(h,0x0319,h,new IntPtr(media<<16));
                return;
            }
            switch(key){
                case "close":DismissDashboard();return;
                case "source":
                    if(!o.Enabled||!o.Wallpaper){
                        Open();Navigate(o.Wallpaper?0:6);
                        Say("Start the desktop with wallpaper playback on to control your scenes.");return;
                    }
                    remoteMedia=!remoteMedia;RefreshDashboard();return;
                case "wallpapers":Open();Navigate(0);return;
                case "audio":Open();Navigate(11);return;
                default:Command(key);DashboardTick();return;
            }
        }
        void TouchDashboard(){remoteExpiry=DateTime.UtcNow.AddSeconds(15);}
        void DismissDashboard()
        {
            bool unpin=!remoteTransient&&o.ShowDashboard;
            CloseDashboard();
            if(!unpin)return;
            o.ShowDashboard=false;Save();
            if(page==7)Navigate(page,true);
        }
        void CloseDashboard()
        {
            Window window=remote;
            remote=null;remoteCard=null;remoteTransient=false;requestedRemoteUntil=DateTime.MinValue;
            if(window!=null)window.Close();
        }
        void OpenDashboard()
        {
            if(test||quitting)return;
            remoteTransient=!(o.Enabled&&o.ShowDashboard);
            TouchDashboard();
            requestedRemoteUntil=remoteExpiry;
            RefreshDashboard();
            if(remote!=null&&remote.IsVisible){
                remote.Activate();
                remoteCard.KeysByAction["source"].Focus();
                Say(remoteTransient?"Quick controls open. Press Esc to close or move away for 15 seconds.":"Quick controls pinned to desktop.");
            }else Say("Quick controls hidden while the screen is busy. Leave full screen or standby to try again.");
        }
        void RefreshDashboard()
        {
            if(test||quitting)return;
            if(!remoteTransient&&!(o.Enabled&&o.ShowDashboard)){CloseDashboard();return;}
            o.ValidateDashboard();
            if(remote==null){
                remoteMedia=o.DashboardSource=="Windows media";
                remote=new Window{
                    Title="VantaGlass  ·  Quick controls",ShowInTaskbar=false,ShowActivated=false,
                    Topmost=true,ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,
                    Background=Brushes.Transparent,AllowsTransparency=true,UseLayoutRounding=true,
                    WindowStartupLocation=WindowStartupLocation.Manual
                };
                remote.MouseLeave+=delegate{TouchDashboard();};
                remote.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                    TouchDashboard();
                    if(e.Key==Key.Escape){e.Handled=true;DismissDashboard();}
                };
                remote.Closed+=delegate(object sender,EventArgs e){
                    if(sender==remote){remote=null;DismissDashboard();}
                };
            }
            var old=Keyboard.FocusedElement as Button;
            string focus=remote.IsKeyboardFocusWithin&&old!=null?old.Tag as string:null;
            var scene=Active;
            remoteScene=scene.Name;
            remoteCard=new DashboardCard(o,scene,remoteMedia,DashboardAction);
            remoteCard.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            remote.Content=new Viewbox{Child=remoteCard,Stretch=Stretch.Uniform};
            DashboardTick();
            if(focus!=null&&remote!=null&&remote.IsVisible){
                Button target;
                if(!remoteCard.KeysByAction.TryGetValue(focus,out target))target=remoteCard.KeysByAction["source"];
                target.Focus();
            }
        }
        void DashboardTick()
        {
            TickCommandDeck();
            // Reuse the studio pulse. No worker, polling timer or player when closed.
            if(remote==null||remoteCard==null||quitting)return;
            if(remoteTransient&&!remote.IsMouseOver&&DateTime.UtcNow>=remoteExpiry){CloseDashboard();return;}
            Rect bounds=DashboardCard.Place(SystemParameters.WorkArea,remoteCard.DesiredSize,o);
            if(deckWindow!=null||bounds.IsEmpty||standby!=null||(Foreground.Full() && DateTime.UtcNow>=requestedRemoteUntil)){
                if(remote.IsVisible)remote.Hide();
                return;
            }
            if(remote.Width!=bounds.Width)remote.Width=bounds.Width;
            if(remote.Height!=bounds.Height)remote.Height=bounds.Height;
            if(remote.Left!=bounds.Left)remote.Left=bounds.Left;
            if(remote.Top!=bounds.Top)remote.Top=bounds.Top;
            remoteCard.Update(o,DateTime.Now,remoteScene,player.Status,paused,finish.HasValue?Countdown():"");
            if(!remote.IsVisible)remote.Show();
        }
        void SaveDashboard()
        {
            o.ValidateDashboard();Save();RefreshDashboard();Navigate(page,true);
        }
        StackPanel RemoteChoice(string name,string[] values,string selected,Action<string> select)
        {
            var line=Row();
            foreach(string value in values){
                var b=Btn(value,delegate{select(value);SaveDashboard();},false,selected==value);
                b.Padding=new Thickness(10,7,10,7);
                AutomationProperties.SetName(b,"Quick controls "+name+" "+value);
                line.Children.Add(Space(b,4));
            }
            return line;
        }
        void DashboardSettings()
        {
            o.ValidateDashboard();
            Setting("Dashboard","Play scenes, control media, start focus and open pinned apps. Use the pencil to customize your shortcuts.",
                Btn("Open dashboard",ShowCommandDeck,true));
            Section("Quick controls");
            var pin=Btn(o.ShowDashboard?"Unpin":"Keep on desktop",delegate{
                o.ShowDashboard=!o.ShowDashboard;remoteTransient=false;SaveDashboard();
            },false,o.ShowDashboard);
            AutomationProperties.SetName(pin,o.ShowDashboard?"Unpin quick controls":"Keep quick controls on desktop");
            var edit=Btn(remoteEditor?"Done":"Customize",delegate{remoteEditor=!remoteEditor;Navigate(page,true);});
            AutomationProperties.SetName(edit,remoteEditor?"Finish quick controls":"Customize quick controls");
            Setting("Playback remote",o.ShowDashboard?"Pinned while the desktop runs. Close the remote to unpin.":
                "Closes after 15 seconds away or Esc. Switch players with the source button.",
                Row(Btn("Open remote",OpenDashboard,true),Space(pin,7),Space(edit,7)));
            if(!remoteEditor)return;
            var scene=Active;
            var preview=new DashboardCard(o,scene,o.DashboardSource=="Windows media",delegate{});
            preview.Update(o,DateTime.Now,scene.Name,player.Status,paused,"");
            preview.IsHitTestVisible=false;preview.IsEnabled=false;
            var banner=Banner(scene,175);
            banner.Children.Add(new Viewbox{Child=preview,Height=o.DashboardSize=="Large"?147:o.DashboardSize=="Small"?102:122,
                Margin=new Thickness(15,0,15,0),HorizontalAlignment=o.DashboardAnchor=="Left"?HorizontalAlignment.Left:
                o.DashboardAnchor=="Center"?HorizontalAlignment.Center:HorizontalAlignment.Right});
            Body.Children.Add(Space(banner,0,0,0,9));
            Setting("Initial source","Uses Windows media while wallpaper playback is off. Player support varies.",
                RemoteChoice("source",Options.RemoteSources,o.DashboardSource,v=>{o.DashboardSource=v;remoteMedia=v=="Windows media";}));
            Setting("Remote color","Scene follows the active wallpaper accent.",
                RemoteChoice("color",Options.RemoteColors,o.DashboardColor,v=>o.DashboardColor=v));
            Setting("Remote position","Above the taskbar on the primary display.",
                RemoteChoice("position",Options.RemotePositions,o.DashboardAnchor,v=>o.DashboardAnchor=v));
            Setting("Remote size","Fits inside the available work area.",
                RemoteChoice("size",Options.RemoteSizes,o.DashboardSize,v=>o.DashboardSize=v));
            Setting("First shortcut","Choosing the other shortcut swaps them.",
                RemoteChoice("first",Options.RemoteTools,o.DashboardFirst,v=>o.AssignRemote(true,v)));
            Setting("Second shortcut","The rightmost button.",
                RemoteChoice("second",Options.RemoteTools,o.DashboardSecond,v=>o.AssignRemote(false,v)));
        }
    }
}
