using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        readonly Dictionary<string,int?> observed=new Dictionary<string,int?>();
        readonly Dictionary<string,int> staged=new Dictionary<string,int>();
        readonly string[] shellTabs={"Taskbar","Start menu","Colors & glass"};
        string shellTab="Taskbar";
        ShellChanges changes;
        DateTime previewEnd;
        TextBlock previewTime;
        Button restoreButton;
        bool canUndo,previewActive,hasLayout;
        string shellProblem="",barEdge="";
        void ObserveWindows()
        {
            observed.Clear();
            canUndo=false;shellProblem="";
            hasLayout=test||WindowsProfile.HasLayout();
            barEdge=test?"Bottom edge":WindowsProfile.Position();
            if(test){
                foreach(var x in ShellOption.All)observed[x.Key]=x.Key=="SystemUsesLightTheme"?0:x.Default;
                return;
            }
            var profile=new WindowsProfile();
            changes=new ShellChanges(profile,Store.Root);
            try {
                var journal=changes.Load();
                canUndo=journal.Saved.Count!=0;
                if(journal.Pending.Count!=0 && !previewActive)shellProblem="An earlier preview needs recovery.";
            } catch{shellProblem="Could not read windows-undo.json. Windows changes are paused.";}
            foreach(var x in ShellOption.All){
                if(!hasLayout && (x.Group==ShellOption.Start || x.Key=="TaskbarSize"))continue;
                if(x.Key=="TaskbarSize" && (barEdge=="Left edge" || barEdge=="Right edge"))continue;
                try { observed[x.Key]=profile.Read(x); } catch { /* Surface unavailable preferences in the editor. */ }
            }
        }
        void RecoverWindows()
        {
            if(test)return;
            changes=new ShellChanges(new WindowsProfile(),Store.Root);
            if(!changes.Exists)return;
            try {
                if(changes.Load().Pending.Count!=0)AfterWindows(changes.Restore(true));
            } catch(Exception e){Say("Windows preview needs recovery. "+e.Message);}
        }
        int WindowsValue(string id)
        {
            int v;int? from;
            return staged.TryGetValue(id,out v)?v:observed.TryGetValue(id,out from)&&from.HasValue?from.Value:ShellOption.For(id).Default;
        }
        void StageWindows(string id,int value)
        {
            if(previewActive || !observed.ContainsKey(id))return;
            if(observed[id]==value)staged.Remove(id);else staged[id]=value;
        }
        void SelectWindows(string id,int value)
        {
            if(id=="ColorPrevalence" && value==1 && WindowsValue("SystemUsesLightTheme")==1)
                StageWindows("SystemUsesLightTheme",0);
            if(id=="SystemUsesLightTheme" && value==1 && WindowsValue("ColorPrevalence")==1)
                StageWindows("ColorPrevalence",0);
            StageWindows(id,value);
            Navigate(15,true);
            Say("Draft only. Select Preview to try the changes on Windows.");
        }
        List<ShellEdit> WindowsPlan()
        {
            var plan=new List<ShellEdit>();
            foreach(var x in ShellOption.All){
                int v;
                if(!staged.TryGetValue(x.Key,out v))continue;
                if(!observed.ContainsKey(x.Key))throw new InvalidOperationException(x.Name+" unavailable. Refresh first.");
                plan.Add(new ShellEdit{Id=x.Key,Before=observed[x.Key],After=v});
            }
            if(WindowsValue("ShowPinnedSection")==0 && WindowsValue("ShowAllAppsSection")==0 &&
                plan.Any(x=>x.Option.Group==ShellOption.Start))throw new InvalidOperationException("Keep Pinned or All apps visible.");
            if(WindowsValue("ColorPrevalence")==1 && WindowsValue("SystemUsesLightTheme")==1 &&
                plan.Any(x=>x.Option.Group==ShellOption.Colors))throw new InvalidOperationException("Choose dark Windows mode to use the accent.");
            return plan;
        }
        void AfterWindows(string result)
        {
            previewActive=false;restoreButton=null;previewEnd=DateTime.MinValue;
            staged.Clear();ObserveWindows();
            if(page==15)Navigate(15,true);
            Say(result);
        }
        void StartWindows(bool apply)
        {
            if(test || previewActive || shellProblem!="")return;
            var plan=WindowsPlan();
            if(plan.Count==0){Say("Select an option to stage a change.");return;}
            if(apply && MessageBox.Show(win,"Keep these changes after exiting VantaGlass?\n\n"+
                String.Join("\n",plan.Select(e=>e.Option.Name+"    "+e.Option.Label(e.Before)+"  →  "+e.Option.Label(e.After)))+
                "\n\nUse Undo here to restore previous values. Windows may defer some changes until sign-in.",
                "Apply Windows settings",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try {
                changes.Begin(plan);
                previewActive=true;
                previewEnd=DateTime.UtcNow.AddSeconds(30);
                if(apply){KeepWindows();return;}
                Navigate(15,true);
                Say("Preview running. Check Windows now. Apply keeps these changes after exit.");
            } catch(Exception e){
                if(!previewActive)AfterWindows(e.Message);
                else { Navigate(15,true);Say(e.Message); }
            }
        }
        void KeepWindows()
        {
            if(test||!previewActive)return;
            if(DateTime.UtcNow>=previewEnd){RestoreWindows(true);return;}
            changes.Commit();
            AfterWindows("Windows preferences saved and read back. If the layout has not refreshed, check again after sign-in.");
        }
        void RestoreWindows(bool preview)
        {
            if(test || changes==null)return;
            try {AfterWindows(changes.Restore(preview));}
            catch(Exception e){AfterWindows(e.Message);}
        }
        void WindowsTick()
        {
            if(!previewActive)return;
            int remaining=(int)Math.Ceiling((previewEnd-DateTime.UtcNow).TotalSeconds);
            if(remaining<=0)RestoreWindows(true);
            else if(page==15){
                if(previewTime!=null)previewTime.Text="Restoring in "+remaining+" s";
                if(restoreButton!=null)restoreButton.Content="Restore now  ·  "+remaining+" s";
            }
        }
        void EndWindowsTrial()
        {
            if(!previewActive || test)return;
            try {changes.Restore(true);} catch { /* The pending journal is retried at next launch. */ }
            previewActive=false;
        }
        Button WindowsLink(string label,string route)
        {
            return Btn(label,delegate {
                if(!test) Process.Start(new ProcessStartInfo("ms-settings:"+route){UseShellExecute=true});
            });
        }
        void WindowsHeader(string name,Action action,bool enabled=true,bool primary=false)
        {
            var b=Btn(name,action,primary);
            if(name=="Restore now")restoreButton=b;
            b.IsEnabled=enabled;Tools.Children.Add(Space(b,8));
        }
        void WindowsRow(ShellOption x)
        {
            int? saved;
            bool available=observed.TryGetValue(x.Key,out saved);
            bool pending=staged.ContainsKey(x.Key);
            var row=Row();
            for(int i=0;i<x.Labels.Length;i++){
                int n=i;
                bool selected=available && (pending?staged[x.Key]==i:saved==i);
                var b=Btn(x.Labels[i],()=>SelectWindows(x.Key,n),false,selected);
                b.IsEnabled=available && !previewActive && shellProblem=="";
                b.Padding=new Thickness(12,7,12,7);
                AutomationProperties.SetName(b,x.Name+" "+x.Labels[i]+(selected?" selected":""));
                row.Children.Add(Space(b,5));
            }
            if(pending && !previewActive){
                var back=Btn("Reset",()=>{staged.Remove(x.Key);Navigate(15,true);Say(staged.Count==0?"Draft cleared. Windows unchanged.":"Draft updated. Review the remaining choices before applying.");});
                AutomationProperties.SetName(back,"Reset "+x.Name);
                back.Padding=new Thickness(9,7,9,7);row.Children.Add(Space(back,6));
            }
            var label=Row(Text(x.Name,15,ink,true));
            string status=!available?"Unavailable":pending?(previewActive?"Preview":"Draft"):saved==null?"Windows default":"";
            if(status!="")label.Children.Add(Space(Text(status,12,pending?red:mute,true),10));
            var note=Text(x.Note,13,mute);note.TextWrapping=TextWrapping.Wrap;
            Body.Children.Add(Space(Box(Pair(Space(Stack(label,Space(note,0,3)),0,0,14),row),panel,12,13),0,0,0,7));
        }
        // A schematic of the choices, never a screenshot of personal pins.
        static FrameworkElement Panes(string color)
        {
            var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=2,Columns=2,Width=16,Height=16};
            for(int i=0;i<4;i++)grid.Children.Add(new Rectangle{Margin=new Thickness(1),Fill=Paint(color)});
            return grid;
        }
        UIElement WindowsSample()
        {
            var art=Banner(Active,146);
            art.Children.Add(new Border{Background=Paint("#57100817")});
            bool left=WindowsValue("TaskbarAl")==0,light=WindowsValue("SystemUsesLightTheme")==1;
            string fore=light?"#191720":ink;
            string tint=light?"#FAF7FC":WindowsValue("ColorPrevalence")==1?"#552438":"#141319";
            var preview=Stack();
            string stateTitle=previewActive?"WINDOWS PREVIEW":staged.Count==0?"WINDOWS   /   "+barEdge.ToUpperInvariant():"DRAFT   /   "+staged.Count+(staged.Count==1?" CHANGE":" CHANGES");
            preview.Children.Add(Text(stateTitle,11,"#FFADBA",true));
            previewTime=Space(Text(previewActive?"Restoring in 30 s":shellTab=="Taskbar"?"Windows taskbar":shellTab=="Start menu"?"Windows Start":"Shared appearance",23,ink,true),0,5);
            preview.Children.Add(previewTime);
            preview.Children.Add(Space(Text(previewActive?"Apply to keep, or let the timer expire.":"Layout sketch   ·   Windows chooses the final look.",13,"#ECE5EC"),0,5));
            preview.HorizontalAlignment=HorizontalAlignment.Left;
            art.Children.Add(Space(preview,22));
            var scene=new Grid{Width=420,HorizontalAlignment=HorizontalAlignment.Right};
            var strip=Row();
            string[] icons={"\uE782","\uE721","\uE7C4","\uE8B7","\uE713","\uE774"};
            for(int i=0;i<icons.Length;i++){
                if(i==1 && WindowsValue("SearchboxTaskbarMode")==0 || i==2 && WindowsValue("ShowTaskViewButton")==0)continue;
                if(i==0){strip.Children.Add(Space(Panes("#569EFF"),6,0,6));continue;}
                var glyph=Text(icons[i],14,fore);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");
                strip.Children.Add(Space(glyph,6,0,6));
                if(i==1 && WindowsValue("SearchboxTaskbarMode")>=2)strip.Children.Add(Space(Text("Search",11,fore),0,0,6));
            }
            strip.HorizontalAlignment=left?HorizontalAlignment.Left:HorizontalAlignment.Center;
            var bar=Box(Pair(strip,Text("20:00",11,fore)),tint,6,WindowsValue("TaskbarSize")==1?3:7);
            bar.VerticalAlignment=VerticalAlignment.Bottom;
            bar.Opacity=WindowsValue("AutoHide")==1?.40:WindowsValue("EnableTransparency")==1?.88:1;
            scene.Children.Add(Space(bar,0,0,18,11));
            var menu=Stack();
            if(WindowsValue("ShowPinnedSection")==1){
                var iconsRow=Row();
                foreach(string c in new[]{"#66AAF9","#EBA7BB","#91BEE0","#FBC884","#CAA1FF","#64D4C5"})
                    iconsRow.Children.Add(Space(new Rectangle{Width=12,Height=12,RadiusX=3,RadiusY=3,Fill=Paint(c)},0,0,9));
                menu.Children.Add(Text("Pinned",10,fore,true));
                menu.Children.Add(Space(iconsRow,0,5));
            }
            if(WindowsValue("ShowAllAppsSection")==1)menu.Children.Add(Space(Text("All apps    ›",10,fore,true),0,5));
            var flyout=Box(menu,tint,9,9);
            flyout.Width=new[]{177,151,224}[WindowsValue("StartMenuSize")];
            flyout.VerticalAlignment=VerticalAlignment.Bottom;
            flyout.HorizontalAlignment=left?HorizontalAlignment.Left:HorizontalAlignment.Center;
            flyout.Opacity=WindowsValue("EnableTransparency")==1?.91:1;
            scene.Children.Add(Space(flyout,0,0,18,51));
            art.Children.Add(scene);
            return art;
        }
        void NativeLayout(string layout)
        {
            if(previewActive || shellProblem!="")return;
            // Leave auto-hide, input preferences and the Windows accent hue alone.
            bool small=layout=="Compact",wide=layout=="Library",focus=layout=="Focus";
            staged.Clear();
            StageWindows("ShowPinnedSection",wide?0:1);
            StageWindows("ShowAllAppsSection",focus?0:1);
            StageWindows("StartMenuSize",small||focus?1:wide?2:0);
            StageWindows("TaskbarSize",small?1:0);
            StageWindows("TaskbarAl",wide?0:1);
            StageWindows("SearchboxTaskbarMode",focus?0:small?1:2);
            StageWindows("ShowTaskViewButton",small||focus?0:1);
            StageWindows("TaskbarGlomLevel",wide?1:0);
            StageWindows("SystemUsesLightTheme",0);
            StageWindows("EnableTransparency",focus?0:1);
            StageWindows("ColorPrevalence",layout=="Accent"?1:0);
            Navigate(15,true);
            Say(layout+" draft. Review each tab, then try Preview 30 s. Windows changes only when you preview or apply.");
        }
        void NativeLayouts()
        {
            var row=Row();
            foreach(string layout in new[]{"Compact","Library","Focus","Accent"}){
                var b=Btn(layout,()=>NativeLayout(layout));
                b.IsEnabled=!previewActive && shellProblem=="";
                AutomationProperties.SetName(b,"Layout "+layout);row.Children.Add(Space(b,5));
            }
            Setting("Windows layouts","Replace your draft across all three tabs. Preview or apply separately.",row);
        }
        void WindowsPage()
        {
            if(observed.Count==0 || (!previewActive && staged.Count==0))ObserveWindows();
            previewTime=null;
            bool ready=shellProblem=="" && staged.Count>0;
            if(previewActive){
                WindowsHeader("Restore now",()=>RestoreWindows(true));
                WindowsHeader("Apply",KeepWindows,true,true);
            } else {
                WindowsHeader(staged.Count==0?"Refresh":"Discard",()=>{staged.Clear();ObserveWindows();Navigate(15,true);Say("Windows preferences reloaded.");});
                WindowsHeader("Undo",()=>RestoreWindows(false),canUndo && shellProblem=="");
                WindowsHeader("Preview 30 s",()=>StartWindows(false),ready);
                WindowsHeader("Apply",()=>StartWindows(true),ready,true);
            }
            Body.Children.Add(WindowsSample());
            var tabs=Row();
            foreach(var tab in shellTabs)tabs.Children.Add(Space(Btn(tab,()=>{shellTab=tab;Navigate(15);},false,shellTab==tab),0,0,7));
            tabs.Children.Add(Btn("Shell styles",()=>Navigate(16)));
            FrameworkElement links=shellTab=="Taskbar"?(FrameworkElement)WindowsLink("Taskbar settings","taskbar"):
                shellTab=="Start menu"?Row(WindowsLink("Start settings","personalization-start"),Space(WindowsLink("Folders","personalization-start-places"),7)):
                (FrameworkElement)WindowsLink("Colors","colors");
            Body.Children.Add(Space(Pair(tabs,links),0,12,0,12));
            if(shellTab=="Colors & glass")Setting("Transparent taskbar and Start","Use the Lite engine to style Windows directly. Shell styles draws optional borders.",Btn("Desktop setup",()=>Navigate(17),true));
            NativeLayouts();
            if(shellProblem!="")Setting("Recovery",shellProblem,Btn("Retry restore",()=>RestoreWindows(true)));
            if(shellTab=="Start menu" && !hasLayout)
                Setting("Layout controls vary by Windows update","Use Start settings above to check which sections your version supports.",WindowsLink("Open Start settings","personalization-start"));
            else {
                foreach(var x in ShellOption.All)
                    if((x.Group==ShellOption.Start?"Start menu":x.Group==ShellOption.Colors?"Colors & glass":"Taskbar")==shellTab)WindowsRow(x);
            }
            if(shellTab=="Taskbar")
                Setting("Temporary surface effects","Clear, Frost and Tint run with the VantaGlass desktop. Windows can ignore these effects.",Btn("Dock & launcher",()=>Navigate(7)));
            if(shellTab=="Colors & glass")
                Setting("Windows accent","Choose the actual accent in Windows Settings. The sketch uses a sample color.",WindowsLink("Choose accent","colors"));
            if(shellTab=="Start menu")
                Setting("Customize your apps","Open Start to pin apps and group folders. Use Start settings above to manage Recent.",Btn("VantaGlass library",()=>Command("apps")));
            Section("Current Windows account");
            var help=Text("Apply keeps changes after exit. Undo restores saved preferences that still match your changes. Windows defaults can vary. Some layouts require signing out and back in. Changes made inside Windows Settings stay separate.",13,mute);
            help.TextWrapping=TextWrapping.Wrap;Body.Children.Add(help);
        }
    }
}
