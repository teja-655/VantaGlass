using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace VantaGlass
{
    // The single download and portable folder use the same player. Media Foundation
    // needs real seekable files. Only the eight fixed media and preset resources
    // below can be materialized, never code from an archive or a third-party path.
    internal static class BundledScenes
    {
        static readonly string[] Assets={
            "media/Crimson-Eclipse-Live.mp4","media/Crimson-Eclipse.png",
            "media/Midnight-Sakura-Live.mp4","media/Midnight-Sakura.png",
            "media/Sakura-Crossing.png","looks/Crimson Hours.vglass",
            "looks/Quiet Glass.vglass","looks/Midnight Glass.vglass"
        };
        static readonly Assembly App=typeof(BundledScenes).Assembly;
        internal static bool Embedded {get{return App.GetManifestResourceInfo("vg."+Assets[0])!=null;}}
        internal static string Looks=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"looks");
        static string Digest(Stream stream)
        {
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream));
        }
        static void EnsureFolder(string path)
        {
            var folder=Directory.CreateDirectory(path);
            if((folder.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose a local VantaGlass data folder.");
        }
        internal static void Prepare(string root)
        {
            if(!Embedded)return;
            var parent=Path.Combine(root,"Bundled");
            EnsureFolder(parent);
            var dir=Path.Combine(parent,App.GetName().Version.ToString(3));
            EnsureFolder(dir);
            foreach(string section in new[]{"media","looks"})EnsureFolder(Path.Combine(dir,section));
            foreach(string key in Assets){
                string path=Path.Combine(dir,key.Replace('/','\\'));
                using(var input=App.GetManifestResourceStream("vg."+key)){
                    if(input==null)throw new InvalidDataException("Incomplete VantaGlass download. Download the EXE again.");
                    if(File.Exists(path)){
                        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected link in cached media.");
                        using(var current=File.OpenRead(path)){
                            if(current.Length==input.Length && Digest(current)==Digest(input))continue;
                        }
                        input.Position=0;
                    }
                    string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{
                        using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                            input.CopyTo(output);
                        if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
                    }finally{if(File.Exists(temp))File.Delete(temp);}
                }
            }
            Looks=Path.Combine(dir,"looks");
            Store.Media=Path.Combine(dir,"media");
        }
        internal static int Test(string[] args)
        {
            string temp=Embedded?Path.Combine(Path.GetTempPath(),"vg-scene-test-"+Guid.NewGuid().ToString("N")):null;
            try{
                if(temp!=null){
                    Prepare(temp);
                    if(args.Length==1 && args[0]=="--self-test"){
                        string path=Path.Combine(Store.Media,"Crimson-Eclipse.png");
                        long size=new FileInfo(path).Length;
                        using(var stream=File.OpenWrite(path))stream.WriteByte(0);
                        Prepare(temp);
                        if(File.ReadAllBytes(path)[0]!=137 || new FileInfo(path).Length!=size)
                            throw new Exception("Cached poster did not recover.");
                        Console.WriteLine("Fresh standalone assets verified. Cached poster repair passed.");
                    }
                }
                if(Array.IndexOf(args,"--test-web")>=0)return WebSceneTests.Render();
                if(Array.IndexOf(args,"--test-web-site")>=0)return WebSceneTests.Render(true);
                if(Array.IndexOf(args,"--test-controls")>=0)return InteractionChecks.Run();
                if(Array.IndexOf(args,"--test-videos")>=0)return PlaybackChecks.Run();
                if(Array.IndexOf(args,"--test-effects")>=0){DesktopPackTests.Video();return MediaChecks.Run();}
                if(Array.IndexOf(args,"--test-standalone")>=0)return StandalonePlaybackTests.Run();
                return Checks.Run(Array.IndexOf(args,"--screenshots")>=0);
            }
            finally{
                if(temp!=null && Directory.Exists(temp)){
                    // Media Foundation can retain a file handle until process exit.
                    try{
                        foreach(var asset in Assets)File.Delete(Path.Combine(temp,"Bundled",App.GetName().Version.ToString(3),asset));
                        foreach(var sub in new[]{"media","looks"})Directory.Delete(Path.Combine(temp,"Bundled",App.GetName().Version.ToString(3),sub));
                        Directory.Delete(Path.Combine(temp,"Bundled",App.GetName().Version.ToString(3)));
                        Directory.Delete(Path.Combine(temp,"Bundled"));Directory.Delete(temp);
                    }catch(IOException){}catch(UnauthorizedAccessException){}
                }
            }
        }
    }
}
