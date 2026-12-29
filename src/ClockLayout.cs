using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.IO;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        void EditClockLayout()
        {
            if(test)return;
            var area=SystemParameters.WorkArea;
            var editor=new Window{Owner=win,Title="VantaGlass clock layout",WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,
                Left=0,Top=0,Width=SystemParameters.PrimaryScreenWidth,Height=SystemParameters.PrimaryScreenHeight,
                Background=Brushes.Black,FontFamily=new FontFamily("Segoe UI")};
            editor.Resources[typeof(Button)]=win.FindResource(typeof(Button));
            var scene=new Grid{ClipToBounds=true};
            var canvas=new Canvas();
            var root=new Grid();
            root.Children.Add(scene);root.Children.Add(canvas);editor.Content=root;
            var face=new ClockFaceView();
            var drag=new Border{Child=face,Background=Brushes.Transparent,Cursor=Cursors.SizeAll,ToolTip="Drag to move. Scroll to resize."};
            canvas.Children.Add(drag);
            bool night=editNight??o.NightClockAt(DateTime.Now);
            double x=o.X,y=o.Y,zoom=o.Scale;
            var label=Text("",14,ink,true);label.Width=55;label.TextAlignment=TextAlignment.Center;
            var toolbar=new Viewbox{StretchDirection=StretchDirection.DownOnly,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(15,22,15,22)};
            root.Children.Add(toolbar);
            var video=new MediaElement{IsMuted=true,Volume=0,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,IsHitTestVisible=false};
            video.MediaEnded+=delegate{video.Position=TimeSpan.Zero;video.Play();};
            video.MediaFailed+=delegate{video.Visibility=Visibility.Collapsed;};
            Action draw=delegate{
                int slot=Math.Max(0,Array.IndexOf(Options.Anchors,o.ClockAnchor));
                double tail=o.ClockShortcuts?54:0;
                double multiplier=Math.Min(zoom,Math.Min(area.Width/face.Width,(area.Height-tail)/face.Height));
                double w=face.Width*multiplier,h=face.Height*multiplier;
                double left=x>=0?x:area.Left+(slot%3==0?25:slot%3==1?(area.Width-w)/2:area.Width-w-25);
                double top=y>=0?y:area.Top+(slot/3==0?25:slot/3==1?(area.Height-h-tail)/2:area.Height-h-tail-25);
                Canvas.SetLeft(drag,Math.Max(area.Left,Math.Min(area.Right-w,left)));
                Canvas.SetTop(drag,Math.Max(area.Top,Math.Min(area.Bottom-h-tail,top)));
                drag.LayoutTransform=new ScaleTransform(multiplier,multiplier);
                label.Text=Math.Round(zoom*100)+"%";
            };
            Button day=null,dark=null;
            Action load=delegate{
                video.Stop();video.Close();scene.Children.Clear();
                var s=Find(night?o.Night:o.Day);
                face.Configure(o,o.Tint(s),night);draw();
                if(File.Exists(s.Poster)){
                    var still=new Image{Source=BitmapFrame.Create(new Uri(s.Poster),BitmapCreateOptions.None,BitmapCacheOption.OnLoad)};
                    ColorGrade.Apply(still,o,1920,1080);scene.Children.Add(still);
                }
                if(s.Video&&s.Available&&!o.AlwaysStill){
                    video.Visibility=Visibility.Visible;scene.Children.Add(video);
                    ColorGrade.Apply(video,o,1920,1080);video.Source=new Uri(s.Media);video.SpeedRatio=o.Speed/100d;video.Play();
                }
                day.Foreground=night?Brushes.White:Paint(red);dark.Foreground=night?Paint(red):Brushes.White;
            };
            day=Btn("Day",delegate{night=false;load();});
            dark=Btn("Night",delegate{night=true;load();});
            Action<double> scale=delta=>{zoom=Math.Max(.45,Math.Min(2.75,Math.Round(zoom+delta,2)));draw();};
            var accept=Btn("Save layout",delegate{
                o.Scale=zoom;o.X=x<0?-1:Canvas.GetLeft(drag);o.Y=y<0?-1:Canvas.GetTop(drag);
                editNight=night;editor.DialogResult=true;
            },true);
            var buttons=Row(Space(Text("Drag the clock",14,ink,true),8,0,17),day,Space(dark,6),Space(Btn("−",()=>scale(-.05)),16),
                label,Btn("+",()=>scale(.05)),Space(Btn("Center",delegate{x=(area.Width-face.Width*zoom)/2+area.Left;y=(area.Height-face.Height*zoom)/2+area.Top;x=Math.Max(0,x);y=Math.Max(0,y);draw();}),13),
                Space(Btn("Move toolbar",delegate{toolbar.VerticalAlignment=toolbar.VerticalAlignment==VerticalAlignment.Bottom?VerticalAlignment.Top:VerticalAlignment.Bottom;}),8),
                Space(Btn("Cancel",()=>editor.Close()),14),Space(accept,7));
            toolbar.Child=Box(buttons,"#EE100F17",15,11);
            Point grab=new Point();
            drag.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                var here=e.GetPosition(canvas);
                grab=new Point(here.X-Canvas.GetLeft(drag),here.Y-Canvas.GetTop(drag));drag.CaptureMouse();
            };
            drag.MouseMove+=delegate(object sender,MouseEventArgs e){
                if(!drag.IsMouseCaptured)return;
                var here=e.GetPosition(canvas);x=Math.Max(area.Left,here.X-grab.X);y=Math.Max(area.Top,here.Y-grab.Y);draw();
            };
            drag.MouseLeftButtonUp+=delegate{drag.ReleaseMouseCapture();};
            editor.MouseWheel+=delegate(object sender,MouseWheelEventArgs e){scale(e.Delta>0?.05:-.05);};
            editor.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape)editor.Close();};
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
            timer.Tick+=delegate{face.SetTime(DateTime.Now);};
            editor.Loaded+=delegate{load();timer.Start();};
            editor.Closed+=delegate{timer.Stop();video.Stop();video.Close();};
            if(editor.ShowDialog()==true){Change();Say("Clock layout saved. Use Clock only to display it over an existing wallpaper.");}
        }
    }
}
