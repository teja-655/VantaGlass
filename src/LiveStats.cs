using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        void StatsPage()
        {
            bool running=meter!=null && meter.IsVisible;
            var preview=new MeterCard(o,Tint);
            preview.Measure(new Size(500,500));
            double height=Math.Max(214,preview.DesiredSize.Height+37);
            var hero=Banner(Active,height);
            hero.Children.Add(Shade());
            string headline=running?"Live on desktop":o.ShowMeter?"Ready for desktop":"Monitor off";
            var status=Text(running?"The preview shares the desktop readings.":o.ShowMeter?
                "Start the desktop to show your monitor.":"Try a reading without starting the desktop.",14,"#E1DEE6");
            var actions=Row(Btn(o.ShowMeter?"Turn off":"Enable monitor",delegate{
                o.ShowMeter=!o.ShowMeter;
                Change();
                if(o.ShowMeter&&!o.Enabled)Say("Live stats will appear when you start the desktop.");
            },!o.ShowMeter));
            FrameworkElement sample;
            if(running)
            {
                // Mirror the active panel. A second set of hardware counters would double the work.
                sample=new Border {
                    Width=meter.Width,Height=meter.Height,Background=new VisualBrush(meter.View) {Stretch=Stretch.Uniform}
                };
            }
            else
            {
                sample=preview;
                Button read=null;
                read=Btn("Test readings",delegate{ReadOnce(preview,status,read);});
                read.IsEnabled=o.MeterCPU || o.MeterRAM || o.MeterGPU || o.MeterNetwork || o.MeterDisk || o.MeterPower || o.MeterClock;
                actions.Children.Add(Space(read,9));
            }
            sample.HorizontalAlignment=HorizontalAlignment.Right;
            sample.VerticalAlignment=VerticalAlignment.Center;
            hero.Children.Add(Space(sample,0,0,42));
            var intro=Stack(Text("SYSTEM MONITOR",11,"#FF9FB1",true),Space(Text(headline,30,ink,true),0,4),
                Space(status,0,6),Space(actions,0,21));
            intro.HorizontalAlignment=HorizontalAlignment.Left;
            hero.Children.Add(Space(intro,30));
            Body.Children.Add(Space(hero,0,0,0,13));
            Setting("Display style","Compact shows numbers without progress bars.",
                Choice(new[]{"Glass","Compact","Solid"},o.MeterStyle,v=>o.MeterStyle=v));
            Setting("Position","Right-click the monitor to open this page.",Choice(Options.Positions,o.MeterAnchor,v=>o.MeterAnchor=v));
            Setting("Refresh rate","Longer intervals reduce background work.",Choice(new[]{"1 s","3 s","5 s","10 s","15 s"},
                o.MeterRefresh+" s",v=>o.MeterRefresh=Int32.Parse(v.Split(' ')[0])));
            Section("Readings");
            Toggle("Processor","CPU usage across logical processors.",o.MeterCPU,v=>o.MeterCPU=v);
            Toggle("Memory","Used and total physical RAM.",o.MeterRAM,v=>o.MeterRAM=v);
            Toggle("Graphics","Busiest GPU engine. Requires compatible Windows graphics counters.",o.MeterGPU,v=>o.MeterGPU=v);
            Toggle("Disk activity","Combined read and write rate across disks, with busy time when available.",o.MeterDisk,v=>o.MeterDisk=v);
            Toggle("Network","Download and upload rates across active Wi-Fi and Ethernet adapters.",o.MeterNetwork,v=>o.MeterNetwork=v);
            Toggle("Battery","Remaining charge and external power status.",o.MeterPower,v=>o.MeterPower=v);
            Toggle("Local time","Uses the hour format selected on Glass clock.",o.MeterClock,v=>o.MeterClock=v);
        }

        async void ReadOnce(MeterCard card,TextBlock status,Button button)
        {
            if(test || !button.IsEnabled)return;
            button.IsEnabled=false;
            status.Text="Measuring activity…";
            try
            {
                using(var reader=new MeterReader(o))
                {
                    await Task.Run(()=>reader.Read());
                    await Task.Delay(1050);
                    if(!card.IsLoaded)return;
                    var values=await Task.Run(()=>reader.Read());
                    if(!card.IsLoaded)return;
                    card.Update(values);
                    status.Text="Snapshot taken at "+DateTime.Now.ToString(o.TwentyFour?"HH:mm:ss":"h:mm:ss tt")+".";
                }
            }
            catch(Exception){status.Text="Windows could not read the selected counters.";}
            finally {button.IsEnabled=true;}
        }
    }
}
