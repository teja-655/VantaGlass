using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace VantaGlass
{
    internal static class DesktopChecks
    {
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(pass,detail)=>{if(!pass)throw new Exception("Desktop setup - "+detail);count++;};
            var at=new DateTime(2026,12,30,9,0,0);
            var options=new Options();
            check(!options.Enabled&&!options.RunEdges&&!options.ShowDock&&!options.ShowDashboard,"clean startup");
            options.PlayScene("eclipse",at);
            check(options.Enabled&&options.Wallpaper&&options.ShowClock&&options.ShowIsland,"one action starts the scene");
            check(options.Selected=="eclipse"&&options.At(at)=="eclipse"&&options.Until==at.Date.AddHours(20).Ticks,"until next boundary");
            options.PlayScene("sakura",at);
            check(options.Selected=="sakura"&&options.At(at)=="sakura"&&!options.ShowDock&&!options.RunEdges,"switch without a new layer");
            foreach(bool bar in new[]{true,false}){
                var raw=new Map{{"schema",1},{"style",bar?"islands":"bento"},{"enabled",true},{"opacity",0},
                    {"corner_radius",bar?0:28},{"win11_xaml_tap",true},{"keep",42}};
                if(bar)raw["rim_intensity"]=36;else raw["size"]="compact";
                var names=bar?LiteDesktop.Bars:LiteDesktop.Menus;
                foreach(var name in names){
                    var next=LiteDesktop.Edit(raw,bar,name,40,16,45,"Wide");
                    check(LiteDesktop.Label(next,bar)==name && LiteDesktop.Number(next,"opacity",-1,100)==40,name+" fields");
                    check(LiteDesktop.Field(next,"keep")=="42" && (int)raw["opacity"]==0,name+" preserved");
                    var saved=LiteDesktop.Json().Deserialize<Map>(LiteDesktop.Json().Serialize(next));
                    check(LiteDesktop.Matches(saved,next,bar),name+" round trip");
                    saved["keep"]=24;
                    var restored=LiteDesktop.Reverse(saved,raw,next,bar);
                    check(LiteDesktop.Matches(restored,raw,bar)&&(int)restored["keep"]==24,name+" undo");
                    saved["opacity"]=18;
                    bool refused=false;
                    try{LiteDesktop.Reverse(saved,raw,next,bar);}catch(InvalidOperationException){refused=true;}
                    check(refused,name+" preserve another edit");
                }
                bool blocked=false;
                try{LiteDesktop.Edit(raw,bar,"Unrecognized",0,0,0,"Compact");}catch(InvalidDataException){blocked=true;}
                check(blocked,"reject unknown theme");
            }
            check(Studio.OfficialDigest.Length==64 && Studio.OfficialDigest.All(Uri.IsHexDigit),"setup digest");
            check(!Studio.VerifySetup(Path.Combine(Store.Media,"Crimson-Eclipse.png")),"wrong file fails");
            return count;
        }
    }

    internal sealed partial class Studio
    {
        void TestDesktopSetup()
        {
            simulateNewInstall=true;
            TestPage(17);
            TestAssert(TestFind<Button>("Get Lite Wallpaper").IsEnabled && TestFind<Button>("Check installer",Tools).IsEnabled &&
                TestFind<Button>("Start Crimson Eclipse").IsEnabled,"new PC setup");
            TestClick("VantaGlass wallpapers");TestAssert(page==0,"standalone gallery");
            simulateNewInstall=false;
            TestPage(17);
            TestClick("Style Midnight Glass");
            TestAssert(liteBar=="Smooth" && liteMenu=="Bento" && rim==36 && liteSize=="Compact","paired smooth style");
            TestClick("Style Nightfall"); TestAssert(liteBar=="Tiles" && liteMenu=="Obsidian","dark style");
            foreach(string bar in LiteDesktop.Bars){TestClick("Lite bar "+bar);TestAssert(liteBar==bar,bar);}
            TestRange("Taskbar opacity",0,100,()=>barAlpha);
            TestRange("Taskbar corners",0,24,()=>barRound);
            TestRange("Edge light",0,100,()=>rim);
            TestClick("Edit Start menu");
            foreach(string menu in LiteDesktop.Menus){TestClick("Lite menu "+menu);TestAssert(liteMenu==menu,menu);}
            foreach(string size in LiteDesktop.Sizes){TestClick("Lite size "+size);TestAssert(liteSize==size,size);}
            TestRange("Start opacity",0,100,()=>menuAlpha);
            TestRange("Start corners",0,28,()=>menuRound);
            TestClick("Style Clear both");
            TestAssert(liteBar=="Clear" && liteMenu=="Crystal" && barAlpha==0 && menuAlpha==0 && rim==0,"clear styles");
            TestAssert(!TestFind<Button>("Undo Lite").IsEnabled && !liteBusy && !liteLive,"no live runtime commands");
            TestClick("Windows layout");TestAssert(page==15,"separate Windows settings");
        }
    }
}
