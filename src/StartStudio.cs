using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        [StructLayout(LayoutKind.Sequential)]
        struct PowerState
        {
            public byte Line,Flags,Percent,EnergySaver;
            public int Seconds,Capacity;
        }
        [DllImport("kernel32.dll")]
        static extern bool GetSystemPowerStatus(out PowerState state);

        Button compareGlass;
        void RememberStart()
        {
            if(test || !startGlass.CanKeep || previewActive)return;
            startGlass.Keep();
            if(!startGlass.Running || startGlass.Previewing || !startGlass.Verified)return;
            if(SaveStartOpacity(startGlass.Opacity))Say("Saved for this PC. VantaGlass must be running. Stop opacity forgets it.");
            RefreshNativeStudio();
        }
        bool SaveStartOpacity(int value)
        {
            int old=o.SavedStartOpacity;
            if(old==value || test)return true;
            o.SavedStartOpacity=value;
            try{SaveSession();return true;}
            catch(Exception ex){o.SavedStartOpacity=old;Say("Could not save Start opacity. "+ex.Message);return false;}
        }
        void RefreshStartControls()
        {
            bool available=!previewActive && shellProblem=="";
            if(shellTab=="Start menu" && compareGlass!=null)
                compareGlass.IsEnabled=available && !startGlass.Running && !TryingMaterial && !shapes.Active &&
                    staged.Count==0 && observed.ContainsKey(WindowsFinish.Glass) && (test || !SystemParameters.HighContrast);
            if(startReport==null)return;
            opacityOptions.IsEnabled=tryGlass.IsEnabled=!startGlass.Running && available &&
                o.SavedStartOpacity==0 && (test || !SystemParameters.HighContrast);
            keepGlass.IsEnabled=rememberGlass.IsEnabled=startGlass.CanKeep && available;
            stopGlass.IsEnabled=!previewActive && (startGlass.Running || o.SavedStartOpacity!=0);
            string status=(startGlass.Previewing?startGlass.Seconds+" s   •   ":"")+startGlass.Status;
            if(o.SavedStartOpacity!=0)status="Saved "+o.SavedStartOpacity+"%   ·   "+status;
            if(startReport.Text!=status){
                startReport.Text=status;
                startReport.Foreground=Paint(startGlass.Running?"#FFB8C4":mute);
            }
        }
        void OpenStartGlass()
        {
            shellTab="Start menu";Navigate(15);
        }
        void CompareStartGlass()
        {
            if(previewActive || staged.Count!=0 || !observed.ContainsKey(WindowsFinish.Glass) ||
                shellProblem!="" || !CanChangeWindows() || TryingMaterial)return;
            if(!test){
                if(SystemParameters.HighContrast){Say("High contrast is on. Windows controls glass.");return;}
                string conflict=new NativeStyle().Conflict(true);
                if(conflict!=null){Say(conflict);return;}
            }
            int current=WindowsValue(WindowsFinish.Glass);
            StageWindows(WindowsFinish.Glass,1-current);
            if(test){Navigate(15,true);return;}
            StartWindows(false);
        }
        void StartGlassPanel()
        {
            var palette=ReadWindowsPalette();
            PowerState power;
            bool saver=!test && GetSystemPowerStatus(out power) && power.EnergySaver==1;
            var title=Text("Windows transparency",16,ink,true);
            string condition=palette.Report+(saver?"   ·   Energy saver can suppress blur":"");
            bool enabled=WindowsValue(WindowsFinish.Glass)==1;
            string description=previewActive?"Open Start now. Restore now cancels the test.":staged.Count!=0?
                "Use Preview above for your draft, or discard it before comparing.":"Compare for 30 seconds across Start, the taskbar and other Windows surfaces.";
            compareGlass=Btn(enabled?"Try solid 30 s":"Try glass 30 s",CompareStartGlass);
            var top=Stack(Pair(title,Text(condition,12,"#FFADB9",true)),
                Space(Pair(Space(NativeNote(description),0,0,10),compareGlass),0,8));
            Body.Children.Add(Space(Box(top,panel,13,13),0,0,0,9));

            startReport=null;
            if(!previewActive && (!(test?testSystemStart:startGlass.CheckRenderer()) || o.SavedStartOpacity!=0))
                OpacityPanel();
            RefreshStartControls();
        }
    }
}
