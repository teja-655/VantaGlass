using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ShapeRegion=VantaGlass.TaskbarShapeSystem.Region;
using Bounds=VantaGlass.TaskbarShapeSystem.Rect;

namespace VantaGlass
{
    // This suite creates hidden windows in the test process. All discovery, layout and
    // competing-editor checks are local doubles. Region writes use real Win32 and GDI.
    internal static class NativeTaskbarShapeTests
    {
        [DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr r,int x,int y);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr r);
        sealed class Windows:TaskbarShapeSystem
        {
            internal readonly Dictionary<IntPtr,uint> Bars=new Dictionary<IntPtr,uint>();
            internal bool Hidden,Busy,Auto,BlockRestore,Restarted;
            internal string Block;
            internal int ExtraWidth,Writes,Slide;
            internal IntPtr BlockApply;
            internal override string Conflict(bool bar){return Block;}
            internal override bool AutoHide(){return Auto;}
            internal override bool Ready(IntPtr h){return !Busy;}
            internal override Dictionary<IntPtr,uint> Taskbars(){return Bars;}
            internal override long Identity(IntPtr h,uint owner){return base.Identity(h,owner)+(Restarted?1:0);}
            internal override TaskbarShapeWindow Layout(IntPtr h,bool auto)
            {
                if(Hidden)return null;
                if(auto)return AutoLayout(new Bounds{T=720+Slide,R=1024+ExtraWidth,B=768+Slide},
                    new[]{new Bounds{R=1024,B=768}},96);
                return new TaskbarShapeWindow{Top=720,Width=1024+ExtraWidth,Height=48,Dpi=96,Edge=3};
            }
            internal override bool WriteRegion(TaskbarShapeWindow w,ShapeRegion target)
            {
                // Even a corrupt recovery record must never cause writes to the user's shell.
                if(!Bars.ContainsKey(w.Hwnd) || Form.FromHandle(w.Hwnd)==null)throw new Exception("Foreign test handle");
                if(target==ShapeRegion.OurShape?w.Hwnd==BlockApply:BlockRestore)return false;
                Writes++;
                return base.WriteRegion(w,target);
            }
        }
        static Form TestBar()
        {
            return new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,ClientSize=new Size(1024,48)};
        }
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception("Taskbar shape - "+name);count++;};
            check(TaskbarShapeSystem.Edge(-1920,1032,0,1080,-1920,0,0,1080)==3,"secondary monitor");
            check(TaskbarShapeSystem.Edge(0,0,1920,48,0,0,1920,1080)==1,"top");
            check(TaskbarShapeSystem.Edge(0,0,48,1080,0,0,1920,1080)==0,"left");
            check(TaskbarShapeSystem.Edge(1872,0,1920,1080,0,0,1920,1080)==2,"right");
            check(TaskbarShapeSystem.Edge(2,1032,1800,1080,0,0,1920,1080)<0,"partial width");
            check(TaskbarShapeSystem.Edge(0,1078,1920,1126,0,0,1920,1080)<0,"sliding out");
            var screen=new Bounds{R=1920,B=1080};
            var above=new Bounds{T=-1080,R=1920};
            var left=new Bounds{L=-1920,B=1080};
            var screens=new[]{screen};
            var bottom=TaskbarShapeSystem.AutoLayout(new Bounds{T=1032,R=1920,B=1080},screens,96);
            check(bottom!=null && bottom.Edge==3 && bottom.Auto,"auto-hide edge while revealed");
            foreach(int slide in new[]{1,24,46,47,48})
                check(bottom.Matches(TaskbarShapeSystem.AutoLayout(new Bounds{T=1032+slide,R=1920,B=1080+slide},screens,96)),
                    "auto-hide movement by "+slide+" px");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{T=-46,R=1920,B=2},screens,96).Top==0,"auto-hide top");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{L=-46,R=2,B=1080},screens,96).Left==0,"auto-hide left");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{L=1918,R=1966,B=1080},screens,96).Left==1872,"auto-hide right");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{L=-1920,T=1078,B=1126},new[]{left,screen},96).Edge==3,"auto-hide secondary");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{T=-46,R=1920,B=2},new[]{screen,above},96)==null,"ambiguous shared edge");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{T=500,R=1920,B=548},screens,96)==null,"floating");
            check(TaskbarShapeSystem.AutoLayout(new Bounds{T=1088,R=1920,B=1136},screens,96)==null,"away from dock");
            foreach(string style in NativeTaskbarShape.Styles)
            foreach(int dpi in new[]{96,144,192}){
                for(int side=0;side<4;side++){
                    int depth=dpi/2;
                    bool horizontal=side%2!=0;
                    var w=new TaskbarShapeWindow{Handle=1,Owner=1,Started=1,Style=style,Dpi=dpi,Edge=side,
                        Width=horizontal?1024:depth,Height=horizontal?depth:1024};
                    IntPtr r=TaskbarShapeSystem.Shape(w);
                    try{
                        bool safe=true;
                        for(int i=0;i<1024;i++){
                            int boundary=side==0||side==1?0:depth-1;
                            if(!PtInRegion(r,horizontal?i:boundary,horizontal?boundary:i) ||
                               !PtInRegion(r,horizontal?i:depth/2,horizontal?depth/2:i)){safe=false;break;}
                        }
                        int inner=side==0 || side==1?depth-1:0;
                        check(safe && !PtInRegion(r,horizontal?0:inner,horizontal?inner:0) &&
                            !PtInRegion(r,horizontal?1023:inner,horizontal?inner:1023) &&
                            PtInRegion(r,horizontal?512:inner,horizontal?inner:512),
                            style+" preserves screen edge and button centers, side "+side+" DPI "+dpi);
                    }finally{DeleteObject(r);}
                    w.Auto=true;
                    r=TaskbarShapeSystem.Shape(w);
                    try{
                        int strip=(dpi*4+95)/96;
                        bool safe=true;
                        for(int d=0;d<depth;d++){
                            if(d>=strip && d<depth*2/5)continue;
                            int pos=side==0 || side==1?depth-1-d:d;
                            for(int i=0;i<1024;i++){
                                if(!PtInRegion(r,horizontal?i:pos,horizontal?pos:i)){safe=false;break;}
                            }
                        }
                        int cut=side==0 || side==1?depth-1-strip:strip;
                        check(safe && !PtInRegion(r,horizontal?0:cut,horizontal?cut:0) &&
                            !PtInRegion(r,horizontal?1023:cut,horizontal?cut:1023) &&
                            PtInRegion(r,horizontal?512:cut,horizontal?cut:512),
                            style+" preserves auto-hide strip and outer band, side "+side+" DPI "+dpi);
                    }finally{DeleteObject(r);}
                }
            }

            string root=Path.Combine(Path.GetTempPath(),"vg-shape-"+Guid.NewGuid().ToString("N"));
            string journal=Path.Combine(root,"taskbar-shape-undo.json");
            Directory.CreateDirectory(root);
            try{
                using(var first=TestBar())
                using(var second=TestBar())
                using(var process=Process.GetCurrentProcess()){
                    var api=new Windows();
                    uint pid=(uint)process.Id;
                    api.Bars.Add(first.Handle,pid);
                    var sample=api.Layout(first.Handle);
                    sample.Handle=first.Handle.ToInt64();sample.Owner=pid;sample.Started=api.Identity(first.Handle,pid);
                    using(var engine=new NativeTaskbarShape(api,root)){
                        check(engine.Recover()==null && !engine.Active && engine.Current=="Windows","empty launch");
                        api.Auto=true;api.Hidden=true;
                        check(engine.Apply("Soft").Contains("Reveal"),"collapsed auto-hide guidance");
                        api.Auto=false;api.Hidden=false;
                        api.Block="Conflicting editor";engine.Apply("Soft");api.Block=null;
                        api.Busy=true;engine.Apply("Soft");api.Busy=false;
                        api.Hidden=true;engine.Apply("Soft");api.Hidden=false;
                        api.ExtraWidth=-990;engine.Apply("Soft");api.ExtraWidth=0;
                        engine.Apply("Unknown");
                        check(!engine.Active && api.Writes==0 && !File.Exists(journal),"preflight blocks before writing");
                        foreach(string style in NativeTaskbarShape.Styles){
                            sample.Style=style;
                            string result=engine.Apply(style);
                            check(engine.Active && engine.Current==style && File.Exists(journal) &&
                                api.ReadRegion(sample)==ShapeRegion.OurShape && engine.Tick()==null,"install "+style+" - "+result);
                            engine.Restore();
                            check(!engine.Active && !File.Exists(journal) && api.ReadRegion(sample)==ShapeRegion.None,"remove "+style);
                        }
                        check(api.WriteRegion(sample,ShapeRegion.Full),"set explicit full rectangle");
                        api.Auto=true;api.Slide=46;sample.Auto=true;sample.Style="Capsule";
                        string message=engine.Apply(sample.Style);
                        check(message.Contains("side notches") && engine.Applied && api.ReadRegion(sample)==ShapeRegion.OurShape,
                            "apply on auto-hidden taskbar");
                        int beforeReveal=api.Writes;
                        foreach(int slide in new[]{23,0,27,46}){
                            api.Slide=slide;
                            check(engine.Tick()==null && engine.Applied && api.Writes==beforeReveal,"show/hide without reapplying");
                        }
                        engine.Restore();
                        check(!engine.Active && api.ReadRegion(sample)==ShapeRegion.Full,"restore while hidden");
                        engine.Apply(sample.Style);api.Slide=0;
                        using(var restart=new NativeTaskbarShape(api,root)){
                            check(restart.Recover()!=null && !restart.Active && api.ReadRegion(sample)==ShapeRegion.Full,
                                "recover auto-hidden shape while revealed");
                        }
                        engine.Restore();
                        engine.Apply(sample.Style);api.Auto=false;sample.Auto=false;
                        check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.Full,
                            "turning auto-hide off releases notches");
                        engine.Apply("Rounded");
                        api.Auto=true;check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.Full,
                            "auto-hide restores explicit starting rectangle");api.Auto=false;
                        engine.Apply("Rounded");api.ExtraWidth=32;
                        check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.None,
                            "resizing clears stale clip");api.ExtraWidth=0;
                        sample.Style="Bevel";api.WriteRegion(sample,ShapeRegion.OurShape);
                        int writes=api.Writes;
                        engine.Apply("Soft");
                        check(!engine.Active && api.Writes==writes && api.ReadRegion(sample)==ShapeRegion.OurShape,"respect existing region");
                        api.WriteRegion(sample,ShapeRegion.None);
                        engine.Apply("Rounded");
                        api.WriteRegion(sample,ShapeRegion.OurShape);
                        check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.OurShape,"external edits win");
                        api.WriteRegion(sample,ShapeRegion.None);
                        engine.Apply("Bevel");api.Bars[first.Handle]=pid+1;
                        check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.OurShape,"changed owner");
                        api.Bars[first.Handle]=pid;api.WriteRegion(sample,ShapeRegion.None);
                        engine.Apply("Bevel");api.Restarted=true;
                        check(engine.Tick()!=null && !engine.Active && api.ReadRegion(sample)==ShapeRegion.OurShape,"reused PID");
                        api.Restarted=false;api.WriteRegion(sample,ShapeRegion.None);
                        engine.Apply("Bevel");api.Bars.Clear();
                        check(engine.Tick()!=null && engine.Active && File.Exists(journal) &&
                            api.ReadRegion(sample)==ShapeRegion.OurShape,"temporary shell discovery failure keeps undo");
                        api.Bars.Add(first.Handle,pid);engine.Restore();
                        check(!engine.Active && api.ReadRegion(sample)==ShapeRegion.None,"retry after shell returns");
                        engine.Apply("Bevel");api.Busy=true;
                        check(engine.Tick()!=null && engine.Active && File.Exists(journal) &&
                            api.ReadRegion(sample)==ShapeRegion.OurShape,"busy shell keeps undo");
                        api.Busy=false;engine.Restore();
                        check(!engine.Active && api.ReadRegion(sample)==ShapeRegion.None,"retry when shell responds");
                        engine.Apply("Rounded");engine.Apply("Bevel");
                        check(engine.Active && api.ReadRegion(sample)==ShapeRegion.OurShape,"switch styles without stacking");
                        engine.Restore();
                        check(!engine.Active && api.ReadRegion(sample)==ShapeRegion.None,"second style restores original");
                        api.Bars.Add(second.Handle,pid);api.BlockApply=second.Handle;
                        engine.Apply("Rounded");
                        check(!engine.Active && !File.Exists(journal) && api.ReadRegion(sample)==ShapeRegion.None,"rollback after secondary failure");
                        api.BlockApply=IntPtr.Zero;
                        engine.Apply("Rounded");
                        check(engine.Active && engine.Tick()==null,"both bars installed");
                        api.BlockRestore=true;engine.Restore();
                        check(engine.Active && File.Exists(journal),"failed undo retained");
                        api.BlockRestore=false;engine.Restore();
                        check(!engine.Active && !File.Exists(journal),"undo retry");
                        engine.Apply("Soft");
                        using(var restart=new NativeTaskbarShape(api,root)){
                            restart.Apply("Bevel");
                            check(!restart.Active,"pending recovery blocks a second apply");
                            string result=restart.Recover();
                            check(result!=null && !restart.Active && !File.Exists(journal) && api.ReadRegion(sample)==ShapeRegion.None,
                                "recover after interruption - "+result);
                        }
                        engine.Restore();
                        File.WriteAllText(journal,"[{\"Style\":\"Odd\"}]");
                        writes=api.Writes;
                        check(engine.Recover()!=null && api.Writes==writes && File.Exists(journal) && !engine.Active,"reject malformed state");
                        File.Delete(journal);
                        engine.Apply("Capsule");
                    }
                    check(api.ReadRegion(sample)==ShapeRegion.None && !File.Exists(journal),"dispose releases taskbars");
                    check(!first.Visible && !second.Visible,"both test windows stayed hidden");
                }
            }finally{
                if(File.Exists(journal))File.Delete(journal);
                Directory.Delete(root);
            }
            return count;
        }
    }
}
