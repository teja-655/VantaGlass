using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed class MeterSample
    {
        internal readonly string Text;
        internal readonly double Ratio;
        internal MeterSample(string text,double ratio=0)
        {
            Text=text;
            Ratio=Math.Min(1,Math.Max(0,ratio));
        }
        internal static MeterSample Percent(double percent)
        {
            percent=Math.Min(100,Math.Max(0,percent));
            return new MeterSample(Math.Round(percent)+"%",percent/100);
        }
    }

    // Windows PDH localizes the English counter path. A wildcard query tracks GPU
    // engines that appear and disappear without enumerating processes or their files.
    internal sealed class MeterCounters : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Value {internal uint Status;internal double Number;}
        [StructLayout(LayoutKind.Sequential)]
        struct Item {internal IntPtr Name;internal Value Reading;}

        [DllImport("pdh.dll",CharSet=CharSet.Unicode)]
        static extern uint PdhOpenQuery(string source,UIntPtr user,out IntPtr query);
        [DllImport("pdh.dll",CharSet=CharSet.Unicode)]
        static extern uint PdhAddEnglishCounter(IntPtr query,string path,UIntPtr user,out IntPtr counter);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);
        [DllImport("pdh.dll")]
        static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint format,IntPtr type,out Value value);
        [DllImport("pdh.dll",CharSet=CharSet.Unicode)]
        static extern uint PdhGetFormattedCounterArray(IntPtr counter,uint format,ref uint bytes,out uint count,IntPtr items);

        const uint MoreData=0x800007D2,AsDouble=0x200;
        IntPtr query,gpu,bytes,idle;
        bool ready,started;
        internal MeterCounters(bool wantGpu,bool wantDisk)
        {
            try
            {
                if(PdhOpenQuery(null,UIntPtr.Zero,out query)!=0){query=IntPtr.Zero;return;}
                if(wantGpu)gpu=Add(@"\GPU Engine(*)\Utilization Percentage");
                if(wantDisk)
                {
                    bytes=Add(@"\PhysicalDisk(_Total)\Disk Bytes/sec");
                    idle=Add(@"\PhysicalDisk(_Total)\% Idle Time");
                }
            }
            catch(EntryPointNotFoundException){Dispose();}
            catch(DllNotFoundException){query=IntPtr.Zero;}
        }

        IntPtr Add(string path)
        {
            IntPtr h;
            return PdhAddEnglishCounter(query,path,UIntPtr.Zero,out h)==0?h:IntPtr.Zero;
        }

        internal void Collect()
        {
            ready=query!=IntPtr.Zero && PdhCollectQueryData(query)==0;
        }

        static bool Valid(Value value)
        {
            return value.Status<=1 && !Double.IsNaN(value.Number) && !Double.IsInfinity(value.Number);
        }

        internal MeterSample Disk()
        {
            if(!ready || bytes==IntPtr.Zero)return new MeterSample("Unavailable");
            if(!started)return new MeterSample("Sampling…");
            Value amount,free;
            if(PdhGetFormattedCounterValue(bytes,AsDouble,IntPtr.Zero,out amount)!=0 || !Valid(amount))
                return new MeterSample("Unavailable");
            string speed=MeterReader.Rate(amount.Number);
            if(idle==IntPtr.Zero || PdhGetFormattedCounterValue(idle,AsDouble,IntPtr.Zero,out free)!=0 || !Valid(free))
                return new MeterSample(speed);
            double busy=Math.Max(0,Math.Min(100,100-free.Number));
            return new MeterSample(speed+"  ·  "+Math.Round(busy)+"%",busy/100);
        }

        internal MeterSample Gpu()
        {
            if(!ready || gpu==IntPtr.Zero)return new MeterSample("Unavailable");
            if(!started)return new MeterSample("Sampling…");
            uint size=0,count;
            if(PdhGetFormattedCounterArray(gpu,AsDouble,ref size,out count,IntPtr.Zero)!=MoreData ||
                size==0 || size>16777216)return new MeterSample("Unavailable");
            IntPtr buffer=Marshal.AllocHGlobal((int)size);
            try
            {
                int stride=Marshal.SizeOf(typeof(Item));
                if(PdhGetFormattedCounterArray(gpu,AsDouble,ref size,out count,buffer)!=0 || count>size/stride)
                    return new MeterSample("Unavailable");
                // Each process contributes to an adapter's physical engine.
                // Combine shares of the SAME engine, then report the busiest engine.
                var totals=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
                double peak=0;
                for(int i=0;i<count;i++)
                {
                    var item=(Item)Marshal.PtrToStructure(IntPtr.Add(buffer,i*stride),typeof(Item));
                    if(item.Name==IntPtr.Zero || !Valid(item.Reading))continue;
                    string name=Marshal.PtrToStringUni(item.Name);
                    int start=name.IndexOf("_luid_",StringComparison.OrdinalIgnoreCase);
                    if(start<0)continue;
                    int end=name.IndexOf("_engtype_",start,StringComparison.OrdinalIgnoreCase);
                    string engine=end<0?name.Substring(start):name.Substring(start,end-start);
                    double share;
                    totals.TryGetValue(engine,out share);
                    totals[engine]=share+=Math.Max(0,item.Reading.Number);
                    peak=Math.Max(peak,share);
                }
                return totals.Count==0?new MeterSample("Unavailable"):MeterSample.Percent(peak);
            }
            finally {Marshal.FreeHGlobal(buffer);}
        }

        internal void EndSample(){started=ready;}
        public void Dispose()
        {
            if(query!=IntPtr.Zero)PdhCloseQuery(query);
            query=IntPtr.Zero;
        }
    }

    // One reader per running HUD, or per explicit one-shot preview. Construction is
    // cheap. Hardware discovery and sampling happen on a worker, never in a UI tick.
    internal sealed class MeterReader : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatus
        {
            internal uint Size, Load;
            internal ulong Total, Available, PageTotal, PageAvailable, VirtualTotal, VirtualAvailable, Extended;
        }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus info);

        readonly bool cpu,ram,power,gpu,disk,network,clock,hour24;
        MeterCounters counters;
        long lastIdle,lastTotal,stamp;
        Dictionary<string,IPInterfaceStatistics> adapters=new Dictionary<string,IPInterfaceStatistics>();
        internal MeterReader(Options o)
        {
            cpu=o.MeterCPU;ram=o.MeterRAM;power=o.MeterPower;gpu=o.MeterGPU;
            disk=o.MeterDisk;network=o.MeterNetwork;clock=o.MeterClock;hour24=o.TwentyFour;
        }

        internal static string Rate(double amount)
        {
            if(amount>=1073741824)return (amount/1073741824).ToString("0.0")+" GiB/s";
            if(amount>=1048576)return (amount/1048576).ToString("0.0")+" MiB/s";
            return Math.Round(Math.Max(0,amount/1024))+" KiB/s";
        }

        MeterSample Cpu()
        {
            long idle,kernel,user;
            if(!GetSystemTimes(out idle,out kernel,out user))return new MeterSample("Unavailable");
            long total=kernel+user;
            var reading=lastTotal>0 && total>lastTotal
                ?MeterSample.Percent(100*(1-(idle-lastIdle)/(double)(total-lastTotal))):new MeterSample("Sampling…");
            lastTotal=total;lastIdle=idle;
            return reading;
        }
        static MeterSample Ram()
        {
            var ram=new MemoryStatus {Size=(uint)Marshal.SizeOf(typeof(MemoryStatus))};
            if(!GlobalMemoryStatusEx(ref ram) || ram.Total==0 || ram.Available>ram.Total)return new MeterSample("Unavailable");
            const double gib=1073741824.0;
            double used=ram.Total-ram.Available;
            return new MeterSample(String.Format("{0:0.0} / {1:0.0} GiB",used/gib,ram.Total/gib),used/ram.Total);
        }
        static MeterSample Power()
        {
            var supply=Forms.SystemInformation.PowerStatus;
            var flags=supply.BatteryChargeStatus;
            double level=supply.BatteryLifePercent;
            bool plugged=supply.PowerLineStatus==Forms.PowerLineStatus.Online;
            if(flags==Forms.BatteryChargeStatus.Unknown || (flags&Forms.BatteryChargeStatus.NoSystemBattery)!=0 ||
                level<0 || level>1)return new MeterSample(plugged?"AC power":"Unavailable");
            return new MeterSample(Math.Round(level*100)+"%"+(plugged?"  ·  AC":""),level);
        }
        MeterSample Network()
        {
            var current=new Dictionary<string,IPInterfaceStatistics>();
            long down=0,up=0;
            bool baseline=false;
            foreach(var item in NetworkInterface.GetAllNetworkInterfaces())
            {
                if(item.OperationalStatus!=OperationalStatus.Up ||
                   (item.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211 &&
                    item.NetworkInterfaceType!=NetworkInterfaceType.Ethernet))continue;
                try
                {
                    var now=item.GetIPStatistics();
                    current[item.Id]=now;
                    IPInterfaceStatistics previous;
                    if(!adapters.TryGetValue(item.Id,out previous))continue;
                    down+=Math.Max(0,now.BytesReceived-previous.BytesReceived);
                    up+=Math.Max(0,now.BytesSent-previous.BytesSent);
                    baseline=true;
                }
                catch(NetworkInformationException){}
            }
            adapters=current;
            long timestamp=Stopwatch.GetTimestamp();
            double duration=(timestamp-stamp)/(double)Stopwatch.Frequency;
            stamp=timestamp;
            if(current.Count==0)return new MeterSample("No active adapter");
            if(!baseline || duration<.01)return new MeterSample("Sampling…");
            return new MeterSample("↓ "+Rate(down/duration)+"   ↑ "+Rate(up/duration));
        }

        static MeterSample TryRead(Func<MeterSample> read)
        {
            try{return read();}
            catch(Exception){return new MeterSample("Unavailable");}
        }
        internal Dictionary<string,MeterSample> Read()
        {
            var values=new Dictionary<string,MeterSample>();
            if(cpu)values["CPU"]=TryRead(Cpu);
            if(ram)values["RAM"]=TryRead(Ram);
            if(power)values["Battery"]=TryRead(Power);
            if(network)values["Network"]=TryRead(Network);
            if(clock)values["Time"]=new MeterSample(DateTime.Now.ToString(hour24?"HH:mm":"h:mm tt"));
            if(gpu || disk)
            {
                if(counters==null)counters=new MeterCounters(gpu,disk);
                counters.Collect();
                if(gpu)values["GPU"]=TryRead(counters.Gpu);
                if(disk)values["Disk I/O"]=TryRead(counters.Disk);
                counters.EndSample();
            }
            return values;
        }
        public void Dispose(){if(counters!=null)counters.Dispose();}
    }

    internal sealed class MeterCard : Border
    {
        readonly Dictionary<string,TextBlock> numbers=new Dictionary<string,TextBlock>();
        readonly Dictionary<string,Border> bars=new Dictionary<string,Border>();
        const double WidthOfBar=248;

        internal MeterCard(Options o,string accent)
        {
            bool compact=o.MeterStyle=="Compact", solid=o.MeterStyle=="Solid";
            var tint=ClockArt.Accent(accent);
            var signal=ClockArt.Brush(ClockArt.Mix(tint,Colors.White,.35));
            Width=282;
            CornerRadius=new CornerRadius(compact?13:19);
            BorderThickness=new Thickness(1);
            BorderBrush=ClockArt.Brush(ClockArt.Mix(Colors.White,tint,.5,90));
            Background=solid?(Brush)ClockArt.Brush(Color.FromRgb(16,16,22)):
                new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink,tint,.12,222),
                    ClockArt.Mix(ClockArt.Ink,tint,.015,242),55);
            var body=new StackPanel {Margin=new Thickness(16,10,16,14)};
            var header=new Grid {Height=25};
            var label=ClockArt.Label("System",14,Brushes.White);
            label.HorizontalAlignment=HorizontalAlignment.Left;
            header.Children.Add(label);
            var glyph=ClockArt.Icon("M1,9 L7,9 10,2 15,16 18,9 25,9",22);
            glyph.Stroke=signal;glyph.HorizontalAlignment=HorizontalAlignment.Right;
            header.Children.Add(glyph);
            body.Children.Add(header);
            var names=new[]{"CPU","RAM","GPU","Disk I/O","Network","Battery","Time"};
            var selected=new[]{o.MeterCPU,o.MeterRAM,o.MeterGPU,o.MeterDisk,o.MeterNetwork,o.MeterPower,o.MeterClock};
            for(int i=0;i<names.Length;i++)
            {
                if(!selected[i])continue;
                string key=names[i];
                var row=new Grid {Height=compact?22:30};
                var name=ClockArt.Label(key,12,ClockArt.Brush(Color.FromRgb(199,198,215)));
                name.HorizontalAlignment=HorizontalAlignment.Left;
                numbers[key]=ClockArt.Label("—",12,Brushes.White);
                numbers[key].MaxWidth=185;
                numbers[key].HorizontalAlignment=HorizontalAlignment.Right;
                row.Children.Add(name);
                row.Children.Add(numbers[key]);
                body.Children.Add(row);
                if(compact || key=="Network" || key=="Time")continue;
                var line=new Grid {Height=3,Width=WidthOfBar};
                line.Children.Add(new Border {Background=ClockArt.Brush(Color.FromArgb(40,255,255,255)),
                    CornerRadius=new CornerRadius(2)});
                bars[key]=new Border {Width=0,HorizontalAlignment=HorizontalAlignment.Left,
                    Background=new LinearGradientBrush(tint,signal.Color,0),CornerRadius=new CornerRadius(2)};
                line.Children.Add(bars[key]);
                body.Children.Add(line);
            }
            if(numbers.Count==0)body.Children.Add(ClockArt.Label("Choose a reading in Live stats",12,signal));
            Child=body;
        }

        internal void Update(Dictionary<string,MeterSample> values)
        {
            foreach(var kv in values)
            {
                TextBlock number;
                if(!numbers.TryGetValue(kv.Key,out number))continue;
                number.Text=kv.Value.Text;
                number.ToolTip=kv.Value.Text;
                Border bar;
                if(bars.TryGetValue(kv.Key,out bar))bar.Width=WidthOfBar*kv.Value.Ratio;
            }
        }
    }

    internal sealed class Meter : Window
    {
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr hwnd,int index,int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

        readonly MeterCard panel;
        readonly string anchor;
        CancellationTokenSource session;

        internal Meter(Options o,string tint,Action<string> command)
        {
            Title="VantaGlass live stats";
            WindowStartupLocation=WindowStartupLocation.Manual;
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            ShowInTaskbar=ShowActivated=false;
            AllowsTransparency=UseLayoutRounding=true;
            Background=Brushes.Transparent;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            panel=new MeterCard(o,tint);
            panel.ToolTip="Right-click to customize live stats";
            Content=panel;
            panel.Measure(new Size(500,500));
            Width=panel.Width;Height=Math.Ceiling(panel.DesiredSize.Height);
            anchor=o.MeterAnchor;
            Position();
            MouseRightButtonUp+=delegate{if(command!=null)command("stats");};
            SourceInitialized+=delegate{
                var hwnd=new WindowInteropHelper(this).Handle;
                SetStyle(hwnd,-20,GetStyle(hwnd,-20)|0x08000080);
            };
            Loaded+=delegate{
                SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(1),0,0,0,0,0x13);
            };
            IsVisibleChanged+=delegate{
                Stop();
                if(IsVisible && o.ShowMeter && (o.MeterCPU || o.MeterRAM || o.MeterPower || o.MeterGPU ||
                    o.MeterDisk || o.MeterNetwork || o.MeterClock))
                {
                    session=new CancellationTokenSource();
                    Run(o,session);
                }
            };
            Closed+=delegate{Stop();};
        }

        internal FrameworkElement View {get{return panel;}}

        void Position()
        {
            var area=SystemParameters.WorkArea;
            Left=anchor.EndsWith("left",StringComparison.Ordinal)?area.Left+24:Math.Max(area.Left,area.Right-Width-24);
            Top=anchor.StartsWith("Upper",StringComparison.Ordinal)?area.Top+24:Math.Max(area.Top,area.Bottom-Height-24);
        }
        void Stop()
        {
            var previous=session;
            session=null;
            if(previous!=null)previous.Cancel();
        }
        async void Run(Options options,CancellationTokenSource source)
        {
            var cancel=source.Token;
            int milliseconds=Math.Max(1,Math.Min(15,options.MeterRefresh))*1000;
            try
            {
                using(var reader=new MeterReader(options))
                {
                    while(!cancel.IsCancellationRequested)
                    {
                        var data=await Task.Run(()=>reader.Read(),cancel);
                        if(cancel.IsCancellationRequested)return;
                        Position();
                        panel.Update(data);
                        await Task.Delay(milliseconds,cancel);
                    }
                }
            }
            catch(OperationCanceledException){}
            catch(Exception ex){panel.ToolTip="Sampling stopped. "+ex.Message;}
            finally
            {
                if(session==source)session=null;
                source.Dispose();
            }
        }
    }
}
