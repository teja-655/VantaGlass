using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace VantaGlass
{
    // Optional desktop-codec diagnostic, separate from headless packaging checks.
    // PowerShell: .\build.ps1
    // .\build\VantaGlass\VantaGlass.exe --test-videos | Out-Host
    internal static class PlaybackChecks
    {
        internal static int Run()
        {
            int result = 0;
            foreach (string name in new[] { "Crimson-Eclipse-Live.mp4", "Midnight-Sakura-Live.mp4" })
            {
                try { Probe(Path.Combine(Store.Media, name)); }
                catch (Exception ex)
                {
                    Console.WriteLine("FAIL {0} - {1} (0x{2:X8})", name, ex.Message, ex.HResult);
                    result = 1;
                }
            }
            return result;
        }

        static void Probe(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Bundled video is missing.", path);
            // Application.Run has not started. Pump only this dispatcher frame
            // so WPF can deliver media events without opening a window.
            var frame = new DispatcherFrame();
            var poll = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(100) };
            var elapsed = Stopwatch.StartNew();
            var player = new MediaPlayer { Volume = 0, IsMuted = true };
            Exception failure = null;
            bool opened = false, advanced = false;
            TimeSpan start = TimeSpan.Zero, progress = TimeSpan.Zero;
            EventHandler onOpen = delegate
            {
                try
                {
                    if (!player.HasVideo || player.NaturalVideoWidth <= 0 || player.NaturalVideoHeight <= 0)
                        throw new InvalidDataException("No video track was recognized.");
                    start = player.Position;
                    opened = true;
                    elapsed.Restart();
                    player.Play();
                }
                catch (Exception ex) { failure = ex; frame.Continue = false; }
            };
            EventHandler<ExceptionEventArgs> onFailure = delegate(object sender, ExceptionEventArgs e)
            {
                failure = e.ErrorException ?? new InvalidDataException("WPF could not play the video.");
                frame.Continue = false;
            };
            EventHandler tick = delegate
            {
                try
                {
                    if (elapsed.Elapsed.TotalSeconds >= (opened ? 5 : 10))
                        throw new TimeoutException(opened ? "Playback stalled after opening." : "Video did not open.");
                    if (!opened) return;
                    progress = player.Position - start;
                    if (progress.TotalMilliseconds < 400) return;
                    advanced = true;
                    frame.Continue = false;
                }
                catch (Exception ex) { failure = ex; frame.Continue = false; }
            };

            player.MediaOpened += onOpen;
            player.MediaFailed += onFailure;
            poll.Tick += tick;
            try
            {
                poll.Start();
                player.Open(new Uri(path, UriKind.Absolute));
                Dispatcher.PushFrame(frame);
                if (failure != null) throw failure;
                if (!advanced) throw new InvalidOperationException("Playback check was interrupted.");
                Console.WriteLine("PASS {0} - {1}x{2}, muted playback advanced {3:F0} ms.",
                    Path.GetFileName(path), player.NaturalVideoWidth, player.NaturalVideoHeight, progress.TotalMilliseconds);
            }
            finally
            {
                poll.Stop();
                poll.Tick -= tick;
                player.MediaOpened -= onOpen;
                player.MediaFailed -= onFailure;
                player.Close();
            }
        }
    }
}
