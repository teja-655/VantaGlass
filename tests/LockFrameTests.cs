using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class LockFrameTests
    {
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Lock screen: " + message);
        }

        static byte[] Pixels(BitmapSource image)
        {
            int stride = (image.PixelWidth * image.Format.BitsPerPixel + 7) / 8;
            var pixels = new byte[stride * image.PixelHeight];
            image.CopyPixels(pixels, stride, 0);
            return pixels;
        }

        static BitmapSource Render(StandbyParticles particles, double time)
        {
            particles.Advance(time);
            particles.Measure(new Size(640, 360));
            particles.Arrange(new Rect(0, 0, 640, 360));
            particles.UpdateLayout();
            var image = new RenderTargetBitmap(640, 360, 96, 96, PixelFormats.Pbgra32);
            image.Render(particles);
            image.Freeze();
            return image;
        }

        internal static int Run()
        {
            var prefs = new Options();
            Require(prefs.StandbyAtmosphere == "None", "motion is optional");
            prefs.StandbyAtmosphere = "invalid";
            Require(prefs.StandbyAtmosphere == "None", "invalid style fallback");
            int count = 2;
            foreach (var style in Options.Atmospheres.Skip(1))
            {
                prefs.StandbyAtmosphere = style;
                var art = new StandbyArt(Store.Library(prefs)[0], prefs, Brushes.Black);
                var first = Pixels(Render(art.Particles, 0));
                var next = Pixels(Render(art.Particles, 1.5));
                Require(first.Any(x => x != 0) && !first.SequenceEqual(next), style + " renders distinct frames");
                Require(first.SequenceEqual(Pixels(Render(art.Particles, 0))), style + " preview is repeatable");
                count += 2;
            }
            prefs.Battery = "Pause";
            Require(StandbyPlayback.Rate(prefs, true) == 0 && StandbyPlayback.Rate(prefs, false) == 1, "battery pause");
            prefs.Battery = "Half";
            Require(StandbyPlayback.Rate(prefs, true) == .5, "battery half speed");
            prefs.OnlyPlugged = true;
            Require(StandbyPlayback.Rate(prefs, true) == 0 && StandbyPlayback.Rate(prefs, false) == 1, "AC only");
            var player = new StandbyPlayback();
            for (int i = 0; i < 7; i++) Require(!player.Stalled(TimeSpan.Zero), "loading grace period");
            Require(player.Stalled(TimeSpan.Zero), "detect a frozen player");
            player.Failed();
            Require(!player.Ready() && !player.Ready() && player.Ready(), "delayed retry");
            for (int i = 0; i < 3; i++) player.Failed();
            for (int i = 0; i < 32; i++) Require(!player.Ready(), "retry limit");
            player.Reset();
            Require(player.Ready() && !player.Stalled(TimeSpan.FromSeconds(1)), "resume resets backoff");
            return count + 8;
        }

        static async Task WaitFor(Func<bool> ready, string reason)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                if (timer.ElapsedMilliseconds >= 8000) throw new TimeoutException("Standby timed out while " + reason + ".");
                await Task.Delay(35);
            }
        }

        static byte[] ParticlePixels(StandbyParticles particles)
        {
            Require(particles.ActualWidth > 0 && particles.ActualHeight > 0, "hidden particle surface has a size");
            var image = new RenderTargetBitmap(320, 180, 96 * 320 / particles.ActualWidth,
                96 * 180 / particles.ActualHeight, PixelFormats.Pbgra32);
            // Read only the particle layer. Never inject a timestamp or capture desktop pixels.
            image.Render(particles);
            return Pixels(image);
        }

        static async Task CheckStandby(Scene scene)
        {
            var options = new Options { StandbyAtmosphere = "Embers", Battery = "Half" };
            // WS_POPUP without WS_VISIBLE. The test never calls Show on the real standby window.
            var args = new HwndSourceParameters("VantaGlass isolated standby check", 640, 360) {
                WindowStyle = unchecked((int)0x82000000), ExtendedWindowStyle = 0x08000080
            };
            using (var host = new HwndSource(args))
            {
                var standby = new LiveStandby(scene, options) { Topmost = false, ShowActivated = false };
                var art = (StandbyArt)standby.Content;
                try
                {
                    Require(!IsWindowVisible(host.Handle), "standby test host must be hidden");
                    standby.Content = null;
                    host.RootVisual = art;
                    await WaitFor(() => art.IsLoaded && art.ActualWidth > 0, "arranging the hidden surface");
                    standby.RefreshPower(true, "60%   ·   Battery");
                    var movie = art.Children.OfType<MediaElement>().Single();
                    Require(movie.Opacity == 0 && movie.IsMuted && movie.Volume == 0, "starts muted behind the poster");
                    await WaitFor(() => movie.Opacity >= .99 && movie.Position.TotalMilliseconds >= 250, "revealing the video");
                    Require(movie.HasVideo && movie.NaturalVideoWidth == 1920 && movie.NaturalVideoHeight == 1080 &&
                        movie.SpeedRatio == .5, "real HD standby video at battery speed");
                    var first = ParticlePixels(art.Particles);
                    var initial = movie.Position;
                    await WaitFor(() => movie.Position > initial + TimeSpan.FromMilliseconds(350), "playing on battery");
                    Require(first.Any(x => x != 0) && !first.SequenceEqual(ParticlePixels(art.Particles)),
                        "the standby timer moves the particles");
                    double advanced = (movie.Position - initial).TotalMilliseconds;
                    options.Battery = "Pause";
                    standby.RefreshPower(true, "60%   ·   Battery");
                    Require(!art.Children.OfType<MediaElement>().Any(), "battery pause released the video");
                    var held = ParticlePixels(art.Particles);
                    await Task.Delay(275);
                    Require(held.SequenceEqual(ParticlePixels(art.Particles)), "battery pause froze the particles");
                    standby.RefreshPower(false, "60%   ·   Plugged in");
                    var resumed = art.Children.OfType<MediaElement>().Single();
                    await WaitFor(() => resumed.Opacity >= .99 && resumed.Position.TotalMilliseconds >= 350, "resuming on AC");
                    Require(resumed.SpeedRatio == 1 && resumed.IsMuted && !held.SequenceEqual(ParticlePixels(art.Particles)),
                        "plugging in resumed full-speed video and motion");
                    Require(!standby.IsVisible && !IsWindowVisible(host.Handle), "standby stayed hidden");
                    Console.WriteLine("PASS Hidden standby 1080p reveal, {0:F0} ms playback at half speed, moving embers, battery pause and AC resume.", advanced);
                }
                finally
                {
                    standby.Close();
                    host.RootVisual = null;
                }
                Require(!art.Children.OfType<MediaElement>().Any(), "standby close released the decoder");
            }
        }

        // Runs inside MediaChecks' temporary data directory. Never calls the Windows lock screen API.
        internal static async Task Media()
        {
            await CheckStandby(Store.Library(new Options()).First(s => s.Video));
            bool slideshow = false;
            foreach (var scene in Store.Library(new Options()).Where(x => x.Video))
            {
                var source = await LockFrames.Open(scene.Media);
                Require(source.At(-1) == TimeSpan.Zero && source.At(100) == source.At(101) &&
                    source.At(100).TotalSeconds > 17 && source.At(100).TotalSeconds < 18.1, "bounded seek");
                var first = await source.Capture(0);
                var later = await source.Capture(43);
                Require(first.IsFrozen && first.PixelWidth == 1920 && first.PixelHeight == 1080, "full HD extraction");
                Require(!Pixels(first).SequenceEqual(Pixels(later)), "seek changed the picture");
                Require((await source.Capture(100)).PixelWidth == 1920, "last frame is usable");
                Console.WriteLine("PASS Lock frame selection at 0%, 43% and 100% for " + scene.Name + ".");
                if (slideshow) continue;
                int progress = 0;
                string folder = await source.Slideshow(Store.Root, n => progress = n, CancellationToken.None);
                var files = Directory.GetFiles(folder, "*.jpg").OrderBy(x => x).ToArray();
                Require(files.Length == 12 && progress == files.Length, "slideshow count");
                foreach (var file in files)
                {
                    using (var input = File.OpenRead(file))
                    {
                        var item = BitmapFrame.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        Require(item.PixelWidth == 1920 && item.PixelHeight == 1080, "slideshow image dimensions");
                    }
                }
                Require(!File.ReadAllBytes(files[0]).SequenceEqual(File.ReadAllBytes(files[5])), "slideshow has motion");
                var before = Directory.GetDirectories(Store.Root).OrderBy(x => x).ToArray();
                using (var cancel = new CancellationTokenSource())
                {
                    bool stopped = false;
                    try { await source.Slideshow(Store.Root, n => cancel.Cancel(), cancel.Token); }
                    catch (OperationCanceledException) { stopped = true; }
                    Require(stopped && before.SequenceEqual(Directory.GetDirectories(Store.Root).OrderBy(x => x)),
                        "cancel cleans partial output and leaves completed exports alone");
                }
                Console.WriteLine("PASS 12 Windows slideshow JPEGs, different frames and safe cancellation.");
                slideshow = true;
            }
        }
    }
}
