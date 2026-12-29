using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class DirectWallpaper
    {
        const int MiB=1024*1024;
        internal static string Extension(Uri uri)
        {
            string path=uri.AbsolutePath;
            int point=path.LastIndexOf('.');
            return point<0?"":path.Substring(point).ToLowerInvariant();
        }
        static string Mime(string ext)
        {
            switch(ext)
            {
                case ".jpg":case ".jpeg":return "image/jpeg";
                case ".png":return "image/png";
                case ".bmp":return "image/bmp";
                case ".gif":return "image/gif";
                case ".mp4":return "video/mp4";
                case ".m4v":return "video/x-m4v";
                case ".mov":return "video/quicktime";
                case ".avi":return "video/x-msvideo";
                case ".mkv":return "video/x-matroska";
                case ".webm":return "video/webm";
                case ".wmv":return "video/x-ms-wmv";
                default:return "";
            }
        }
        static bool Video(string ext){return Mime(ext).StartsWith("video/",StringComparison.Ordinal);}
        internal static int Limit(string ext){return (Video(ext)?256:32)*MiB;}

        // Pure parsing only. Typing into the dialog never causes a DNS or network request.
        internal static Uri Parse(string text)
        {
            Uri link;
            if(String.IsNullOrWhiteSpace(text) || text.Length>4096 || text.IndexOf('\\')>=0 ||
               text.Any(Char.IsControl) || !Uri.TryCreate(text.Trim(),UriKind.Absolute,out link) ||
               link.Scheme!="https" || link.Port!=443 || link.UserInfo.Length!=0 || link.Fragment.Length!=0 ||
               link.HostNameType!=UriHostNameType.Dns || link.IsLoopback ||
               !link.IsWellFormedOriginalString() || Mime(Extension(link))=="")return null;
            string host=link.IdnHost.ToLowerInvariant();
            var parts=host.Split('.');
            if(parts.Length<2 || host.Length>253 || parts.Any(label=>label.Length<1 || label.Length>63 ||
                label[0]=='-' || label[label.Length-1]=='-' || label.Any(c=>!(c>='a'&&c<='z') && !(c>='0'&&c<='9') && c!='-')))
                return null;
            if(new[]{"localhost","local","lan","internal","home","corp","onion","arpa","invalid","test","example"}.Contains(parts.Last()))
                return null;
            if(link.PathAndQuery.Any(c=>c<33 || c>126))return null;
            return link;
        }

        internal static bool PublicAddress(IPAddress address)
        {
            if(address==null || IPAddress.IsLoopback(address))return false;
            byte[] b=address.GetAddressBytes();
            if(address.AddressFamily==AddressFamily.InterNetworkV6)
            {
                // Accept global unicast only, excluding protocol, documentation and transition ranges.
                return address.ScopeId==0 && (b[0]&0xE0)==0x20 &&
                    !(b[0]==0x20 && b[1]==1 && (b[2]<2 || (b[2]==0x0d && b[3]==0xb8))) &&
                    !(b[0]==0x20 && b[1]==2) &&
                    !(b[0]==0x3f && b[1]==0xff && b[2]<16);
            }
            if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
            return b[0]!=0 && b[0]!=10 && b[0]!=127 && b[0]<224 &&
                !(b[0]==100 && b[1]>=64 && b[1]<=127) &&
                !(b[0]==169 && b[1]==254) && !(b[0]==172 && b[1]>=16 && b[1]<=31) &&
                !(b[0]==192 && (b[1]==168 || (b[1]==0 && (b[2]==0 || b[2]==2)) || (b[1]==88 && b[2]==99))) &&
                !(b[0]==198 && (b[1]==18 || b[1]==19 || (b[1]==51 && b[2]==100))) &&
                !(b[0]==203 && b[1]==0 && b[2]==113);
        }

        static bool Signature(string ext,byte[] bytes)
        {
            if(bytes.Length<16)return false;
            string tag=Encoding.ASCII.GetString(bytes,0,12);
            switch(ext)
            {
                case ".png":return bytes.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10});
                case ".jpg":case ".jpeg":return bytes[0]==255 && bytes[1]==216 && bytes[2]==255;
                case ".bmp":return tag.Substring(0,2)=="BM";
                case ".gif":return tag.Substring(0,6)=="GIF89a" || tag.Substring(0,6)=="GIF87a";
                case ".mp4":case ".m4v":case ".mov":return bytes[0]==0 && tag.Substring(4,4)=="ftyp";
                case ".avi":return tag.Substring(0,4)=="RIFF" && tag.Substring(8,4)=="AVI ";
                case ".mkv":case ".webm":return bytes.Take(4).SequenceEqual(new byte[]{26,69,223,163});
                case ".wmv":return bytes.SequenceEqual(new byte[]{48,38,178,117,142,102,207,17,166,217,0,170,0,98,206,108});
                default:return false;
            }
        }

        internal static async Task Validate(string path,string ext,CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            using(var data=File.OpenRead(path))
            {
                if(data.Length>Limit(ext) || data.Length<16 || !Signature(ext,new BinaryReader(data).ReadBytes(16)))
                    throw new InvalidDataException("The contents do not match the media type.");
                if(!Video(ext))
                {
                    data.Position=0;
                    var codec=BitmapDecoder.Create(data,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
                    if(codec.Frames.Count==0 || codec.Frames.Count>3000)throw new InvalidDataException("Unsupported image sequence.");
                    var frame=codec.Frames[0];
                    if(frame.PixelWidth<1 || frame.PixelHeight<1 || (long)frame.PixelWidth*frame.PixelHeight>36000000)
                        throw new InvalidDataException("Choose an image up to 36 megapixels.");
                    frame.CopyPixels(new Int32Rect(0,0,1,1),new byte[32],32,0);
                    return;
                }
            }
            var file=await Platform.GetStorageFile(path);
            var job=file.Properties.GetVideoPropertiesAsync();
            var op=(Windows.Foundation.IAsyncInfo)job;
            using(cancel.Register(()=>{try{op.Cancel();}catch(Exception){}}))
                await Platform.WaitFor(op);
            cancel.ThrowIfCancellationRequested();
            var properties=job.GetResults();
            if(properties.Width==0 || properties.Height==0 || properties.Duration<=TimeSpan.Zero ||
                (long)properties.Width*properties.Height>36000000)
                throw new InvalidDataException("Windows could not verify a playable video of up to 36 megapixels.");
        }

        static string Line(Stream wire,int limit)
        {
            var text=new StringBuilder();
            while(text.Length<limit)
            {
                int b=wire.ReadByte();
                if(b==13 && wire.ReadByte()==10)return text.ToString();
                if(b<0 || (b<32 && b!=9) || b==127)break;
                text.Append((char)b);
            }
            throw new InvalidDataException("Incomplete or invalid HTTP response.");
        }

        // A single HTTP/1.x response, with a bounded header and an explicit body length
        // or chunked encoding. No redirects, cookies, decompression or authentication.
        internal static void CopyBody(Stream wire,Stream file,string ext,CancellationToken cancel,Action<int> report)
        {
            cancel.ThrowIfCancellationRequested();
            string status=Line(wire,1024);
            if(!status.StartsWith("HTTP/1.1 200 ",StringComparison.Ordinal) &&
               !status.StartsWith("HTTP/1.0 200 ",StringComparison.Ordinal))
                throw new InvalidDataException("Use a direct file link. Redirects and sign-in pages are unsupported.");
            int budget=32768,limit=Limit(ext);
            int length=-1;
            bool chunked=false;
            string type=null;
            for(;;)
            {
                string line=Line(wire,budget);
                budget-=line.Length+2;
                if(line.Length==0)break;
                int split=line.IndexOf(':');
                if(split<1 || Char.IsWhiteSpace(line[0]))throw new InvalidDataException("Malformed media response.");
                string key=line.Substring(0,split).Trim().ToLowerInvariant();
                string value=line.Substring(split+1).Trim().ToLowerInvariant();
                switch(key)
                {
                    case "content-type":
                        if(type!=null)throw new InvalidDataException("Ambiguous media type.");
                        type=value.Split(';')[0].Trim();break;
                    case "content-length":
                        if(length!=-1 || !Int32.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out length)
                            || length<=0 || length>limit)throw new InvalidDataException("Invalid file size or download too large.");
                        break;
                    case "transfer-encoding":
                        if(chunked || value!="chunked")throw new InvalidDataException("Unsupported transfer encoding.");
                        chunked=true;break;
                    case "content-encoding":
                        if(value!="identity")throw new InvalidDataException("Choose a direct uncompressed file response.");
                        break;
                }
            }
            if(Mime(ext)=="" || (type!=Mime(ext) && type!="application/octet-stream" &&
                !(ext==".m4v" && type=="video/mp4") && !(ext==".bmp" && type=="image/x-ms-bmp") &&
                !(ext==".avi" && type=="video/avi")))
                throw new InvalidDataException("The server did not return the requested media type.");
            if(chunked==(length>=0))throw new InvalidDataException("The server did not provide a valid transfer length.");
            byte[] buffer=new byte[65536];
            int total=0,last=0;
            for(int chunks=0;;chunks++)
            {
                cancel.ThrowIfCancellationRequested();
                int count=length;
                if(chunked)
                {
                    if(chunks>65536 || !Int32.TryParse(Line(wire,256).Split(';')[0],NumberStyles.AllowHexSpecifier,
                        CultureInfo.InvariantCulture,out count) || count<0 || count>limit-total)
                        throw new InvalidDataException("Invalid chunk or download too large.");
                    if(count==0)break;
                }
                while(count>0)
                {
                    cancel.ThrowIfCancellationRequested();
                    int n=wire.Read(buffer,0,Math.Min(count,buffer.Length));
                    if(n<=0)throw new InvalidDataException("The download ended early.");
                    file.Write(buffer,0,n);
                    count-=n;total+=n;
                    if(total-last>=MiB){last=total;report(total/MiB);}
                }
                if(!chunked)break;
                if(Line(wire,2)!="")throw new InvalidDataException("Invalid media transfer.");
            }
            if(total<16)throw new InvalidDataException("The file is too short.");
        }

        static void Fetch(Uri link,Stream output,CancellationToken cancel,Action<int> report)
        {
            string host=link.IdnHost;
            // Resolve only after confirmation. Connect to the exact approved address.
            // A second DNS lookup during the connection could return a private IP.
            var addresses=Dns.GetHostAddresses(host+".");
            if(addresses.Length==0 || addresses.Any(a=>!PublicAddress(a)))
                throw new InvalidDataException("The destination must resolve only to public internet addresses.");
            var address=addresses.FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetwork)??addresses[0];
            cancel.ThrowIfCancellationRequested();
            using(var client=new TcpClient(address.AddressFamily))
            using(cancel.Register(client.Close))
            {
                client.ReceiveTimeout=client.SendTimeout=15000;
                client.Connect(address,443);
                using(var tls=new SslStream(client.GetStream(),false))
                {
                    // Keep Windows certificate and host validation enabled, including SNI.
                    tls.AuthenticateAsClient(host);
                    string request="GET "+link.PathAndQuery+" HTTP/1.1\r\nHost: "+host+
                        "\r\nUser-Agent: VantaGlass/2\r\nConnection: close\r\nAccept-Encoding: identity\r\n\r\n";
                    byte[] bytes=Encoding.ASCII.GetBytes(request);
                    tls.Write(bytes,0,bytes.Length);
                    tls.Flush();
                    using(var wire=new BufferedStream(tls,65536))
                        CopyBody(wire,output,Extension(link),cancel,report);
                }
            }
        }

        internal static async Task<string> Download(Uri link,CancellationToken cancel,Action<int> report)
        {
            if(link==null || Parse(link.OriginalString)==null)throw new InvalidDataException("Invalid media URL.");
            string ext=Extension(link);
            string dir=Path.Combine(Store.Root,"Downloads");
            Directory.CreateDirectory(dir);
            // The remote path, query string and Content-Disposition never name a file on disk.
            string target=Path.Combine(dir,"Wallpaper-"+Guid.NewGuid().ToString("N")+ext);
            string part=target+".part";
            bool created=false,moved=false,verified=false;
            try
            {
                using(var file=new FileStream(part,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    created=true;
                    Fetch(link,file,cancel,report);
                }
                cancel.ThrowIfCancellationRequested();
                File.Move(part,target);moved=true;
                await Validate(target,ext,cancel);
                cancel.ThrowIfCancellationRequested();
                verified=true;
                return target;
            }
            finally
            {
                if(created && !verified)
                {
                    try{File.Delete(moved?target:part);}
                    catch(IOException){}
                    catch(UnauthorizedAccessException){}
                }
            }
        }
    }

    internal sealed partial class Studio
    {
        async void ImportLink()
        {
            if(test)return;
            var box=new Window {
                Title="Import wallpaper",Owner=win,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
                Width=Math.Max(360,Math.Min(610,SystemParameters.WorkArea.Width-36)),
                MaxHeight=Math.Max(270,SystemParameters.WorkArea.Height-36),SizeToContent=SizeToContent.Height,
                FontFamily=win.FontFamily,Background=Paint("#121218"),Foreground=Paint(ink)
            };
            box.Resources[typeof(Button)]=win.FindResource(typeof(Button));
            var url=Input("Direct HTTPS link","",Double.NaN,4096);
            url.HorizontalAlignment=HorizontalAlignment.Stretch;
            url.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;
            var host=Text("Paste a public HTTPS file link.",14,ink,true);
            host.TextWrapping=TextWrapping.Wrap;
            host.TextTrimming=TextTrimming.None;
            AutomationProperties.SetName(host,"Download host");
            var privacy=Text("The site sees your IP address and the requested path and query. VantaGlass sends no browser cookies or credentials. Use a trusted link to a file you have permission to use.",13,mute);
            var types=Text("JPG, PNG, BMP or GIF up to 32 MiB. MP4, M4V, MOV, AVI, MKV, WebM or WMV up to 256 MiB. Redirects are blocked.",13,mute);
            var info=Text("Files are saved in %LOCALAPPDATA%\\VantaGlass\\Downloads.",13,mute);
            foreach(var line in new[]{privacy,types,info}){line.TextWrapping=TextWrapping.Wrap;line.TextTrimming=TextTrimming.None;}
            var status=Text("",13,"#FFACBA");
            status.TextWrapping=TextWrapping.Wrap;
            var progress=new ProgressBar {Height=3,Foreground=Paint(red),Visibility=Visibility.Collapsed};
            CancellationTokenSource active=null;
            string downloaded=null;
            bool stopping=false;
            Button go=null;
            var close=Btn("Cancel",delegate{
                if(active==null)box.Close();
                else {stopping=true;active.Cancel();status.Text="Canceling…";}
            });
            Action update=delegate{
                Uri link=DirectWallpaper.Parse(url.Text);
                go.IsEnabled=link!=null && active==null;
                host.Text=link!=null?link.IdnHost:"Enter a direct HTTPS link ending in a supported file extension.";
                status.Text="";
            };
            go=Btn("Download",async delegate{
                var link=DirectWallpaper.Parse(url.Text);
                if(link==null || active!=null || host.Text!=link.IdnHost)return;
                go.IsEnabled=false;url.IsReadOnly=true;
                progress.Visibility=Visibility.Visible;progress.IsIndeterminate=true;
                status.Text="Connecting to the displayed site…";
                active=new CancellationTokenSource(TimeSpan.FromMinutes(3));
                var token=active.Token;
                IProgress<int> notify=new Progress<int>(amount=>{
                    if(active!=null && !stopping)status.Text="Received "+amount+" MiB";
                });
                try
                {
                    downloaded=await Task.Run(()=>DirectWallpaper.Download(link,token,notify.Report));
                }
                catch(Exception ex)
                {
                    status.Text=stopping?"Download canceled.":token.IsCancellationRequested?"Download timed out.":
                        ex is InvalidDataException?ex.Message:"Could not download or verify the file. Check the HTTPS link, available space and media format.";
                }
                finally
                {
                    active.Dispose();active=null;
                    progress.IsIndeterminate=false;progress.Visibility=Visibility.Collapsed;
                    go.IsEnabled=true;url.IsReadOnly=false;
                }
                if(downloaded!=null || stopping)box.Close();
            },true);
            url.TextChanged+=delegate{update();};
            update();
            var actions=Row(close,Space(go,9));actions.HorizontalAlignment=HorizontalAlignment.Right;
            var body=Stack(Text("Import from URL",25,ink,true),Space(types,0,9),Space(url,0,17),
                Space(Text("DOWNLOAD HOST",11,red,true),0,19),Space(host,0,6),Space(privacy,0,12),
                Space(info,0,9),Space(status,0,11),Space(progress,0,8),Space(actions,0,15));
            var frame=Box(body,"#14141B",0,25);
            box.Content=new ScrollViewer {Content=frame,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            box.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs args){
                if(active==null)return;
                args.Cancel=true;stopping=true;active.Cancel();status.Text="Canceling…";
            };
            box.Loaded+=delegate{url.Focus();};
            box.ShowDialog();
            if(downloaded!=null)
            {
                try{await AddLocal(downloaded);}
                catch(Exception){Say("The file was downloaded, but import failed. Check the Downloads folder in VantaGlass.");}
            }
        }
    }
}
