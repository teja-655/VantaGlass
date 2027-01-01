using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    public sealed partial class Options
    {
        // Local-only choices. Neither one is part of a transferred desktop.
        public bool LockAlbumEnabled, LockAlbumImports;
    }

    // Quiesce on each plug transition. Never defer a required pause, and let
    // a deliberate refresh run immediately if the battery policy permits it.
    internal sealed class LockAlbumPower
    {
        bool? previous;
        TimeSpan resume;
        internal bool Ready(bool onBattery,TimeSpan elapsed,bool manual)
        {
            if(previous.HasValue && previous.Value!=onBattery)resume=elapsed+TimeSpan.FromSeconds(20);
            previous=onBattery;
            if(manual)resume=elapsed;
            return elapsed>=resume;
        }
    }

    // The app writes JPEGs, never Windows preferences. A single album path stays
    // usable across scene changes. Immutable generations make replacement safe
    // when Windows is temporarily reading one of the old pictures.
    internal static class LockAlbum
    {
        const int Limit=4*1024*1024;
        const string Header="VantaGlass album 1";
        internal static string Folder(string root){return Path.Combine(root,"LockAlbum");}
        internal static bool Paused(Options o,bool battery)
        {
            return battery && (o.OnlyPlugged || o.Battery=="Pause");
        }
        internal static int Count(Scene scene,Options o,bool battery)
        {
            return !scene.Video?3:battery && o.Battery=="Half"?6:12;
        }
        internal static bool Allowed(Options o,Scene scene)
        {
            return o.LockAlbumEnabled && !o.SyncLock && scene!=null && !WebScene.IsWeb(scene.FileName)
                && (scene.BuiltIn || o.LockAlbumImports);
        }
        static string Hash(byte[] bytes)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        }
        static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Album contains an unfamiliar or changed file. Move it out of the album, then refresh.");
        }
        static void Plain(string folder)
        {
            if(!FolderIndex.Local(folder))throw new IOException("Album needs a local folder without links.");
        }
        static void PlainFile(string path,int max)
        {
            var file=new FileInfo(path);
            Require(file.Exists && file.Length>0 && file.Length<=max &&
                (file.Attributes & (FileAttributes.Offline|FileAttributes.ReparsePoint|FileAttributes.Directory))==0);
        }
        internal static string Key(Scene scene)
        {
            string path=Path.GetFullPath(scene.Media);
            if(!Store.ValidLocal(path) || WebScene.IsWeb(path) || !FolderIndex.Local(Path.GetDirectoryName(path)))
                throw new IOException("Choose a local picture or video without folder links.");
            var info=new FileInfo(path);
            if(!info.Exists || info.Length==0 || (info.Attributes & (FileAttributes.Offline|FileAttributes.ReparsePoint))!=0)
                throw new IOException("The local source is missing or offline.");
            return Hash(Encoding.UTF8.GetBytes(path+"\n"+info.Length.ToString(CultureInfo.InvariantCulture)+"\n"+
                info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture)));
        }

        sealed class Generation
        {
            internal string Id,Key;
            internal string[] Checks;
            internal string Index {get{return "VG-"+Id+".album";}}
            internal string Photo(int i){return "VG-"+Id+"-"+(i+1).ToString("00",CultureInfo.InvariantCulture)+".jpg";}
            internal byte[] Record {get{return Encoding.ASCII.GetBytes(Header+"\n"+Key+"\n"+String.Join("\n",Checks));}}
            internal bool Complete;
        }
        static void CheckBytes(string folder,string name,string digest,int limit)
        {
            Plain(folder);
            string path=Path.Combine(folder,name);
            PlainFile(path,limit);
            Require(Hash(File.ReadAllBytes(path))==digest);
        }
        static List<Generation> Read(string folder)
        {
            Plain(folder);
            var names=new HashSet<string>(Directory.EnumerateFileSystemEntries(folder).Take(27)
                .Select(x=>Path.GetFileName(x)),StringComparer.Ordinal);
            Require(names.Count<=26);
            var records=new List<Generation>();
            foreach(var name in names.Where(x=>x.EndsWith(".album",StringComparison.Ordinal)).ToList()){
                Require(name.Length==41 && name.StartsWith("VG-",StringComparison.Ordinal) && Store.ValidId(name.Substring(3,32)));
                string path=Path.Combine(folder,name);
                PlainFile(path,1280);
                var lines=File.ReadAllText(path,Encoding.ASCII).Split('\n');
                Require(lines.Length>=3 && lines.Length<=14 && lines[0]==Header &&
                    lines.Skip(1).All(x=>x.Length==64 && x.All(Uri.IsHexDigit)));
                var g=new Generation{Id=name.Substring(3,32),Key=lines[1],Checks=lines.Skip(2).ToArray(),Complete=true};
                Require(g.Index==name && (g.Checks.Length==3 || g.Checks.Length==6 || g.Checks.Length==12));
                CheckBytes(folder,g.Index,Hash(g.Record),1280);
                names.Remove(name);
                for(int i=0;i<g.Checks.Length;i++){
                    if(!names.Remove(g.Photo(i))){g.Complete=false;continue;}
                    CheckBytes(folder,g.Photo(i),g.Checks[i],Limit);
                }
                records.Add(g);
            }
            Require(names.Count==0 && records.Count<=2);
            return records;
        }
        static void Remove(string folder,Generation record)
        {
            for(int i=0;i<record.Checks.Length;i++){
                string name=record.Photo(i),path=Path.Combine(folder,name);
                if(!File.Exists(path))continue;
                CheckBytes(folder,name,record.Checks[i],Limit);
                File.Delete(path);
            }
            CheckBytes(folder,record.Index,Hash(record.Record),1280);
            File.Delete(Path.Combine(folder,record.Index));
        }
        // Never publish a partial album index or JPEG. A crash can leave a scratch
        // file in the private parent folder, outside the Windows slideshow. It
        // cannot block recovery. No wildcard cleanup or overwriting existing files.
        static void Write(string folder,string name,byte[] data)
        {
            Plain(folder);
            string root=Path.GetDirectoryName(folder);
            string scratch="VG-album-"+Guid.NewGuid().ToString("N")+".tmp";
            string path=Path.Combine(root,scratch);
            bool created=false;
            try{
                using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    created=true;
                    stream.Write(data,0,data.Length);
                    stream.Flush(true);
                }
                Plain(folder);
                File.Move(path,Path.Combine(folder,name));
            }catch{
                if(created){
                    try{
                        // Only remove a byte-for-byte match. Leave any uncertain
                        // content alone, including an incomplete write on disk.
                        CheckBytes(root,scratch,Hash(data),data.Length);
                        File.Delete(path);
                    }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
                }
                throw;
            }
        }
        static bool Existing(string folder,string key,int count)
        {
            var all=Read(folder);
            return all.Count==1 && all[0].Complete && all[0].Key==key && all[0].Checks.Length==count;
        }
        static void Commit(string folder,string key,List<byte[]> frames,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var all=Read(folder);
            var previous=all.FirstOrDefault(x=>x.Complete);
            // Recovery only handles verified generations. No recursive cleanup.
            foreach(var g in all)if(g!=previous)Remove(folder,g);
            var next=new Generation{Id=Guid.NewGuid().ToString("N"),Key=key,Checks=frames.Select(Hash).ToArray()};
            token.ThrowIfCancellationRequested();
            Write(folder,next.Index,next.Record);
            try{
                for(int i=0;i<frames.Count;i++){
                    token.ThrowIfCancellationRequested();
                    Write(folder,next.Photo(i),frames[i]);
                }
                token.ThrowIfCancellationRequested();
            }catch{
                try{Remove(folder,next);}catch(IOException){}catch(UnauthorizedAccessException){}
                throw;
            }
            if(previous!=null)Remove(folder,previous);
        }
        internal static bool CanOpen(string root)
        {
            try{return FolderIndex.Local(Folder(root));}catch(Exception){return false;}
        }
        static BitmapSource ReadPhoto(string path)
        {
            using(var stream=File.OpenRead(path)){
                var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
                var f=decoder.Frames[0];
                int w=f.PixelWidth,h=f.PixelHeight;
                if(w<=0 || h<=0 || (long)w*h>64000000)throw new InvalidDataException("Choose a photo up to 64 megapixels.");
                stream.Position=0;
                var copy=new BitmapImage();
                copy.BeginInit();copy.CacheOption=BitmapCacheOption.OnLoad;copy.StreamSource=stream;
                if(Math.Max(w,h)>1920){if(w>h)copy.DecodePixelWidth=1920;else copy.DecodePixelHeight=1920;}
                copy.EndInit();copy.Freeze();return copy;
            }
        }
        static byte[] Encode(BitmapSource frame,int crop)
        {
            // Reconstruct from pixels only. Strip the source's name, GPS and EXIF.
            int dx=frame.PixelWidth*crop/40,dy=frame.PixelHeight*crop/40;
            int w=frame.PixelWidth-2*dx,h=frame.PixelHeight-2*dy;
            var pixels=new byte[checked(3*w*h)];
            var image=new FormatConvertedBitmap(frame,PixelFormats.Bgr24,null,0);
            image.CopyPixels(new Int32Rect(dx,dy,w,h),pixels,w*3,0);
            var jpeg=new JpegBitmapEncoder{QualityLevel=90};
            jpeg.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w,h,96,96,PixelFormats.Bgr24,null,pixels,w*3)));
            using(var output=new MemoryStream()){
                jpeg.Save(output);
                if(output.Length>Limit)throw new InvalidDataException("One of the pictures is too large for the automatic album.");
                return output.ToArray();
            }
        }
        // Run from a worker. Never hold the Windows decoder between updates.
        internal static async Task<int> Update(string root,Scene scene,int count,bool force,Action<int> progress,CancellationToken token)
        {
            if(scene.Video?(count!=6 && count!=12):count!=3)throw new ArgumentOutOfRangeException("count");
            token.ThrowIfCancellationRequested();
            string key=Key(scene),folder=Folder(root);
            Plain(root);
            Directory.CreateDirectory(folder);
            if(Existing(folder,key,count) && !force)return 0;
            token.ThrowIfCancellationRequested();
            var frames=new List<byte[]>();
            var video=scene.Video?await LockFrames.Open(scene.Media):null;
            var photo=video==null?ReadPhoto(scene.Media):null;
            for(int i=0;i<count;i++){
                token.ThrowIfCancellationRequested();
                var frame=video==null?photo:await video.Capture(i*100d/count);
                token.ThrowIfCancellationRequested();
                frames.Add(Encode(frame,video==null?i:0));
                if(progress!=null)progress(i+1);
            }
            token.ThrowIfCancellationRequested();
            if(Key(scene)!=key)throw new IOException("Scene changed while reading. Refresh to use the new file.");
            Commit(folder,key,frames,token);
            return count;
        }
    }
}
