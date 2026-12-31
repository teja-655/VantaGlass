using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace VantaGlass
{
    // Optional local diagnostic. The only parent is a hidden HWND owned by
    // this process, never the desktop. No shell reparenting or user settings.
    internal static class StandalonePlaybackTests
    {
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr hwnd);

        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }

        static void Wait(WallpaperEngine e,Func<bool> condition,string reason,int limit=9000)
        {
            var frame=new DispatcherFrame();
            var poll=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(35)};
            var elapsed=Stopwatch.StartNew();
            Exception failure=null;
            bool done=false;
            poll.Tick+=delegate{
                try{
                    if(condition()){done=true;frame.Continue=false;}
                    else if(elapsed.ElapsedMilliseconds>=limit)throw new TimeoutException(reason+" ("+e.Status+").");
                }catch(Exception ex){failure=ex;frame.Continue=false;}
            };
            try{poll.Start();Dispatcher.PushFrame(frame);}
            finally{poll.Stop();}
            if(failure!=null)throw failure;
            Check(done,"Interrupted while checking "+reason);
        }

        static MediaElement Movie(WallpaperEngine e)
        {
            return e.PreviewCanvas==null ? null : e.PreviewCanvas.Children.OfType<MediaElement>().SingleOrDefault();
        }

        static void ConfirmChild(WallpaperEngine e,HwndSource parent)
        {
            var child=HwndSource.FromVisual(e.PreviewCanvas) as HwndSource;
            Check(e.IsActive && child!=null && GetParent(child.Handle)==parent.Handle &&
                !IsWindowVisible(parent.Handle) && !IsWindowVisible(child.Handle),"The preview must remain inside its hidden parent.");
            Check(e.Composited && child.CompositionTarget.UsesPerPixelOpacity,
                "WPF did not create a composited child for the raised desktop.");
        }

        // Render only the offscreen WPF scene that this test owns. Do not read
        // pixels from Windows, Explorer, the user's display or any other window.
        static byte[] Sample(WallpaperEngine e)
        {
            var root=e.PreviewCanvas;
            const int w=320,h=180;
            Check(root.ActualWidth>0 && root.ActualHeight>0,"The preview has not been arranged.");
            var frame=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,
                96*w/root.ActualWidth,96*h/root.ActualHeight,System.Windows.Media.PixelFormats.Pbgra32);
            frame.Render(root);
            var pixels=new byte[w*h*4];
            frame.CopyPixels(pixels,w*4,0);
            return pixels;
        }
        static void CheckMotion(WallpaperEngine e,MediaElement movie,Scene scene)
        {
            var first=Sample(e);
            var start=movie.Position;
            Wait(e,()=>movie.Position>start+TimeSpan.FromMilliseconds(750),"rendering a second frame");
            var second=Sample(e);
            int changed=0,litFirst=0,litSecond=0;
            for(int i=0;i<first.Length;i+=4){
                int delta=0;
                for(int c=i;c<i+3;c++)delta+=Math.Abs((int)first[c]-second[c]);
                if(first[i]+first[i+1]+first[i+2]>45)litFirst++;
                if(second[i]+second[i+1]+second[i+2]>45)litSecond++;
                if(delta>=6)changed++;
            }
            // Both bundled films contain sustained movement. Large margins
            // accommodate differences across hardware and software decoders.
            Check(litFirst>1000 && litSecond>1000 && changed>100,
                "Media clock advanced but the hidden scene stayed blank or still.");
            Console.WriteLine("PASS {0} changed {1} of 57600 sampled pixels on the hidden WPF surface.",scene.Name,changed);
        }

        static void Play(WallpaperEngine e,HwndSource parent,Scene scene)
        {
            e.SetPolicy("Normal",true,true);
            e.Play(scene.Media,scene.Poster);
            Wait(e,()=>e.Status=="Paused" && Movie(e)!=null,"initial paused frame");
            ConfirmChild(e,parent);
            var poster=e.PreviewCanvas.Children.OfType<Image>().First();
            var movie=Movie(e);
            Check(movie.IsMuted && movie.Opacity==0 && poster.Source!=null && poster.Opacity==1,
                "Poster should remain visible before the first moving frame.");
            Check(movie.NaturalVideoWidth==1920 && movie.NaturalVideoHeight==1080,"Unexpected video dimensions.");
            e.SetPolicy("Normal",true,false);
            Wait(e,()=>e.Status.StartsWith("Playing",StringComparison.Ordinal) && movie.Opacity>=.99 &&
                poster.Opacity==0 && movie.Position.TotalMilliseconds>=300,"opening the moving scene");
            Check(movie.IsMuted && movie.Source.LocalPath==scene.Media,"Playback must be muted and local.");
            CheckMotion(e,movie,scene);
            e.SetPolicy("Normal",true,true);
            Check(e.Status=="Paused","Manual pause.");
            var settle=Stopwatch.StartNew();
            Wait(e,()=>settle.ElapsedMilliseconds>=175,"decoder pause settle");
            var hold=movie.Position;
            settle.Restart();
            Wait(e,()=>settle.ElapsedMilliseconds>=300,"measuring pause");
            Check((movie.Position-hold).Duration().TotalMilliseconds<90,"Paused movie kept advancing.");
            e.SetPolicy("Normal",true,false);
            Wait(e,()=>movie.Position>hold+TimeSpan.FromMilliseconds(250),"resume");
            Check(movie.NaturalDuration.HasTimeSpan && movie.NaturalDuration.TimeSpan.TotalSeconds>=5,"Video length.");
            var end=movie.NaturalDuration.TimeSpan-TimeSpan.FromMilliseconds(600);
            movie.Position=end;
            Wait(e,()=>movie.Position>end-TimeSpan.FromSeconds(1),"seek near end");
            Wait(e,()=>movie.Position.TotalMilliseconds>=200 && movie.Position.TotalSeconds<4 && Movie(e)==movie &&
                e.Status.StartsWith("Playing",StringComparison.Ordinal),"repeat after MediaEnded",7000);
            Console.WriteLine("PASS {0} 1080p, poster, reveal, mute, pause, resume and loop. Hidden layered child = {1}.",
                scene.Name,e.Composited);
        }

        internal static int Run()
        {
            try{
                Check(WallpaperNative.Preview(IntPtr.Zero)==null,"Missing test parent must be refused.");
                var args=new HwndSourceParameters("VantaGlass isolated scene check",640,360){
                    WindowStyle=unchecked((int)0x82000000),ExtendedWindowStyle=0x08000080
                };
                using(var parent=new HwndSource(args))
                using(var e=new WallpaperEngine(parent.Handle)){
                    Check(!IsWindowVisible(parent.Handle),"A visible parent cannot be used.");
                    var options=new Options{Muted=true,Volume=0,FadeTime=90,PauseFull=true};
                    var scenes=Store.Library(options);
                    Scene eclipse=scenes.Single(s=>s.Id=="eclipse"),sakura=scenes.Single(s=>s.Id=="sakura");
                    var still=scenes.Single(s=>s.Id=="crossing");
                    e.Configure(options,0,true,false);
                    e.Play(still.Media,still.Poster);
                    Wait(e,()=>e.Status=="Still image","opening a still");
                    ConfirmChild(e,parent);
                    Check(Movie(e)==null,"Still image opened a video decoder.");
                    Play(e,parent,eclipse);
                    Play(e,parent,sakura);
                    var old=e.PreviewCanvas;
                    e.Reload();
                    Wait(e,()=>e.PreviewCanvas!=old && Movie(e)!=null && Movie(e).Position.TotalMilliseconds>250 &&
                        Movie(e).Opacity>=.99,"surface reload");
                    ConfirmChild(e,parent);
                    e.Configure(options,0,true,true);
                    Check(e.Status=="Paused for app","Application pause did not apply.");
                    e.Configure(options,0,true,false);
                    e.Play(Path.Combine(Store.Media,"not-present-in-bundle.mp4"),null);
                    Check(e.IsActive && e.Status.Contains("Previous wallpaper kept"),"Missing media should preserve the last scene.");
                    e.Play(eclipse.Media,eclipse.Poster);
                    e.Play(still.Media,still.Poster);
                    e.Play(sakura.Media,sakura.Poster);
                    Wait(e,()=>Movie(e)!=null && Movie(e).Source.LocalPath==sakura.Media &&
                        e.Status.StartsWith("Playing",StringComparison.Ordinal),"rapid scene switch");
                    ConfirmChild(e,parent);
                    e.Play(still.Media,still.Poster);
                    e.Stop();
                    var delay=Stopwatch.StartNew();
                    Wait(e,()=>delay.ElapsedMilliseconds>=400,"pending work cancellation");
                    Check(!e.IsActive && e.PreviewCanvas==null && e.Status=="Off","Stopping should cancel pending loads.");
                    Console.WriteLine("PASS isolated still, reload, app pause, missing media, rapid switches and stop.");
                }
                Console.WriteLine("Shell layout (read only)  "+WallpaperNative.Layout());
                return 0;
            }catch(Exception ex){Console.WriteLine("FAIL isolated desktop playback  "+ex);return 1;}
        }
    }
}
