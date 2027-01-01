using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace VantaGlass
{
    // Optional --test-effects check. Uses the real local Windows codecs and
    // software WPF renderer without opening a window or starting the desktop.
    internal static class MediaChecks
    {
        internal static int Run()
        {
            var dispatcher=Dispatcher.CurrentDispatcher;
            var frame=new DispatcherFrame();
            var deadline=new DispatcherTimer(DispatcherPriority.Send){Interval=TimeSpan.FromMinutes(4)};
            string previous=Store.Root;
            string root=Path.Combine(Path.GetTempPath(),"VantaGlass-media-"+Guid.NewGuid().ToString("N"));
            int result=1;
            bool timedOut=false;
            deadline.Tick+=delegate{
                timedOut=true;
                Console.WriteLine("FAIL Media check exceeded four minutes.");
                frame.Continue=false;
            };
            Directory.CreateDirectory(root);
            try
            {
                Store.Root=root;
                deadline.Start();
                // Begin work on the dispatcher so awaited WinRT calls return here,
                // including when this command runs before Application.Run.
                dispatcher.BeginInvoke(new Action(async delegate {
                    try
                    {
                        CheckGrade();
                        await CheckGif(root);
                        await CheckVideo(root);
                        await LockFrameTests.Media();
                        await LockAlbumTests.Media();
                        if(!timedOut)result=0;
                    }
                    catch(Exception ex){Console.WriteLine("FAIL "+ex);}
                    finally{frame.Continue=false;}
                }));
                Dispatcher.PushFrame(frame);
            }
            finally
            {
                deadline.Stop();
                Store.Root=previous;
                try {Directory.Delete(root,true);}
                catch(IOException){Console.WriteLine("Temporary media still in use at "+root);result=1;}
                catch(UnauthorizedAccessException){Console.WriteLine("Could not remove temporary media at "+root);result=1;}
            }
            return result;
        }

        const int Side=48;
        static BitmapSource Pattern(int variant)
        {
            var pixels=new byte[Side*Side*4];
            for(int i=0;i<pixels.Length;i+=4){
                int x=i/4%Side,y=i/4/Side;
                pixels[i]=(byte)(variant==0?64+x:180);
                pixels[i+1]=(byte)(40+2*y);
                pixels[i+2]=(byte)(variant==0?145+(x+y)%2*40:35);
                pixels[i+3]=255;
            }
            return BitmapSource.Create(Side,Side,96,96,PixelFormats.Bgra32,null,pixels,Side*4);
        }
        static byte[] Pixels(BitmapSource image)
        {
            var data=new byte[Side*Side*4];
            image.CopyPixels(data,Side*4,0);
            return data;
        }
        static byte[] Render(Image image,Options settings)
        {
            ColorGrade.Apply(image,settings,Side,Side);
            image.Measure(new Size(Side,Side));
            image.Arrange(new Rect(0,0,Side,Side));
            image.UpdateLayout();
            var target=new RenderTargetBitmap(Side,Side,96,96,PixelFormats.Pbgra32);
            target.Render(image);
            return Pixels(target);
        }
        static void CheckGrade()
        {
            if(ColorGrade.Load()==null)throw new InvalidOperationException("WPF pixel shader compilation failed.");
            var image=new Image{Source=Pattern(0)};
            byte[] neutral=Render(image,new Options());
            var settings=new[]{
                new Options{Brightness=18},new Options{Contrast=35},new Options{Saturation=-70},
                new Options{Hue=65},new Options{Sharpen=50},
                new Options{Brightness=10,Contrast=20,Saturation=-10,Hue=35,Sharpen=15,Rotation=90,Fit="Stretch"}
            };
            var names=new[]{"brightness","contrast","saturation","hue","sharpen","combined"};
            for(int i=0;i<settings.Length;i++){
                byte[] output=Render(image,settings[i]);
                if(!(image.Effect is ColorGrade) || neutral.SequenceEqual(output) || output[3]==0)
                    throw new InvalidOperationException("Unexpected WPF output for "+names[i]+".");
            }
            if(!(image.LayoutTransform is RotateTransform) || image.Stretch!=Stretch.Fill)
                throw new InvalidOperationException("Rotation or stretch was not applied.");
            if(!neutral.SequenceEqual(Render(image,new Options())) || image.Effect!=null)
                throw new InvalidOperationException("Reset did not restore the original pixels.");
            Console.WriteLine("PASS WPF colour, sharpening, rotation, fit and reset.");
        }

        static async Task CheckGif(string root)
        {
            string path=Path.Combine(root,"motion.gif");
            var gif=new GifBitmapEncoder();
            gif.Frames.Add(BitmapFrame.Create(Pattern(0)));
            gif.Frames.Add(BitmapFrame.Create(Pattern(1)));
            using(var output=File.Create(path))gif.Save(output);
            var target=new Image();
            using(var loop=new GifLoop(path,target)){
                byte[] first=Pixels((BitmapSource)target.Source);
                loop.Set(true,1);
                var elapsed=Stopwatch.StartNew();
                while(first.SequenceEqual(Pixels((BitmapSource)target.Source))){
                    if(elapsed.Elapsed.TotalSeconds>4)throw new TimeoutException("GIF frame did not advance.");
                    await Task.Delay(15);
                }
                loop.Set(false,1);
                var held=target.Source;
                await Task.Delay(230);
                if(!Object.ReferenceEquals(target.Source,held))throw new InvalidOperationException("GIF did not pause.");
            }
            Console.WriteLine("PASS Two-frame GIF advanced and paused.");
        }
        static byte[] Digest(string file)
        {
            using(var sha=SHA256.Create())
            using(var stream=File.OpenRead(file))return sha.ComputeHash(stream);
        }
        static void CheckPath(string root,string file)
        {
            if(String.IsNullOrEmpty(file)||!Path.GetFullPath(file).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||
                !File.Exists(file)||new FileInfo(file).Length==0)
                throw new InvalidDataException("Expected a new local file in temporary storage.");
        }
        static async Task CheckVideo(string root)
        {
            string original=Path.Combine(Store.Media,"Crimson-Eclipse-Live.mp4");
            byte[] before=Digest(original);
            try
            {
                string poster=await MediaTools.Poster(original);
                CheckPath(root,poster);
                using(var stream=File.OpenRead(poster)){
                    var bitmap=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    if(bitmap.PixelWidth<16 || bitmap.PixelHeight<16)throw new InvalidDataException("Unusable video thumbnail.");
                    Console.WriteLine("PASS Local thumbnail {0}x{1}.",bitmap.PixelWidth,bitmap.PixelHeight);
                }
                var elapsed=Stopwatch.StartNew();
                string video=await MediaTools.Optimize(original,720,delegate{},()=>elapsed.Elapsed.TotalSeconds>=85);
                CheckPath(root,video);
                var file=await Platform.GetStorageFile(video);
                var query=file.Properties.GetVideoPropertiesAsync();
                await Platform.WaitFor((Windows.Foundation.IAsyncInfo)query);
                var properties=query.GetResults();
                if(properties.Width!=1280 || properties.Height!=720 || Math.Abs(properties.Duration.TotalSeconds-18)>.5)
                    throw new InvalidDataException("Unexpected 720p video dimensions or duration.");
                Console.WriteLine("PASS Optimized {0}x{1}, {2:F1} seconds.",properties.Width,properties.Height,properties.Duration.TotalSeconds);
            }
            finally
            {
                if(!before.SequenceEqual(Digest(original)))throw new InvalidDataException("The original video changed.");
                Console.WriteLine("PASS Original video SHA-256 unchanged.");
            }
        }
    }
}
