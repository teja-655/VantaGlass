using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace VantaGlass
{
    // Optional integration via the installed application's own command line.
    // Never load foreign libraries or write directly to the other app's profile.
    internal sealed class LiteDesktop
    {
        internal static readonly string[] Bars={"Clear","Unified","Tiles","Smooth","Shelf","Notch"};
        internal static readonly string[] Menus={"Crystal","Frosted","Bento","Docked","Wireframe","Obsidian"};
        static readonly string[] barIds={"clear","dock","tiles","islands","shelf","notch"};
        static readonly string[] menuIds={"clear","glass","bento","docked","frame","obsidian"};
        internal static readonly string[] Sizes={"Compact","Standard","Wide"};
        static string Local{get{return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);}}
        internal static string StudioExe{get{return Path.Combine(Local,"Programs","LiteWallpaper","LiteWallpaper.exe");}}
        static string Runtime{get{return Path.Combine(Path.GetDirectoryName(StudioExe),"LiteWallpaper.Runtime.exe");}}
        static string Data(bool bar){return Path.Combine(Local,"LiteWallpaper",bar?"taskbar.json":"start-menu.json");}
        static string Backup{get{return Path.Combine(Store.Root,"lite-appearance-undo.json");}}
        internal static bool CanRestore{get{return File.Exists(Backup);}}
        internal static bool Installed
        {
            get{
                try{
                    foreach(var file in new[]{StudioExe,Runtime}){
                        if(!File.Exists(file))return false;
                        var info=FileVersionInfo.GetVersionInfo(file);
                        if(info.ProductName!="Lite Wallpaper" || info.OriginalFilename!=Path.GetFileName(file) || info.FileMajorPart!=4)return false;
                    }
                    return true;
                }catch{return false;}
            }
        }
        internal static bool Running
        {
            get{
                using(var me=Process.GetCurrentProcess()){
                    bool match=false;
                    foreach(var p in Process.GetProcessesByName("LiteWallpaper.Runtime"))
                    using(p)try{
                        if(p.SessionId==me.SessionId && String.Equals(p.MainModule.FileName,Runtime,StringComparison.OrdinalIgnoreCase))match=true;
                    }catch(Exception){}
                    return match;
                }
            }
        }
        internal static void Open()
        {
            if(!Installed)throw new InvalidOperationException("Install Lite Wallpaper 4 in its default location, then refresh.");
            using(Process.Start(new ProcessStartInfo(StudioExe){WorkingDirectory=Path.GetDirectoryName(StudioExe),UseShellExecute=false})){}
        }
        internal static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=262144,RecursionLimit=24};}
        internal static string Field(Map data,string key)
        {
            object value;
            return data!=null && data.TryGetValue(key,out value)?Convert.ToString(value):"";
        }
        static Map Part(Map data,string key)
        {
            object value;
            return data!=null && data.TryGetValue(key,out value)?value as Map:null;
        }
        static Map ReadFile(string file)
        {
            if(!File.Exists(file))throw new InvalidOperationException("Open Lite Wallpaper first. Apply its taskbar and Start styles once, then refresh.");
            if(new FileInfo(file).Length>32768)throw new IOException("Unexpected appearance settings size.");
            var v=Json().Deserialize<Map>(File.ReadAllText(file));
            if(v==null)throw new IOException("Appearance settings unreadable.");
            return v;
        }
        internal static int Number(Map m,string key,int fallback,int high)
        {
            int value;
            return Int32.TryParse(Field(m,key),out value) && value>=0 && value<=high?value:fallback;
        }
        internal static Map Read(bool bar)
        {
            var map=ReadFile(Data(bar));
            int schema=Number(map,"schema",0,2);
            if(schema<1 || (bar && schema!=1) || !map.ContainsKey("enabled") || !map.ContainsKey("style") ||
                map.Values.Any(v=>!(v is string || v is int || v is bool)))
                throw new InvalidOperationException("Unsupported Lite appearance format. Open its full editor.");
            return map;
        }
        internal static string Label(Map map,bool bar)
        {
            int i=Array.IndexOf(bar?barIds:menuIds,Field(map,"style"));
            return i<0?"":(bar?Bars:Menus)[i];
        }
        internal static Map Edit(Map before,bool bar,string choice,int opacity,int radius,int rim,string size)
        {
            int index=Array.IndexOf(bar?Bars:Menus,choice);
            if(index<0 || opacity<0 || opacity>100 || radius<0 || radius>(bar?24:28) || rim<0 || rim>100 || !Sizes.Contains(size))
                throw new InvalidDataException("Choose a supported style and size.");
            var v=new Map(before);
            v["style"]=(bar?barIds:menuIds)[index];
            v["enabled"]=true;v["opacity"]=opacity;v["corner_radius"]=radius;
            if(bar)v["rim_intensity"]=rim;
            else v["size"]=size.ToLowerInvariant();
            return v;
        }
        // Only undo the fields we own. Preserve unrelated changes and never
        // turn a profile entry into a program path, verb or command argument.
        static string[] Keys(bool bar){return new[]{"style","enabled","opacity","corner_radius",bar?"rim_intensity":"size"};}
        internal static bool Matches(Map actual,Map wanted,bool bar)
        {
            return Keys(bar).All(k=>wanted.ContainsKey(k) && actual.ContainsKey(k) && Object.Equals(actual[k],wanted[k]));
        }
        static Map Fields(Map source,bool bar)
        {
            var result=new Map();
            foreach(string k in Keys(bar)){
                if(!source.ContainsKey(k))throw new InvalidDataException("Incomplete Lite settings. Save the design once in its full editor.");
                result[k]=source[k];
            }
            return result;
        }
        internal static Map Reverse(Map current,Map before,Map after,bool bar)
        {
            if(Matches(current,before,bar))return current;
            if(!Matches(current,after,bar))throw new InvalidOperationException("A style changed outside VantaGlass. Undo stopped to preserve it.");
            var v=new Map(current);
            foreach(var entry in Fields(before,bar))v[entry.Key]=entry.Value;
            return v;
        }
        static void Journal(Map oldBar,Map oldMenu,Map newBar,Map newMenu)
        {
            var plan=new Map{{"bar",Fields(oldBar,true)},{"menu",Fields(oldMenu,false)},
                {"newBar",Fields(newBar,true)},{"newMenu",Fields(newMenu,false)}};
            Directory.CreateDirectory(Store.Root);
            string file=Backup+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(file,Json().Serialize(plan),new UTF8Encoding(false));
                if(CanRestore)File.Replace(file,Backup,null);else File.Move(file,Backup);
            }finally{if(File.Exists(file))File.Delete(file);}
        }
        static string Quote(string full)
        {
            if(String.IsNullOrEmpty(full)||full.Contains("\"")||!Path.IsPathRooted(full)||!File.Exists(full))
                throw new InvalidDataException("A local file is required.");
            return "\""+Path.GetFullPath(full)+"\"";
        }
        static Map Call(string args,bool allowStart=false)
        {
            if(!Installed || (!allowStart && !Running))throw new InvalidOperationException("Open Lite Wallpaper and apply a scene before using its controls.");
            var config=new ProcessStartInfo(Runtime,args){WorkingDirectory=Path.GetDirectoryName(Runtime),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
            using(var p=Process.Start(config)){
                var reply=p.StandardOutput.ReadLineAsync();
                if(!reply.Wait(12000) || String.IsNullOrEmpty(reply.Result))throw new IOException("No reply from Lite. Refresh before trying again.");
                var response=Json().Deserialize<Map>(reply.Result);
                if(!String.Equals(Field(response,"ok"),"true",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Lite declined the request. Open the Lite editor to check compatibility.");
                return response;
            }
        }
        internal static string Status()
        {
            var reply=Call("--status");
            var bar=Part(reply,"taskbar");var start=Part(reply,"start_menu");
            return "Lite "+Field(reply,"version")+"    /    Taskbar "+Field(bar,"effective_style")+" · "+Field(bar,"tap_status")+
                "    /    Start "+Field(start,"style")+" · "+Field(start,"tap_status");
        }
        internal static void Playback(string name)
        {
            if(name!="pause" && name!="resume" && name!="next" && name!="previous")throw new ArgumentException();
            Call("--"+name);
        }
        internal static void SetScene(Scene s)
        {
            if(!s.BuiltIn || !s.Available)throw new InvalidOperationException("Use a bundled scene.");
            Call((s.Video?"--set-video ":"--set-image ")+Quote(s.Media)+(s.Video?" --poster "+Quote(s.Poster):"")+" --fit fill",true);
        }
        static void Write(bool bar,Map old,Map value)
        {
            if(Matches(old,value,bar))return;
            var fresh=Read(bar);
            if(!Matches(fresh,old,bar))throw new InvalidOperationException("Appearance changed. Refresh before applying.");
            foreach(var pair in Fields(value,bar))fresh[pair.Key]=pair.Value;
            string file=Path.Combine(Store.Root,Guid.NewGuid().ToString("N")+".json");
            try{
                File.WriteAllText(file,Json().Serialize(fresh),new UTF8Encoding(false));
                Call((bar?"--taskbar-config":"--start-menu-config")+" --payload-file "+Quote(file));
                if(!Matches(Read(bar),fresh,bar))throw new IOException("Lite did not save the requested style. Check its full editor.");
            }finally{if(File.Exists(file))File.Delete(file);}
        }
        internal static void Apply(Map expectedBar,Map expectedMenu,Map nextBar,Map nextMenu)
        {
            if(!Running)throw new InvalidOperationException("Start Lite Wallpaper first.");
            var bar=Read(true);var menu=Read(false);
            if(!Matches(bar,expectedBar,true)||!Matches(menu,expectedMenu,false))
                throw new InvalidOperationException("Lite changed since this draft was opened. Refresh and try again.");
            if(Matches(bar,nextBar,true)&&Matches(menu,nextMenu,false))return;
            Journal(bar,menu,nextBar,nextMenu);
            try{Write(true,bar,nextBar);Write(false,menu,nextMenu);}
            catch{
                try{Undo();}catch{throw new IOException("Apply was interrupted. Check both styles and use Undo Lite after reconnecting.");}
                throw;
            }
        }
        internal static void Undo()
        {
            if(!CanRestore)return;
            var j=ReadFile(Backup);var bar=Read(true);var menu=Read(false);
            var oldBar=Reverse(bar,Part(j,"bar"),Part(j,"newBar"),true);
            var oldMenu=Reverse(menu,Part(j,"menu"),Part(j,"newMenu"),false);
            Write(false,menu,oldMenu);Write(true,bar,oldBar);
            File.Delete(Backup);
        }
    }
}
