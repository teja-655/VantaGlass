using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class CommandDeckChecks
    {
        static Size Layout(CommandDeck view)
        {
            view.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            var size=view.DesiredSize;view.Arrange(new Rect(size));view.UpdateLayout();return size;
        }
        static RenderTargetBitmap Render(CommandDeck view)
        {
            var size=Layout(view);
            var frame=new RenderTargetBitmap((int)Math.Ceiling(size.Width),(int)Math.Ceiling(size.Height),96,96,PixelFormats.Pbgra32);
            frame.Render(view);return frame;
        }
        static void Save(RenderTargetBitmap frame,string name)
        {
            string folder=Path.Combine(Environment.CurrentDirectory,"docs");
            Directory.CreateDirectory(folder);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(frame));
            using(var file=File.Create(Path.Combine(folder,name+".png")))png.Save(file);
        }
        internal static int Run(bool render)
        {
            int count=0;
            Action<bool,string> check=(ok,detail)=>{
                if(!ok)throw new InvalidOperationException("Dashboard failed "+detail);
                count++;
            };
            var prefs=new Options();
            string[] transport={"pause","next","previous","mute"};
            var fresh=new Options();
            check(Studio.DeckPlaybackProblem("activate",fresh,false,false,true)==null,"fresh desktop may start");
            check(Studio.DeckPlaybackProblem("activate",fresh,false,true,true)!=null &&
                  Studio.DeckPlaybackProblem("activate",fresh,false,false,false)!=null &&
                  Studio.DeckPlaybackProblem("activate",fresh,true,false,true)!=null &&
                  !fresh.Enabled && fresh.Override=="","blocked start leaves preferences alone");
            fresh.Enabled=true;fresh.Wallpaper=false;
            check(Studio.DeckPlaybackProblem("activate",fresh,false,false,true)==null &&
                  transport.All(k=>Studio.DeckPlaybackProblem(k,fresh,false,false,true)!=null),"widgets-only startup");
            fresh.Wallpaper=true;
            check(Studio.DeckPlaybackProblem("activate",fresh,false,false,true)!=null &&
                  transport.All(k=>Studio.DeckPlaybackProblem(k,fresh,false,false,true)==null &&
                    Studio.DeckPlaybackProblem(k,fresh,false,true,true)!=null),"no restart or competing edits");
            check(new[]{"litewallpaper.runtime.exe","org.LivelyWallpaper!App","wallpaper64.exe","VantaGlass",""}
                    .All(id=>!CommandDeckMedia.AcceptMedia(id)) && CommandDeckMedia.AcceptMedia("MusicPlayer.exe"),
                "wallpaper sessions excluded from Windows media");
            prefs.DeckActions=null;prefs.DeckPosition="middle";prefs.DeckColor="rogue";prefs.DeckSize="zero";
            prefs.ValidateDashboard();
            check(prefs.DeckPosition=="Right"&&prefs.DeckColor=="Crimson"&&prefs.DeckSize=="Standard"&&
                prefs.DeckActions.SequenceEqual(Options.DeckTools.Take(5)),"safe defaults");
            prefs.DeckActions[0]="outside.exe";prefs.ValidateDeck();
            check(prefs.DeckActions[0]=="apps","reject executable key");
            prefs.DeckActions[1]="apps";prefs.ValidateDeck();
            check(prefs.DeckActions[1]=="files","duplicate shortcut");
            prefs.AssignDeck(0,"files");prefs.AssignDeck(2,"unknown");prefs.AssignDeck(-1,"apps");
            check(prefs.DeckActions[0]=="files"&&prefs.DeckActions[1]=="apps"&&prefs.DeckActions[2]=="clock","swap and validate");
            prefs.DeckActions=Options.DeckTools.Take(5).ToArray();
            var catalog=Enumerable.Range(0,8).Select(i=>new LaunchEntry("test"+i,"App "+i,"Synthetic")).ToList();
            prefs.Pins.AddRange(new[]{"missing.exe","TEST1","test0","test1"});
            prefs.Pins.AddRange(catalog.Select(c=>c.Key));
            var pins=Studio.ResolveDeckPins(prefs,catalog);
            check(pins.Count==6&&pins[0]==catalog[1]&&pins[1]==catalog[0]&&pins.Distinct().Count()==6,"only indexed unique pins");
            prefs.DeckPins=false;
            check(Studio.ResolveDeckPins(prefs,catalog).Count==0,"hidden pins");
            prefs.DeckPins=true;
            var scene=Store.Library(prefs).First(x=>x.Id=="eclipse");
            var photo=Store.Library(prefs).First(x=>x.Id=="crossing");
            var art=new ImageBrush(BitmapFrame.Create(new Uri(scene.Poster),BitmapCreateOptions.IgnoreImageCache,BitmapCacheOption.OnLoad)){Stretch=Stretch.UniformToFill};
            var now=new DateTime(2026,1,20,21,34,0);
            string action=null;
            Action<string> invoke=key=>action=key;
            var off=new CommandDeck(prefs,scene,art,null,invoke,false,0);
            check(off.Actions.ContainsKey("activate")&&!off.Actions.ContainsKey("pause"),"wallpaper off");
            check(off.Actions["player-apps"].IsVisible==false && off.Actions["player-apps"].Visibility==Visibility.Visible &&
                !off.Actions["track-next"].IsEnabled,"empty media launches library");
            prefs.Enabled=true;
            var card=new CommandDeck(prefs,scene,art,pins,invoke,false,0);
            card.Update(now,"100%",1,"Playing",false,"25:00",false,false);
            check(!card.Actions["reset"].IsEnabled,"disabled idle reset");
            card.Media("A studio sample","Demo media",true,true,false,true);
            check(!card.Actions["track-previous"].IsEnabled&&card.Actions["track-next"].IsEnabled&&
                card.Actions["player-apps"].Visibility==Visibility.Collapsed,"transport capabilities");
            card.Media("A studio sample","Demo media",true,true,true,true);
            card.Update(now,"73%",.73,"Playing",true,"18:43",true,false);
            check(AutomationProperties.GetName(card.Actions["timer"])=="Pause focus"&&
                AutomationProperties.GetName(card.Actions["pause"])=="Resume wallpaper","live focus and playback");
            var bitmap=Render(card);
            check(bitmap.PixelWidth==458&&bitmap.PixelHeight<600&&bitmap.PixelHeight>=460,"compact layout");
            var bytes=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];bitmap.CopyPixels(bytes,bitmap.PixelWidth*4,0);
            check(bytes[3]==0&&bytes[(bitmap.PixelWidth*75+100)*4+3]>192,"translucent rounded panel");
            foreach(bool still in new[]{false,true}){
                prefs.AlwaysStill=still;
                var item=new CommandDeck(prefs,still?scene:photo,art,null,invoke,false,0);
                check(!item.Actions.ContainsKey("pause")&&item.Actions.ContainsKey("gallery")&&!item.Actions.ContainsKey("mute"),"poster controls");
            }
            prefs.AlwaysStill=false;
            var edit=new CommandDeck(prefs,scene,art,null,invoke,true,1);
            edit.Update(now,"73%",.73,"Playing",false,"25:00",false,false);
            foreach(var panel in new[]{off,card,edit}){
                var size=Layout(panel);
                foreach(var item in panel.Actions){
                    Button b=item.Value;
                    if(!b.IsEnabled||b.Visibility!=Visibility.Visible)continue;
                    action="";b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
                    check(action==item.Key&&b.ToolTip!=null&&b.Focusable&&AutomationProperties.GetName(b)!="","action "+item.Key);
                    Point p=b.TranslatePoint(new Point(),panel);
                    check(p.X>=0&&p.Y>=0&&p.X+b.ActualWidth<=size.Width+.01&&p.Y+b.ActualHeight<=size.Height+.01,"bounds "+item.Key);
                }
            }
            if(render){
                var shot=new CommandDeck(prefs,scene,art,null,invoke,false,0);
                shot.Update(now,"73%",.73,"Playing   ·   1080p",false,"18:43",true,false);
                shot.Media("After midnight","Sample media",true,true,true,true);
                Save(Render(shot),"dashboard");
                Save(Render(edit),"dashboard-edit");
            }
            Studio.CheckDeckEditor(edit,prefs,check);
            foreach(string anchor in Options.RemotePositions)
            foreach(string scale in Options.RemoteSizes)
            foreach(Rect area in new[]{new Rect(0,0,1366,718),new Rect(-220,-12,120,120),new Rect(-200,30,785,500)}){
                prefs.DeckPosition=anchor;prefs.DeckSize=scale;prefs.ShowDock=true;
                Rect placed=CommandDeck.Place(area,edit.DesiredSize,prefs);
                check(area.Contains(placed)&&placed.Width>0&&placed.Height>0,"fit "+anchor+" "+scale);
            }
            check(CommandDeck.Place(Rect.Empty,card.DesiredSize,prefs).IsEmpty,"missing display");
            return count;
        }
    }
    internal sealed partial class Studio
    {
        internal static void CheckDeckEditor(CommandDeck view,Options prefs,Action<bool,string> check)
        {
            int slot=0;
            foreach(string k in view.Actions.Keys){
                if(k=="edit"||k=="close"||k=="done")continue;
                check(ChangeDeckLayout(prefs,k,ref slot),"editor "+k);
                if(k.StartsWith("slot-"))check(slot.ToString()==k.Substring(5),"slot");
                if(k.StartsWith("set-"))check(prefs.DeckActions[slot]==k.Substring(4)&&prefs.DeckActions.Distinct().Count()==5,"action swap");
                if(k.StartsWith("tone-"))check(prefs.DeckColor==k.Substring(5),"tone");
                if(k.StartsWith("place-"))check(prefs.DeckPosition==k.Substring(6),"anchor");
                if(k.StartsWith("scale-"))check(prefs.DeckSize==k.Substring(6),"scale");
            }
            check(!ChangeDeckLayout(prefs,"set-any.exe",ref slot)&&!ChangeDeckLayout(prefs,"slot-10",ref slot),"unknown action");
            ChangeDeckLayout(prefs,"defaults",ref slot);
            check(prefs.DeckActions.SequenceEqual(Options.DeckTools.Take(5))&&prefs.DeckColor=="Crimson"&&prefs.DeckPins,"restore");
        }
    }
}
