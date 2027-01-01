using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        Action stopMotion;
        static double MotionRate(Options preferences)
        {
            return StandbyPlayback.Rate(preferences,Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline);
        }
        Button MotionButton(StandbyArt sample,Scene scene,bool live)
        {
            Button b=null;
            Action run=delegate {
                if(test)return;
                if(stopMotion!=null){EndPreview();return;}
                double speed=MotionRate(o);
                if(speed==0){Say("Battery rules pause motion. Try on AC power or review Settings.");return;}
                var timer=new DispatcherTimer(DispatcherPriority.Background);
                timer.Interval=TimeSpan.FromMilliseconds(sample.Particles==null?250:66);
                var watch=Stopwatch.StartNew();
                int lastSecond=-1;
                MediaElement movie=null;
                if(live)movie=new MediaElement{IsMuted=true,Volume=0,LoadedBehavior=MediaState.Manual,
                    UnloadedBehavior=MediaState.Close,Stretch=Stretch.UniformToFill,IsHitTestVisible=false,Opacity=0};
                b.Content="Stop preview";
                AutomationProperties.SetName(b,"Stop standby preview");
                stopMotion=delegate{
                    timer.Stop();
                    if(movie!=null){movie.Close();sample.Children.Remove(movie);}
                    b.Content="Play here";
                    AutomationProperties.SetName(b,"Play here");
                };
                var mine=stopMotion;
                timer.Tick+=delegate{
                    if(stopMotion!=mine)return;
                    if(watch.Elapsed.TotalSeconds>=30 || !win.IsVisible || speed!=MotionRate(o)){
                        EndPreview();return;
                    }
                    if(sample.Particles!=null)sample.Particles.Advance(watch.Elapsed.TotalSeconds*speed);
                    int second=(int)(movie==null?watch.Elapsed:movie.Position).TotalSeconds;
                    if(second!=lastSecond){
                        bool onBattery;
                        sample.Update(DateTime.Now,LiveStandby.CurrentPower(out onBattery));
                        b.Content="Stop  "+TimeSpan.FromSeconds(second).ToString(@"mm\:ss");
                        lastSecond=second;
                    }
                };
                try {
                    timer.Start();
                    if(movie!=null){
                        movie.MediaOpened+=delegate{if(stopMotion==mine){movie.SpeedRatio=speed;movie.Opacity=1;}};
                        movie.MediaEnded+=delegate{if(stopMotion==mine){movie.Position=TimeSpan.Zero;movie.Play();}};
                        movie.MediaFailed+=delegate{if(stopMotion==mine){EndPreview();Say("The video could not open. Try a local H.264 MP4.");}};
                        sample.Children.Insert(0,movie);
                        movie.Source=new Uri(scene.Media,UriKind.Absolute);
                        movie.Play();
                    }
                    Say("Muted preview for 30 seconds. Windows stays unlocked.");
                }catch{EndPreview();throw;}
            };
            b=Btn("Play here",run);
            b.IsEnabled=live || sample.Particles!=null;
            if(!b.IsEnabled)b.ToolTip="Choose a video or add an atmosphere to preview motion.";
            return b;
        }
    }
}
