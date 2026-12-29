// Locked-camera procedural lighting and wind simulation for Crimson Eclipse.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal static class Eclipse {
    const int W=Renderer.Width,H=Renderer.Height,Seconds=Renderer.Seconds,Frames=Renderer.Frames;
    const int EmberCount=183, Seed=159324;
    const double Tau=2*Math.PI;
    const string Scene="Crimson-Eclipse";
    static readonly int[] plate=new int[W*H], pixels=new int[W*H];
    static readonly double[] gauss=new double[4096];
    static readonly List<Cinder> embers=new List<Cinder>();
    static Random rng;
    static double R(double min,double max){return min+(max-min)*rng.NextDouble();}
    static double Frac(double v){return v-Math.Floor(v);}
    static double Sat(double v){return v<=0?0:v>=1?1:v;}
    static double Smooth(double v){v=Sat(v);return v*v*(3-2*v);}
    static double Sin(double x){return Math.Sin(x);}
    static double Gaussian(double v){return v>=8?0:gauss[(int)(v*512)];}
    static void Add(int idx,double r,double g,double b) {
        int c=pixels[idx];
        int red=((c>>16)&255)+(int)(r+.5);
        int green=((c>>8)&255)+(int)(g+.5);
        int blue=(c&255)+(int)(b+.5);
        pixels[idx]=unchecked((int)0xff000000)|(Math.Min(255,red)<<16)|(Math.Min(255,green)<<8)|Math.Min(255,blue);
    }
    // Soft additive emission, resolved at fractional positions to avoid stepping.
    // Length grows with velocity over a 1/50 s shutter. The nearest flakes defocus.
    static void Spark(double x,double y,double vx,double vy,double radius,double defocus,double warmth,double brightness) {
        if(brightness<.015)return;
        double v=Math.Sqrt(vx*vx+vy*vy)+.00001;
        double axisX=vx/v, axisY=vy/v;
        double a=radius+v*.012, b=radius*.66;
        double scale=1/(a*a+defocus*defocus), edge=1/(b*b+defocus*defocus);
        double halo=radius*3.4+defocus*1.4;
        double haloSq=1/(halo*halo);
        int d=(int)Math.Ceiling(Math.Max(halo*2.15,a*2.2));
        int left=Math.Max(0,(int)x-d), right=Math.Min(W-1,(int)x+d);
        int top=Math.Max(0,(int)y-d),bottom=Math.Min(H-1,(int)y+d);
        if(right<left || bottom<top)return;
        for(int j=top;j<=bottom;j++){
            double dy=j-y;
            for(int i=left;i<=right;i++){
                double dx=i-x;
                double u=axisX*dx+axisY*dy, w=axisX*dy-axisY*dx;
                double core=Gaussian((u*u*scale+w*w*edge)*1.13)*brightness;
                double glow=Gaussian((dx*dx+dy*dy)*haloSq)*brightness;
                double red=core*320+glow*40;
                if(red<.5)continue;
                Add(j*W+i,red,core*(65+132*warmth)+glow*4.5,core*(19+63*warmth)+glow*3);
            }
        }
    }
    class Cinder {
        readonly double z,x0,y0,dx,dy,r0,depthShift,seed,phase,life,heat,opacity,swirl,drag;
        readonly int cycles;
        public Cinder(int i,int count){
            z=i%9==0?R(.84,1):i%3==0?R(.45,.76):R(.08,.45);
            x0=R(-230,1920);y0=R(720,1140);
            if(i%5==4){x0=R(-180,1190);y0=R(538,754);}
            if(i%6==0){x0=R(795,1830);y0=R(900,1150);}
            cycles=z>.8?3:z>.37?2:1;
            life=R(.48,.92);
            phase=(i+R(.11,.9))/count;
            seed=R(0,Tau);
            heat=R(.08,.99);
            depthShift=R(-.13,.17);
            opacity=R(.66,1.1);
            dx=(300+350*z)*R(.51,1.23);
            dy=(290+235*z)*R(.45,1.35);
            r0=R(.8,1.46);
            swirl=R(.5,1.45);
            drag=R(.13,.47);
        }
        // The same wind field passes over every depth layer. Buoyancy decays
        // with the cinder's heat, leaving a shallower path as the flake cools.
        void Position(double t,double q,out double x,out double y){
            double wind=Tau*t;
            double o=seed+swirl*Tau*q, air=(1.2+z)*.55;
            double pulse=Sin(wind*3+.0025*x0-.001*y0)+.43*Sin(wind*5+.007*y0);
            x=x0+dx*(q*(.84+q*.16))+air*(31*pulse+22*Sin(o)+8*Sin(1.9*o+wind*2));
            y=y0-dy*q*(1-drag*q)+air*(20*Sin(o*1.3-.5)+16*Sin(wind*3+.003*x)+7*Sin(o*2.6+wind*2));
        }
        public void Draw(double t){
            double age=Frac(t*cycles+phase)/life;
            if(age>=1)return;
            double x,y,x1,y1; Position(t,age,out x,out y);
            if(x< -45||x>W+45||y< -45||y>H+45)return;
            double alpha=Smooth(age/.105)*Smooth((1-age)/.31);
            double p=seed+Tau*age*4.07;
            double d=z+depthShift*(age-.5);
            double w=Sat(heat+.22*Sin(1.87*p)-age*.41)*.82;
            double radius=r0*(.77+1.43*d*d)*(.84+.16*Sin(p));
            double defocus=.29+2.25*Smooth((d-.74)/.32);
            alpha*=opacity*(.84+.14*Sin(p)+.12*Sin(p*1.7))*(.82+d*.64);
            alpha*=1-.54*Smooth((d-.73)/.26);
            // Keep the clock area and the swordsman's silhouette legible.
            alpha*=Smooth((y-374)/170);
            alpha*=.07+.93*Smooth(Math.Max(Math.Abs(x-1610)/213,Math.Abs(y-575)/311)-.49);
            Position(t+.01/Seconds,age+.01/Seconds*cycles/life,out x1,out y1);
            if(z>.77||z>.52&&heat>.71){
                // Windblown flakes rotate around the lift vector. Their thin
                // edge catches the moon briefly when facing the viewer.
                double pitch=seed+Tau*age*2.68;
                double roll=.3*Sin(pitch*.74)-.4+.13*Sin(1.94*pitch);
                double length=(450+126*Sin(pitch*2.1))*z;
                double face=Math.Abs(Sin(pitch));
                Spark(x,y,length*Math.Cos(roll),length*Sin(roll),radius*(.62+.39*face),
                      .46+.24*defocus,.09*w,alpha*(1.08+.67*face));
            }else{
                Spark(x,y,100*(x1-x),100*(y1-y),radius,defocus,w,alpha);
            }
        }
    }
    // A periodic, multiscale density volume sampled at two depths. The
    // foreground advects faster, while ridge and tree masks stay fixed.
    const int Nx=512, Ny=256;
    static readonly double[] mist=new double[Nx*Ny];
    struct Haze {
        public int idx;
        public double x,y,alpha;
    }
    static readonly List<Haze> haze=new List<Haze>();
    static double Lerp(double a,double b,double f){return a+(b-a)*f;}
    static double Noise(double[] field,int w,int h,double x,double y){
        int a=(int)x,b=(int)y;
        double tx=x-a,ty=y-b;
        int l=a&(w-1),r=(a+1)&(w-1),u=(b&(h-1))*w,v=((b+1)&(h-1))*w;
        return Lerp(Lerp(field[u+l],field[u+r],tx),Lerp(field[v+l],field[v+r],tx),ty);
    }
    static void SetupMist(){
        haze.Clear();
        Array.Clear(mist,0,mist.Length);
        for(int w=8;w<=256;w*=2){
            int h=w/2;
            var field=new double[w*h];
            for(int i=0;i<field.Length;i++)field[i]=R(-1,1);
            double amp=Math.Pow(w/8,-.58);
            for(int j=0;j<Ny;j++)for(int i=0;i<Nx;i++){
                double x=(double)(i*w)/Nx,y=(double)(j*h)/Ny;
                x=Math.Floor(x)+Smooth(Frac(x));y=Math.Floor(y)+Smooth(Frac(y));
                mist[j*Nx+i]+=amp*Noise(field,w,h,x,y);
            }
        }
        for(int j=648;j<H;j++)for(int i=0;i<W;i++){
            int idx=j*W+i, color=plate[idx], r=(color>>16)&255, g=(color>>8)&255;
            double amount=Smooth((r-g-14)/71.0)*Smooth((237-r)/48.0);
            // Shelter parts of the cliff, distant trees and figure from mist.
            amount*=Smooth((j-648)/91.0)*Smooth((1700-i)/220.0);
            if(i>1060 && j>842)amount*=Smooth((1172-i)/111.0);
            if(i>1420 && j<825)amount*=Smooth((1530-i)/110.0);
            if(amount<.035)continue;
            double layer=Smooth((j-746)/280.0);
            double curl=Sin(i*.0084+j*.011)*11+Sin(.031*i+.009*j)*3.5;
            haze.Add(new Haze{idx=idx,x=1050+i*.76,y=85+(j-640)*1.44+curl,
                              alpha=amount*(10+15*layer)});
        }
    }
    static void DrawMist(double t){
        double top=512*t,low=1024*t, eddy=4*Sin(2*Tau*t);
        for(int p=0;p<haze.Count;p++){
            Haze h=haze[p];
            double far=Noise(mist,Nx,Ny,h.x-top,h.y+eddy);
            double near=Noise(mist,Nx,Ny,h.x*1.54-low,h.y*1.25-eddy+far*9);
            double lum=(.54+.44*far+.39*near)*h.alpha;
            if(lum>.49)Add(h.idx,lum,lum*.23,lum*.22);
        }
    }
    struct Lantern {
        public int x,y,n;
        public double p,lum;
    }
    static readonly List<Lantern> lights=new List<Lantern>();
    // Snap the lights to painted windows inside the temple and hillside villages.
    static void FindLights(int x0,int y0,int x1,int y1){
        for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
            int c=plate[y*W+x],r=c>>16&255,g=c>>8&255;
            if(r<165||g<34)continue;
            bool blocked=false;
            for(int i=0;i<lights.Count;i++)if(Math.Abs(x-lights[i].x)<12&&Math.Abs(y-lights[i].y)<10){blocked=true;break;}
            if(!blocked)lights.Add(new Lantern{x=x,y=y,n=(int)R(3,7),p=R(0,Tau),lum=R(.34,.85)});
        }
    }
    static void DrawLights(double t){
        foreach(var l in lights){
            double pulse=.5+.5*Sin(l.p+Tau*l.n*t);
            double a=l.lum*(.08+.78*pulse*pulse+.14*Sin(3*l.p+Tau*t*11));
            Spark(l.x,l.y,28,.1,1.83,.62,.83,a);
        }
    }
    static void DrawFalls(double t){
        // Fine rivulets descending over the rock lip accelerate toward the spray.
        for(int i=0;i<85;i++){
            double f=Frac(i*.618033989+(9+(i%4))*t),v=.14*f+.86*f*f;
            double x=455+15*Frac(i*.312957)+7*(1-Math.Exp(-v*9))+Sin(i*2.68+f*3.54)*1.17;
            double y=922+131*v;
            double bright=.176*Smooth(f/.09)*Smooth((1-v)/.43)*(.71+.29*Sin(i*.7+f*6));
            Spark(x,y,7,95+414*f,.69,.28,.95,bright);
        }
    }
    static void Setup(){
        rng=new Random(Seed);
        embers.Clear();lights.Clear();
        for(int i=0;i<gauss.Length;i++)gauss[i]=Math.Exp(-i/512.0);
        using(var img=Image.FromFile(Path.Combine("media",Scene+".png")))
        using(var canvas=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
            using(var ctx=Graphics.FromImage(canvas))
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(WrapMode.TileFlipXY);
                ctx.InterpolationMode=InterpolationMode.HighQualityBicubic;
                ctx.PixelOffsetMode=PixelOffsetMode.HighQuality;
                ctx.DrawImage(img,new Rectangle(0,0,W,H),0,0,img.Width,img.Height,GraphicsUnit.Pixel,attr);
            }
            var data=canvas.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(data.Scan0,plate,0,plate.Length);}finally{canvas.UnlockBits(data);}
        }
        for(int i=0;i<EmberCount;i++)embers.Add(new Cinder(i,EmberCount));
        FindLights(238,762,319,843);
        FindLights(346,880,461,920);
        FindLights(532,761,764,824);
        SetupMist();
        Console.WriteLine("Cinders = {0}, village lights = {1}, fog mask = {2} pixels",embers.Count,lights.Count,haze.Count);
    }
    static void Render(Bitmap dest,int index){
        double t=(double)index/Frames;
        Array.Copy(plate,pixels,plate.Length);
        DrawMist(t);
        DrawFalls(t);
        DrawLights(t);
        foreach(Cinder c in embers)c.Draw(t);
        var data=dest.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}finally{dest.UnlockBits(data);}
    }
    public static void Run(string output,bool encode) {
        Setup();
        Renderer.Write(Scene,output,encode,Render);
    }
}
