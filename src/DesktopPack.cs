using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace VantaGlass
{
    // A pack has no directory entries, compression or paths. Its fixed sequence is
    // magic, little-endian JSON length, UTF-8 manifest, day then night media (each
    // followed by its poster if a video), and a SHA-256 of all preceding bytes.
    // The digest detects damage. It does not establish who created a pack.
    internal sealed class DesktopPack
    {
        const int MaxHeader=16384;
        static readonly byte[] Magic=Encoding.ASCII.GetBytes("VGLASSPACK1\n");
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        static readonly string[] Images={".png",".jpg",".jpeg",".gif",".bmp"};
        static readonly string[] Videos={".mp4",".m4v",".mov",".avi",".wmv",".mkv",".webm"};
        static readonly Scene[] BuiltIns=Store.Library(new Options()).Where(s=>s.BuiltIn).ToArray();
        static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=MaxHeader,RecursionLimit=8};}

        // Explicit appearance allowlist. No user-entered captions, app paths, media
        // names, absolute clock position, pointer changes, startup or shell choices.
        sealed class Style
        {
            public int StartDay,StartNight,WeekendDay,WeekendNight;
            public bool Weekends,ShowClock,ShowIsland,Glass,TwentyFour,Seconds,Shortcuts;
            public double Scale,Opacity;
            public string Color,Face,NightFace,Tint,NightTint,Font,Date,Anchor,Calendar;
            public IslandSettings Island;
            public bool PauseCovered,PauseFull,PauseForFocus,Still,OnlyPlugged,Fade;
            public string Battery,Fit;
            public int Speed,Rotation,Brightness,Contrast,Hue,Saturation,Sharpen,FadeTime;

            internal static Style Capture(Options o)
            {
                var island=o.IslandStyle.Copy();
                island.X=island.Y=0;
                return new Style{
                    StartDay=o.StartDay,StartNight=o.StartNight,WeekendDay=o.WeekendDay,WeekendNight=o.WeekendNight,
                    Weekends=o.Weekends,ShowClock=o.ShowClock,ShowIsland=o.ShowIsland,Glass=o.Glass,TwentyFour=o.TwentyFour,
                    Seconds=o.ClockSeconds,Shortcuts=o.ClockShortcuts,Scale=o.Scale,Opacity=o.ClockOpacity,
                    Color=o.Color,Face=o.ClockFace,NightFace=o.NightFace,Tint=o.ClockTint,NightTint=o.NightTint,
                    Font=o.ClockFont,Date=o.ClockDate,Anchor=o.ClockAnchor,Calendar=o.ClockCalendar,Island=island,
                    PauseCovered=o.PauseCovered,PauseFull=o.PauseFull,PauseForFocus=o.PauseForFocus,Still=o.AlwaysStill,
                    OnlyPlugged=o.OnlyPlugged,Fade=o.Fade,Battery=o.Battery,Fit=o.Fit,Speed=o.Speed,
                    Rotation=o.Rotation,Brightness=o.Brightness,Contrast=o.Contrast,Hue=o.Hue,Saturation=o.Saturation,
                    Sharpen=o.Sharpen,FadeTime=o.FadeTime
                };
            }
            internal void Install(Options o)
            {
                o.StartDay=StartDay;o.StartNight=StartNight;o.WeekendDay=WeekendDay;o.WeekendNight=WeekendNight;
                o.Weekends=Weekends;o.ShowClock=ShowClock;o.ShowIsland=ShowIsland;o.Glass=Glass;o.TwentyFour=TwentyFour;
                o.ClockSeconds=Seconds;o.ClockShortcuts=Shortcuts;o.Scale=Scale;o.ClockOpacity=Opacity;
                o.Color=Color;o.ClockFace=Face;o.NightFace=NightFace;o.ClockTint=Tint;o.NightTint=NightTint;
                o.ClockFont=Font;o.ClockDate=Date;o.ClockAnchor=Anchor;o.ClockCalendar=Calendar;
                o.X=o.Y=-1;o.IslandStyle=Island.Copy();
                o.PauseCovered=PauseCovered;o.PauseFull=PauseFull;o.PauseForFocus=PauseForFocus;o.AlwaysStill=Still;
                o.OnlyPlugged=OnlyPlugged;o.Fade=Fade;o.Battery=Battery;o.Fit=Fit;o.Speed=Speed;
                o.Rotation=Rotation;o.Brightness=Brightness;o.Contrast=Contrast;o.Hue=Hue;o.Saturation=Saturation;
                o.Sharpen=Sharpen;o.FadeTime=FadeTime;
            }
            internal void Validate()
            {
                Require(Island!=null);
                var clean=new Options();
                Install(clean);
                clean.Validate();
                // Never silently replace an unknown value or allow arbitrary strings in a pack.
                Require(Json().Serialize(this)==Json().Serialize(Capture(clean)));
            }
        }

        sealed class Slot
        {
            public string Kind,Accent,Media,Poster;
            public int Bytes,PosterBytes;
            internal void Validate(bool night)
            {
                if(Kind!="custom"){
                    Require((night && Kind=="same") || BuiltIns.Any(x=>x.Id==Kind));
                    Require(Accent==null && Media==null && Poster==null && Bytes==0 && PosterBytes==0);
                    return;
                }
                Require(Accent!=null && Accent.Length==7 && Options.ValidClockTint(Accent));
                Require(Images.Contains(Media) || Videos.Contains(Media));
                Require(Bytes>=16 && Bytes<=DirectWallpaper.Limit(Media));
                if(Videos.Contains(Media))
                    Require(Images.Contains(Poster) && PosterBytes>=16 && PosterBytes<=DirectWallpaper.Limit(Poster));
                else Require(Poster==null && PosterBytes==0);
            }
            internal string Label()
            {
                if(Kind=="custom")return Videos.Contains(Media)?"Included video":Media==".gif"?"Included GIF":"Included picture";
                return Kind=="same"?"Same as day":BuiltIns.First(s=>s.Id==Kind).Name;
            }
        }
        sealed class Manifest
        {
            public Style Preferences;
            public Slot Day,Night;
            internal void Validate()
            {
                Require(Preferences!=null && Day!=null && Night!=null);
                Preferences.Validate();Day.Validate(false);Night.Validate(true);
            }
            internal int Size(){return Day.Bytes+Day.PosterBytes+Night.Bytes+Night.PosterBytes;}
        }
        readonly string path,header;
        readonly Manifest data;
        readonly byte[] digest;
        DesktopPack(string path,string header,Manifest data,byte[] digest)
        {this.path=path;this.header=header;this.data=data;this.digest=digest;}
        static void Require(bool valid)
        {
            if(!valid)throw new InvalidDataException("Invalid or damaged VantaGlass desktop pack.");
        }
        static string Hour(int min)
        {return (min/60).ToString("00",CultureInfo.InvariantCulture)+":"+(min%60).ToString("00",CultureInfo.InvariantCulture);}
        internal string Summary
        {
            get{
                var p=data.Preferences;
                return Hour(p.StartDay)+"   "+data.Day.Label()+"\n"+Hour(p.StartNight)+"   "+data.Night.Label()+
                    (p.Weekends?"\nWeekend   "+Hour(p.WeekendDay)+" and "+Hour(p.WeekendNight):"")+
                    "\nClock   "+(p.ShowClock?p.Face+" / "+p.NightFace:"Off")+"     Island   "+(p.ShowIsland?p.Island.Shape:"Off")+
                    "\nBattery   "+p.Battery+(p.OnlyPlugged?"   ·   AC only":"")+(p.Still?"   ·   Still images":"")+
                    (data.Size()==0?"\nBuilt-in scenes only.":"\nIncluded media   "+(data.Size()/1048576d).ToString("0.##")+" MiB");
            }
        }
        internal static bool NeedsMedia(Options o)
        {return !BuiltIns.Any(x=>x.Id==o.Day) || !BuiltIns.Any(x=>x.Id==o.Night);}

        static void ValidateMedia(string file,string ext)
        {
            // Run the same signature, dimensions and Windows media checks as a direct import.
            // Avoid capturing a WPF synchronization context if called by a synchronous client.
            Task.Run(()=>DirectWallpaper.Validate(file,ext,CancellationToken.None)).GetAwaiter().GetResult();
        }
        static int AddFile(string path,string ext,List<string> files)
        {
            if(!Store.ValidLocal(path) || path.IndexOf(':',2)>=0 || !File.Exists(path))
                throw new InvalidDataException("A scheduled file or its poster is missing. Choose it again before exporting.");
            if(!Images.Contains(ext) && !Videos.Contains(ext))throw new InvalidDataException("Unsupported pack media format.");
            var info=new FileInfo(path);
            if(info.Length<16 || info.Length>DirectWallpaper.Limit(ext))
                throw new InvalidDataException("Packs support videos up to 256 MiB and pictures up to 32 MiB each.");
            ValidateMedia(path,ext);
            files.Add(path);
            return (int)info.Length;
        }
        static Slot Describe(Options o,string id,bool includeMedia,List<string> files)
        {
            if(BuiltIns.Any(x=>x.Id==id))return new Slot{Kind=id};
            if(!includeMedia)throw new InvalidOperationException("A custom scene requires explicit permission to include its files.");
            var scene=o.Imports.FirstOrDefault(s=>s.Id==id && !s.BuiltIn);
            if(scene==null)throw new InvalidDataException("Choose a scene from the library for both time slots first.");
            var m=new Slot{Kind="custom",Accent=scene.Accent,Media=(Path.GetExtension(scene.FileName)??"").ToLowerInvariant()};
            m.Bytes=AddFile(scene.FileName,m.Media,files);
            if(scene.Video){
                m.Poster=(Path.GetExtension(scene.Cover)??"").ToLowerInvariant();
                if(!Images.Contains(m.Poster))throw new InvalidDataException("A video needs a local poster picture.");
                m.PosterBytes=AddFile(scene.Cover,m.Poster,files);
            }
            return m;
        }

        static void Copy(Stream input,Stream output,long length)
        {
            var buffer=new byte[81920];
            while(length>0){
                int read=input.Read(buffer,0,(int)Math.Min(buffer.Length,length));
                Require(read>0);output.Write(buffer,0,read);length-=read;
            }
        }
        internal static void Export(Options o,string path,bool includeMedia)
        {
            path=Path.GetFullPath(path);
            if(!String.Equals(Path.GetExtension(path),".vglasspack",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Choose a .vglasspack file.");
            var files=new List<string>();
            var data=new Manifest{Preferences=Style.Capture(o),Day=Describe(o,o.Day,includeMedia,files),
                Night=o.Day==o.Night?new Slot{Kind="same"}:Describe(o,o.Night,includeMedia,files)};
            data.Validate();
            var header=Utf8.GetBytes(Json().Serialize(data));Require(header.Length<=MaxHeader);
            string tmp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
            try{
                using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var sha=SHA256.Create())
                using(var hashed=new CryptoStream(stream,sha,CryptoStreamMode.Write)){
                    var writer=new BinaryWriter(hashed);
                    writer.Write(Magic);writer.Write(header.Length);writer.Write(header);
                    int index=0;
                    foreach(int size in new[]{data.Day.Bytes,data.Day.PosterBytes,data.Night.Bytes,data.Night.PosterBytes}){
                        if(size==0)continue;
                        using(var input=File.OpenRead(files[index++])){
                            Require(input.Length==size);
                            Copy(input,hashed,size);
                        }
                    }
                    hashed.FlushFinalBlock();
                    stream.Write(sha.Hash,0,32);
                }
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }

        static string ReadHeader(Stream stream)
        {
            var reader=new BinaryReader(stream);
            Require(reader.ReadBytes(Magic.Length).SequenceEqual(Magic));
            int count=reader.ReadInt32();Require(count>0 && count<=MaxHeader);
            byte[] bytes=reader.ReadBytes(count);Require(bytes.Length==count);
            return Utf8.GetString(bytes);
        }
        internal static DesktopPack Read(string path)
        {
            path=Path.GetFullPath(path);
            using(var stream=File.OpenRead(path)){
                string header=ReadHeader(stream);
                Manifest data;
                try{data=Json().Deserialize<Manifest>(header);}
                catch(ArgumentException){throw new InvalidDataException("Invalid VantaGlass desktop pack.");}
                catch(InvalidOperationException){throw new InvalidDataException("Invalid VantaGlass desktop pack.");}
                Require(data!=null && Json().Serialize(data)==header);
                data.Validate();
                Require(stream.Length==stream.Position+data.Size()+32);
                stream.Position=stream.Length-32;
                return new DesktopPack(path,header,data,new BinaryReader(stream).ReadBytes(32));
            }
        }
        static void PlainDirectory(string dir)
        {
            Directory.CreateDirectory(dir);
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Choose a local app folder without directory links.");
        }
        static string Take(Stream source,string dir,string name,string ext,int bytes,List<string> created)
        {
            string file=Path.Combine(dir,name+ext);
            using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created.Add(file);
                Copy(source,output,bytes);
            }
            return file;
        }
        static Scene Unpack(Stream source,string dir,Slot slot,string name,List<string> created)
        {
            if(slot.Kind!="custom"){
                var scene=BuiltIns.Single(s=>s.Id==slot.Kind);
                if(!scene.Available || !File.Exists(scene.Poster))
                    throw new InvalidDataException("A built-in scene is missing. Extract the full VantaGlass download first.");
                return scene;
            }
            string file=Take(source,dir,name,slot.Media,slot.Bytes,created);
            string cover=slot.PosterBytes>0?Take(source,dir,name+"-poster",slot.Poster,slot.PosterBytes,created):file;
            return new Scene{Id=Guid.NewGuid().ToString("N"),Name="Imported "+name.ToLowerInvariant()+" scene",
                FileName=file,Cover=cover,Tag="Desktop pack",Accent=slot.Accent};
        }
        // User confirmation precedes this step. It can run off the UI thread. No
        // archive-supplied string becomes a path except an exact allowlisted extension.
        internal Action<Options> Prepare()
        {
            var created=new List<string>();
            string dir=null;
            Scene day,night;
            try{
                using(var source=File.OpenRead(path)){
                    Require(header==ReadHeader(source));
                    long offset=source.Position;
                    Require(source.Length==offset+data.Size()+32);
                    source.Position=0;
                    using(var sha=SHA256.Create())
                    using(var sink=new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write)){
                        Copy(source,sink,source.Length-32);sink.FlushFinalBlock();
                        Require(digest.SequenceEqual(sha.Hash) && digest.SequenceEqual(new BinaryReader(source).ReadBytes(32)));
                    }
                    source.Position=offset;
                    if(data.Size()>0){
                        var parent=Path.Combine(Store.Root,"Packs");
                        PlainDirectory(Store.Root);PlainDirectory(parent);
                        dir=Path.Combine(parent,Guid.NewGuid().ToString("N"));
                        PlainDirectory(dir);
                    }
                    day=Unpack(source,dir,data.Day,"Day",created);
                    night=data.Night.Kind=="same"?day:Unpack(source,dir,data.Night,"Night",created);
                }
                foreach(var item in created)ValidateMedia(item,Path.GetExtension(item));
            }catch{
                foreach(var file in created)try{File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
                if(dir!=null)try{Directory.Delete(dir,false);}catch(IOException){}catch(UnauthorizedAccessException){}
                throw;
            }
            return delegate(Options target){
                if(!day.BuiltIn && !target.Imports.Contains(day))target.Imports.Add(day);
                if(!night.BuiltIn && !target.Imports.Contains(night))target.Imports.Add(night);
                data.Preferences.Install(target);
                target.Day=day.Id;target.Night=night.Id;target.Resume();
                target.Cycle=target.FolderMode=target.ByTheme=false;
                target.Selected=target.Slot(DateTime.Now);
            };
        }
        internal void Apply(Options target){Prepare()(target);}
    }
}
