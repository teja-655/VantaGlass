using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        bool? editNight;

        void ResetClock()
        {
            o.ClockFace="Glass";o.NightFace="Cinema";
            o.ClockTint=o.NightTint="Scene";
            o.ClockFont="Segoe UI";o.ClockDate="Long";o.ClockCaption="";o.ClockZone="Off";
            o.ClockCalendar="Click";o.ClockAnchor="Upper left";
            o.ClockShortcuts=true;o.ClockSeconds=o.ClockLocked=false;
            o.X=o.Y=-1;o.Scale=new Options().Scale;o.ClockOpacity=1;
            editNight=null;
            Change();
            Say("Clock appearance reset. Your wallpaper and visibility settings are unchanged.");
        }

        void ClockPage()
        {
            bool liveNight=o.NightClockAt(DateTime.Now);
            bool night=editNight??liveNight;
            string name=night?o.NightFace:o.ClockFace;
            string color=night?o.NightTint:o.ClockTint;
            var scene=night==liveNight?Active:Find(night?o.Night:o.Day);
            string tint=o.Tint(scene);
            bool shown=o.Enabled?o.ShowClock:o.ClockOnly;

            var hero=Banner(scene,196);
            var veil=new LinearGradientBrush();
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(89,6,7,13),0));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(7,6,7,13),.51));
            veil.GradientStops.Add(new GradientStop(Color.FromArgb(205,6,7,13),1));
            veil.StartPoint=new Point(0,0);veil.EndPoint=new Point(1,0);
            hero.Children.Add(new Border{Background=veil});
            var face=new ClockFaceView();
            face.Configure(o,tint,night);
            var stage=new Viewbox {Child=face,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left};
            Action sizePreview=delegate{
                double factor=Math.Min(1.24,Math.Sqrt(o.Scale));
                stage.Width=Math.Min(513,414*factor);
                stage.Height=Math.Min(182,151*factor);
                stage.Margin=new Thickness((543-stage.Width)/2,0,0,0);
            };
            sizePreview();
            hero.Children.Add(stage);
            if(!test)
            {
                var tick=new DispatcherTimer(DispatcherPriority.Background) {Interval=TimeSpan.FromSeconds(1)};
                tick.Tick+=delegate{
                    DateTime now=DateTime.Now;
                    if(page==2 && o.NightClockAt(now)!=liveNight)Navigate(2,true);
                    else face.SetTime(now);
                };
                hero.IsVisibleChanged+=delegate{if(hero.IsVisible)tick.Start();else tick.Stop();};
                hero.Unloaded+=delegate{tick.Stop();};
            }
            var profiles=Row();
            foreach(bool evening in new[]{false,true})
            {
                string period=evening?"Night":"Day";
                var select=Btn(period,delegate{editNight=evening;Navigate(2,true);},false,night==evening);
                select.Width=107;
                profiles.Children.Add(Space(select,evening?7:0));
            }
            string label=night==liveNight?"ACTIVE PROFILE":"SCHEDULED PROFILE";
            var actions=Row();
            var show=Btn(shown?(o.Enabled?"Hide clock":"Stop clock only"):(o.Enabled?"Show clock":"Clock only"),delegate{
                if(o.Enabled)o.ShowClock=!o.ShowClock;else o.ClockOnly=!o.ClockOnly;
                Change();
                Say(shown?"Clock hidden.":"Clock shown behind apps. Minimize windows to see it. Right-click the clock for settings.");
            },!shown);
            actions.Children.Add(show);
            if(shown)actions.Children.Add(Space(Btn("Minimize",delegate{if(!test)win.WindowState=WindowState.Minimized;}),7));
            var controls=Stack(Text(label,11,"#EADFE6",true),Space(profiles,0,8),Space(actions,0,17));
            controls.HorizontalAlignment=HorizontalAlignment.Right;
            hero.Children.Add(Space(controls,0,0,25));
            Body.Children.Add(hero);

            string periodName=night?"Night":"Day";
            var styleLabel=Row(Text(periodName+" design",17,ink,true),Space(Text("·   "+name,14,mute),9));
            var copy=Btn(night?"Copy night to day":"Copy day to night",delegate{
                if(night){o.ClockFace=o.NightFace;o.ClockTint=o.NightTint;}
                else {o.NightFace=o.ClockFace;o.NightTint=o.ClockTint;}
                Change();
                Say("Both profiles now use "+name+" and the same color setting.");
            });
            copy.Padding=new Thickness(11,5,11,5);
            Body.Children.Add(Space(Pair(styleLabel,copy),0,12,0,9));
            var tiles=Row();
            foreach(var styleName in Options.Faces)
            {
                var tileFace=new ClockFaceView();
                tileFace.Configure(o,tint,night,styleName);
                tileFace.SetTime(new DateTime(2026,3,14,10,8,32),true);
                var tile=Btn(styleName,delegate{
                    if(night)o.NightFace=styleName;else o.ClockFace=styleName;
                    Change();
                },false,name==styleName);
                var title=Text(styleName,13,name==styleName?"#FFADBC":mute,true);
                title.HorizontalAlignment=HorizontalAlignment.Center;
                var small=new Viewbox {Width=100,Height=42,Child=tileFace,Stretch=Stretch.Uniform};
                tile.Content=Stack(small,Space(title,0,6));
                tile.Padding=new Thickness(2,9,2,9);tile.Width=135;
                tiles.Children.Add(Space(tile,tiles.Children.Count==0?0:8));
            }
            Body.Children.Add(Space(tiles,0,0,0,12));

            var size=Text(Math.Round(o.Scale*100)+"%",14,ink,true);size.Width=49;
            var scale=new Slider {Minimum=.45,Maximum=2.75,Value=o.Scale,Width=268,TickFrequency=.05,
                IsSnapToTickEnabled=true,SmallChange=.05,LargeChange=.25,IsMoveToPointEnabled=true,
                VerticalAlignment=VerticalAlignment.Center,Foreground=Paint(red)};
            AutomationProperties.SetName(scale,"Clock size");
            scale.ValueChanged+=delegate{
                o.Scale=Math.Round(scale.Value,2);
                size.Text=Math.Round(o.Scale*100)+"%";
                sizePreview();
                ClockUpdate();
                if(!scale.IsMouseCaptureWithin)Save();
            };
            scale.LostMouseCapture+=delegate{Save();};
            var minus=Btn("−",()=>scale.Value-=.05);var plus=Btn("+",()=>scale.Value+=.05);
            AutomationProperties.SetName(minus,"Smaller clock");AutomationProperties.SetName(plus,"Larger clock");
            Setting("Desktop size","45% to 275%. Large designs fit the available screen. The calendar stays the same size.",
                Row(minus,Space(scale,12,0,12),plus,Space(size,16)));
            var swatches=Row();
            foreach(var value in new[]{"Scene","#FF3559","#FFB86B","#81EBD1","#7ACDFF","#C2A6FF","#F5F2FA"})
            {
                var choose=Btn(value,delegate{
                    if(night)o.NightTint=value;else o.ClockTint=value;
                    Change();
                },false,value==color);
                if(value!="Scene")
                {
                    choose.Content=new System.Windows.Shapes.Ellipse{Width=17,Height=17,Fill=Paint(value)};
                    choose.ToolTip=value;
                    choose.Padding=new Thickness(8);
                }
                swatches.Children.Add(Space(choose,5));
            }
            var hex=Input("Custom clock color",color=="Scene"?tint:color,90,7);
            Action accept=delegate{
                string value=hex.Text.Trim().ToUpperInvariant();
                if(value.Length==6)value="#"+value;
                if(!Options.ValidClockTint(value)){Say("Enter a six-digit color such as #FF3559.");return;}
                if(night)o.NightTint=value;else o.ClockTint=value;
                Change();
            };
            hex.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;accept();}};
            swatches.Children.Add(Space(hex,11));swatches.Children.Add(Space(Btn("Set",accept),6));
            Setting(periodName+" color","Scene follows the wallpaper accent.",swatches);

            Section("Both profiles");
            Toggle("Clock only","Keep the clock on your current wallpaper while the VantaGlass desktop is off.",
                o.ClockOnly,v=>o.ClockOnly=v);
            Toggle("Clock with live desktop","Show the clock when the VantaGlass desktop is running.",o.ShowClock,v=>o.ShowClock=v);
            Setting("Hour format","Also applies to standby and the island.",Choice(new[]{"12 hour","24 hour"},o.TwentyFour?"24 hour":"12 hour",v=>o.TwentyFour=v=="24 hour"));
            Toggle("Seconds","Add a seconds counter or a second hand. Keeping it off reduces redraws.",o.ClockSeconds,v=>o.ClockSeconds=v);
            Setting("Type","Applies to the digital numerals.",Choice(Options.Fonts,o.ClockFont,v=>o.ClockFont=v));
            Setting("Opacity","Blend the face into the wallpaper.",Choice(new[]{"35%","55%","70%","85%","100%"},Math.Round(100*o.ClockOpacity)+"%",v=>o.ClockOpacity=Int32.Parse(v.TrimEnd('%'))/100d));
            Setting("Date","Choose the line under the time.",Choice(Options.Dates,o.ClockDate,v=>o.ClockDate=v));
            Setting("Second time zone","Shows a second local time and any date difference.",Choice(Options.Zones,o.ClockZone,v=>o.ClockZone=v));
            var caption=Input("Clock caption",o.ClockCaption,317,64);
            Action saveCaption=delegate{o.ClockCaption=caption.Text.Trim();Change();};
            caption.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;saveCaption();}};
            Setting("Personal line","Up to 64 characters. Save an empty line to remove it.",Row(caption,Space(Btn("Save",saveCaption),8)));

            Section("Placement and controls");
            var places=new UniformGrid {Columns=3,Rows=3,Width=412};
            foreach(var anchor in Options.Anchors)
            {
                var button=Btn(anchor,delegate{o.X=o.Y=-1;o.ClockAnchor=anchor;Change();},false,
                    o.X<0&&o.Y<0&&o.ClockAnchor==anchor);
                button.Margin=new Thickness(3);
                places.Children.Add(button);
            }
            Setting("Position","Pick a screen anchor or drag the clock to a custom location. Right-click to open this page.",places);
            Toggle("Lock position","Prevent accidental drags.",o.ClockLocked,v=>o.ClockLocked=v);
            Toggle("Shortcut strip","Show Apps, Videos, Files and the studio below the time.",o.ClockShortcuts,v=>o.ClockShortcuts=v);
            Setting("Calendar","Click the clock to toggle the calendar. Pinned opens it automatically.",Choice(new[]{"Click","Pinned","Off"},o.ClockCalendar,v=>o.ClockCalendar=v));
            Setting("Desktop accent","Controls the studio’s desktop widgets and the Scene color option.",Choice(new[]{"Auto","Ice","Rose","Amber","Pearl"},o.Color,v=>o.Color=v));
            Toggle("Performance monitor","Show processor load, memory and power beside the desktop.",o.ShowMeter,x=>o.ShowMeter=x);
        }
    }
}
