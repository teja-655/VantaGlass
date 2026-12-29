using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;

// Petal trajectories, rooftop ripples and city lights above a fixed background.
internal static class Sakura {
    const int W=Renderer.Width,H=Renderer.Height,Frames=Renderer.Frames;
    const int PetalCount=40, RippleCount=137, Seed=77277;
    const string Scene="Midnight-Sakura";
    const double tau=2*Math.PI;
    static Random random=new Random(Seed);
    static double Rand(double a,double b){return a+random.NextDouble()*(b-a);}
    static double Unit(double t){return t-Math.Floor(t);}
    static double Smooth(double k){if(k<=0)return 0;if(k>=1)return 1;return k*k*(3-2*k);}
    static double S(double x){return Math.Sin(x);}
    static int Alpha(double k){return Math.Min(255,Math.Max(0,(int)Math.Round(k)));}
    static void Glow(Graphics g,float x,float y,float w,float h,Color color) {
        using(var path=new GraphicsPath()) {
            path.AddEllipse(x-w,y-h,w*2,h*2);
            using(var brush=new PathGradientBrush(path)){
                brush.CenterPoint=new PointF(x,y);
                brush.CenterColor=color;brush.SurroundColors=new[]{Color.FromArgb(0,color)};
                brush.Blend=new Blend{Positions=new[]{0f,0.38f,0.68f,1f},Factors=new[]{0f,0.08f,0.45f,1f}};
                g.FillPath(brush,path);
            }
        }
    }
    class Petal{
        public double offset,span,x0,x1,y0,y1,size,phase,freq,roll,opacity;
        public Petal(int n) {
            offset=(n+Rand(.05,.95))/PetalCount;
            bool near=n%4==0, far=n%3==2;
            span=near?Rand(.43,.6):Rand(.56,.91);
            phase=Rand(0,tau);freq=Rand(2.2,3.5);roll=Rand(1.7,3.9);
            x0=Rand(1050,1970);y0=Rand(55,235);
            if(n%5==1){x0=Rand(1730,1970);y0=Rand(140,400);}
            if(n%8==0){x0=Rand(950,1290);y0=Rand(65,124);}
            x1=x0-Rand(440,960);y1=Rand(770,1120);
            size=near?Rand(19,27):far?Rand(5,9):Rand(10,17);
            opacity=near?234:far?156:205;
        }
        public void Draw(Graphics g,double t){
            double f=Unit(t+offset)/span;if(f>=1)return;
            double wind=tau*t;
            double o=f*freq*tau+phase;
            double swing=S(o)*.68+S(.56*o+1.2)*.32;
            double fade=Smooth(f/.07)*Smooth((1-f)/.11);
            double x=x0+(x1-x0)*f+52*swing+25*S(wind*2+phase*.26)+14*S(4*wind+.2);
            double y=y0+(y1-y0)*f+21*S(o+1.6)+11*S(2*o+.1)+16*S(wind*3+.8*phase);
            if(x<400 && y<355)fade*=Smooth(Math.Max((x-350)/50,(y-305)/50));
            if(x>1950 || y>1105 || fade<=0)return;
            double pitch=roll*tau*f+phase+.7*S(o+1.7);
            double bank=S(pitch);
            float len=(float)(size*(1+.13*S(o*.71))*(.91+.09*S(2*pitch)));
            float wid=len*(float)(.085+.43*Math.Abs(bank));
            int a=Alpha(fade*opacity*(.74+.25*Math.Abs(bank)));
            if(a==0)return;
            var state=g.Save();g.TranslateTransform((float)x,(float)y);
            g.RotateTransform((float)(-29+39*swing+19*S(pitch+.4)));
            g.ScaleTransform(len/20,wid/10);
            using(var p=new GraphicsPath()){
                p.AddBezier(-10,1,-6,-4,4,-8,9,-3);
                p.AddLine(9,-3,7,-.5f);p.AddLine(7,-.5f,10,.5f);
                p.AddBezier(10,.5f,8,5,-1,6,-10,1);p.CloseFigure();
                using(var grad=new LinearGradientBrush(new PointF(0,-5.5f),new PointF(0,6.5f),
                  Color.FromArgb(a,255,209,230),Color.FromArgb(a,bank>0?245:203,111,173)))g.FillPath(grad,p);
                if(len>10)using(var pen=new Pen(Color.FromArgb(a/2,255,224,232),.72f))g.DrawBezier(pen,-10,1,-5,-1,2,0,7,-.5f);
            }
            g.Restore(state);
        }
    }
    class Ring{
        public float x,y,rad,stretch;
        public double start,span,alpha;
        public Ring(int i) {
            x=(float)Rand(595,1900);y=(float)Rand(Math.Max(872,1060-.17*x),1075);
            if(i%3==1){x=(float)Rand(940,1320);y=(float)Rand(906,1068);}
            if(i%6==3){x=(float)Rand(1670,1890);y=(float)Rand(873,1053);}
            rad=(float)(Rand(18,47)*(.6+.4*(y-850)/225));
            stretch=(float)Rand(.128,.215);
            start=Rand(0,1);span=Rand(.055,.114);alpha=Rand(84,164);
        }
        public void Draw(Graphics g,double t){
            double f=Unit(start+t)/span;if(f>=1)return;
            float r=(float)(rad*(1-Math.Pow(1-f,1.7))),h=r*stretch;
            if(r<.5)return;
            int a=Alpha(alpha*Smooth(f*14)*Math.Pow(1-f,1.65));
            Color tint=x>1700?Color.FromArgb(255,125,162):Color.FromArgb(164,218,255);
            using(var dark=new Pen(Color.FromArgb(a/2,0,12,37),1.15f))g.DrawEllipse(dark,x-r,y-h+1,r*2,h*2);
            using(var pen=new Pen(Color.FromArgb(a,tint),.95f)){
                g.DrawArc(pen,x-r,y-h,r*2,h*2,13,136);
                g.DrawArc(pen,x-r,y-h,r*2,h*2,194,132);
                if(f>.27){pen.Color=Color.FromArgb(a/2,tint);g.DrawEllipse(pen,x-r*.6f,y-h*.6f,r*1.2f,h*1.2f);}
            }
        }
    }
    class Light{
        public int x,y,n;public double p,w;public Color c;
        public Light(int x,int y,Color v){
            this.x=x;this.y=y;n=(int)Rand(2,7);p=Rand(0,tau);w=Rand(3,8);
            c=v.R>v.B?Color.FromArgb(255,191,130):Color.FromArgb(116,209,255);
        }
        public void Draw(Graphics g,double t){
            double intensity=Math.Pow(.5+.5*S(p+n*t*tau),3);
            if(intensity<.04)return;
            Glow(g,x,y,(float)w*1.5f,(float)w,Color.FromArgb(Alpha(85*intensity),c));
            using(var b=new SolidBrush(Color.FromArgb(Alpha(127*intensity),255,241,219)))g.FillEllipse(b,x-1.1f,y-1,2.2f,2);
        }
    }
    static List<Petal> petals=new List<Petal>();
    static List<Ring> ripples=new List<Ring>();
    static List<Light> lights=new List<Light>();
    static void Setup(Bitmap sky) {
        petals.Clear();ripples.Clear();lights.Clear();random=new Random(Seed);
        for(int i=0;i<PetalCount;i++)petals.Add(new Petal(i));
        for(int i=0;i<RippleCount;i++)ripples.Add(new Ring(i));
        for(int tries=0;lights.Count<149 && tries<12000;tries++){
            int x=(int)Rand(250,1320),y=(int)Rand(497,757);
            if(y>670 && x>620 && x<1120)continue;
            var c=sky.GetPixel(x,y);
            if(c.R<120 || c.G<118 || c.B<73)continue;
            if(lights.Exists(l=>Math.Abs(l.x-x)<12 && Math.Abs(l.y-y)<9))continue;
            lights.Add(new Light(x,y,c));
        }
    }
    static void Render(Bitmap dest, Bitmap background,int frame){
        double t=(double)frame/Frames;
        using(var g=Graphics.FromImage(dest)){
            g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(background,0,0);
            g.CompositingMode=CompositingMode.SourceOver;g.SmoothingMode=SmoothingMode.AntiAlias;
            Glow(g,1037,274,153,118,Color.FromArgb(Alpha(15+10*S(t*tau)+4*S(2*t*tau)),158,219,255));
            foreach(var l in lights)l.Draw(g,t);
            foreach(var r in ripples)r.Draw(g,t);
            foreach(var p in petals)p.Draw(g,t);
        }
    }
    public static void Run(string output,bool encode) {
        using(var sky=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
            using(var original=Image.FromFile(Path.Combine("media",Scene+".png")))
            using(var g=Graphics.FromImage(sky))
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(original,new Rectangle(0,0,W,H),0,0,original.Width,original.Height,GraphicsUnit.Pixel,attr);
            }
            Setup(sky);
            Renderer.Write(Scene,output,encode,(destination,frame)=>Render(destination,sky,frame));
        }
    }
}
