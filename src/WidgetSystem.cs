using System;
using System.IO;
using System.Net;
using System.Globalization;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Forms;
using PowerLineStatus=System.Windows.Forms.PowerLineStatus;

namespace VantaGlass
{
    internal sealed partial class WidgetView
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryInfo
        {
            public uint Size, Load;
            public ulong Total, Free, Page, AvailablePage, Virtual, AvailableVirtual, Extended;
        }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryInfo memory);
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();

        static string Bytes(double value)
        {
            return value>=1073741824?(value/1073741824).ToString("0.0")+" GiB":
                value>=1048576?(value/1048576).ToString("0.0")+" MiB":(value/1024).ToString("0.0")+" KiB";
        }
        void SystemCard()
        {
            Readout(w.Kind=="cpu" || w.Kind=="drive" || w.Kind=="ram" || w.Kind=="battery");
            cadence=w.Kind=="drive"?60:w.Kind=="uptime"?15:w.Kind=="screen"?20:3;
            long a=0,b=0,stamp=0;
            update=n=>{
                if(preview){Show("Live data",WidgetLibrary.Find(w.Kind).Note);return;}
                switch(w.Kind) {
                    case "cpu":
                        long idle,kernel,user;
                        if(!GetSystemTimes(out idle,out kernel,out user)){Show("Unavailable","No CPU readings");return;}
                        long total=kernel+user;
                        if(a!=0 && total>a){
                            double used=Math.Max(0,Math.Min(1,1-(idle-b)/(double)(total-a)));
                            Show(Math.Round(used*100)+"%",Environment.ProcessorCount+" logical processors");Ratio(used);
                        }else Show("Sampling…","Waiting for a second reading");
                        a=total;b=idle;break;
                    case "ram":
                        var mem=new MemoryInfo{Size=(uint)Marshal.SizeOf(typeof(MemoryInfo))};
                        if(!GlobalMemoryStatusEx(ref mem) || mem.Total==0){Show("Unavailable","No memory readings");return;}
                        Show(Bytes(mem.Total-mem.Free),Bytes(mem.Free)+" available");Ratio(1-mem.Free/(double)mem.Total);break;
                    case "drive":
                        var drive=new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory));
                        long available=drive.AvailableFreeSpace;
                        Show(Bytes(available),drive.Name+"   /   Free of "+Bytes(drive.TotalSize));Ratio(1-available/(double)drive.TotalSize);break;
                    case "battery":
                        var power=SystemInformation.PowerStatus;
                        double battery=power.BatteryLifePercent;
                        string source=power.PowerLineStatus==PowerLineStatus.Online?"Plugged in":
                            power.PowerLineStatus==PowerLineStatus.Offline?"On battery":"Power status unknown";
                        if(battery<0 || battery>1 || (power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery)!=0)
                            {Show("No battery",source);Ratio(0);return;}
                        Show(Math.Round(battery*100)+"%",source);Ratio(battery);break;
                    case "uptime":
                        var span=TimeSpan.FromMilliseconds(GetTickCount64());
                        Show(span.Days+"d "+span.Hours+"h "+span.Minutes+"m","Includes time asleep");break;
                    case "screen":
                        var dpi=PresentationSource.FromVisual(this);
                        var size=Screen.PrimaryScreen.Bounds;
                        Show(size.Width+" × "+size.Height,dpi==null?"Primary display":"UI scale   /   "+Math.Round(100*dpi.CompositionTarget.TransformToDevice.M11)+"%");break;
                    case "process":
                        using(var proc=Process.GetCurrentProcess())Show(Bytes(proc.WorkingSet64),"Resident memory for VantaGlass");break;
                    case "net":
                        long down=0,up=0;
                        foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()){
                            if(adapter.OperationalStatus!=OperationalStatus.Up ||
                                (adapter.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211 && adapter.NetworkInterfaceType!=NetworkInterfaceType.Ethernet))continue;
                            try {var stats=adapter.GetIPStatistics();down+=stats.BytesReceived;up+=stats.BytesSent;}
                            catch(NetworkInformationException){}
                        }
                        long time=Stopwatch.GetTimestamp();
                        if(stamp==0)Show("Sampling…","Wi-Fi and Ethernet");
                        else {
                            double seconds=(time-stamp)/(double)Stopwatch.Frequency;
                            if(seconds>.1)Show(Bytes(Math.Max(0,down-a)/seconds)+"/s","Upload   /   "+Bytes(Math.Max(0,up-b)/seconds)+"/s");
                        }
                        stamp=time;a=down;b=up;break;
                }
            };
        }

        // No device location or background service. A visible, opted-in city
        // triggers two HTTPS requests at most every 30 minutes.
        sealed class SearchResponse { public Location[] results {get;set;} }
        sealed class Location {
            public string name {get;set;}
            public string country_code {get;set;}
            public double latitude {get;set;}
            public double longitude {get;set;}
        }
        sealed class WeatherResponse { public Conditions current {get;set;} }
        sealed class Conditions {
            public double temperature_2m {get;set;}
            public double relative_humidity_2m {get;set;}
            public double wind_speed_10m {get;set;}
        }
        static T Request<T>(string endpoint)
        {
            var request=(HttpWebRequest)WebRequest.Create(endpoint);
            request.Timeout=8000;request.ReadWriteTimeout=8000;
            request.AllowAutoRedirect=false;request.UserAgent="VantaGlass/2";
            using(var response=request.GetResponse())
            using(var reader=new StreamReader(response.GetResponseStream())){
                char[] data=new char[65536];
                int count=reader.ReadBlock(data,0,data.Length);
                if(count>=data.Length)throw new InvalidDataException();
                return new JavaScriptSerializer().Deserialize<T>(new string(data,0,count));
            }
        }
        static string[] Query(string city)
        {
            try {
                var search=Request<SearchResponse>("https://geocoding-api.open-meteo.com/v1/search?count=1&name="+Uri.EscapeDataString(city));
                if(search.results==null || search.results.Length==0)return new[]{"City not found","Edit the city name to try again."};
                var place=search.results[0];
                string query=String.Format(CultureInfo.InvariantCulture,
                    "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,relative_humidity_2m,wind_speed_10m",
                    place.latitude,place.longitude);
                var now=Request<WeatherResponse>(query).current;
                return new[]{now.temperature_2m.ToString("0.#")+" °C",place.name+", "+place.country_code+"   ·   "+DateTime.Now.ToString("HH:mm")+
                    "\nHumidity "+now.relative_humidity_2m+"%   ·   Wind "+now.wind_speed_10m+" km/h"};
            }catch(Exception){return new[]{"Unavailable","Check your connection. Retrying in 30 min."};}
        }
        void Weather()
        {
            Readout();
            Show("Weather",!w.WeatherOptIn?"Enable city lookup in the editor.":w.Body);
            Buttons(Key("Open-Meteo",()=>Process.Start("https://open-meteo.com/")),Key("GeoNames",()=>Process.Start("https://www.geonames.org/")));
            if(!w.WeatherOptIn || preview || String.IsNullOrWhiteSpace(w.Body) || w.Body.Length>80)return;
            DateTime due=DateTime.MinValue;
            Task<string[]> lookup=null;
            update=n=>{
                if(lookup!=null && lookup.IsCompleted) {
                    if(lookup.Status==TaskStatus.RanToCompletion)Show(lookup.Result[0],lookup.Result[1]);
                    else Show("Unavailable","Retrying in 30 min.");
                    lookup=null;
                }
                if(lookup!=null || DateTime.UtcNow<due)return;
                string city=w.Body;
                Show("Updating…",city);
                due=DateTime.UtcNow.AddMinutes(30);
                lookup=Task.Run(()=>Query(city));
            };
        }
    }
}
