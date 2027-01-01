using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class Checks
    {
        internal static int Run(bool render)
        {
            int count=EngineChecks.Run()+ModelChecks.Run()+WidgetChecks.Run()+PointerChecks.Run()+WindowsChecks.Run()+FolderChecks.Run()+SurfaceChecks.Run()+DashboardChecks.Run()+DesktopChecks.Run();
            count+=LockAlbumTests.Run()+WindowsScreenSaverTests.Run();
            count+=NativeTaskbarShapeTests.Run()+StartGlassTests.Run()+LockFrameTests.Run();
            count+=DesktopPackTests.Run()+WindowsFinishTests.Run()+CommandDeckChecks.Run(render)+WebSceneTests.Run()+MaterialChecks.Run();
            var options=new Options();
            if(Options.Faces.Length!=6 || options.Scale!=1.5)throw new InvalidOperationException("Clock preset defaults");
            if(DirectWallpaper.Parse("http://invalid.local/file.mp4")!=null || DirectWallpaper.Parse("https://localhost/clip.mp4")!=null ||
               DirectWallpaper.Parse("https://example.com/payload.exe")!=null || DirectWallpaper.Parse("https://example.com/wall.mp4")==null)
                throw new InvalidOperationException("Direct link parsing failed.");
            count+=2;
            options.Choose("eclipse",DateTime.Now);
            foreach(var s in Store.Library(options)) {
                if(!s.Available || !File.Exists(s.Poster))throw new InvalidDataException("Missing "+s.Name);
                var img=BitmapFrame.Create(new Uri(s.Poster),BitmapCreateOptions.IgnoreImageCache,BitmapCacheOption.OnLoad);
                if(img.PixelWidth<1024)throw new InvalidDataException("Small poster");
                if(s.Video){
                    using(var b=new BinaryReader(File.OpenRead(s.Media))) {
                        b.BaseStream.Position=4;
                        if(new string(b.ReadChars(4))!="ftyp" || b.BaseStream.Length<100000)throw new InvalidDataException("Bad MP4");
                    }
                }
                count++;
            }
            using(var app=new Studio(options,true))count+=app.CheckPages(render);
            var profile=new Options{Day="private-content",ShowDock=true,Color="Amber",Keys=true,SyncLock=true};
            profile.Pins.Add("private-content");profile.Tasks.Add(new WorkItem{Title="private-content"});
            string encoded=Look.Capture(profile).Encode();
            if(encoded.Contains("private-content") || encoded.Contains("SyncLock") || encoded.Contains("Keys"))
                throw new InvalidDataException("A private field appeared in a shared look.");
            var received=new Options{Battery="Pause"};
            Look.Decode(encoded).Apply(received);
            if(received.Day!="sakura" || received.Color!="Amber" || !received.ShowDock || received.Keys || received.SyncLock || received.Battery!="Pause")
                throw new InvalidDataException("Unexpected settings after loading a look.");
            bool rejected=false;
            try{Look.Decode(encoded.Replace("sakura","file:///example.mp4"));}catch(InvalidDataException){rejected=true;}
            if(!rejected)throw new InvalidDataException("External scene was accepted by the look importer.");
            count+=3;
            foreach(var file in new[]{"Crimson Hours","Quiet Glass","Midnight Glass"}){
                var look=Look.Decode(File.ReadAllText(Path.Combine(BundledScenes.Looks,file+".vglass")));
                if(look.Still!=(file=="Quiet Glass") || !look.Clock)throw new InvalidDataException("Unexpected look defaults.");
                count++;
            }
            Console.WriteLine("Passed "+count+" checks. Desktop and user settings untouched.");
            return 0;
        }
    }
    internal sealed partial class Studio
    {
        internal int CheckPages(bool render)
        {
            if(!test)throw new InvalidOperationException();
            var folder=Path.Combine(Environment.CurrentDirectory,"docs");
            if(render)Directory.CreateDirectory(folder);
            var view=(FrameworkElement)win.Content;
            string[] files={"studio","schedule","clock","island","pointers","focus","settings","dock","widgets","lock","wheel","display","playlist","stats","rules","windows","styles","setup"};
            int count=0;
            for(int i=0;i<files.Length;i++){
                if(i==5) {
                    o.Tasks.Add(new WorkItem{Title="Plan tomorrow’s session"});
                    o.Tasks.Add(new WorkItem{Title="Pick a night scene",Done=true});
                }
                if(i==15)shellTab="Taskbar";
                Navigate(i);
                view.Measure(new Size(1124,734));view.Arrange(new Rect(0,0,1124,734));view.UpdateLayout();
                if(Body.Children.Count==0 || Body.ActualWidth<840 || Get<TextBlock>("Heading").Text!=pages[i])
                    throw new InvalidOperationException("Page failed layout check "+pages[i]);
                if(render){
                    var frame=new RenderTargetBitmap(1124,734,96,96,PixelFormats.Pbgra32);
                    frame.Render(view);
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(frame));
                    using(var file=File.Create(Path.Combine(folder,files[i]+".png"))) png.Save(file);
                }
                count++;
            }
            if(render){
                foreach(var name in new[]{"native","finishes","start","album"}){
                    if(name=="native"){testSystemStart=false;OpenNativeStudio();}
                    else if(name=="start"){shellTab="Start menu";Navigate(15);}
                    else if(name=="album")OpenLockTab("Windows");
                    else OpenWindowsFinishes();
                    view.Measure(new Size(1124,734));view.Arrange(new Rect(0,0,1124,734));view.UpdateLayout();
                    var image=new RenderTargetBitmap(1124,734,96,96,PixelFormats.Pbgra32);
                    image.Render(view);
                    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
                    using(var output=File.Create(Path.Combine(folder,name+".png")))encoder.Save(output);
                }
            }
            if(Parse("07:00")!=420 || Parse("20:00")!=1200)throw new InvalidOperationException("Schedule parser");
            SetTimer(false);
            if(!finish.HasValue || Countdown()!="25:00")throw new InvalidOperationException("Focus start");
            SetTimer(false);
            if(finish.HasValue || remaining<=TimeSpan.Zero)throw new InvalidOperationException("Focus hold");
            SetTimer(true);
            if(remaining!=TimeSpan.Zero)throw new InvalidOperationException("Focus reset");
            return count+4;
        }
    }
}
