using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

namespace VantaGlass
{
    internal static partial class PointerKit
    {
        internal static readonly string[] Names={"Arrow","Link","Text","Precision","Busy","Working","Unavailable","Help","Move","Horizontal","Vertical","Diagonal NW","Diagonal NE","Alternate","Pen","Location","Person"};
        internal static readonly uint[] Ids={32512,32649,32513,32515,32514,32650,32648,32651,32646,32644,32645,32642,32643,32516,32631,32671,32672};
        static readonly int[] HotX={3,12,16,16,16,3,16,3,16,16,16,16,16,16,4,3,3};
        static readonly int[] HotY={2,2,16,16,16,2,16,2,16,16,16,16,16,3,28,2,2};
        static void Marker(Graphics g,Color c,string design,int frame)
        {
            float phase=frame*30;
            using(var p=Stroke(c,1.9f))
            using(var white=Stroke(Pearl,1.5f))
            using(var dark=Stroke(Outline,3.9f))
            using(var fill=new SolidBrush(c)){
                var state=g.Save();g.TranslateTransform(24,8);
                if(design=="Bloom"){
                    g.RotateTransform(phase);
                    for(int i=0;i<5;i++){g.FillEllipse(fill,-1.85f,-6.5f,3.7f,5.5f);g.RotateTransform(72);}
                    g.FillEllipse(Brushes.White,-1.5f,-1.5f,3,3);
                } else if(design=="Pixel"){
                    for(int i=0;i<3;i++)g.FillRectangle(((i+frame/2)%3)==0?Brushes.White:fill,-6+i*4,1-i*3,3.5f,3.5f);
                } else if(design=="Pulse"){
                    g.DrawLines(p,new[]{new PointF(-7,1),new PointF(-3,1),new PointF(-1,-4+(float)Math.Cos(phase*Math.PI/180)*2),new PointF(2,4),new PointF(4,0),new PointF(6,0)});
                } else if(design=="Rune"){
                    g.RotateTransform(phase);
                    g.DrawPolygon(p,new[]{new PointF(0,-6),new PointF(4,0),new PointF(0,6),new PointF(-4,0)});
                    g.FillEllipse(Brushes.White,-1,-1,2,2);
                } else if(design=="Orbit"){
                    g.RotateTransform(phase);
                    g.DrawEllipse(p,-6,-3,12,6);g.FillEllipse(Brushes.White,3,-3,4,4);
                } else if(design=="Blade"){
                    g.RotateTransform(phase);
                    for(int i=0;i<3;i++){g.DrawArc(p,-5,-5,10,10,0,70);g.RotateTransform(120);}
                } else{
                    g.RotateTransform(phase/4);
                    for(int i=0;i<(design=="Frost"?6:4);i++){
                        g.DrawLine(i%2==0?p:white,0,0,0,-6);g.RotateTransform(design=="Frost"?60:90);
                    }
                }
                g.Restore(state);
            }
        }
        static void Shape(Graphics g,Color c,string design,int role,int frame)
        {
            if(role==0 || role==5 || role==7 || role>=15){
                if(design=="Pixel"){
                    Point[] outline={new Point(3,2),new Point(3,25),new Point(8,20),new Point(12,29),new Point(17,27),new Point(13,18),new Point(22,18)};
                    using(var edge=Stroke(Outline,4))g.DrawPolygon(edge,outline);
                    using(var fill=new SolidBrush(c))g.FillPolygon(fill,outline);
                    using(var line=Stroke(Pearl,1.4f))g.DrawPolygon(line,outline);
                }else if(design=="Rune" || design=="Blade" || design=="Frost"){
                    PointF[] tip={new PointF(3,2),new PointF(23,21),new PointF(12,18),new PointF(8,29)};
                    using(var e=Stroke(Outline,4))g.DrawPolygon(e,tip);
                    using(var b=new LinearGradientBrush(new Rectangle(0,0,26,30),Pearl,c,75f))g.FillPolygon(b,tip);
                    using(var light=Stroke(Pearl,1))g.DrawPolygon(light,tip);
                    using(var inset=Stroke(Outline,1))g.DrawLine(inset,6,8,12,18);
                }else Arrow(g,c);
                if(role==0)Marker(g,c,design,frame);
                else if(role==5){using(var p=Stroke(c,2.5f))g.DrawArc(p,17,2,12,12,frame*30,260);}
                else if(role==7) {
                    using(var font=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var b=new SolidBrush(c))g.DrawString("?",font,b,18,-1);
                }else if(role==15){
                    using(var p=Stroke(c,2)){g.DrawEllipse(p,20,2,8,8);g.DrawLines(p,new[]{new Point(20,7),new Point(24,14),new Point(28,7)});}
                }else using(var b=new SolidBrush(c)){g.FillEllipse(b,21,1,6,6);g.FillEllipse(b,18,8,12,6);}
                return;
            }
            if(role==1){Hand(g,c);return;}
            if(role==2){Text(g,c);return;}
            if(role==3){Cross(g,c);return;}
            if(role==4){g.TranslateTransform(16,16);g.RotateTransform(frame*30);g.TranslateTransform(-16,-16);Busy(g,c);return;}
            if(role==6){Blocked(g,c);return;}
            using(var e=Stroke(Outline,4.5f))
            using(var w=Stroke(Pearl,2))
            using(var p=Stroke(c,2.3f)){
                if(role==14){
                    foreach(var pen in new[]{e,w})g.DrawPolygon(pen,new[]{new Point(4,28),new Point(7,19),new Point(23,3),new Point(29,9),new Point(13,25)});
                    g.DrawLine(p,10,21,24,7);return;
                }
                g.TranslateTransform(16,16);
                g.RotateTransform(role==10||role==13?90:role==11?45:role==12?-45:0);
                for(int j=0;j<(role==8?2:1);j++){
                    foreach(var pen in new[]{e,w}){
                        g.DrawLine(pen,-12,0,12,0);
                        g.DrawLines(pen,new[]{new Point(-7,-5),new Point(-12,0),new Point(-7,5)});
                        if(role!=13)g.DrawLines(pen,new[]{new Point(7,-5),new Point(12,0),new Point(7,5)});
                    }
                    g.DrawLine(p,-4,0,4,0);g.RotateTransform(90);
                }
            }
        }
        internal static System.Windows.Media.Imaging.BitmapImage Thumb(string design,string hex,int role,int phase)
        {
            using(var b=new Bitmap(96,96))
            using(var ms=new MemoryStream()){
                using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(3,3);Shape(g,ColorTranslator.FromHtml(hex),design,role,phase);}
                b.Save(ms,ImageFormat.Png);ms.Position=0;
                var img=new System.Windows.Media.Imaging.BitmapImage();img.BeginInit();img.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                img.StreamSource=ms;img.EndInit();img.Freeze();return img;
            }
        }
        static byte[] Frame(int id,int side,string pack,Color tint,int phase)
        {
            using(var ms=new MemoryStream())
            using(var b=new BinaryWriter(ms)){
                b.Write((ushort)0);b.Write((ushort)2);b.Write((ushort)1);
                b.Write((byte)side);b.Write((byte)side);b.Write((ushort)0);
                b.Write((ushort)Math.Round(side*HotX[id]/32d));b.Write((ushort)Math.Round(side*HotY[id]/32d));
                b.Write(40+side*(side*4+MaskStride(side)));b.Write(22);
                WriteBitmap(b,side,tint,(g,c)=>Shape(g,c,pack,id,phase));
                return ms.ToArray();
            }
        }
        static void Four(BinaryWriter writer,string code){writer.Write(Encoding.ASCII.GetBytes(code));}
        internal static byte[] CursorBytes(int id,Options o,string accent)
        {
            var color=ColorTranslator.FromHtml(accent);
            if(!AnimatedRole(id,o))return Frame(id,o.PointerSize,o.PointerPack,color,0);
            using(var ms=new MemoryStream())
            using(var b=new BinaryWriter(ms)){
                Four(b,"RIFF");b.Write(0);Four(b,"ACON");
                Four(b,"anih");b.Write(36);
                foreach(int i in new[]{36,12,12,0,0,0,0,o.PointerSpeed,1})b.Write(i);
                Four(b,"LIST");long field=ms.Position;b.Write(0);Four(b,"fram");
                for(int n=0;n<12;n++){
                    var frame=Frame(id,o.PointerSize,o.PointerPack,color,n);
                    Four(b,"icon");b.Write(frame.Length);b.Write(frame);
                    if(frame.Length%2>0)b.Write((byte)0);
                }
                int sz=(int)ms.Length;ms.Position=4;b.Write(sz-8);ms.Position=field;b.Write(sz-(int)field-4);
                return ms.ToArray();
            }
        }
        static bool AnimatedRole(int id,Options o){return o.Animated&&(id==0||id==4||id==5);}
        internal static string RoleFile(string dir,int id,Options o){return Path.Combine(dir,Names[id]+(AnimatedRole(id,o)?".ani":".cur"));}
        internal static string Pack(string dir,Options o,string accent)
        {
            string path=Path.Combine(dir,"VantaGlass "+o.PointerPack+" "+o.PointerSize+"px "+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(path);
            for(int i=0;i<Names.Length;i++)File.WriteAllBytes(RoleFile(path,i,o),CursorBytes(i,o,accent));
            return path;
        }
    }
}
