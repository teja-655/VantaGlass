using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Automation;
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
            check(options.Day=="sakura" && options.Night=="eclipse" && options.At(at)=="sakura","default day scene");
            options.PlayScene("eclipse",at);
            check(options.Enabled&&options.Wallpaper&&options.ShowClock&&options.ShowIsland,"one action starts the scene");
            check(options.Selected=="eclipse"&&options.At(at)=="eclipse"&&options.Until==at.Date.AddHours(20).Ticks,"until next boundary");
            options.PlayScene("sakura",at);
            check(options.Selected=="sakura"&&options.At(at)=="sakura"&&!options.ShowDock&&!options.RunEdges,"switch without a new layer");
            check(options.At(at.Date.AddHours(20))=="eclipse","resumes night after override");
            check(options.At(at.Date.AddHours(31))=="sakura","resumes day");
            check(typeof(Studio).Assembly.GetType("VantaGlass.LiteDesktop")==null,"no external runtime adapter");
            check(ShellStyle.Icons.Length==IslandSettings.Captions.Length && IslandSettings.Captions.Length==IslandSettings.Commands.Length,"island commands and symbols");
            return count;
        }
    }
    internal sealed partial class Studio
    {
        void TestDesktopSetup()
        {
            TestPage(17);
            foreach(string name in new[]{"Start desktop","Browse wallpapers","Dashboard","Taskbar & Start","Browser wallpaper","Reload schedule","Edit times","Play day","Play night","Display & audio","App rules"})
                TestAssert(TestFind<Button>(name).IsEnabled,"standalone "+name);
            foreach(string name in new[]{"Import desktop","Export desktop","Transfer guide"})
                TestAssert(TestFind<Button>(name,Tools).IsEnabled,name);
            TestAssert(!TestControls<Button>(Body).Any(b=>AutomationProperties.GetName(b).Contains("Lite")),"no third-party setup");
            TestClick("Play day");TestAssert(o.Selected==o.Day,"select day");
            TestClick("Play night");TestAssert(o.Selected==o.Night,"select night");
            TestToggle("Desktop clock",()=>o.ShowClock);
            TestToggle("Desktop island",()=>o.ShowIsland);
            TestClick("Browse wallpapers");TestAssert(page==0 && TestFind<Button>("Web",Tools).IsEnabled,"gallery");
            TestPage(17);TestClick("Edit times");TestAssert(page==1,"edit schedule");
            TestPage(17);TestClick("Taskbar & Start");TestAssert(page==15 && shellTab=="Colors & glass","finish editor");
            TestClick("Taskbar");TestClick("Material Tint");TestClick("Material color Jade");
            TestAssert(draftInk=="#55EABA" && draftMaterial=="Tint","native taskbar tint");
            TestRange("Material intensity",1,100,()=>draftIntensity);
            TestClick("Material Frost");TestAssert(draftMaterial=="Frost" && draftIntensity==-1,"reset material intensity");
            TestClick("Material Clear");TestAssert(TestFind<Button>("Try 20 s").IsEnabled,"clear trial available");
            TestClick("Material Windows");TestAssert(!TestFind<Button>("Try 20 s").IsEnabled && !TryingMaterial,"material stays in draft");
            TestPage(17);TestClick("Settings");TestAssert(page==6,"settings");
            var saved=Store.Root; var active=o.Wallpaper;var enabled=o.Enabled;
            try{
                o.Wallpaper=o.Enabled=true;HoldForPlayer();TestAssert(!o.Enabled&&deferredStart,"competing player delay");
                SaveSession();TestAssert(Store.Load().Enabled && !o.Enabled,"preferences preserved while held");
            }finally{deferredStart=false;o.Wallpaper=active;o.Enabled=enabled;Store.Root=saved;}
        }
    }
}
