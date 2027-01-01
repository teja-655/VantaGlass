using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Editing;
using Windows.Storage.Streams;

namespace VantaGlass
{
    // Uses the local Windows decoder only when the user opens the frame picker.
    // One composition per picker, one outstanding seek, no permanently running player.
    internal sealed class LockFrames
    {
        readonly MediaComposition timeline;
        readonly int width, height;
        readonly TimeSpan last;
        internal const int SlideCount = 12;

        LockFrames(MediaClip clip)
        {
            var encoding = clip.GetVideoEncodingProperties();
            if (encoding == null || encoding.Width == 0 || encoding.Height == 0 || clip.OriginalDuration <= TimeSpan.Zero)
                throw new InvalidDataException("This video has no usable picture track.");
            timeline = new MediaComposition();
            timeline.Clips.Add(clip);
            double scale = Math.Min(1, 1920d / Math.Max(encoding.Width, encoding.Height));
            width = Math.Max(1, (int)Math.Round(encoding.Width * scale));
            height = Math.Max(1, (int)Math.Round(encoding.Height * scale));
            var fps = encoding.FrameRate;
            double seconds = fps != null && fps.Numerator > 0 && fps.Denominator > 0 ?
                fps.Denominator / (double)fps.Numerator : .05;
            // Seeking exactly to Duration can return an empty frame instead of the last image.
            last = TimeSpan.FromTicks(Math.Max(0, clip.OriginalDuration.Ticks -
                Math.Max(1L, (long)Math.Round(TimeSpan.TicksPerSecond * seconds))));
        }

        internal static async Task<LockFrames> Open(string path)
        {
            var file = await Platform.GetStorageFile(path);
            var op = MediaClip.CreateFromFileAsync(file);
            await Platform.WaitFor((IAsyncInfo)op);
            return new LockFrames(op.GetResults());
        }

        internal TimeSpan At(double percent)
        {
            return TimeSpan.FromTicks((long)Math.Round(last.Ticks * Math.Max(0, Math.Min(100, percent)) / 100));
        }

        internal async Task<BitmapSource> Capture(double percent)
        {
            var op = timeline.GetThumbnailAsync(At(percent), width, height, VideoFramePrecision.NearestFrame);
            await Platform.WaitFor((IAsyncInfo)op);
            using (var image = op.GetResults())
            {
                if (image == null || image.Size == 0 || image.Size > 32000000)
                    throw new InvalidDataException("No usable frame at this position.");
                using (var reader = new DataReader(image.GetInputStreamAt(0)))
                {
                    var load = reader.LoadAsync((uint)image.Size);
                    await Platform.WaitFor((IAsyncInfo)load);
                    if (load.GetResults() != image.Size) throw new EndOfStreamException();
                    var bytes = new byte[(int)image.Size];
                    reader.ReadBytes(bytes);
                    using (var stream = new MemoryStream(bytes))
                    {
                        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        frame.Freeze();
                        return frame;
                    }
                }
            }
        }

        internal static Task<string> SavePicture(BitmapSource frame, string folder, string name)
        {
            // A frozen BitmapFrame can still reference a thread-bound decoder for its
            // original metadata. Hand just the pixels to the worker and omit metadata.
            int width = frame.PixelWidth, height = frame.PixelHeight, stride = checked(width * 3);
            var pixels = new byte[checked(stride * height)];
            new FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgr24, null, 0).CopyPixels(pixels, stride, 0);
            return Task.Run(delegate {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, name + ".jpg");
                var jpeg = new JpegBitmapEncoder { QualityLevel = 96 };
                var source = BitmapSource.Create(width, height, 96, 96, System.Windows.Media.PixelFormats.Bgr24, null, pixels, stride);
                jpeg.Frames.Add(BitmapFrame.Create(source));
                using (var buffer = new MemoryStream())
                {
                    jpeg.Save(buffer);
                    buffer.Position = 0;
                    bool created = false;
                    try
                    {
                        using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                        {
                            created = true;
                            buffer.CopyTo(file);
                        }
                    }
                    catch
                    {
                        if (created) RemoveFile(path);
                        throw;
                    }
                }
                return path;
            });
        }

        static void RemoveFile(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal async Task<string> Slideshow(string parent, Action<int> progress, CancellationToken cancellation)
        {
            string folder = Path.Combine(parent, "VantaGlass-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var files = new List<string>();
            try
            {
                cancellation.ThrowIfCancellationRequested();
                Directory.CreateDirectory(folder);
                for (int i = 0; i < SlideCount; i++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var frame = await Capture(i * 100d / SlideCount);
                    cancellation.ThrowIfCancellationRequested();
                    files.Add(await SavePicture(frame, folder, "Frame-" + (i + 1).ToString("00", CultureInfo.InvariantCulture)));
                    progress(i + 1);
                }
                cancellation.ThrowIfCancellationRequested();
                return folder;
            }
            catch
            {
                // Never recursively remove a directory selected by the user.
                foreach (string file in files) RemoveFile(file);
                try { Directory.Delete(folder, false); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                throw;
            }
        }
    }
}
