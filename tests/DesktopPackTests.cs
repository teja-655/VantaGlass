using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace VantaGlass
{
    // These tests never read or write the user's profile. Images are generated
    // for each run and only the dedicated throwaway folder is cleaned up.
    internal static class DesktopPackTests
    {
        static void WithScratch(Action<string> action)
        {
            string prior=Store.Root;
            string root=Path.Combine(Path.GetTempPath(),"vg-pack-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try{
                Store.Root=Path.Combine(root,"Profile");
                action(root);
            }
            finally{
                Store.Root=prior;
                Clean(root);
            }
        }
        static void Clean(string dir)
        {
            if(!Directory.Exists(dir) || (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
            foreach(var file in Directory.GetFiles(dir))File.Delete(file);
            foreach(var sub in Directory.GetDirectories(dir))Clean(sub);
            Directory.Delete(dir);
        }

        // Rebuild a pack with a valid checksum. A checksum alone must never
        // authorize a path, executable payload, unexpected setting or raw URL.
        static byte[] Rewrite(byte[] bytes,Func<string,string> change,bool badImage=false)
        {
            const int magicLength=12;
            int prefix=magicLength+4, size=BitConverter.ToInt32(bytes,magicLength);
            string text=Encoding.UTF8.GetString(bytes,prefix,size);
            string altered=change(text);
            if(altered==text && !badImage)throw new Exception("Invalid pack fixture made no change.");
            byte[] header=Encoding.UTF8.GetBytes(altered);
            using(var dst=new MemoryStream()){
                dst.Write(bytes,0,magicLength);
                dst.Write(BitConverter.GetBytes(header.Length),0,4);
                dst.Write(header,0,header.Length);
                int start=prefix+size;
                if(badImage){dst.WriteByte(0);start++;}
                dst.Write(bytes,start,bytes.Length-start-32);
                using(var hash=SHA256.Create()){
                    byte[] checksum=hash.ComputeHash(dst.ToArray());
                    dst.Write(checksum,0,checksum.Length);
                }
                return dst.ToArray();
            }
        }

        static bool Rejected(Action act)
        {
            try{act();}
            catch(InvalidDataException){return true;}
            catch(EndOfStreamException){return true;}
            catch(InvalidOperationException){return true;}
            return false;
        }
        static string Encode(Options o){return new JavaScriptSerializer().Serialize(o);}
        static Scene Local(string file)
        {
            return new Scene{Id=Guid.NewGuid().ToString("N"),Name="secret-label",FileName=file,
                Cover=file,Accent="#B3133D",Tag="secret-tag"};
        }
        static Scene Picture(string root,string name,int pixels)
        {
            string file=Path.Combine(root,name);
            using(var img=new System.Drawing.Bitmap(pixels,8)){
                img.SetPixel(2,3,System.Drawing.Color.Crimson);
                img.Save(file,System.Drawing.Imaging.ImageFormat.Png);
            }
            return Local(file);
        }

        // The release self-test can run headless. This additional Windows media
        // probe runs with --test-standalone on a PC with working video codecs.
        internal static void Video()
        {
            WithScratch(delegate(string root){
                var source=new Options();
                var movie=Local(Path.Combine(Store.Media,"Crimson-Eclipse-Live.mp4"));
                movie.Cover=Path.Combine(Store.Media,"Crimson-Eclipse.png");
                source.Imports.Add(movie);source.Night=movie.Id;
                string path=Path.Combine(root,"video.vglasspack");
                DesktopPack.Export(source,path,true);
                var result=new Options();
                DesktopPack.Read(path).Apply(result);
                var imported=result.Imports.Single();
                if(imported.Id!=result.Night || result.Day!=source.Day || !imported.Video || !imported.Available ||
                   !File.ReadAllBytes(imported.Media).SequenceEqual(File.ReadAllBytes(movie.Media)) ||
                   !File.ReadAllBytes(imported.Poster).SequenceEqual(File.ReadAllBytes(movie.Poster)))
                    throw new InvalidDataException("The video or its poster changed during transfer.");
                Console.WriteLine("PASS Windows validated an imported video and its poster. Both match the originals.");
            });
        }

        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=delegate(bool ok,string reason){
                if(!ok)throw new InvalidOperationException("Desktop transfer check failed. "+reason);
                count++;
            };
            string originalRoot=Store.Root;
            WithScratch(delegate(string folder){
                var source=new Options{
                    Day="sakura",Night="eclipse",StartDay=345,StartNight=1234,
                    Weekends=true,WeekendDay=400,WeekendNight=1222,
                    ShowClock=true,ClockFace="Outline",NightFace="Flip",Scale=1.75,
                    ClockTint="#BB1350",ClockAnchor="Middle left",X=911,Y=221,
                    ClockCaption="secret-caption",PointerStartup=true,Keys=true,SyncLock=true,
                    Battery="Half",PauseCovered=true,Speed=85,Muted=false,Taskbar="Clear",
                    PausedApps="secret-app.exe",Color="Rose",ShowIsland=true
                };
                source.IslandStyle.Preset("Cinema");
                source.IslandStyle.X=476;
                source.IslandStyle.Y=129;
                source.WheelPaths[1]=@"C:\secret-path\app.exe";
                source.Pins.Add("secret-pin");
                source.Tasks.Add(new WorkItem{Title="secret-task"});
                string name=Path.Combine(folder,"example.vglasspack");
                string snapshot=Encode(source);
                check(!DesktopPack.NeedsMedia(source),"Bundled scenes should not need local files.");
                DesktopPack.Export(source,name,false);
                byte[] builtIn=File.ReadAllBytes(name);
                check(builtIn.Length<=16432,"Built-in pack contains only its manifest and checksum.");
                check(Encode(source)==snapshot,"Export changed the source profile.");
                string contents=Encoding.UTF8.GetString(builtIn);
                check(!contents.Contains("secret-") && !contents.Contains("Taskbar") &&
                    !contents.Contains("PointerStartup") && !contents.Contains("SyncLock") &&
                    !contents.Contains("Keys") && !contents.Contains("WheelPaths"),"Private or system settings escaped.");
                var result=DesktopPack.Read(name);
                check(result.Summary.Contains("05:45") && result.Summary.Contains("20:34") &&
                    result.Summary.Contains("Crimson Eclipse") && result.Summary.Contains("Midnight Sakura"),
                    "Preview did not show the chosen schedule.");
                var target=new Options{ClockCaption="local-only",Taskbar="Frost",Enabled=false,Wallpaper=false,
                    Muted=true,FolderMode=true,ByTheme=true,Cycle=true,Override="crossing",Until=DateTime.MaxValue.Ticks};
                target.Pins.Add("existing");
                result.Apply(target);
                check(!Directory.Exists(Store.Root),"A built-in pack created files during preview or import.");
                check(target.Day=="sakura" && target.Night=="eclipse" && target.StartDay==345 && target.StartNight==1234 &&
                    target.Weekends && target.WeekendDay==400 && target.WeekendNight==1222,"Schedule did not survive.");
                check(target.ClockFace=="Outline" && target.NightFace=="Flip" && target.Scale==1.75 &&
                    target.ClockAnchor=="Middle left" && target.ClockTint=="#BB1350","Clock styling did not survive.");
                check(target.X==-1 && target.Y==-1 && target.IslandStyle.X==0 && target.IslandStyle.Y==0,
                    "Positions from a different display escaped.");
                check(target.ShowIsland && target.IslandStyle.Motif=="Pulse" && target.IslandStyle.Media &&
                    target.Speed==85 && target.Color=="Rose","Island or playback styling did not survive.");
                check(!target.Enabled && !target.Wallpaper && target.Muted && target.Taskbar=="Frost" &&
                    target.ClockCaption=="local-only" && !target.PointerStartup && !target.Keys && !target.SyncLock &&
                    target.Pins.Single()=="existing" && target.Tasks.Count==0,"Import changed unrelated settings.");
                check(!target.FolderMode && !target.ByTheme && !target.Cycle && target.Override=="" && target.Until==0,
                    "A stale automation override hides the imported scenes.");
                check(Rejected(()=>DesktopPack.Export(source,Path.Combine(folder,"bad.exe"),false)),"Wrong extension accepted.");

                Scene day=Picture(folder,"secret-day.png",15),night=Picture(folder,"secret-night.png",23);
                source.Imports.Add(day);source.Imports.Add(night);
                source.Day=source.Night=day.Id;
                check(DesktopPack.NeedsMedia(source),"Custom scene should request permission.");
                check(Rejected(()=>DesktopPack.Export(source,name,false)) && File.ReadAllBytes(name).SequenceEqual(builtIn),
                    "Denied media inclusion overwrote the original file.");
                DesktopPack.Export(source,name,true);
                byte[] custom=File.ReadAllBytes(name);
                check(!Encoding.UTF8.GetString(custom).Contains("secret-"),"Private scene labels or file names escaped.");
                var one=DesktopPack.Read(name);
                check(one.Summary.Contains("Same as day") && !Directory.Exists(Store.Root),"Preview wrote files.");
                var same=new Options();
                Action<Options> apply=one.Prepare();
                check(same.Imports.Count==0,"Background preparation edited the live profile.");
                apply(same);apply(same);
                check(same.Imports.Count==1 && same.Day==same.Night && same.Day!=source.Day,
                    "A repeated scene was extracted twice.");
                var imported=same.Imports.Single();
                check(imported.FileName.StartsWith(Path.Combine(Store.Root,"Packs")+Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase) && imported.Cover==imported.FileName &&
                    File.ReadAllBytes(imported.Media).SequenceEqual(File.ReadAllBytes(day.Media)),"Local picture changed.");
                source.Night=night.Id;
                DesktopPack.Export(source,name,true);
                check(Rejected(()=>one.Apply(target)),"The file changed after preview.");
                var pair=new Options();
                DesktopPack.Read(name).Apply(pair);
                check(pair.Imports.Count==2 && pair.Day!=pair.Night &&
                    File.ReadAllBytes(pair.Imports.Single(s=>s.Id==pair.Night).Media).SequenceEqual(File.ReadAllBytes(night.Media)),
                    "Distinct imported scenes were not preserved.");
                pair.Validate();
                check(pair.Imports.Count==2 && pair.Imports.All(s=>s.Available),"Validation discarded a valid imported scene.");

                int expected=Directory.GetFileSystemEntries(Path.Combine(Store.Root,"Packs")).Length;
                string before=Encode(pair);
                Action<byte[],string> reject=delegate(byte[] bad,string label){
                    File.WriteAllBytes(name,bad);
                    check(Rejected(()=>DesktopPack.Read(name).Apply(pair)),label);
                    check(Encode(pair)==before && Directory.GetFileSystemEntries(Path.Combine(Store.Root,"Packs")).Length==expected,
                        "An invalid import changed settings or leaked files.");
                };
                var badMagic=(byte[])custom.Clone();badMagic[0]=0;
                reject(badMagic,"Bad magic.");
                var badSize=(byte[])custom.Clone();BitConverter.GetBytes(Int32.MaxValue).CopyTo(badSize,12);
                reject(badSize,"Oversized manifest.");
                reject(custom.Take(20).ToArray(),"Truncated pack.");
                reject(custom.Concat(new byte[]{0}).ToArray(),"Trailing bytes.");
                var corrupt=(byte[])custom.Clone();corrupt[corrupt.Length-1]^=1;
                reject(corrupt,"Damaged checksum.");
                reject(Rewrite(custom,x=>x.Replace("\".png\"","\"../hidden.png\"")),"Unexpected path.");
                reject(Rewrite(custom,x=>x.Replace("\".png\"","\".exe\"")),"Executable content.");
                reject(Rewrite(custom,x=>x.Replace("\".png\"","\".vgweb\"")),"Web content in a transferred scene.");
                reject(Rewrite(custom,x=>x.Replace("\"Pulse\"","\"UnknownMotif\"")),"Invalid island motif.");
                reject(Rewrite(custom,x=>x.Replace("\"StartDay\":345","\"StartDay\":1500")),"Bad schedule.");
                reject(Rewrite(custom,x=>x.Replace("\"StartDay\":345","\"StartDay\":345,\"Keys\":true")),"Unexpected field.");
                reject(Rewrite(custom,x=>x,true),"Damaged media with a recomputed checksum.");
                check(!File.Exists(Store.PathName),"Transfer tests wrote real preferences.");
            });
            check(Store.Root==originalRoot,"Test profile was not released.");
            return count;
        }
    }
}
