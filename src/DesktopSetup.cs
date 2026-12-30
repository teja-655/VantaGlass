using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        bool simulateNewInstall;
        bool liteChecked,litePresent,liteLive,liteBusy;
        string liteMessage="",liteBar="Clear",liteMenu="Crystal",liteSize="Standard";
        Map existingBar,existingMenu;
        int barAlpha,menuAlpha,barRound,menuRound=20,rim=35;
        bool editBar=true;
        bool LiteOwnsDesktop {get{return !test && liteLive && !(o.Enabled && o.Wallpaper);}}

        void LoadAppearance(Map a,Map b)
        {
            existingBar=a;existingMenu=b;
            liteBar=LiteDesktop.Label(a,true);liteMenu=LiteDesktop.Label(b,false);
            barAlpha=LiteDesktop.Number(a,"opacity",0,100);menuAlpha=LiteDesktop.Number(b,"opacity",0,100);
            barRound=LiteDesktop.Number(a,"corner_radius",0,24);menuRound=LiteDesktop.Number(b,"corner_radius",20,28);
            rim=LiteDesktop.Number(a,"rim_intensity",35,100);
            liteSize=LiteDesktop.Sizes.FirstOrDefault(s=>s.ToLowerInvariant()==LiteDesktop.Field(b,"size"))??"Standard";
        }
        void CheckLite()
        {
            if(test || liteBusy)return;
            liteChecked=true;liteLive=false;litePresent=LiteDesktop.Installed;
            existingBar=existingMenu=null;
            if(!litePresent){liteMessage="Standalone mode   ·   Lite Wallpaper 4 not detected in its default folder";return;}
            liteLive=LiteDesktop.Running;
            liteMessage=liteLive?"Lite Wallpaper is running   ·   Refresh to read its live status":"Lite Wallpaper installed   ·   Open Lite and apply a wallpaper first";
            try{LoadAppearance(LiteDesktop.Read(true),LiteDesktop.Read(false));}
            catch(Exception e){liteMessage=e.Message;}
        }
        async void UseLite(Func<string> work,string message)
        {
            if(test||liteBusy)return;
            liteBusy=true;liteMessage=message;
            if(page==17)Navigate(17,true);
            Say(message);
            string result;
            try{result=await Task.Run(work);}
            catch(Exception e){result=e.Message;}
            liteBusy=false;
            if(quitting)return;
            CheckLite();liteMessage=result;
            if(page==17)Navigate(17,true);
            Say(result);
        }
        void RefreshLite()
        {
            if(test||liteBusy)return;
            CheckLite();
            if(liteLive)UseLite(LiteDesktop.Status,"Reading live taskbar and Start status…");
            else Navigate(17,true);
        }
        bool SingleDesktop()
        {
            if(test || liteBusy)return false;
            if(o.Enabled || o.ClockOnly || o.RunEdges || TryingEdges || style.PointersActive || remote!=null){
                if(MessageBox.Show(win,"Turn off VantaGlass desktop layers and release its pointer effects before using Lite? Your designs stay saved. Applied Windows preferences stay in place.",
                    "Keep one desktop",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
                if(o.RunEdges || TryingEdges)StopEdges();
                if(style.PointersActive){Say(style.SetPointers(null));currentPointer="";}
                o.Enabled=o.ClockOnly=false;CloseDashboard();Change();
            }
            return true;
        }
        void OpenLite()
        {
            if(!SingleDesktop())return;
            LiteDesktop.Open();
            Say("Use Lite for its full gallery, island, clocks, widgets and native Windows styles. Refresh here after applying a wallpaper.");
        }
        void PlayLite(Scene scene)
        {
            if(!SingleDesktop())return;
            if(MessageBox.Show(win,"Use "+scene.Name+" in Lite Wallpaper? This replaces the current Lite wallpaper selection. Your original files stay in place.",
                "Change Lite wallpaper",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            UseLite(delegate{LiteDesktop.SetScene(scene);return "Lite accepted "+scene.Name+". Check the desktop and reopen Lite for schedules.";},
                "Sending "+scene.Name+" to Lite Wallpaper…");
        }
        void CommitAppearance(bool undo)
        {
            if(test || liteBusy || !liteLive)return;
            var before=existingBar;var start=existingMenu;
            if(before==null || start==null){RefreshLite();return;}
            if(!SingleDesktop())return;
            if(undo){
                UseLite(delegate{LiteDesktop.Undo();return "Restored the last saved Lite pair.  "+LiteDesktop.Status();},"Restoring the previous Lite designs…");return;
            }
            var a=LiteDesktop.Edit(before,true,liteBar,barAlpha,barRound,rim,liteSize);
            var b=LiteDesktop.Edit(start,false,liteMenu,menuAlpha,menuRound,rim,liteSize);
            UseLite(delegate{
                LiteDesktop.Apply(before,start,a,b);
                try{return "Saved and read back.  "+LiteDesktop.Status();}
                catch{return "Saved in Lite. Refresh to check attachment to Windows.";}
            },"Applying the pair through Lite Wallpaper…");
        }
        void SelectPair(string which)
        {
            if(which=="Clear both"){liteBar="Clear";liteMenu="Crystal";barAlpha=menuAlpha=rim=0;barRound=0;menuRound=16;}
            else if(which=="Midnight Glass"){liteBar="Smooth";liteMenu="Bento";barAlpha=menuAlpha=0;barRound=0;menuRound=28;liteSize="Compact";rim=36;}
            else{liteBar="Tiles";liteMenu="Obsidian";barAlpha=18;menuAlpha=55;barRound=12;menuRound=18;rim=60;}
            Say("Draft only. Apply in Lite saves this pair. Undo Lite restores the previous pair.");
        }
        StackPanel NativeOptions(string label,string[] names,string selected,Action<string> change)
        {
            var row=Row();
            foreach(string name in names){
                var button=Btn(name,()=>{change(name);Navigate(17,true);},false,name==selected);
                button.Padding=new Thickness(10,7,10,7);
                AutomationProperties.SetName(button,label+" "+name);
                row.Children.Add(Space(button,4));
            }
            return row;
        }
        void NativeSlider(string title,int max,int value,Action<int> set)
        {
            var v=Text(value.ToString(),15,"#FFA1B4",true);v.Width=45;
            var bar=new Slider{Minimum=0,Maximum=max,Value=value,Width=316,IsSnapToTickEnabled=true,TickFrequency=1};
            AutomationProperties.SetName(bar,title);
            bar.ValueChanged+=delegate{set((int)bar.Value);v.Text=((int)bar.Value).ToString();};
            Body.Children.Add(Space(Box(Pair(Text(title,14,ink,true),Row(bar,Space(v,22))),panel,12,14),0,0,0,8));
        }
        void DesktopSetup()
        {
            if(!liteChecked && !test)CheckLite();
            bool available=litePresent||test && !simulateNewInstall;
            bool ready=(test || liteLive && existingBar!=null && existingMenu!=null)&&!liteBusy;
            WindowsHeader("Refresh",RefreshLite,!liteBusy);
            if(available)WindowsHeader("Open Lite",OpenLite,!liteBusy);
            else WindowsHeader("Check installer",CheckInstaller,!liteBusy);
            var hero=Banner(Find("eclipse"),190);hero.Children.Add(Shade());
            var primary=available?Btn("Open full Lite editor",OpenLite,true):Btn("Get Lite Wallpaper",GetLite,true);
            primary.IsEnabled=!liteBusy;
            var block=Stack(Text("WINDOWS 11     /     DESKTOP ENGINE",11,"#FFA2B2",true),
                Space(Text("One desktop at a time",27,ink,true),0,6),
                Space(Text("Use Lite for the original taskbar, Start menu, island and widgets.",14,"#EFDBE5"),0,5),
                Space(Row(primary,Space(Btn("VantaGlass wallpapers",()=>Navigate(0)),9)),0,19));
            block.HorizontalAlignment=HorizontalAlignment.Left;hero.Children.Add(Space(block,24));
            Body.Children.Add(Space(hero,0,0,0,8));
            var transport=Text(test?"Sample settings   ·   Lite Wallpaper integration":liteMessage,13,"#FFABBD",true);
            transport.TextWrapping=TextWrapping.Wrap;
            Body.Children.Add(Space(transport,2,4,0,8));
            if(!available){
                Setting("Get the original engine","Download the original 4.1.4 setup in your browser. Choose Check installer, then run the verified download if you trust it. Keep the default location, apply a wallpaper and select Refresh.",Btn("Official release",OpenLiteRelease));
                Setting("Prefer VantaGlass alone?","Start a live wallpaper, clock and island without a second taskbar. Windows controls its own transparency.",Btn("Start Crimson Eclipse",()=>Choose("eclipse"),true));
                Setting("Start at sign-in","Choose this in the app that runs your desktop. Avoid starting both wallpaper players.",Btn("Settings",()=>Navigate(6)));
                return;
            }
            if(!ready && !liteBusy)Setting("Connect the desktop","In Lite, apply a wallpaper and save its taskbar and Start styles. Return here and click Refresh.",Btn("Open Lite editor",OpenLite));
            var apply=Btn("Apply in Lite",()=>CommitAppearance(false),true);apply.IsEnabled=ready && liteBar!="" && liteMenu!="";
            var undo=Btn("Undo Lite",()=>CommitAppearance(true));undo.IsEnabled=ready && !test && LiteDesktop.CanRestore;
            var pairs=NativeOptions("Style",new[]{"Clear both","Midnight Glass","Nightfall"},"",SelectPair);
            Body.Children.Add(Space(Pair(pairs,Row(undo,Space(apply,8))),0,4,0,9));
            Body.Children.Add(Space(Pair(NativeOptions("Edit",new[]{"Taskbar","Start menu"},editBar?"Taskbar":"Start menu",x=>editBar=x=="Taskbar"),
                Text((liteBar==""?"Custom":liteBar)+"    /    "+(liteMenu==""?"Custom":liteMenu)+"    ·    Draft",14,"#F4A0B6",true)),0,4,4,10));
            if(editBar){
                Setting("Windows taskbar","Choose the real bar’s material.",NativeOptions("Lite bar",LiteDesktop.Bars,liteBar,x=>liteBar=x));
                NativeSlider("Taskbar opacity",100,barAlpha,x=>barAlpha=x);
                NativeSlider("Taskbar corners",24,barRound,x=>barRound=x);
                NativeSlider("Edge light",100,rim,x=>rim=x);
            }else{
                Setting("Windows Start","Choose a menu material.",NativeOptions("Lite menu",LiteDesktop.Menus,liteMenu,x=>liteMenu=x));
                Setting("Menu size","Keep all other visibility preferences.",NativeOptions("Lite size",LiteDesktop.Sizes,liteSize,x=>liteSize=x));
                NativeSlider("Start opacity",100,menuAlpha,x=>menuAlpha=x);
                NativeSlider("Start corners",28,menuRound,x=>menuRound=x);
            }
            Setting("Both surfaces change together","Apply in Lite enables its styles and saves one previous pair. Windows versions, accessibility settings and other styling apps can limit the effect.",Btn("Windows layout",()=>Navigate(15)));
            var scenes=Row();
            foreach(var s in Store.Library(o).Where(x=>x.BuiltIn)){
                var button=Btn(s.Name,()=>PlayLite(s));button.IsEnabled=!liteBusy && s.Available;
                scenes.Children.Add(Space(button,5));
            }
            Setting("Play with Lite","Use a bundled scene in Lite. Keep the media folder in place.",scenes);
            var controls=Row();
            foreach(string action in new[]{"Pause","Resume","Previous","Next"}){
                var b=Btn(action,()=>UseLite(delegate{LiteDesktop.Playback(action.ToLowerInvariant());return "Lite accepted "+action+".";},action+"…"));
                b.IsEnabled=liteLive && !liteBusy;controls.Children.Add(Space(b,5));
            }
            Setting("Lite playback","Previous and Next require a playlist.",controls);
            Setting("VantaGlass on its own","Exit Lite before starting the independent wallpaper player. The extra dock and decorative outlines are opt-in.",Btn("Open wallpapers",()=>Navigate(0)));
        }
    }
}
