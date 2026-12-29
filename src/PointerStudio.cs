using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
namespace VantaGlass
{
    internal sealed partial class Studio
    {
        PointerLight glow;
        DispatcherTimer sampleMotion;
        string currentPointer="";
        void StopPointerSample(){if(sampleMotion!=null){sampleMotion.Stop();sampleMotion=null;}}
        string PointerKey {get{return o.PointerPack+o.PointerAccent(Tint)+o.PointerSize+"/"+o.PointerSpeed+"/"+o.Animated;}}
        void ApplyPointer(bool activate)
        {
            style.Scheme=o;
            string state=style.SetPointers(activate?o.PointerAccent(Tint):null);
            Say(state);
            if(!activate)o.PointerStartup=false;
            currentPointer=style.PointersActive?PointerKey:"";
            if(activate && !style.PointersActive)o.PointerStartup=false;
            PointerEffects();Save();
        }
        void PointerEffects()
        {
            if(test)return;
            if(glow!=null){glow.Close();glow=null;}
            if((style.PointersActive||o.Enabled) && (o.Trails||o.Ripple)){
                glow=new PointerLight(o,o.PointerAccent(Tint));glow.Show();
            }
        }
        void ExportPointers()
        {
            using(var dialog=new Forms.FolderBrowserDialog{Description="Choose a folder for your new pointer pack"}){
                if(dialog.ShowDialog()!=Forms.DialogResult.OK)return;
                var dir=PointerKit.Pack(dialog.SelectedPath,o,o.PointerAccent(Tint));
                Say("Saved all 17 roles to "+dir);Process.Start("explorer.exe","\""+dir+"\"");
            }
        }
        void Pointers()
        {
            var tint=o.PointerAccent(Tint);
            var tiles=new WrapPanel();
            int idx=0;
            foreach(var design in Options.Packs){
                var btn=Btn(design,delegate{o.PointerPack=design;Change();},false,o.PointerPack==design);
                var icon=new Image{Width=44,Height=44,Source=PointerKit.Thumb(design,tint,0,0)};
                var name=Text(design,13,ink,true);name.HorizontalAlignment=HorizontalAlignment.Center;
                btn.Content=Stack(icon,Space(name,0,7));btn.Width=99;btn.Padding=new Thickness(3,12,3,10);
                tiles.Children.Add(Space(btn,idx++==0?0:8));
            }
            Body.Children.Add(tiles);
            var row=Row();
            Image[] icons=new Image[17];
            for(int i=0;i<17;i++){
                icons[i]=new Image{Width=34,Height=34,ToolTip=PointerKit.Names[i],Source=PointerKit.Thumb(o.PointerPack,tint,i,0)};
                row.Children.Add(Space(icons[i],6,0,6));
            }
            row.HorizontalAlignment=HorizontalAlignment.Center;
            Body.Children.Add(Space(Box(row),0,11,0,11));
            if(!test && o.Animated && SystemParameters.ClientAreaAnimation){
                var frames=new[]{0,4,5}.Select(i=>Enumerable.Range(0,12).Select(n=>PointerKit.Thumb(o.PointerPack,tint,i,n)).ToArray()).ToArray();
                int phase=0;
                sampleMotion=new DispatcherTimer{Interval=TimeSpan.FromSeconds(o.PointerSpeed/60d)};
                sampleMotion.Tick+=delegate{
                    if(!win.IsVisible||win.WindowState==WindowState.Minimized)return;
                    phase=(phase+1)%12;icons[0].Source=frames[0][phase];icons[4].Source=frames[1][phase];icons[5].Source=frames[2][phase];
                };sampleMotion.Start();
            }
            Setting(style.PointersActive?"Custom pointers active":"Windows pointers","Apply all 17 roles. Restore reloads your saved Windows scheme.",
                Row(Btn("Restore",delegate{ApplyPointer(false);Navigate(4,true);}),Space(Btn("Apply pack",delegate{ApplyPointer(true);Navigate(4,true);},true),8)));
            Setting("Color","Scene follows the active accent.",Swatches(o.PointerColor,x=>o.PointerColor=x));
            Setting("Pointer size","Output size in pixels.",Choice(new[]{"24","32","40","48","56","64","72"},o.PointerSize.ToString(),v=>o.PointerSize=int.Parse(v)));
            Toggle("Animate","The arrow, busy ring and working pointer use 12-frame native animations.",o.Animated,x=>o.Animated=x);
            if(o.Animated)Setting("Motion","Choose how quickly the animation cycles.",Choice(new[]{"Slow","Smooth","Quick"},o.PointerSpeed==10?"Slow":o.PointerSpeed==3?"Quick":"Smooth",v=>o.PointerSpeed=v=="Slow"?10:v=="Quick"?3:6));
            Section("Effects while pointers or desktop are running");
            Toggle("Click ripple","Expand a ring at the pointer on a left click.",o.Ripple,x=>o.Ripple=x);
            Toggle("Motion trail","Leave a small fading trail. Uses additional power while moving.",o.Trails,x=>o.Trails=x);
            Toggle("Apply with desktop","Automatically reapply this set next time you start the desktop.",o.PointerStartup,x=>o.PointerStartup=x);
            Setting("Saved Windows scheme","For a permanent scheme, export the pack and browse to the files in Mouse Properties.",Btn("Mouse Properties",()=>Process.Start("control.exe","main.cpl,,1")));
        }
    }
    // A small, non-interactive pointer overlay. No global hook or input recording.
    internal sealed class PointerLight:Window
    {
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr h,int i);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr h,int i,int v);
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly Options settings;
        readonly Color accent;
        readonly Point[] trail=Enumerable.Repeat(new Point(-9999,-9999),10).ToArray();
        Point pt,click;
        int age=24;bool wasDown;
        public PointerLight(Options o,string tint)
        {
            settings=o;accent=ClockArt.Accent(tint);Width=Height=180;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=ShowActivated=Focusable=false;
            AllowsTransparency=true;Topmost=true;IsHitTestVisible=false;Background=Brushes.Transparent;
            SourceInitialized+=delegate{
                var h=new WindowInteropHelper(this).Handle;SetStyle(h,-20,GetStyle(h,-20)|0x080000A0);
                timer.Interval=TimeSpan.FromMilliseconds(25);timer.Start();
            };
            timer.Tick+=delegate{
                var cursor=Forms.Cursor.Position;
                var next=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Point(cursor.X,cursor.Y));
                bool down=Forms.Control.MouseButtons.HasFlag(Forms.MouseButtons.Left);
                if(down&&!wasDown && settings.Ripple){click=next;age=0;}wasDown=down;
                if(next==pt && trail[9]==next && age>=23)return;
                if(settings.Trails){Array.Copy(trail,0,trail,1,9);trail[0]=next;}else trail[9]=next;
                pt=next;age=Math.Min(24,age+1);
                var center=settings.Trails||age>=23?pt:click;
                Left=center.X-90;Top=center.Y-90;InvalidateVisual();
            };
            Closed+=delegate{timer.Stop();};
        }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if(settings.Trails)for(int i=1;i<trail.Length;i++){
                if(trail[i]==pt)continue;
                var b=ClockArt.Brush(Color.FromArgb((byte)(162-i*15),accent.R,accent.G,accent.B));
                dc.DrawEllipse(b,null,new Point(trail[i].X-Left,trail[i].Y-Top),5-i*.45,5-i*.45);
            }
            if(settings.Ripple && age<23){
                var brush=ClockArt.Brush(Color.FromArgb((byte)(230-10*age),accent.R,accent.G,accent.B));
                dc.DrawEllipse(null,new Pen(brush,2.4),new Point(click.X-Left,click.Y-Top),age*1.55,age*1.55);
            }
        }
    }
}
