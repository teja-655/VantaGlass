using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;
using Windows.Storage.FileProperties;
using System.Runtime.InteropServices;

namespace VantaGlass
{
    internal static class MediaTools
    {
        internal static async Task<string> Poster(string path)
        {
            try{
                var file=await Platform.GetStorageFile(path);
                var op=file.GetThumbnailAsync(ThumbnailMode.VideosView,1280,ThumbnailOptions.UseCurrentScale);
                await Platform.WaitFor((Windows.Foundation.IAsyncInfo)op);
                using(var thumb=op.GetResults()){
                    if(thumb==null || thumb.Type!=ThumbnailType.Image)return "";
                    if(thumb.Size==0 || thumb.Size>32000000)return "";
                    using(var reader=new Windows.Storage.Streams.DataReader(thumb.GetInputStreamAt(0))){
                        var load=reader.LoadAsync((uint)thumb.Size);
                        await Platform.WaitFor((Windows.Foundation.IAsyncInfo)load);
                        var bytes=new byte[load.GetResults()];reader.ReadBytes(bytes);
                        using(var input=new MemoryStream(bytes)){
                        var bitmap=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                        var output=new PngBitmapEncoder();output.Frames.Add(bitmap);
                        string dir=Path.Combine(Store.Root,"Posters");Directory.CreateDirectory(dir);
                        string outputPath=Path.Combine(dir,Guid.NewGuid().ToString("N")+".png");
                        using(var stream=File.Create(outputPath))output.Save(stream);
                        return outputPath;}
                    }
                }
            }catch(Exception){return "";}
        }
        internal static async Task<string> Optimize(string input,int height,Action<string> report,Func<bool> cancelled)
        {
            var source=await Platform.GetStorageFile(input);
            var props=source.Properties.GetVideoPropertiesAsync();
            await Platform.WaitFor((Windows.Foundation.IAsyncInfo)props);
            var video=props.GetResults();
            if(video.Width==0||video.Height==0)throw new InvalidDataException("Windows could not decode this video.");
            var profile=MediaEncodingProfile.CreateMp4(height==720?VideoEncodingQuality.HD720p:VideoEncodingQuality.HD1080p);
            double fit=Math.Min(1,Math.Min((double)height/video.Height,height*16d/(video.Width*9d)));
            profile.Video.Width=2*(uint)Math.Max(1,Math.Round(fit*video.Width/2));
            profile.Video.Height=2*(uint)Math.Max(1,Math.Round(fit*video.Height/2));
            profile.Video.FrameRate.Numerator=30;profile.Video.FrameRate.Denominator=1;
            profile.Video.Bitrate=height==720?2500000u:4800000u;
            string outDir=Path.Combine(Store.Root,"Optimized");Directory.CreateDirectory(outDir);
            var folder=StorageFolder.GetFolderFromPathAsync(outDir);
            await Platform.WaitFor((Windows.Foundation.IAsyncInfo)folder);
            var dest=folder.GetResults().CreateFileAsync("VantaGlass-"+height+"p-"+Guid.NewGuid().ToString("N").Substring(0,8)+".mp4",CreationCollisionOption.FailIfExists);
            await Platform.WaitFor((Windows.Foundation.IAsyncInfo)dest);
            var output=dest.GetResults();bool complete=false;
            try{
                var encoder=new MediaTranscoder{HardwareAccelerationEnabled=true,AlwaysReencode=true};
                var prepare=encoder.PrepareFileTranscodeAsync(source,output,profile);
                await Platform.WaitFor((Windows.Foundation.IAsyncInfo)prepare);
                var job=prepare.GetResults();
                if(!job.CanTranscode)throw new InvalidDataException("Windows cannot convert this format. "+job.FailureReason);
                var work=job.TranscodeAsync();
                var status=(Windows.Foundation.IAsyncInfo)work;
                int seconds=0;
                while(status.Status==Windows.Foundation.AsyncStatus.Started){
                    if(cancelled()){status.Cancel();throw new OperationCanceledException();}
                    report("Creating a "+height+"p H.264 copy   ·   "+seconds+" s");
                    await Task.Delay(1000);seconds++;
                }
                work.GetResults();complete=true;return output.Path;
            }finally{
                if(!complete)try{File.Delete(output.Path);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
    // Decode one GIF frame at a time, bounding memory for long animations.
    internal sealed class GifLoop:IDisposable
    {
        readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Background);
        readonly MemoryStream bytes;
        readonly System.Drawing.Image source;
        readonly System.Drawing.Imaging.FrameDimension time=System.Drawing.Imaging.FrameDimension.Time;
        readonly System.Windows.Controls.Image target;
        GifBitmapDecoder fallback;
        int index,count;int[] delays;
        double rate=1;
        internal GifLoop(string file,System.Windows.Controls.Image image)
        {
            if(new FileInfo(file).Length>128*1024*1024)throw new InvalidDataException("This GIF is over 128 MB.");
            target=image;bytes=new MemoryStream(File.ReadAllBytes(file));source=System.Drawing.Image.FromStream(bytes);
            count=source.GetFrameCount(time);
            if(count==1){
                // Some GIF writers omit frame timing. GDI+ then reports a single image.
                var frames=new GifBitmapDecoder(new MemoryStream(bytes.ToArray()),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand);
                if(frames.Frames.Count>1){fallback=frames;count=frames.Frames.Count;}
            }
            delays=new int[count];byte[] times=null;
            try{times=source.GetPropertyItem(0x5100).Value;}catch(ArgumentException){}
            for(int i=0;i<count;i++)delays[i]=times!=null&&times.Length>=(i+1)*4?Math.Max(20,Math.Min(60000,BitConverter.ToInt32(times,i*4)*10)):100;
            tick.Tick+=delegate{index=(index+1)%count;try{Draw();}catch(Exception ex){Console.WriteLine(ex.Message);tick.Stop();}};
            Draw();
        }
        void Draw()
        {
            if(fallback!=null){
                target.Source=fallback.Frames[index];tick.Interval=TimeSpan.FromMilliseconds(Math.Max(33,100/rate));return;
            }
            source.SelectActiveFrame(time,index);
            using(var bmp=new System.Drawing.Bitmap(source)){
                var area=new System.Drawing.Rectangle(0,0,bmp.Width,bmp.Height);
                var data=bmp.LockBits(area,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                try{
                    var frame=BitmapSource.Create(bmp.Width,bmp.Height,96,96,PixelFormats.Pbgra32,null,data.Scan0,data.Stride*bmp.Height,data.Stride);
                    frame.Freeze();target.Source=frame;
                }finally{bmp.UnlockBits(data);}
            }
            tick.Interval=TimeSpan.FromMilliseconds(Math.Max(33,delays[index]/rate));
        }
        internal void Set(bool playing,double speed){rate=Math.Max(.05,speed);tick.IsEnabled=playing&&count>1;}
        public void Dispose(){tick.Stop();source.Dispose();bytes.Dispose();}
    }
}
