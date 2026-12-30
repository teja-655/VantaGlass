using System;
using System.IO;
using System.Threading.Tasks;

namespace VantaGlass
{
    // No windows, desktop host, timers, media devices or user settings.
    internal static class EngineChecks
    {
        internal static int Run()
        {
            int checkedCases = 0;
            var flags = new[] { false, true };
            foreach (bool manual in flags)
            foreach (bool locked in flags)
            foreach (bool battery in flags)
            foreach (bool covered in flags)
            foreach (string policy in new[] { "Normal", "Half", "Pause" })
            {
                bool expectedPause = manual || locked || covered || (battery && policy == "Pause");
                string reason = WallpaperEngine.HoldReason(manual, locked, battery, policy, covered);
                double speed = WallpaperEngine.PlaybackRate(battery, policy);
                if (expectedPause != !String.IsNullOrEmpty(reason) ||
                    (!expectedPause && speed != (battery && policy == "Half" ? .5 : 1.0)))
                    throw new InvalidOperationException(String.Format(
                        "Unexpected playback policy for manual={0}, locked={1}, battery={2}, covered={3}, mode={4}.",
                        manual, locked, battery, covered, policy));
                checkedCases++;
            }
            Action<bool,string> check=delegate(bool ok,string label){
                if(!ok)throw new InvalidOperationException("Wallpaper check failed: "+label);
                checkedCases++;
            };
            DateTime boundary=new DateTime(2027,1,1,23,59,59);
            foreach(int offset in new[]{0,3,71,680,999}){
                var instant=boundary.AddMilliseconds(offset);
                var next=instant.AddMilliseconds(GlassClock.NextClockDelay(instant));
                check(next==boundary.AddSeconds(1).AddMilliseconds(3),"clock catches midnight after "+offset+" ms delay");
            }
            int[] delays={1,1,2,2,5,5,10,10,30};
            for(int i=0;i<delays.Length;i++)
                check(WallpaperEngine.RetrySeconds(i+1)==delays[i],"host retry "+(i+1));
            check(WallpaperEngine.RetrySeconds(Int32.MaxValue)==30,"slow automatic recovery after delayed Explorer");
            check(!WallpaperEngine.CanReveal(false,true,TimeSpan.FromSeconds(2)),"opening video retains poster");
            check(!WallpaperEngine.CanReveal(true,false,TimeSpan.FromSeconds(2)),"paused video retains poster");
            check(!WallpaperEngine.CanReveal(true,true,TimeSpan.Zero),"decoder opened before first frame");
            check(WallpaperEngine.CanReveal(true,true,TimeSpan.FromMilliseconds(80)),"moving decoder reveals the movie");
            check(WallpaperNative.Fits(0,0,1920,1080,1920,1080),"single display");
            check(WallpaperNative.Fits(1920,0,1920,1080,3840,1080),"secondary display");
            check(WallpaperNative.Fits(-1,1,3840,1080,3840,1080),"one pixel DPI rounding");
            check(!WallpaperNative.Fits(0,0,1920,1080,1280,720),"incomplete parent during login");
            check(!WallpaperNative.Fits(0,0,0,1080,1920,1080),"zero width client");
            check(!WallpaperNative.Fits(Int32.MaxValue,0,1920,1080,1920,1080),"overflowing offset");
            var poster=Task.Run(()=>WallpaperEngine.ReadImage(Path.Combine(Store.Media,"Sakura-Crossing.png"))).Result;
            check(poster!=null && poster.IsFrozen && poster.PixelWidth>0,"poster transferred from a worker");
            var pixels=new byte[16];
            poster.CopyPixels(new System.Windows.Int32Rect(0,0,1,1),pixels,pixels.Length,0);
            check(WallpaperEngine.ReadImage("")==null,"absent poster");
            check(WallpaperEngine.ReadImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"looks","Quiet Glass.vglass"))==null,"invalid poster file");
            return checkedCases;
        }
    }
}
