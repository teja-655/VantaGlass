using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// A file-only, video-only Windows Media Foundation writer. Input is top-down BT.709 NV12.
sealed class NightEncoder : IDisposable {
    [ComImport,Guid("3137F1CD-FE5E-4805-A5D8-FB477448CB3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Sink {
        void AddStream(Media mt,out int index);
        void SetInputMediaType(int id,Media mt,IntPtr parameters);
        void BeginWriting();
        void WriteSample(int id,Sample sample);
        void SendStreamTick(); void PlaceMarker(); void NotifyEndOfSegment(); void Flush();
        void Finish();
    }
    [ComImport,Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Media {
        void Item();void TypeOf();void CompareItem();void Compare();void U32();void U64();void Dbl();void Id();void Length();
        void Str();void GetStr();void BlobSize();void Blob();void GetBlob();void Unknown();void SetItem();void Del();void Clear();
        void SetU32([In,MarshalAs(UnmanagedType.LPStruct)] Guid k,int v);
        void SetU64([In,MarshalAs(UnmanagedType.LPStruct)] Guid k,long v);
        void SetDouble();
        void SetGuid([In,MarshalAs(UnmanagedType.LPStruct)] Guid k,[In,MarshalAs(UnmanagedType.LPStruct)] Guid v);
    }
    [ComImport,Guid("045FA593-8799-42B8-BC8D-8968C6453507"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface BufferMF {
        void Lock(out IntPtr ptr,out int max,out int size);
        void Unlock();void Length();void SetCurrentLength(int length);void GetMaxLength();
    }
    [ComImport,Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Sample {
        void A1();void A2();void A3();void A4();void A5();void A6();void A7();void A8();void A9();void A10();
        void A11();void A12();void A13();void A14();void A15();void A16();void A17();void A18();void A19();void A20();
        void A21();void A22();void A23();void A24();void A25();void A26();void A27();void A28();void A29();void A30();
        void Flags();void SetFlags();void Time();void SetSampleTime(long t);void Duration();void SetSampleDuration(long t);
        void Count();void Index();void ConvertToContiguousBuffer();void AddBuffer(BufferMF buf);
    }
    [DllImport("mfplat.dll")]static extern int MFStartup(int version,int flags);
    [DllImport("mfplat.dll")]static extern int MFShutdown();
    [DllImport("mfplat.dll")]static extern int MFCreateMediaType(out Media t);
    [DllImport("mfplat.dll")]static extern int MFCreateSample(out Sample s);
    [DllImport("mfplat.dll")]static extern int MFCreateMemoryBuffer(int n,out BufferMF b);
    [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int MFCreateSinkWriterFromURL(string url,IntPtr stream,IntPtr options,out Sink sink);
    static void OK(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
    static long Pair(int a,int b){return ((long)a<<32)|(uint)b;}
    Media Format(bool h264) {
        Media m;OK(MFCreateMediaType(out m));
        m.SetGuid(new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"),new Guid("73646976-0000-0010-8000-00aa00389b71"));
        m.SetGuid(new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),new Guid((h264?"34363248":"3231564e")+"-0000-0010-8000-00aa00389b71"));
        m.SetU64(new Guid("1652c33d-d6b2-4012-b834-72030849a37d"),Pair(width,height));
        m.SetU64(new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"),Pair(fps,1));
        m.SetU64(new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"),Pair(1,1));
        m.SetU32(new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd"),2);
        m.SetU32(new Guid("3e23d450-2c75-4d25-a00e-b91670d12327"),1);
        m.SetU32(new Guid("c21b8ee5-b956-4071-8daf-325edf5cab11"),2);
        m.SetU32(new Guid("dbfbe4d7-0740-4ee0-8192-850ab0e21935"),2);
        m.SetU32(new Guid("5fb0fce9-be5c-4935-a811-ec838f8eed93"),5);
        if(h264)m.SetU32(new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e"),3800000);
        return m;
    }
    readonly int width,height,fps;
    Sink sink;int id,number;
    byte[] frame;
    int[] current,previous;
    public NightEncoder(string path,int w,int h,int rate){
        if(File.Exists(path))throw new IOException("Choose a new output file.");
        width=w;height=h;fps=rate;
        frame=new byte[w*h*3/2];current=new int[w*h];previous=new int[w*h];
        OK(MFStartup(0x20070,0));OK(MFCreateSinkWriterFromURL(Path.GetFullPath(path),IntPtr.Zero,IntPtr.Zero,out sink));
        Media output=Format(true),input=Format(false);
        sink.AddStream(output,out id);sink.SetInputMediaType(id,input,IntPtr.Zero);sink.BeginWriting();
        Marshal.ReleaseComObject(output);Marshal.ReleaseComObject(input);
    }
    static byte Luma(int c) {
        int r=c>>16&255,g=c>>8&255,b=c&255;
        return (byte)(16+((11966*r+40254*g+4064*b+32768)>>16));
    }
    void ConvertFrame(Bitmap bmp){
        var data=bmp.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            if(data.Stride!=width*4)throw new InvalidDataException();
            Marshal.Copy(data.Scan0,current,0,current.Length);
        }finally{bmp.UnlockBits(data);}
        int uv=width*height;
        for(int y=0;y<height;y+=2){
            int i=y*width;
            for(int x=0;x<width;x+=2,i+=2,uv+=2){
                int j=i+width;
                int a=current[i],b=current[i+1],c=current[j],d=current[j+1];
                if(a==previous[i] && b==previous[i+1] && c==previous[j] && d==previous[j+1] && number>0)continue;
                frame[i]=Luma(a);frame[i+1]=Luma(b);frame[j]=Luma(c);frame[j+1]=Luma(d);
                int red=(a>>16&255)+(b>>16&255)+(c>>16&255)+(d>>16&255);
                int green=(a>>8&255)+(b>>8&255)+(c>>8&255)+(d>>8&255);
                int blue=(a&255)+(b&255)+(c&255)+(d&255);
                frame[uv]=(byte)(128+((-6596*red-22188*green+28784*blue+131072)>>18));
                frame[uv+1]=(byte)(128+((28784*red-26145*green-2639*blue+131072)>>18));
            }
        }
        int[] swap=previous;previous=current;current=swap;
    }
    public void Write(Bitmap bmp){
        ConvertFrame(bmp);
        BufferMF buf;Sample sample;
        OK(MFCreateMemoryBuffer(frame.Length,out buf));
        OK(MFCreateSample(out sample));
        try{
            IntPtr ptr;int max,size;
            buf.Lock(out ptr,out max,out size);
            try{if(max<frame.Length)throw new InvalidDataException();Marshal.Copy(frame,0,ptr,frame.Length);}finally{buf.Unlock();}
            buf.SetCurrentLength(frame.Length);
            sample.AddBuffer(buf);sample.SetSampleTime(number*10000000L/fps);sample.SetSampleDuration(10000000L/fps);
            sink.WriteSample(id,sample);number++;
        }finally{Marshal.ReleaseComObject(sample);Marshal.ReleaseComObject(buf);}
    }
    public void Dispose(){
        if(sink!=null){try{sink.Finish();}finally{Marshal.ReleaseComObject(sink);sink=null;MFShutdown();}}
    }
}
