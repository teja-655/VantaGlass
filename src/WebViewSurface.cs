using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Rect=System.Drawing.Rectangle;

namespace VantaGlass
{
    internal sealed class WebViewSurface:IWebSurface
    {
        static bool loaderSet;
        CoreWebView2Controller controller;
        CoreWebView2 view;
        TaskCompletionSource<bool> navigated;
        bool closed, offline, wantVisible=true, reduced, sleepInFlight;
        Rect bounds;
        public string Status{get;private set;}
        public bool Ready{get;private set;}

        internal WebViewSurface(string sdkPath)
        {
            if(!loaderSet){CoreWebView2Environment.SetLoaderDllFolderPath(sdkPath);loaderSet=true;}
            Status="Opening private browser";
        }
        internal static string Missing="WebView2 unavailable. Showing the saved picture.";
        public async Task Open(IntPtr window,Rect area,string choice)
        {
            if(closed || controller!=null || navigated!=null)throw new InvalidOperationException();
            bounds=area;
            int preset=Array.IndexOf(WebScene.Names,choice);
            Uri page=WebScene.Address(choice);
            offline=preset>=0;
            if(!offline && page==null)throw new InvalidDataException("Invalid web scene.");
            try{
                if(!offline){
                    Status="Checking site";
                    var lookup=Dns.GetHostAddressesAsync(page.IdnHost);
                    if(await Task.WhenAny(lookup,Task.Delay(8000))!=lookup)throw new InvalidDataException("DNS timeout. Showing the saved picture.");
                    IPAddress[] addresses=await lookup;
                    if(addresses.Length==0 || addresses.Any(a=>!DirectWallpaper.PublicAddress(a)))
                        throw new InvalidDataException("Web wallpapers require a public HTTPS host.");
                }
                if(closed)return;
                Status="Starting WebView2";
                var path=Path.Combine(Store.Root,"BrowserData");
                if((Directory.CreateDirectory(path).Attributes&FileAttributes.ReparsePoint)!=0)
                    throw new InvalidDataException("Unexpected WebView2 profile path.");
                var env=await CoreWebView2Environment.CreateAsync(null,path,null);
                if(closed)return;
                var options=env.CreateCoreWebView2ControllerOptions();
                options.IsInPrivateModeEnabled=true;
                // Reuse one named InPrivate profile for each kind. A distinct
                // on-disk profile per scene switch would grow without bound.
                options.ProfileName=offline?"VantaGlassCanvas":"VantaGlassPages";
                var instance=await env.CreateCoreWebView2ControllerAsync(window,options);
                if(closed){instance.Close();return;}
                controller=instance;controller.IsVisible=false;
                controller.AllowExternalDrop=false;
                controller.Bounds=bounds;
                view=controller.CoreWebView2;
                if(!view.Profile.IsInPrivateModeEnabled)throw new InvalidDataException("Private browser profile required.");
                view.IsMuted=true;
                var settings=view.Settings;
                settings.AreHostObjectsAllowed=false;
                settings.IsWebMessageEnabled=false;
                settings.AreDevToolsEnabled=false;
                settings.IsGeneralAutofillEnabled=false;
                settings.IsPasswordAutosaveEnabled=false;
                settings.IsBuiltInErrorPageEnabled=false;
                settings.AreBrowserAcceleratorKeysEnabled=false;
                settings.AreDefaultContextMenusEnabled=false;
                settings.AreDefaultScriptDialogsEnabled=false;
                settings.IsStatusBarEnabled=false;
                settings.IsZoomControlEnabled=false;
                settings.IsPinchZoomEnabled=false;
                settings.IsSwipeNavigationEnabled=false;
                view.PermissionRequested+=delegate(object s,CoreWebView2PermissionRequestedEventArgs e){
                    e.State=CoreWebView2PermissionState.Deny;e.SavesInProfile=false;e.Handled=true;
                };
                view.ScriptDialogOpening+=delegate{};
                view.BasicAuthenticationRequested+=delegate(object s,CoreWebView2BasicAuthenticationRequestedEventArgs e){e.Cancel=true;};
                view.ClientCertificateRequested+=delegate(object s,CoreWebView2ClientCertificateRequestedEventArgs e){e.Cancel=true;e.Handled=true;};
                view.ServerCertificateErrorDetected+=delegate(object s,CoreWebView2ServerCertificateErrorDetectedEventArgs e){
                    e.Action=CoreWebView2ServerCertificateErrorAction.Cancel;
                };
                view.NewWindowRequested+=delegate(object s,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
                view.LaunchingExternalUriScheme+=delegate(object s,CoreWebView2LaunchingExternalUriSchemeEventArgs e){e.Cancel=true;};
                view.DownloadStarting+=delegate(object s,CoreWebView2DownloadStartingEventArgs e){e.Cancel=true;e.Handled=true;};
                view.NotificationReceived+=delegate(object s,CoreWebView2NotificationReceivedEventArgs e){e.Handled=true;};
                view.SaveAsUIShowing+=delegate(object s,CoreWebView2SaveAsUIShowingEventArgs e){e.Cancel=true;e.SuppressDefaultDialog=true;};
                view.FrameNavigationStarting+=delegate(object s,CoreWebView2NavigationStartingEventArgs e){e.Cancel=true;};
                // Reject later top-level navigations, redirects and cross-origin embeds.
                bool first=true;
                view.NavigationStarting+=delegate(object s,CoreWebView2NavigationStartingEventArgs e){
                    bool allowed=offline?(e.Uri=="about:blank" || e.Uri.StartsWith("data:text/html;",StringComparison.OrdinalIgnoreCase)):String.Equals(e.Uri,page.AbsoluteUri,StringComparison.Ordinal);
                    if(!first || e.IsRedirected || !allowed)e.Cancel=true;
                    first=false;
                };
                view.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All,CoreWebView2WebResourceRequestSourceKinds.All);
                view.WebResourceRequested+=delegate(object s,CoreWebView2WebResourceRequestedEventArgs e){
                    string url=e.Request.Uri;
                    if(offline && (url=="about:blank" || url.StartsWith("data:text/html;",StringComparison.OrdinalIgnoreCase)))return;
                    if(!WebScene.SameSite(page,url) || (e.Request.Method!="GET" && e.Request.Method!="HEAD"))
                        e.Response=env.CreateWebResourceResponse(null,403,"Blocked","Content-Length: 0\r\n");
                };
                navigated=new TaskCompletionSource<bool>();
                view.NavigationCompleted+=delegate(object s,CoreWebView2NavigationCompletedEventArgs e){
                    navigated.TrySetResult(e.IsSuccess && (offline || (e.HttpStatusCode>=200 && e.HttpStatusCode<300)));
                };
                view.ProcessFailed+=delegate(object s,CoreWebView2ProcessFailedEventArgs e){
                    if(closed)return;
                    Ready=false;Status="Web process stopped. Reload the wallpaper.";
                    navigated.TrySetResult(false);
                    try{if(controller!=null)controller.IsVisible=false;}catch(Exception){}
                };
                Status=offline?"Painting canvas":"Loading site";
                if(offline)view.NavigateToString(WebArt.Source(preset));else view.Navigate(page.AbsoluteUri);
                if(await Task.WhenAny(navigated.Task,Task.Delay(20000))!=navigated.Task || !navigated.Task.Result)
                    throw new InvalidDataException("Page unavailable. Check the URL and use a direct page without redirects.");
                if(closed)return;
                Ready=true;
                Status=offline?"Live canvas":"Live web page";
                controller.IsVisible=wantVisible;
                if(!wantVisible)Suspend();
                if(offline && reduced)Rate();
            }catch(Exception e){
                if(!closed){
                    Status=e is InvalidDataException?e.Message:e is System.Net.Sockets.SocketException?"Site unavailable. Showing the saved picture.":Missing;
                    Dispose();
                }
            }
        }
        public async Task<byte[]> Capture()
        {
            if(closed || !Ready)throw new InvalidOperationException("Wait until the page opens.");
            using(var bytes=new MemoryStream()){
                await view.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,bytes);
                return bytes.ToArray();
            }
        }
        internal bool Visible{get{return Ready && !closed && controller.IsVisible;}}
        async void Rate()
        {
            try{if(offline && Ready && !closed)await view.ExecuteScriptAsync(reduced?"window.cadence=90":"window.cadence=45");}
            catch(Exception){}
        }
        async void Suspend()
        {
            if(sleepInFlight || closed || !Ready || wantVisible)return;
            sleepInFlight=true;
            try{await view.TrySuspendAsync();}
            catch(Exception){}
            finally{
                sleepInFlight=false;
                try{if(!closed && wantVisible && Ready)view.Resume();}catch(Exception){}
            }
        }
        public void Update(Rect area,bool active,bool lowerRate)
        {
            wantVisible=active;
            bounds=area;
            bool changed=reduced!=lowerRate;
            reduced=lowerRate;
            if(closed || !Ready)return;
            try{
                if(bounds!=controller.Bounds)controller.Bounds=bounds;
                if(active!=controller.IsVisible){
                    controller.IsVisible=active;
                    if(!active)Suspend();else view.Resume();
                }
                if(changed && offline)Rate();
            }catch(Exception){Status="Web scene interrupted. Reload from Settings.";Dispose();}
        }
        public void Dispose()
        {
            if(closed)return;
            closed=true;Ready=false;
            if(navigated!=null)navigated.TrySetResult(false);
            if(controller!=null)try{controller.Close();}catch(Exception){}
            controller=null;view=null;
        }
    }
}
