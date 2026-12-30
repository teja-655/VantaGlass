using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class DashboardChecks
    {
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(ok,step)=>{
                if(!ok)throw new InvalidOperationException("Quick controls failed "+step);
                count++;
            };
            var o=new Options();
            check(!o.ShowDashboard&&o.DashboardSource=="Wallpaper","opt in");
            o.DashboardFirst="bad";o.DashboardSecond=null;o.DashboardSize="tiny";
            o.DashboardAnchor=null;o.DashboardColor="bad";o.DashboardSource="";
            o.ValidateDashboard();
            check(o.DashboardFirst=="Focus"&&o.DashboardSecond=="Apps"&&o.DashboardSize=="Standard"&&
                o.DashboardAnchor=="Right"&&o.DashboardColor=="Crimson"&&o.DashboardSource=="Wallpaper","defaults");
            o.AssignRemote(false,"Focus");
            check(o.DashboardFirst=="Apps"&&o.DashboardSecond=="Focus","swap");
            o.AssignRemote(true,"outside");
            check(o.DashboardFirst=="Apps","unknown action");
            var movie=new Scene{FileName="preview.mp4",Name="Sunset",Accent="#A0EDFF"};
            var still=new Scene{FileName="preview.png",Name="Snow"};
            var gif=new Scene{FileName="preview.gif",Name="Snowfall"};
            var off=new DashboardCard(o,movie,false,delegate{});
            check(off.KeysByAction.ContainsKey("track-toggle")&&!off.KeysByAction.ContainsKey("next"),"desktop off");
            o.Enabled=true;
            var photo=new DashboardCard(o,still,false,delegate{});
            check(photo.KeysByAction.ContainsKey("wallpapers")&&photo.KeysByAction.ContainsKey("audio")&&
                !photo.KeysByAction.ContainsKey("pause")&&!photo.KeysByAction.ContainsKey("mute"),"static controls");
            var anim=new DashboardCard(o,gif,false,delegate{});
            check(anim.KeysByAction.ContainsKey("pause")&&!anim.KeysByAction.ContainsKey("mute"),"GIF controls");
            o.AlwaysStill=true;
            check(!new DashboardCard(o,movie,false,delegate{}).KeysByAction.ContainsKey("pause"),"poster mode");
            o.AlwaysStill=false;
            foreach(bool media in new[]{true,false})
            foreach(string color in Options.RemoteColors){
                o.DashboardColor=color;
                string action="";
                var card=new DashboardCard(o,movie,media,key=>action=key);
                var now=new DateTime(2026,1,1,13,14,0);
                card.Update(o,now,movie.Name,"Playing",false,"");
                card.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                var size=card.DesiredSize;
                check(size.Width<=340&&size.Height<=145,"compact layout");
                card.Arrange(new Rect(size));card.UpdateLayout();
                var bmp=new RenderTargetBitmap(340,145,96,96,PixelFormats.Pbgra32);
                bmp.Render(card);
                var pixels=new byte[bmp.PixelWidth*bmp.PixelHeight*4];
                bmp.CopyPixels(pixels,bmp.PixelWidth*4,0);
                check(pixels[3]==0&&pixels[(bmp.PixelWidth*60+90)*4+3]>200,"rounded glass");
                check(card.KeysByAction.Count==9,"button count");
                foreach(var pair in card.KeysByAction){
                    var button=pair.Value;
                    action=null;button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
                    check(action==pair.Key&&button.IsEnabled&&button.Focusable&&
                        !String.IsNullOrEmpty(AutomationProperties.GetName(button))&&button.ToolTip!=null,"action "+pair.Key);
                }
                if(!media){
                    o.Muted=false;
                    card.Update(o,now,movie.Name,"Paused",true,"05:00");
                    check(AutomationProperties.GetName(card.KeysByAction["pause"])=="Resume wallpaper"&&
                        AutomationProperties.GetName(card.KeysByAction["mute"])=="Mute wallpaper audio","live state");
                }
            }
            check(Studio.RemoteCommand("track-previous")==12&&Studio.RemoteCommand("track-next")==11&&
                Studio.RemoteCommand("track-toggle")==14&&Studio.RemoteCommand("system-mute")==8&&
                Studio.RemoteCommand("pause")==0&&Studio.RemoteCommand("mute")==0,"separate audio controls");
            foreach(string anchor in Options.RemotePositions)
            foreach(string scale in Options.RemoteSizes)
            foreach(var work in new[]{new Rect(-120,23,1920,1020),new Rect(50,-430,200,97)}){
                o.DashboardAnchor=anchor;o.DashboardSize=scale;o.ShowDock=false;
                var plain=DashboardCard.Place(work,new Size(323,124),o);
                o.ShowDock=true;
                var raised=DashboardCard.Place(work,new Size(323,124),o);
                check(work.Contains(raised)&&work.Contains(plain)&&raised.Bottom<plain.Bottom,"work area "+anchor+" "+scale);
                if(work.Width>1000)
                    check(anchor=="Left"?raised.Left==work.Left+16:anchor=="Right"?
                        Math.Abs(raised.Right-work.Right+16)<.01:Math.Abs(raised.Left+(raised.Width-work.Width)/2-work.Left)<.01,
                        "alignment "+anchor);
            }
            check(DashboardCard.Place(Rect.Empty,new Size(100,40),o).IsEmpty,"display change");
            using(var editor=new Studio(new Options(),true))editor.CheckDashboardEditor(check);
            return count;
        }
    }

    internal sealed partial class Studio
    {
        internal void CheckDashboardEditor(Action<bool,string> check)
        {
            if(!test)throw new InvalidOperationException("Requires test mode");
            Navigate(7);
            TestClick("Open remote");
            check(remote==null&&!o.ShowDashboard,"no window in test mode");
            TestClick("Keep quick controls on desktop");
            check(o.ShowDashboard,"pin");
            TestClick("Unpin quick controls");
            check(!o.ShowDashboard,"unpin");
            TestClick("Customize quick controls");
            check(remoteEditor,"expand");
            foreach(string value in Options.RemoteColors){
                TestClick("Quick controls color "+value);
                check(o.DashboardColor==value,"color "+value);
            }
            foreach(string value in Options.RemotePositions){
                TestClick("Quick controls position "+value);
                check(o.DashboardAnchor==value,"position "+value);
            }
            foreach(string value in Options.RemoteSizes){
                TestClick("Quick controls size "+value);
                check(o.DashboardSize==value,"size "+value);
            }
            foreach(string value in Options.RemoteSources){
                TestClick("Quick controls source "+value);
                check(o.DashboardSource==value,"source "+value);
            }
            foreach(string value in Options.RemoteTools){
                TestClick("Quick controls first "+value);
                check(o.DashboardFirst==value&&o.DashboardSecond!=value,"first "+value);
                TestClick("Quick controls second "+value);
                check(o.DashboardSecond==value&&o.DashboardFirst!=value,"second "+value);
            }
            TestClick("Finish quick controls");
            check(!remoteEditor&&remote==null&&!win.IsVisible,"collapse");
        }
    }
}
