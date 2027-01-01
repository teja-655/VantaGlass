using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        readonly NativeTaskbarShape shapes=new NativeTaskbarShape();
        readonly StartGlass startGlass=new StartGlass();
        readonly DispatcherTimer glassPulse=new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch shapeTrial=new Stopwatch();
        string shapeDraft="Rounded",shapeMessage="Choose a shape, then preview it on your taskbar.";
        int opacityDraft=88;
        TextBlock shapeReport,startReport;
        Button tryShape,keepShape,stopShape,tryGlass,keepGlass,rememberGlass,stopGlass;
        FrameworkElement shapeOptions,opacityOptions;

        void StartNativeStyles()
        {
            if(test)return;
            glassPulse.Interval=TimeSpan.FromMilliseconds(220);
            glassPulse.Tick+=delegate{
                startGlass.Tick();
                if(!startGlass.Running){glassPulse.Stop();Say(startGlass.Status);}
                if(startGlass.SystemGlassOnly && page==15 && (shellTab=="Live styles" || shellTab=="Start menu"))Navigate(15,true);
                RefreshNativeStudio();
            };
            if(o.SavedStartOpacity!=0 && shellProblem==""){
                opacityDraft=o.SavedStartOpacity;
                string saved=startGlass.Resume(opacityDraft);
                if(startGlass.Running)glassPulse.Start();else Say(saved);
                if(page==15)Navigate(15,true);
            }
            string message=shapes.Recover();
            if(message!=null){shapeMessage=message;Say(message);RefreshNativeStudio();}
        }
        void DisposeNativeStyles()
        {
            glassPulse.Stop();
            startGlass.Dispose();
            shapes.Dispose();
        }
        bool CanChangeWindows()
        {
            if(!shapes.Active && !startGlass.Running)return true;
            Say("Use Live styles → Restore both before changing Windows preferences.");
            return false;
        }
        void ReleaseNativeStyles()
        {
            if(test)return;
            string menu=startGlass.Stop();
            if(!startGlass.Running)glassPulse.Stop();
            shapeTrial.Reset();
            shapeMessage=shapes.Restore();
            if(SaveStartOpacity(0))Say(shapeMessage+" "+menu);
            RefreshNativeStudio();
        }
        int ShapeRemaining {get{return Math.Max(0,30-(int)shapeTrial.Elapsed.TotalSeconds);}}
        void ShapeTick()
        {
            if(test || !shapes.Active)return;
            string report=shapeTrial.IsRunning && ShapeRemaining==0?shapes.Restore():shapes.Tick();
            if(report!=null){shapeTrial.Reset();shapeMessage=report;Say(report);}
            RefreshNativeStudio();
        }
        void ChangeShape(string action)
        {
            if(test || previewActive)return;
            if(action=="preview"){
                if(shapes.Active)return;
                shapeMessage=shapes.Apply(shapeDraft);
                if(shapes.Applied)shapeTrial.Restart();
            }else if(action=="keep"){
                ShapeTick();
                if(!shapeTrial.IsRunning || !shapes.Active)return;
                shapeTrial.Reset();
                shapeMessage=shapes.Current+" stays on until you restore it or exit VantaGlass.";
            }else{
                shapeTrial.Reset();shapeMessage=shapes.Restore();
            }
            Say(shapeMessage);
            RefreshNativeStudio();
        }
        void ChangeGlass(string action)
        {
            if(test || previewActive || (action=="try" && o.SavedStartOpacity!=0))return;
            string message=action=="try"?startGlass.Preview(opacityDraft):
                action=="keep"?startGlass.Keep():startGlass.Stop();
            if(startGlass.Running)glassPulse.Start();else glassPulse.Stop();
            if(action!="stop" || SaveStartOpacity(0))Say(message);
            RefreshNativeStudio();
        }
        void RefreshNativeStudio()
        {
            if(page!=15)return;
            if(shellTab=="Start menu"){RefreshStartControls();return;}
            if(shellTab!="Live styles" || shapeReport==null)return;
            bool available=!previewActive && shellProblem=="";
            bool trial=shapeTrial.IsRunning;
            shapeOptions.IsEnabled=tryShape.IsEnabled=!shapes.Active && available;
            keepShape.IsEnabled=trial && ShapeRemaining>0;
            stopShape.IsEnabled=shapes.Active;
            shapeReport.Text=(trial?ShapeRemaining+" s   •   ":"")+shapeMessage;
            shapeReport.Foreground=Paint(trial?"#FFB8C4":mute);
            RefreshStartControls();
        }
        void OpenNativeStudio()
        {
            if(!previewActive)shellTab="Live styles";
            Navigate(15);
        }
        void DraftMidnight()
        {
            if(previewActive || shellProblem!="" || !WindowsFinish.Available(observed))return;
            if(!test && SystemParameters.HighContrast){Say("High contrast is on. Your draft is unchanged.");return;}
            // Only the five preferences described on the card. Keep any separate layout edits.
            StageWindows(WindowsFinish.Mode,0);
            StageWindows(WindowsFinish.Glass,1);
            StageWindows(WindowsFinish.Tint,0);
            StageWindows("TaskbarAl",1);
            StageWindows("SearchboxTaskbarMode",1);
            OpenWindowsFinishes();
            Say(staged.Count==0?"Midnight Glass is already selected. Windows controls the blur.":
                "Midnight Glass draft. Review Colors & glass and Taskbar, then preview all pending changes for 30 seconds.");
        }
        void AddWindowsTabs(StackPanel tabs)
        {
            foreach(var tab in shellTabs){
                var button=Btn(tab,()=>{shellTab=tab;Navigate(15);},false,shellTab==tab);
                button.Padding=new Thickness(12,8,12,8);
                if(tab=="Live styles" && previewActive)button.IsEnabled=false;
                tabs.Children.Add(Space(button,0,0,6));
            }
            tabs.Children.Add(Btn("Shell styles",()=>Navigate(16)));
        }
        bool AutoShape {get{int? value;return observed.TryGetValue("AutoHide",out value) && value==1;}}
        Button ShapeTile(string name)
        {
            bool selected=shapeDraft==name;
            string path=name=="Bevel"?"M0,24 L0,10 10,0 110,0 120,10 120,24 Z":
                name=="Shelf"?"M0,24 L0,8 4,4 16,4 20,0 100,0 104,4 116,4 120,8 120,24 Z":
                name=="Soft"?"M0,24 L0,4 Q0,0 4,0 L116,0 Q120,0 120,4 L120,24 Z":
                name=="Rounded"?"M0,24 L0,10 Q0,0 10,0 L110,0 Q120,0 120,10 L120,24 Z":
                "M0,24 L0,17 Q0,0 17,0 L103,0 Q120,0 120,17 L120,24 Z";
            if(AutoShape){
                string cut=name=="Bevel"?"L5,6 0,10":name=="Shelf"?"L3,2 3,4 8,4 8,8 3,8 3,10 0,10":
                    name=="Soft"?"Q3,4 0,6":name=="Rounded"?"Q8,6 0,10":"Q14,6 0,10";
                // Mirror the two sides while preserving the thin reveal strip.
                path="M0,0 L0,2 "+cut+" L0,24 60,24 60,0 Z";
            }
            var art=new Grid{Width=120,Height=24};
            art.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Fill=Paint(selected?"#C3435D":"#585661")});
            if(AutoShape)art.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),
                RenderTransform=new ScaleTransform(-1,1,60,0),Fill=Paint(selected?"#C3435D":"#585661")});
            var icons=Row();
            icons.HorizontalAlignment=HorizontalAlignment.Center;
            foreach(var color in new[]{"#FEF8FF","#FFBCC7","#C8CBF2","#FFE2BA"})
                icons.Children.Add(Space(new Border{Width=8,Height=8,CornerRadius=new CornerRadius(2),Background=Paint(color)},3,1,3));
            art.Children.Add(icons);
            var title=Text(name,13,selected?"#FFADB9":ink,true);
            title.HorizontalAlignment=HorizontalAlignment.Center;
            var b=Btn("Shape "+name,()=>{shapeDraft=name;Navigate(15,true);},false,selected);
            b.Padding=new Thickness(6,10,6,8);
            b.Content=Stack(art,Space(title,0,6));
            return Space(b,3,0,3);
        }
        static TextBlock NativeNote(string label)
        {
            var note=Text(label,13,mute);note.TextWrapping=TextWrapping.Wrap;note.TextTrimming=TextTrimming.None;
            return note;
        }
        void SystemStartPanel(WindowsPalette palette)
        {
            startReport=null;
            var row=Row();
            foreach(var finish in WindowsFinish.All){
                if(finish.Transparent!=1)continue;
                var b=Btn(finish.Name,delegate{
                    shellTab="Colors & glass";
                    StageFinish(finish,false);
                    Navigate(15);
                },false,finish.Matches(WindowsValue));
                b.IsEnabled=WindowsFinish.Available(observed) && !palette.HighContrast && shellProblem=="";
                AutomationProperties.SetName(b,"Draft "+finish.Name);
                row.Children.Add(Space(b,0,0,7));
            }
            var intro=NativeNote("Windows draws this Start menu separately. Choose a shared glass finish for Start and the taskbar. " +
                "Review the draft on Colors & glass. Windows sets the blur strength and keeps text sharp.");
            var card=Stack(Pair(Text("Start menu glass",19,ink,true),Text("02    /    WINDOWS",11,red,true)),
                Space(intro,0,5),Space(Pair(row,Row(Btn("Check again",OpenNativeStudio),Space(Btn("Compare glass",OpenStartGlass),8))),0,15),
                Space(NativeNote(palette.Report+"   ·   These finishes use Windows preferences. Preview before applying."),0,14));
            Body.Children.Add(Space(Box(card),0,0,0,12));
        }
        void NativeStudio()
        {
            bool systemOnly=test?testSystemStart:(startGlass.CheckRenderer() && o.SavedStartOpacity==0);
            WindowsHeader(systemOnly?"Reset live shape":"Restore both",ReleaseNativeStyles);
            WindowsHeader("Windows glass",OpenWindowsFinishes,true,true);
            var tabs=Row();AddWindowsTabs(tabs);
            var palette=ReadWindowsPalette();
            string draft=staged.Count>0?"DRAFT   /   "+staged.Count:palette.Report;
            Body.Children.Add(Space(Pair(tabs,Text(draft,11,mute,true)),0,0,0,12));
            if(shellProblem!="")Setting("Recovery",shellProblem,Btn("Retry restore",()=>RestoreWindows(true)));
            var options=new UniformGrid{Columns=5};
            foreach(string name in NativeTaskbarShape.Styles)options.Children.Add(ShapeTile(name));
            shapeOptions=options;
            shapeReport=NativeNote("");
            tryShape=Btn("Try shape 30 s",()=>ChangeShape("preview"),true);
            keepShape=Btn("Keep shape",()=>ChangeShape("keep"));
            stopShape=Btn("Restore shape",()=>ChangeShape("restore"));
            var shapesCard=Stack(
                Pair(Text(AutoShape?"Taskbar side notches":"Taskbar corners",19,ink,true),Text("01    /    EXPLORER",11,red,true)),
                Space(NativeNote(AutoShape?"Auto-hide is on. Shapes leave the reveal strip intact. Move to the screen edge to see the bar.":
                    "Shapes the inner corners of the real bar. For Clear, Frost or Tint, open Taskbar."),0,4),
                Space(options,-3,15,-3),
                Space(Pair(Space(shapeReport,0,0,12),Row(tryShape,Space(keepShape,7),Space(stopShape,7))),0,15));
            Body.Children.Add(Space(Box(shapesCard),0,0,0,10));

            if(systemOnly)SystemStartPanel(palette);
            else OpacityPanel();
            MidnightCard(palette,systemOnly);
            RefreshNativeStudio();
        }
        void OpacityPanel()
        {
            startReport=NativeNote("");
            tryGlass=Btn("Try Start 30 s",()=>ChangeGlass("try"),true);
            keepGlass=Btn("Keep opacity",()=>ChangeGlass("keep"));
            rememberGlass=Btn("Remember",RememberStart);
            rememberGlass.ToolTip="Use this opacity every time VantaGlass opens. Stop opacity clears it.";
            keepGlass.ToolTip="Keep only until VantaGlass exits.";
            stopGlass=Btn("Stop opacity",()=>ChangeGlass("stop"));
            var value=Text(opacityDraft+"%",19,"#FFB8C4",true);value.Width=65;
            var slider=new Slider{Minimum=75,Maximum=99,Value=opacityDraft,Width=346,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
            AutomationProperties.SetName(slider,"Start opacity");
            slider.ValueChanged+=delegate{opacityDraft=(int)slider.Value;value.Text=opacityDraft+"%";};
            var presets=Row();
            foreach(int n in new[]{80,88,95}){
                var b=Btn(n+"%",()=>slider.Value=n);
                AutomationProperties.SetName(b,"Start opacity "+n);
                presets.Children.Add(Space(b,6));
            }
            opacityOptions=Pair(Row(value,Text("Clearer",12,mute),Space(slider,10,0,10),Text("Denser",12,mute)),presets);
            var menuCard=Stack(
                Pair(Text("Start menu opacity",19,ink,true),Text("02    /    EXPERIMENTAL",11,red,true)),
                Space(NativeNote("Try Start, then press the Windows key. Icons and text fade too. Keep opacity lasts this session. Remember reapplies on launch. Stop opacity clears both."),0,4),
                Space(opacityOptions,0,14),
                Space(Pair(Space(startReport,0,0,12),Row(tryGlass,Space(keepGlass,7),Space(rememberGlass,7),Space(stopGlass,7))),0,15));
            Body.Children.Add(Space(Box(menuCard),0,0,0,12));
        }
        void MidnightCard(WindowsPalette palette,bool systemOnly)
        {
            var midnight=Btn("Draft Midnight Glass",DraftMidnight);
            midnight.IsEnabled=!palette.HighContrast && shellProblem=="" && WindowsFinish.Available(observed);
            var look=Pair(Stack(Text("Midnight Glass",15,ink,true),
                Space(NativeNote("Dark Windows glass, no accent fill, centered icons and compact Search."),0,3)),midnight);
            var tile=Box(look,"#1C1821",13,12);
            tile.Background=new LinearGradientBrush(Color.FromRgb(50,25,36),Color.FromRgb(24,24,35),10);
            Body.Children.Add(Space(tile,0,0,0,8));
            Body.Children.Add(Space(NativeNote(systemOnly?"Keep shape lasts until you restore or exit. Undo on Colors & glass reverses saved Windows changes.":
                "Restore both clears shape and saved opacity. Windows drafts are separate."),2));
        }
    }
}
