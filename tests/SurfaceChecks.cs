using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    // Only WPF drawings and synthetic rectangles. No desktop windows or live shell queries.
    internal sealed class SurfaceChecks
    {
        int count;
        internal static int Run()
        {
            var checks=new SurfaceChecks();
            checks.Options();
            checks.Art();
            checks.Buttons();
            checks.Menu();
            checks.Visibility();
            return checks.count;
        }
        void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Surface check failed for "+detail);
            count++;
        }
        void Options()
        {
            var off=new SurfaceLook{Bar="Off",Menu="Off"};
            Check(!off.Any && !new Options().RunEdges,"styles opt in");
            off.Explorer=true;
            Check(off.Any,"Explorer can run alone");
            off.Explorer=false;off.Panels=true;
            Check(off.Any,"panels can run alone");
            var low=new SurfaceLook{Bar=null,Menu="Unknown",Accent="blue",Radius=-1,Line=0,Glow=-2,
                Wash=-3,Gap=-4,Width=0,Inset=-1,Offset=-100,Tiles=0};
            low.Validate();
            Check(!low.Any && low.Accent=="#F53E5C","invalid choices");
            Check(low.Radius==0 && low.Line==1 && low.Glow==0 && low.Wash==0 && low.Gap==0 &&
                low.Width==30 && low.Inset==0 && low.Offset==-35 && low.Tiles==3,"lower bounds");
            var high=new SurfaceLook{Accent="#abcDEF",Radius=60,Line=8,Glow=101,Wash=30,Gap=14,
                Width=100,Inset=48,Offset=42,Tiles=77};
            high.Validate();
            Check(high.Accent=="#abcDEF" && high.Radius==32 && high.Line==4 && high.Glow==100 &&
                high.Wash==20 && high.Gap==9 && high.Width==80 && high.Inset==32 && high.Offset==35 &&
                high.Tiles==32,"upper bounds");
            var bars=new HashSet<string>();
            var menus=new HashSet<string>();
            foreach(string name in SurfaceLook.Sets){
                var look=SurfaceLook.Preset(name);
                look.Validate();
                Check(look.Bar!="Off" && look.Menu!="Off" && bars.Add(look.Bar) && menus.Add(look.Menu),name+" pair");
                var draft=look.Copy();
                draft.Bar="Off";draft.Menu="Off";draft.Accent="#000000";
                Check(look.Any && look.Accent!="#000000",name+" isolated draft");
            }
            Check(bars.SetEquals(SurfaceLook.Bars.Except(new[]{"Off"})) &&
                menus.SetEquals(SurfaceLook.Menus.Except(new[]{"Off"})),"presets cover each frame");
        }
        static byte[] Draw(SurfaceLook look,string role,int width,int height,BarMap map=null,string scene="#DA2144")
        {
            var art=new SurfaceArt(look,scene,role);
            if(art.IsHitTestVisible || !art.ClipToBounds)throw new InvalidOperationException("Frame input or clipping.");
            if(map!=null)art.Fit(map);
            art.Measure(new Size(width,height));
            art.Arrange(new Rect(0,0,width,height));
            art.UpdateLayout();
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(art);
            var data=new byte[width*height*4];
            bitmap.CopyPixels(data,width*4,0);
            return data;
        }
        static bool HasEdge(byte[] pixels)
        {
            int strong=0,light=0;
            for(int i=3;i<pixels.Length;i+=4){
                if(pixels[i]>80)strong++;
                if(pixels[i]<65)light++;
            }
            return strong>12 && light>pixels.Length/8;
        }
        void Art()
        {
            var off=new SurfaceLook{Bar="Off",Menu="Off"};
            Check(Draw(off,"Taskbar",320,36).All(v=>v==0),"off bar blank");
            Check(Draw(off,"Start",240,260).All(v=>v==0),"off menu blank");
            Check(Draw(new SurfaceLook(),"Taskbar",320,12).All(v=>v==0),"sliver suppressed");
            foreach(string name in SurfaceLook.Sets){
                var look=SurfaceLook.Preset(name);
                Check(HasEdge(Draw(look,"Taskbar",520,44)),name+" horizontal bar");
                Check(HasEdge(Draw(look,"Taskbar",44,520)),name+" vertical bar");
                Check(HasEdge(Draw(look,"Start",340,300)),name+" Start");
            }
            var smart=new SurfaceLook{Bar="Tiles",Tiles=7,Glow=0,Wash=0,Gap=5};
            var fit=ExampleBar();
            var automatic=Draw(smart,"Taskbar",500,44,fit);
            var fallback=Draw(smart,"Taskbar",500,44);
            Check(HasEdge(automatic) && !automatic.SequenceEqual(fallback),"fitted Tiles differ from fallback");
            smart.FitButtons=false;
            Check(fallback.SequenceEqual(Draw(smart,"Taskbar",500,44,fit)),"manual ignores button measurements");
            smart.Tiles=13;
            Check(!fallback.SequenceEqual(Draw(smart,"Taskbar",500,44)),"manual tile count");
            smart.Bar="Islands";smart.Width=30;smart.Offset=-35;
            var left=Draw(smart,"Taskbar",500,44,fit);
            smart.Offset=35;
            Check(HasEdge(left) && !left.SequenceEqual(Draw(smart,"Taskbar",500,44,fit)),"manual offset");
            smart.FitButtons=true;
            Check(HasEdge(Draw(smart,"Taskbar",500,44,fit)),"fitted Islands");
            var linked=SurfaceLook.Preset("Noir");
            Check(!Draw(linked,"Start",240,220,null,"#FF0000").SequenceEqual(
                Draw(linked,"Start",240,220,null,"#00FF00")),"scene tint");
            var glass=new SurfaceLook{Menu="Halo",Wash=20,Glow=0,Explorer=true,Panels=true};
            var painted=Draw(glass,"Start",320,240);
            int alpha=painted[(120*320+160)*4+3];
            Check(alpha>=49 && alpha<=53,"maximum tint stays translucent");
            glass.Wash=0;
            Check(Draw(glass,"Start",320,240)[(120*320+160)*4+3]==0,"zero tint transparent center");
            Check(HasEdge(Draw(glass,"Explorer",320,240)) && HasEdge(Draw(glass,"Panel",320,240)),"optional frames");
        }
        static BarMap ExampleBar()
        {
            // Negative monitor origin, an out-of-order sample, duplicates, a tray pair and irrelevant bounds.
            return new BarMap(new Rect(-1000,720,1000,48),new[]{
                new Rect(-712,724,40,40),new Rect(-800,724,40,40),new Rect(-756,724,40,40),
                new Rect(-756,724,40,40),new Rect(-960,724,40,40),new Rect(-916,724,40,40),
                new Rect(-799,725,35,35),new Rect(-760,724,190,40),new Rect(-820,510,40,40),Rect.Empty
            });
        }
        void Buttons()
        {
            var cuts=ExampleBar().Cuts;
            double[] expected={.20,.242,.286,.328};
            Check(cuts.Length==expected.Length && cuts.Zip(expected,(a,b)=>Math.Abs(a-b)<1e-8).All(v=>v),
                "relative cuts between centers of button gaps");
            Func<int,int,Rect[]> cells=(x,n)=>Enumerable.Range(0,n).Select(i=>new Rect(x+i*44,4,40,40)).ToArray();
            var bar=new Rect(0,0,1000,48);
            Check(new BarMap(bar,cells(400,2)).Cuts.Length==0,"too few controls");
            Check(new BarMap(bar,cells(400,3)).Cuts.Length==4,"minimum run");
            Check(new BarMap(bar,cells(0,3)).Cuts.Length==0,"leading cluster alone");
            Check(new BarMap(bar,cells(810,3)).Cuts.Length==0,"trailing cluster alone");
            Check(new BarMap(bar,cells(200,2).Concat(cells(400,2))).Cuts.Length==0,"separated runs stay separate");
            Check(new BarMap(new Rect(0,0,48,900),cells(0,5)).Cuts.Length==0,"vertical fallback");
            Check(new BarMap(new Rect(0,0,4000,48),cells(0,65)).Cuts.Length==0,"oversized run");
        }
        void Menu()
        {
            var host=new Rect(0,0,1280,800);
            var menu=new Rect(360,160,500,420);
            Check(new MenuBounds(host,new[]{host,Rect.Empty,new Rect(-20,0,600,700),
                new Rect(0,20,1200,720),new Rect(0,0,120,600),new Rect(0,0,750,300)}).Content.IsEmpty,
                "reject host, clipped panels and impossible proportions");
            var main=new MenuBounds(host,new[]{menu,menu,host,new Rect(380,270,330,300),
                new Rect(875,130,300,410),new Rect(875,80,300,45)});
            Check(main.Content==menu,"use main content and exclude sidecar");
            Check(main.Companion==new Rect(875,130,300,450),"adjacent panel");
            var left=new Rect(75,170,270,400);
            Check(new MenuBounds(host,new[]{menu,left}).Companion==new Rect(75,160,270,420),"left companion");
            Check(new MenuBounds(host,new[]{menu,new Rect(920,130,300,410)}).Companion.IsEmpty,"ignore distant neighbor");
            Check(new MenuBounds(host,new[]{menu,new Rect(855,130,300,410)}).Companion.IsEmpty,"exclude overlapping card");
            Check(new MenuBounds(host,new[]{menu,new Rect(875,130,300,110)}).Companion.IsEmpty,"exclude small controls");
            Check(HasEdge(Draw(new SurfaceLook {Menu="Orbit"},"Companion",240,370)),"companion art");
            Check(new MenuBounds(host,new[]{menu,left,new Rect(180,600,40,36)}).Companion.Bottom==648,"companion footer");
            var measured=new MenuBounds(host,new[]{menu,new Rect(380,95,460,40),new Rect(380,590,460,50)});
            Check(measured.Content==new Rect(360,79,500,577),"menu includes search and account rows");
            var scaled=new MenuBounds(host,new[]{menu,new Rect(380,30,460,60),new Rect(380,640,460,80)},2);
            Check(scaled.Content==new Rect(360,0,500,752),"scaled clearance clipped to monitor");
            Check(new MenuBounds(host,new[]{menu,new Rect(0,3,500,38),new Rect(390,730,380,32)}).Content==menu,
                "distant controls ignored");
        }
        void Visibility()
        {
            var monitor=new Rect(0,0,1920,1080);
            Check(SurfaceHost.Fits("Taskbar",new Rect(0,1032,1920,48),monitor),"bottom taskbar");
            Check(SurfaceHost.Fits("Taskbar",new Rect(-1200,0,48,1080),new Rect(-1200,0,1200,1080)),"left secondary taskbar");
            Check(!SurfaceHost.Fits("Taskbar",new Rect(0,1078,1920,48),monitor),"auto-hidden taskbar");
            Check(!SurfaceHost.Fits("Taskbar",new Rect(0,0,1920,12),monitor),"thin taskbar");
            Check(!SurfaceHost.Fits("Taskbar",new Rect(0,0,1920,380),monitor),"oversized taskbar");
            Check(!SurfaceHost.Fits("Taskbar",new Rect(0,0,100,50),monitor),"short taskbar");
            Check(!SurfaceHost.Fits("Start",monitor,monitor) && !SurfaceHost.Fits("Panel",monitor,monitor),"screen-sized host");
            Check(!SurfaceHost.Fits("Panel",new Rect(30,10,160,160),monitor),"tiny popup");
            Check(!SurfaceHost.Fits("Start",Rect.Empty,monitor) && !SurfaceHost.Fits("Start",monitor,Rect.Empty),"missing geometry");
            Check(!SurfaceHost.Fits("Explorer",new Rect(2000,20,450,560),monitor),"off monitor");
            Check(!SurfaceHost.Fits("Start",new Rect(-60,100,400,520),monitor),"partially hidden menu");
            Check(SurfaceHost.Fits("Start",new Rect(450,100,520,680),monitor),"normal menu");
        }
    }
}
