using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Interop;
using System.Windows.Threading;
using Rect=System.Drawing.Rectangle;

namespace VantaGlass
{
    internal static class WebSceneTests
    {
        static void Require(bool success,string why){if(!success)throw new InvalidOperationException("Web scene check failed. "+why);}
        internal static int Run()
        {
            int passed=0;
            WebRuntime.VerifyResources();passed++;
            foreach(var bad in new[]{"http://example.com/","https://localhost","https://127.0.0.1/",
                "file:///c:/wall.html","https://example.com:8443","https://user@example.com","https://a.lan",
                "https://private.local/foo","javascript:alert(1)","blob:https://example.com/id","https://[::1]/","https://a.b/ test"}){
                Require(WebScene.Address(bad)==null,"Rejected address");passed++;
            }
            var uri=WebScene.Address("https://example.com/wallpaper/index.html");
            Require(uri!=null && WebScene.SameSite(uri,"https://example.com/a.png"),"Same site media");passed++;
            Require(!WebScene.SameSite(uri,"https://cdn.example.com/1") && !WebScene.SameSite(uri,"file:///c:/test.txt"),"Site isolation");passed++;
            var file=Guid.NewGuid().ToString("N")+".vgweb";
            Require(WebScene.ValidFile(Path.Combine(WebScene.Root,file)) && !WebScene.ValidFile(Path.Combine(Store.Root,file))
                && !WebScene.ValidFile(Path.Combine(WebScene.Root,"..",file)) && !WebScene.ValidFile("a.vgweb"),"Local web descriptors only");passed++;
            foreach(var scene in WebScene.Names){
                var html=WebArt.Source(Array.IndexOf(WebScene.Names,scene));
                Require(html.Contains("requestAnimationFrame") && html.Contains("default-src 'none'") &&
                    !html.Contains("https:") && !html.Contains("http:"),"Offline scene "+scene);passed++;
            }
            return passed;
        }
        static void Until(Task task,TimeSpan limit)
        {
            var frame=new DispatcherFrame();
            var watch=Stopwatch.StartNew();
            var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(35)};
            timer.Tick+=delegate{
                if(task.IsCompleted || watch.Elapsed>limit)frame.Continue=false;
            };
            try{timer.Start();Dispatcher.PushFrame(frame);}finally{timer.Stop();}
            if(!task.IsCompleted)throw new TimeoutException("Browser did not complete within "+limit.TotalSeconds+" seconds.");
            task.GetAwaiter().GetResult();
        }
        static bool Distinct(byte[] first,byte[] second)
        {
            using(var a=new MemoryStream(first))using(var b=new MemoryStream(second))
            using(var frame1=new System.Drawing.Bitmap(a))using(var frame2=new System.Drawing.Bitmap(b)){
                if(frame1.Width!=640 || frame1.Height!=360 || frame2.Size!=frame1.Size)return false;
                int changes=0;
                for(int x=10;x<640;x+=4)for(int y=10;y<360;y+=4)
                    if(frame1.GetPixel(x,y)!=frame2.GetPixel(x,y))changes++;
                return changes>10;
            }
        }
        static async Task Production(IntPtr parent,Scene scene)
        {
            using(var engine=new WallpaperEngine(parent)){
                engine.Configure(new Options(),0,true,false);
                engine.SetPolicy("Normal",true,false);
                engine.Play(scene.Media,scene.Poster);
                for(int i=0;i<180 && (engine.PreviewWeb==null || !engine.PreviewWeb.Ready);i++)
                    await Task.Delay(100);
                Require(engine.PreviewWeb!=null && engine.PreviewWeb.Ready && engine.IsActive,engine.Status);
                var web=engine.PreviewWeb;
                await Task.Delay(400);
                var first=await web.Capture();
                await Task.Delay(600);
                Require(Distinct(first,await web.Capture()),"Hidden engine canvas did not advance");
                engine.SetPolicy("Normal",true,true);
                Require(engine.Status=="Paused" && !((WebViewSurface)web).Visible,"Engine pause");
                engine.SetPolicy("Normal",true,false);
                Require(engine.Status=="Live canvas" && ((WebViewSurface)web).Visible,"Engine resume");
                engine.Stop();
                Require(!web.Ready && !engine.IsActive && engine.PreviewWeb==null,"Browser teardown");
                Console.WriteLine("PASS production wallpaper child, moving browser content, pause and stop.");
            }
        }
        internal static int Render(bool publicPage=false)
        {
            var previousContext=System.Threading.SynchronizationContext.Current;
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            string root=Store.Root;
            Store.Root=Path.Combine(Path.GetTempPath(),"vg-web-test-"+Guid.NewGuid().ToString("N"));
            try{
                var window=new HwndSourceParameters("VantaGlass hidden browser check",640,360){
                    WindowStyle=unchecked((int)0x82000000),ExtendedWindowStyle=0x08000080
                };
                using(var parent=new HwndSource(window)){
                    var area=new Rect(0,0,640,360);
                    // Only the explicit online test contacts this public example site.
                    if(publicPage){
                        using(var site=WebRuntime.Create()){
                            const string address="https://example.com/";
                            Until(site.Open(parent.Handle,area,address),TimeSpan.FromSeconds(40));
                            Require(site.Ready && site.Status=="Live web page",site.Status);
                            Until(Task.Delay(800),TimeSpan.FromSeconds(3));
                            var capture=site.Capture();Until(capture,TimeSpan.FromSeconds(8));
                            using(var input=new MemoryStream(capture.Result))
                            using(var bitmap=new System.Drawing.Bitmap(input)){
                                Require(bitmap.Width==640 && bitmap.Height==360,"Public preview size");
                                bool content=false;
                                int pixel=bitmap.GetPixel(0,0).ToArgb();
                                for(int y=0;y<bitmap.Height&&!content;y+=3)
                                    for(int x=0;x<bitmap.Width&&!content;x+=3)
                                        content=bitmap.GetPixel(x,y).ToArgb()!=pixel;
                                Require(content,"The test page was blank.");
                            }
                            Console.WriteLine("PASS example.com live preview and non-blank rendered content.");
                        }
                        return 0;
                    }
                    byte[] old=null;
                    Scene loaded=null;
                    foreach(var name in WebScene.Names)
                    using(var player=WebRuntime.Create()){
                        Until(player.Open(parent.Handle,area,name),TimeSpan.FromSeconds(28));
                        Require(player.Ready,player.Status);
                        Until(Task.Delay(500),TimeSpan.FromSeconds(2));
                        var first=player.Capture();Until(first,TimeSpan.FromSeconds(5));
                        Until(Task.Delay(700),TimeSpan.FromSeconds(2));
                        var next=player.Capture();Until(next,TimeSpan.FromSeconds(5));
                        Require(Distinct(first.Result,next.Result),"Canvas did not advance for "+name);
                        Require(old==null || Distinct(old,next.Result),"Identical themes");
                        old=next.Result;
                        player.Update(area,false,true);Until(Task.Delay(200),TimeSpan.FromSeconds(2));
                        Require(!((WebViewSurface)player).Visible,"Paused canvas remained visible");
                        player.Update(area,true,true);Until(Task.Delay(450),TimeSpan.FromSeconds(2));
                        var resumed=player.Capture();Until(resumed,TimeSpan.FromSeconds(5));
                        Require(Distinct(next.Result,resumed.Result),"Canvas did not resume");
                        var saved=WebScene.Save(name,resumed.Result);
                        loaded=saved;
                        Require(WebScene.Read(saved.Media)==name && saved.Moving && saved.Available && File.Exists(saved.Poster),"Gallery round trip");
                        Console.WriteLine("PASS "+name+" private web scene. Frames changed, paused and resumed, and a local poster was saved.");
                    }
                    Until(Production(parent.Handle,loaded),TimeSpan.FromSeconds(30));
                }
                return 0;
            }catch(Exception e){Console.WriteLine(e.ToString());return 1;}
            finally{
                // WebView2 may keep its temporary private profile open until its last browser process exits.
                Store.Root=root;
                System.Threading.SynchronizationContext.SetSynchronizationContext(previousContext);
            }
        }
    }
}
