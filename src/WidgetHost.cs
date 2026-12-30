using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed class WidgetHost : Window
    {
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr window,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr window,int index,int flags);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
        readonly WidgetSetting setting;
        readonly WidgetView view;
        readonly Action save;
        Point origin,start;
        bool dragging;
        Rect area;
        internal readonly string Scene;
        internal WidgetHost(WidgetSetting w,WidgetView card,string scene,Action persist,IEnumerable<WidgetHost> others)
        {
            setting=w;view=card;save=persist;Scene=scene;
            Title="VantaGlass · "+w.Title;
            WindowStyle=WindowStyle.None;
            WindowStartupLocation=WindowStartupLocation.Manual;
            ShowActivated=false;ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;Background=Brushes.Transparent;
            area=SystemParameters.WorkArea;
            view.LayoutTransform=new ScaleTransform(w.Scale,w.Scale);
            view.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            Width=Math.Ceiling(view.DesiredSize.Width);
            Height=Math.Ceiling(view.DesiredSize.Height);
            Content=view;
            if(w.X<0 || w.Y<0){
                // Prefer a free slot along the right edge. Never rearrange custom positions.
                double x=area.Right-Width-18,y=area.Top+72;
                bool found=false;
                for(double col=x;col>=area.Left && !found;col-=Width+10)
                for(double row=y;row+Height<area.Bottom-6;row+=12){
                    var slot=new Rect(col-4,row-4,Width+8,Height+8);
                    if(!others.Any(h=>slot.IntersectsWith(new Rect(h.Left,h.Top,h.Width,h.Height)))){
                        x=col;y=row;found=true;break;
                    }
                }
                if(!found){x-=others.Count()*12;y+=others.Count()*12;}
                Move(x,y);
            }else Move(w.X,w.Y);
            SourceInitialized+=delegate{
                var hwnd=new WindowInteropHelper(this).Handle;
                SetStyle(hwnd,-20,GetStyle(hwnd,-20)|0x08000080);
            };
            Loaded+=delegate{SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(1),0,0,0,0,0x13);};
            view.Grip.MouseLeftButtonDown+=Begin;
            view.Grip.MouseMove+=Drag;
            view.Grip.MouseLeftButtonUp+=delegate{view.Grip.ReleaseMouseCapture();};
            view.Grip.LostMouseCapture+=delegate{
                if(!dragging)return;
                dragging=false;setting.X=Left;setting.Y=Top;save();
            };
        }
        void Move(double x,double y)
        {
            Left=Math.Max(area.Left,Math.Min(x,area.Right-Width));
            Top=Math.Max(area.Top,Math.Min(y,area.Bottom-Height));
        }
        Point CursorPoint(MouseEventArgs e)
        {
            return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(PointToScreen(e.GetPosition(this)));
        }
        void Begin(object sender,MouseButtonEventArgs e)
        {
            if(setting.Locked)return;
            start=CursorPoint(e);origin=new Point(Left,Top);
            view.Grip.CaptureMouse();e.Handled=true;
        }
        void Drag(object sender,MouseEventArgs e)
        {
            if(!view.Grip.IsMouseCaptured || e.LeftButton!=MouseButtonState.Pressed)return;
            var offset=CursorPoint(e)-start;
            if(!dragging && offset.Length<3)return;
            dragging=true;Move(origin.X+offset.X,origin.Y+offset.Y);
        }
        internal void Pulse(DateTime now)
        {
            if(WindowState==WindowState.Minimized || dragging)return;
            view.Tick(now);
            if(!view.IsMeasureValid || area!=SystemParameters.WorkArea){
                area=SystemParameters.WorkArea;
                view.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                Height=Math.Ceiling(view.DesiredSize.Height);
                Move(Left,Top);
            }
        }
    }

    internal sealed partial class Studio
    {
        readonly Dictionary<WidgetSetting,WidgetHost> desktopWidgets=new Dictionary<WidgetSetting,WidgetHost>();
        bool timedWidgets,powerWidgets;
        Forms.PowerLineStatus widgetPower;
        int widgetMinute;
        static Forms.PowerLineStatus WidgetPower()
        {
            try{return Forms.SystemInformation.PowerStatus.PowerLineStatus;}
            catch(InvalidOperationException){return Forms.PowerLineStatus.Unknown;}
        }
        void ConfigureWidgets()
        {
            if(test || quitting || !o.Enabled){CloseWidgets();return;}
            timedWidgets=o.Widgets.Any(w=>!w.Hidden && w.Scheduled);
            powerWidgets=o.Widgets.Any(w=>!w.Hidden && w.Power!="Always");
            widgetMinute=(int)DateTime.Now.TimeOfDay.TotalMinutes;
            widgetPower=powerWidgets?WidgetPower():Forms.PowerLineStatus.Unknown;
            string colour=o.Tint(Active);
            foreach(var item in desktopWidgets.ToArray())
                if(!o.Widgets.Contains(item.Key)||!item.Key.VisibleAt(widgetMinute,widgetPower)||(item.Key.Tone=="Scene" && item.Value.Scene!=colour)){
                    desktopWidgets.Remove(item.Key);item.Value.Close();
                }
            foreach(var w in o.Widgets){
                if(!w.VisibleAt(widgetMinute,widgetPower) || desktopWidgets.ContainsKey(w))continue;
                try{
                    var card=new WidgetView(w,o,colour,win.TryFindResource(typeof(System.Windows.Controls.Button)) as Style,
                        Save,Command,delegate{Open();Navigate(8);EditWidget(w,w.Copy());},false);
                    var host=new WidgetHost(w,card,colour,Save,desktopWidgets.Values);
                    host.Closed+=delegate{desktopWidgets.Remove(w);};
                    desktopWidgets.Add(w,host);host.Show();
                }catch(Exception ex){Say("Could not show "+w.Title+". "+ex.Message);}
            }
        }
        void CloseWidgets()
        {
            timedWidgets=powerWidgets=false;
            foreach(var host in desktopWidgets.Values.ToArray())host.Close();
            desktopWidgets.Clear();
        }
        void WidgetTick()
        {
            DateTime now=DateTime.Now;
            // Re-check even when every widget is currently filtered out.
            if((timedWidgets && widgetMinute!=(int)now.TimeOfDay.TotalMinutes) ||
               (powerWidgets && widgetPower!=WidgetPower()))ConfigureWidgets();
            if(desktopWidgets.Count==0)return;
            foreach(var host in desktopWidgets.Values)host.Pulse(now);
        }
    }
}
