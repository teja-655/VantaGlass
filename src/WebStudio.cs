using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Rect=System.Drawing.Rectangle;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        static Rect WebBounds(Window owner,FrameworkElement preview)
        {
            var origin=preview.TranslatePoint(new Point(0,0),owner);
            var scale=PresentationSource.FromVisual(owner).CompositionTarget.TransformToDevice;
            var corner=scale.Transform(origin);
            var size=scale.Transform(new Vector(preview.ActualWidth,preview.ActualHeight));
            return new Rect((int)Math.Round(corner.X),(int)Math.Round(corner.Y),
                Math.Max(1,(int)Math.Round(size.X)),Math.Max(1,(int)Math.Round(size.Y)));
        }
        void OpenWebScenes()
        {
            if(test)return;
            var box=new Window{
                Title="Web wallpapers",Owner=win,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
                Width=Math.Max(390,Math.Min(722,SystemParameters.WorkArea.Width-32)),
                Height=Math.Max(350,Math.Min(707,SystemParameters.WorkArea.Height-22)),
                FontFamily=win.FontFamily,Background=Paint("#111117"),Foreground=Paint(ink)
            };
            box.Resources[typeof(Button)]=win.FindResource(typeof(Button));
            var info=Text("Choose an offline scene. Move your pointer over the preview to shift the light.",13,mute);
            var title=Text("Web wallpapers",24,ink,true);
            title.MouseLeftButtonDown+=delegate{box.DragMove();};
            var close=Btn("Close",box.Close);close.IsCancel=true;
            var url=Input("Public HTTPS page","",Double.NaN,2048);
            url.HorizontalAlignment=HorizontalAlignment.Stretch;
            url.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;
            string chosen="";
            int revision=0;
            bool closing=false;
            IWebSurface surface=null;
            var notice=Text("A saved website reloads when selected. Its address and preview stay on this PC. Web scenes use Windows WebView2.",12,mute);
            var status=Text("Preparing canvas…",13,"#FFADBE",true);
            var hint=Text("PUBLIC HTTPS PAGE",10,mute,true);
            foreach(var line in new[]{notice,info,status}){line.TextWrapping=TextWrapping.Wrap;line.TextTrimming=TextTrimming.None;}
            var viewport=new Border{Background=Paint("#090913"),CornerRadius=new CornerRadius(9)};
            var previewSite=Btn("Preview site",delegate{});
            previewSite.IsEnabled=false;
            var save=Btn("Add to library",delegate{},true);
            save.IsEnabled=false;
            var choices=Row();
            Func<string,Task> show=async delegate(string value){
                int seq=++revision;
                if(surface!=null)surface.Dispose();
                surface=null;chosen="";
                save.IsEnabled=false;status.Text="Opening preview…";
                try{
                    var item=surface=WebRuntime.Create();
                    await item.Open(new WindowInteropHelper(box).Handle,WebBounds(box,viewport),value);
                    if(closing || seq!=revision)return;
                    if(!item.Ready){status.Text=item.Status;return;}
                    chosen=value;
                    save.IsEnabled=true;status.Text=WebScene.Address(value)==null?value+"    ·    Offline canvas":WebScene.Address(value).IdnHost+"    ·    Muted web preview";
                }catch(Exception){
                    if(!closing && seq==revision)status.Text="WebView2 is unavailable. Local videos and pictures still work.";
                }
            };
            foreach(string label in WebScene.Names){
                var button=Btn(label,async delegate{await show(label);});
                choices.Children.Add(Space(button,0,0,8));
            }
            url.TextChanged+=delegate{previewSite.IsEnabled=WebScene.Address(url.Text.Trim())!=null;};
            previewSite.Click+=async delegate{
                var site=WebScene.Address(url.Text.Trim());
                if(site==null)return;
                if(MessageBox.Show(box,"Open "+site.IdnHost+" as a live wallpaper preview?\n\nUse a public page you trust. The site sees your IP address and the URL you enter. Its scripts can run in a separate private profile. Do not enter credentials or private links. Downloads, permission requests, redirects and other domains are blocked.",
                    "Connect to this site",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                await show(site.AbsoluteUri);
            };
            Scene added=null;
            save.Click+=async delegate{
                int seq=revision;string value=chosen;
                if(value=="" || surface==null || !surface.Ready)return;
                save.IsEnabled=false;
                try{
                    byte[] image=await surface.Capture();
                    if(closing || seq!=revision)return;
                    added=WebScene.Save(value,image);
                    box.Close();
                }catch(Exception ex){if(!closing && seq==revision){status.Text=ex.Message;save.IsEnabled=true;}}
            };
            var legal=Btn("SDK license",delegate{MessageBox.Show(box,WebRuntime.License,"Microsoft WebView2 SDK");});
            legal.Padding=new Thickness(10,4,10,4);legal.FontSize=11;
            var controls=Stack(Pair(title,close),Space(info,0,6),Space(choices,0,10));
            var footer=Stack(Space(hint,0,9),Space(Pair(url,Space(previewSite,9)),0,5),
                Space(Pair(notice,Space(legal,12)),0,7),Space(Pair(status,Space(save,10)),0,9));
            var layout=new DockPanel{Margin=new Thickness(22,16,22,18)};
            DockPanel.SetDock(controls,Dock.Top);DockPanel.SetDock(footer,Dock.Bottom);
            layout.Children.Add(controls);layout.Children.Add(footer);layout.Children.Add(Space(viewport,0,11));
            box.Content=layout;
            viewport.SizeChanged+=delegate{
                if(surface!=null && box.IsVisible)surface.Update(WebBounds(box,viewport),true,false);
            };
            box.ContentRendered+=async delegate{if(!closing && revision==0)await show(WebScene.Names[0]);};
            box.Closed+=delegate{closing=true;revision++;if(surface!=null)surface.Dispose();};
            box.ShowDialog();
            if(added!=null){
                o.Imports.Add(added);o.Selected=added.Id;query="";galleryFilter="All";
                Save();Navigate(0);Say("Saved "+added.Name+". Select the scene to play it or add it to Schedule.");
            }
        }
    }
}
