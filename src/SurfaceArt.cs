using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public SurfaceLook Edges=new SurfaceLook();
        public bool RunEdges;
    }

    public sealed class SurfaceLook
    {
        internal static readonly string[] Bars={"Off","Rail","Islands","Tiles","Cove","Shelf","Ribbon"};
        internal static readonly string[] Menus={"Off","Halo","Velvet","Brackets","Orbit","Sill","Spectrum"};
        internal static readonly string[] Sets={"Midnight","Ember","Fjord","Petal","Pearl","Noir"};
        public string Bar="Islands", Menu="Halo", Accent="#F53E5C";
        public int Radius=16,Line=2,Glow=55,Wash=9,Gap=3,Width=60,Inset=1,Offset=-9,Tiles=21;
        public bool Explorer,Panels,Companion,Quiet=true,FitButtons=true;
        internal SurfaceLook Copy(){return (SurfaceLook)MemberwiseClone();}
        internal static SurfaceLook Preset(string name)
        {
            var x=new SurfaceLook();
            switch(name){
                case "Ember": x.Bar="Cove";x.Menu="Velvet";x.Accent="#FF593F";x.Glow=85;x.Wash=15;break;
                case "Fjord": x.Bar="Shelf";x.Menu="Brackets";x.Accent="#48DAFF";x.Radius=5;x.Line=2;x.Wash=4;break;
                case "Petal": x.Bar="Tiles";x.Menu="Orbit";x.Accent="#F29AD6";x.Radius=22;x.Gap=5;x.Glow=35;break;
                case "Pearl": x.Bar="Ribbon";x.Menu="Spectrum";x.Accent="#D5E5FF";x.Line=1;x.Glow=45;x.Wash=5;break;
                case "Noir": x.Bar="Rail";x.Menu="Sill";x.Accent="Scene";x.Line=1;x.Glow=20;x.Radius=9;x.Wash=2;break;
            }
            return x;
        }
        internal void Validate()
        {
            if(!Bars.Contains(Bar))Bar="Off";
            if(!Menus.Contains(Menu))Menu="Off";
            if(Accent!="Scene" && !System.Text.RegularExpressions.Regex.IsMatch(Accent??"", "^#[0-9a-fA-F]{6}$"))Accent="#F53E5C";
            Radius=Limit(Radius,0,32);Line=Limit(Line,1,4);Glow=Limit(Glow,0,100);Wash=Limit(Wash,0,20);
            Offset=Limit(Offset,-35,35);Tiles=Limit(Tiles,3,32);
            Gap=Limit(Gap,0,9);Width=Limit(Width,30,80);Inset=Limit(Inset,0,32);
        }
        static int Limit(int v,int a,int b){return Math.Max(a,Math.Min(v,b));}
        internal bool Any {get{return Bar!="Off"||Menu!="Off"||Explorer||Panels;}}
    }

    // Draw just the decorative pixels. All text, buttons and flyout content belong to Windows.
    internal sealed class SurfaceArt:FrameworkElement
    {
        readonly SurfaceLook look;
        readonly string role;
        readonly Color tint;
        double[] cuts=new double[0];
        internal void Fit(BarMap map)
        {
            if(map.Cuts.SequenceEqual(cuts))return;
            cuts=map.Cuts;InvalidateVisual();
        }
        internal SurfaceArt(SurfaceLook settings,string scene,string target)
        {
            look=settings;role=target;tint=(Color)ColorConverter.ConvertFromString(look.Accent=="Scene"?scene:look.Accent);
            IsHitTestVisible=false;ClipToBounds=true;
        }
        Color A(double opacity){return Color.FromArgb((byte)Math.Round(Math.Max(0,Math.Min(1,opacity))*255),tint.R,tint.G,tint.B);}
        SolidColorBrush Ink(double a){return new SolidColorBrush(A(a));}
        LinearGradientBrush Gleam(bool spectrum)
        {
            var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
            b.GradientStops.Add(new GradientStop(A(.96),0));
            b.GradientStops.Add(new GradientStop(spectrum?Color.FromRgb(122,128,255):A(.40),.32));
            b.GradientStops.Add(new GradientStop(spectrum?Color.FromRgb(120,245,228):Color.FromArgb(204,255,222,218),.66));
            b.GradientStops.Add(new GradientStop(A(.93),1));
            return b;
        }
        void DrawShape(DrawingContext dc,Geometry shape,bool spectrum=false,double factor=1)
        {
            if(look.Glow>0){
                for(int i=3;i>=1;i--)dc.DrawGeometry(null,new Pen(Ink((4-i)*look.Glow*.00056*factor),look.Line+i*3),shape);
            }
            dc.DrawGeometry(Ink(look.Wash*.01*factor),new Pen(Gleam(spectrum),look.Line),shape);
        }
        void Plate(DrawingContext dc,Rect r,bool spectrum=false)
        {
            if(r.Width<2||r.Height<2)return;
            double radius=Math.Min(look.Radius,Math.Min(r.Width,r.Height)*.5);
            DrawShape(dc,new RectangleGeometry(r,radius,radius),spectrum);
        }
        void Line(DrawingContext dc,Point p,Point q,bool spectrum=false)
        {
            var l=new LineGeometry(p,q);
            if(look.Glow>0)for(int i=3;i>=1;i--)dc.DrawGeometry(null,new Pen(Ink((4-i)*look.Glow*.00072),look.Line+i*3),l);
            dc.DrawLine(new Pen(Gleam(spectrum),look.Line){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},p,q);
        }
        protected override void OnRender(DrawingContext dc)
        {
            double w=RenderSize.Width,h=RenderSize.Height;
            if(w<16||h<16)return;
            if(role=="Taskbar"){
                if(look.Bar=="Off")return;
                bool sideways=h>w;
                if(sideways)dc.PushTransform(new MatrixTransform(0,1,1,0,0,0));
                Bar(dc,sideways?h:w,sideways?w:h);
                if(sideways)dc.Pop();
            }else{
                string face=(role=="Start" || role=="Companion")?look.Menu:role=="Explorer"?"Brackets":"Halo";
                if(face=="Off")return;
                double d=Math.Min((role=="Start"?2:1)+look.Line*.5,Math.Min(w,h)*.2);
                var box=new Rect(d,d,w-2*d,h-2*d);
                double l=box.Left,t=box.Top,r=box.Right,b=box.Bottom,s=Math.Min(68,Math.Min(box.Width,box.Height)*.23);
                if(face=="Brackets"){
                    foreach(var z in new[]{new Point(l,t),new Point(r,t),new Point(l,b),new Point(r,b)}){
                        double dx=z.X==l?1:-1,dy=z.Y==t?1:-1;
                        double k=Math.Min(s,look.Radius);
                        var curve=new StreamGeometry();
                        using(var c=curve.Open()){
                            c.BeginFigure(new Point(z.X+dx*s,z.Y),false,false);
                            c.LineTo(new Point(z.X+dx*k,z.Y),true,false);
                            c.QuadraticBezierTo(z,new Point(z.X,z.Y+dy*k),true,false);
                            c.LineTo(new Point(z.X,z.Y+dy*s),true,false);
                        }
                        DrawShape(dc,curve);
                    }
                    return;
                }
                if(face=="Sill"){
                    Line(dc,new Point(l+s*.3,b),new Point(r-s*.3,b));
                    Line(dc,new Point(w*.36,t),new Point(w*.64,t));return;
                }
                Plate(dc,box,face=="Spectrum");
                if(face=="Orbit" && box.Width>42 && box.Height>42){
                    box.Inflate(-5,-5);
                    dc.DrawRoundedRectangle(null,new Pen(Ink(.58),1),box,look.Radius,look.Radius);
                }
                if(face=="Velvet"){
                    var fill=new LinearGradientBrush(A(.18),A(0),90);
                    dc.DrawRoundedRectangle(fill,null,new Rect(l,t,box.Width,Math.Min(90,h*.31)),look.Radius,look.Radius);
                    Line(dc,new Point(w*.32,b),new Point(w*.68,b));
                }
            }
        }
        void Segment(DrawingContext dc,Rect r)
        {
            Plate(dc,r);
            // The native taskbar may cover the body. Keep a small, visible cap
            // above each tile without obscuring icons or changing hit targets.
            if(look.Bar!="Tiles" || r.Width<12)return;
            double x=r.X+r.Width*.5,s=Math.Min(r.Width*.27,13);
            Line(dc,new Point(x-s,r.Top),new Point(x+s,r.Top));
        }
        void Bar(DrawingContext dc,double w,double h)
        {
            double d=Math.Min(look.Gap+look.Line*.5,h*.27),height=h-2*d,mid=w*.5;
            var rect=new Rect(d,d,w-2*d,height);
            if(look.Bar=="Shelf" ||look.Bar=="Ribbon"){
                Line(dc,new Point(d,d),new Point(w-d,d),look.Bar=="Ribbon");
                if(look.Bar=="Ribbon")Line(dc,new Point(d,h-d),new Point(w-d,h-d),true);
            }else if(look.Bar=="Rail"||w<180)Plate(dc,rect);
            else if(look.Bar=="Islands" ||look.Bar=="Tiles"){
                if(cuts.Length>=4 && w>h*4 && look.FitButtons){
                    double margin=Math.Min(look.Gap*.5+1,h*.09);
                    double left=cuts[0]*w,right=cuts.Last()*w;
                    if(left-d>h*.6)Plate(dc,new Rect(d,d,left-d-margin,height));
                    if(w-right-d>h*.6)Plate(dc,new Rect(right+margin,d,w-right-d-margin,height));
                    int step=look.Bar=="Tiles"?1:cuts.Length-1;
                    for(int i=0;i<cuts.Length-1;i+=step){
                        double x=Math.Max(d,cuts[i]*w+margin);
                        double end=Math.Min(w-d,cuts[i+step]*w-margin);
                        if(end>x+1)Segment(dc,new Rect(x,d,end-x,height));
                    }
                    return;
                }
                double span=w*look.Width/100.0;
                double space=Math.Min(look.Gap+2,w*.015);
                double outside=Math.Max(d,Math.Min(w-d-span,(w-span)*.5+w*look.Offset/100.0));
                double side=outside-d-space,tail=w-d-span-outside-space;
                if(side>2)Plate(dc,new Rect(d,d,side,height));
                if(tail>2)Plate(dc,new Rect(w-d-tail,d,tail,height));
                int count=look.Bar=="Tiles"?Math.Min(look.Tiles,Math.Max(1,(int)(span/10))):1;
                space=Math.Min(space,span/(count*2));
                double each=(span-(count-1)*space)/count;
                for(int i=0;i<count;i++)Segment(dc,new Rect(outside+i*(each+space),d,each,height));
            }else{
                double cut=Math.Min(w*.16,h*1.75),q=Math.Min(look.Radius,height*.45),x=w-d,y=h-d;
                var g=new StreamGeometry();
                using(var c=g.Open()){
                    c.BeginFigure(new Point(d+q,d),true,true);
                    c.LineTo(new Point(mid-cut,d),true,false);
                    c.BezierTo(new Point(mid-cut*.36,d),new Point(mid-cut*.6,d+height*.30),new Point(mid,d+height*.30),true,false);
                    c.BezierTo(new Point(mid+cut*.6,d+height*.30),new Point(mid+cut*.36,d),new Point(mid+cut,d),true,false);
                    c.LineTo(new Point(x-q,d),true,false);
                    c.QuadraticBezierTo(new Point(x,d),new Point(x,d+q),true,false);
                    c.LineTo(new Point(x,y-q),true,false);c.QuadraticBezierTo(new Point(x,y),new Point(x-q,y),true,false);
                    c.LineTo(new Point(d+q,y),true,false);c.QuadraticBezierTo(new Point(d,y),new Point(d,y-q),true,false);
                    c.LineTo(new Point(d,d+q),true,false);c.QuadraticBezierTo(new Point(d,d),new Point(d+q,d),true,false);
                }
                DrawShape(dc,g);
            }
        }
    }
}
