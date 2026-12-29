using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Runtime.InteropServices;
using System.Text;

namespace VantaGlass
{
    // One small local shader, compiled from this source only. No files or driver configuration changes.
    internal sealed class ColorGrade:ShaderEffect
    {
        const string Source=@"
sampler2D picture : register(s0);
float4 red : register(c0);
float4 green : register(c1);
float4 blue : register(c2);
float4 detail : register(c3);
float4 main(float2 uv:TEXCOORD) : COLOR0 {
 float4 p=tex2D(picture,uv);
 float3 n=tex2D(picture,uv+float2(detail.x,0)).rgb+tex2D(picture,uv-float2(detail.x,0)).rgb;
 n+=tex2D(picture,uv+float2(0,detail.y)).rgb+tex2D(picture,uv-float2(0,detail.y)).rgb;
 float4 c=float4(p.rgb+detail.z*(4*p.rgb-n),1);
 return float4(saturate(float3(dot(c,red),dot(c,green),dot(c,blue))),p.a);
}";
        [DllImport("d3dcompiler_47.dll",CallingConvention=CallingConvention.StdCall,CharSet=CharSet.Ansi)]
        static extern int D3DCompile(byte[] source,UIntPtr length,string name,IntPtr defines,IntPtr include,string entry,string target,uint flags,uint flags2,out IntPtr result,out IntPtr error);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate IntPtr Pointer(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate UIntPtr Length(IntPtr self);
        static readonly DependencyProperty Input=RegisterPixelShaderSamplerProperty("Input",typeof(ColorGrade),0);
        static DependencyProperty Constant(string name,int ix)
        {return DependencyProperty.Register(name,typeof(Point4D),typeof(ColorGrade),new UIPropertyMetadata(new Point4D(),PixelShaderConstantCallback(ix)));}
        static readonly DependencyProperty Red=Constant("Red",0),Green=Constant("Green",1),Blue=Constant("Blue",2),Detail=Constant("Detail",3);
        static PixelShader shader;
        internal static bool Unsupported;
        internal static PixelShader Load()
        {
            if(shader!=null || Unsupported)return shader;
            IntPtr data=IntPtr.Zero,msg=IntPtr.Zero;
            try{
                var src=Encoding.ASCII.GetBytes(Source);
                int result=D3DCompile(src,new UIntPtr((uint)src.Length),"VantaGlass",IntPtr.Zero,IntPtr.Zero,"main","ps_2_0",0,0,out data,out msg);
                if(result<0)throw new InvalidOperationException();
                IntPtr table=Marshal.ReadIntPtr(data);
                var ptr=(Pointer)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table,3*IntPtr.Size),typeof(Pointer));
                var len=(Length)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table,4*IntPtr.Size),typeof(Length));
                byte[] bytes=new byte[(int)len(data).ToUInt32()];Marshal.Copy(ptr(data),bytes,0,bytes.Length);
                var value=new PixelShader();using(var ms=new MemoryStream(bytes))value.SetStreamSource(ms);
                value.Freeze();shader=value;
            }catch(Exception){Unsupported=true;}
            finally{if(data!=IntPtr.Zero)Marshal.Release(data);if(msg!=IntPtr.Zero)Marshal.Release(msg);}
            return shader;
        }
        ColorGrade(Options o,int w,int h)
        {
            PixelShader=Load();UpdateShaderValue(Input);
            double sat=1+o.Saturation/100d,cont=1+o.Contrast/100d,offset=o.Brightness/100d+.5*(1-cont);
            double a=o.Hue*Math.PI/180,x=Math.Cos(a)*sat,y=Math.Sin(a)*sat;
            var luminance=new[]{.213,.715,.072};
            double[,] sin={{-.213,-.715,.928},{.143,.140,-.283},{-.787,.715,.072}};
            var rows=new[]{Red,Green,Blue};
            for(int i=0;i<3;i++){
                double[] c=new double[3];
                for(int j=0;j<3;j++)c[j]=cont*(luminance[j]*(1-x)+(i==j?x:0)+sin[i,j]*y);
                SetValue(rows[i],new Point4D(c[0],c[1],c[2],offset));UpdateShaderValue(rows[i]);
            }
            SetValue(Detail,new Point4D(1d/Math.Max(w,1),1d/Math.Max(h,1),o.Sharpen/180d,0));UpdateShaderValue(Detail);
        }
        internal static void Apply(FrameworkElement target,Options o,int w,int h)
        {
            if(target==null)return;
            bool color=o.Brightness!=0||o.Contrast!=0||o.Saturation!=0||o.Hue!=0||o.Sharpen!=0;
            target.Effect=color && Load()!=null ? new ColorGrade(o,w,h):null;
            var image=target as Image;var media=target as MediaElement;
            var stretch=o.Fit=="Fit"?Stretch.Uniform:o.Fit=="Center"?Stretch.None:o.Fit=="Stretch"?Stretch.Fill:Stretch.UniformToFill;
            if(image!=null)image.Stretch=stretch;
            if(media!=null)media.Stretch=stretch;
            target.LayoutTransform=o.Rotation==0?Transform.Identity:new RotateTransform(o.Rotation);
        }
    }
}
