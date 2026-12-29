using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VantaGlass
{
    // All paths are drawn locally. Exports never change the active pointer scheme.
    internal static partial class PointerKit
    {
        static readonly int[] Sizes={32,48,64};
        static readonly Color Outline=Color.FromArgb(18,15,24);
        static readonly Color Pearl=Color.FromArgb(250,249,255);

        public static string Export(string folder,string accent)
        {
            if(!Directory.Exists(folder)) throw new DirectoryNotFoundException("Choose an existing folder.");
            int rgb;
            if(accent==null || accent.Length!=7 || accent[0]!='#' ||
                !Int32.TryParse(accent.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))
                throw new ArgumentException("Choose a six-digit accent color.");
            var color=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
            string root=Path.Combine(Path.GetFullPath(folder),"VantaGlass Pointers - "+rgb.ToString("X6"));
            string dir=root;
            for(int suffix=2;Directory.Exists(dir)||File.Exists(dir);suffix++)
                dir=root+" ("+suffix.ToString(CultureInfo.InvariantCulture)+")";
            Directory.CreateDirectory(dir);
            Save(dir,"Normal Select",color,3,2,Arrow);
            Save(dir,"Link Select",color,12,2,Hand);
            Save(dir,"Text Select",color,16,16,Text);
            Save(dir,"Precision Select",color,16,16,Cross);
            Save(dir,"Busy",color,16,16,Busy);
            Save(dir,"Working in Background",color,3,2,Working);
            Save(dir,"Unavailable",color,16,16,Blocked);
            using(var stream=new FileStream(Path.Combine(dir,"How to use.txt"),FileMode.CreateNew,FileAccess.Write))
            using(var help=new StreamWriter(stream,new UTF8Encoding(false)))
            {
                help.WriteLine("VantaGlass  /  #"+rgb.ToString("X6"));
                help.WriteLine("Keep this folder in a permanent location before choosing these pointers.");
                help.WriteLine("Open Windows Settings, search for Mouse settings, then open Additional mouse settings.");
                help.WriteLine("On the Pointers tab, select a role and use Browse to choose the matching .cur file.");
                help.WriteLine("Use Save As to keep a named scheme, then Apply.");
                help.WriteLine("To return to the original look, choose your previous scheme and click Apply.");
                help.WriteLine("Each file includes 32, 48 and 64 pixel images. Busy and Working are static designs.");
            }
            return dir;
        }

        static Pen Stroke(Color c,float width)
        {
            return new Pen(c,width){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
        }

        static void Arrow(Graphics g,Color c)
        {
            PointF[] boundary={new PointF(3,2),new PointF(25,18),new PointF(15,19),
                new PointF(20,28),new PointF(15,30),new PointF(10,20),new PointF(3,26)};
            using(var edge=Stroke(Outline,4))
            using(var body=Stroke(Pearl,1.4f))
            using(var inset=new SolidBrush(Outline))
            using(var accent=new SolidBrush(c))
            {
                g.DrawPolygon(edge,boundary);
                g.FillPolygon(Brushes.White,boundary);
                g.DrawPolygon(body,boundary);
                g.FillPolygon(accent,new[]{new PointF(4.5f,5),new PointF(21,17),
                    new PointF(11,17),new PointF(4.5f,22.5f)});
                g.FillPolygon(inset,new[]{new PointF(5,6),new PointF(10,16),
                    new PointF(5,21)});
            }
        }

        static void Hand(Graphics g,Color c)
        {
            using(var hand=new GraphicsPath())
            using(var dark=Stroke(Outline,3.5f))
            using(var light=Stroke(Pearl,.9f))
            using(var accent=new SolidBrush(c))
            {
                hand.StartFigure();
                hand.AddBezier(9.5f,16.5f,5,11,1.5f,15,4,18);
                hand.AddLine(4,18,11,28.5f);
                hand.AddLine(11,28.5f,24,28.5f);
                hand.AddBezier(24,28.5f,28,23,27,17,27,15);
                hand.AddBezier(27,15,27,12,24,11,22.8f,13);
                hand.AddBezier(22.8f,13,22.7f,9.5f,19.8f,9,18.4f,11);
                hand.AddBezier(18.4f,11,18,8,15,8,14,10);
                hand.AddLine(14,10,14,5);
                hand.AddBezier(14,5,14,1.1f,9.5f,1.1f,9.5f,5);
                hand.CloseFigure();
                g.DrawPath(dark,hand);
                g.FillPath(Brushes.White,hand);
                g.DrawPath(light,hand);
                g.FillRectangle(accent,11.25f,24,12.5f,3.8f);
                g.FillEllipse(accent,10.15f,3.6f,3.35f,3.35f);
                using(var line=Stroke(Outline,1.4f))
                    foreach(float x in new[]{14.5f,18.8f,23f})g.DrawLine(line,x,14.5f,x,18.7f);
            }
        }

        static void Text(Graphics g,Color c)
        {
            using(var outline=Stroke(Outline,5))
            using(var white=Stroke(Pearl,2.3f))
            using(var accent=Stroke(c,2.3f))
            {
                foreach(Pen pen in new[]{outline,white})
                {
                    g.DrawLine(pen,16,5,16,27);
                    g.DrawBezier(pen,10,3,14,3,15,4,16,6);
                    g.DrawBezier(pen,22,3,18,3,17,4,16,6);
                    g.DrawBezier(pen,10,29,14,29,15,28,16,26);
                    g.DrawBezier(pen,22,29,18,29,17,28,16,26);
                }
                g.DrawLine(accent,16,12,16,20);
            }
        }

        static void Cross(Graphics g,Color c)
        {
            using(var outline=Stroke(Outline,4.7f))
            using(var white=Stroke(Pearl,2.1f))
            using(var ring=Stroke(c,2))
            {
                g.DrawEllipse(outline,8,8,16,16);
                g.DrawEllipse(ring,8,8,16,16);
                foreach(Pen pen in new[]{outline,white})
                {
                    g.DrawLine(pen,3,16,11,16); g.DrawLine(pen,21,16,29,16);
                    g.DrawLine(pen,16,3,16,11); g.DrawLine(pen,16,21,16,29);
                }
                g.DrawLine(outline,16,16,16.1f,16);
                g.DrawLine(white,16,16,16.1f,16);
            }
        }

        static void Busy(Graphics g,Color c)
        {
            using(var outline=Stroke(Outline,7f))
            using(var white=Stroke(Pearl,4.7f))
            using(var arc=Stroke(c,3.5f))
            {
                g.DrawEllipse(outline,5,5,22,22);
                g.DrawEllipse(white,5,5,22,22);
                g.DrawArc(arc,5,5,22,22,161,206);
                g.FillEllipse(Brushes.White,14,14,4,4);
            }
        }

        static void Working(Graphics g,Color c)
        {
            Arrow(g,c);
            var saved=g.Save();
            g.TranslateTransform(17,0);
            g.ScaleTransform(.45f,.45f);
            Busy(g,c);
            g.Restore(saved);
        }

        static void Blocked(Graphics g,Color c)
        {
            using(var outline=Stroke(Outline,6.5f))
            using(var white=Stroke(Pearl,4.5f))
            using(var ring=Stroke(c,2.6f))
                foreach(Pen p in new[]{outline,white,ring})
                {
                    g.DrawEllipse(p,5,5,22,22);
                    g.DrawLine(p,8.25f,8.25f,23.75f,23.75f);
                }
        }

        // A .cur contains an ICONDIR with type 2. Each entry stores its own hotspot and DIB.
        static void Save(string folder,string role,Color color,int x,int y,Action<Graphics,Color> draw)
        {
            using(var stream=new FileStream(Path.Combine(folder,role+".cur"),FileMode.CreateNew,FileAccess.Write))
            using(var writer=new BinaryWriter(stream))
            {
                writer.Write((ushort)0);writer.Write((ushort)2);writer.Write((ushort)Sizes.Length);
                int offset=6+16*Sizes.Length;
                foreach(int size in Sizes)
                {
                    int bytes=40+size*(size*4+MaskStride(size));
                    writer.Write((byte)size); writer.Write((byte)size);
                    writer.Write((ushort)0);
                    writer.Write((ushort)Math.Round(x*size/32d));
                    writer.Write((ushort)Math.Round(y*size/32d));
                    writer.Write(bytes);writer.Write(offset);
                    offset+=bytes;
                }
                foreach(int size in Sizes) WriteBitmap(writer,size,color,draw);
            }
        }
        internal static System.Windows.Media.ImageSource Preview(int index,string accent)
        {
            Action<Graphics,Color>[] draws={Arrow,Hand,Text,Cross,Busy,Working,Blocked};
            using(var img=new Bitmap(128,128,PixelFormat.Format32bppArgb))
            using(var stream=new MemoryStream()){
                using(var g=Graphics.FromImage(img)){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.ScaleTransform(4,4);
                    draws[index](g,ColorTranslator.FromHtml(accent));
                }
                img.Save(stream,ImageFormat.Png);
                stream.Position=0;
                var source=new System.Windows.Media.Imaging.BitmapImage();
                source.BeginInit();source.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                source.StreamSource=stream;source.EndInit();source.Freeze();return source;
            }
        }
        static int MaskStride(int size){return ((size+31)/32)*4;}

        static void WriteBitmap(BinaryWriter writer,int size,Color color,Action<Graphics,Color> draw)
        {
            int maskStride=MaskStride(size);
            var mask=new byte[size*maskStride];
            writer.Write(40);writer.Write(size);writer.Write(2*size);
            writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(0);
            writer.Write(size*size*4);
            for(int i=0;i<4;i++)writer.Write(0);
            // Supersample alpha, preserving crisp outlines at fractional Windows scales.
            int high=size*4;
            var source=new int[high*high];
            using(var image=new Bitmap(high,high,PixelFormat.Format32bppArgb))
            {
                using(var g=Graphics.FromImage(image))
                {
                    g.Clear(Color.Transparent);
                    g.ScaleTransform(high/32f,high/32f);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    draw(g,color);
                }
                var data=image.LockBits(new Rectangle(0,0,high,high),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(data.Scan0,source,0,source.Length);}
                finally{image.UnlockBits(data);}
            }
            for(int row=0;row<size;row++)
            for(int x=0;x<size;x++)
            {
                int a=0,r=0,g=0,b=0;
                for(int dy=0;dy<4;dy++)
                for(int dx=0;dx<4;dx++)
                {
                    int px=source[((size-1-row)*4+dy)*high+x*4+dx];
                    int weight=(px>>24)&255;
                    a+=weight;
                    r+=weight*((px>>16)&255);g+=weight*((px>>8)&255);b+=weight*(px&255);
                }
                int alpha=(a+8)/16;
                if(alpha==0)
                {
                    writer.Write(0);
                    mask[row*maskStride+x/8]|=(byte)(0x80>>(x%8));
                }
                else
                {
                    writer.Write((byte)(b/a)); writer.Write((byte)(g/a));
                    writer.Write((byte)(r/a)); writer.Write((byte)alpha);
                }
            }
            writer.Write(mask);
        }
    }
}
