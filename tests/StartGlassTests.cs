using System;
using System.IO;
using System.Runtime.InteropServices;

namespace VantaGlass
{
    internal static class StartGlassTests
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr CreateWindowEx(uint ex,string type,string caption,uint style,
            int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr data);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);

        // Never activate, show, inspect or write a real shell window. Exercise
        // the actual style + alpha APIs against an invisible HWND in this process.
        sealed class Fixture:StartGlassHost
        {
            internal IntPtr Window;
            internal bool Open=true,Recognized=true,RefuseAlpha,RefuseReset,Contrast,RefuseReadback,ChangeAlpha;
            internal string Block,Reason;
            internal int Diagnoses;
            internal bool OwnRenderer;
            internal override bool NeedsSystemGlass(){return OwnRenderer;}
            internal override string Diagnose(IntPtr h){Diagnoses++;return Reason;}
            internal override IntPtr VisibleStart(){return Open?Window:IntPtr.Zero;}
            internal override bool CorrectClass(IntPtr h){return h==Window;}
            internal override bool Visible(IntPtr h){return Open && h==Window;}
            internal override bool IsStart(IntPtr h,uint pid){return h==Window && Recognized;}
            internal override bool HighContrast(){return Contrast;}
            internal override string Conflict(){return Block;}
            internal override void WriteStyle(IntPtr h,uint style)
            {
                if(h!=Window || (RefuseReset && (style&Layered)==0))
                    throw new InvalidOperationException("Fixture write rejected.");
                base.WriteStyle(h,style);
            }
            internal override bool SetAlpha(IntPtr h,byte alpha)
            {
                return h==Window && !RefuseAlpha && base.SetAlpha(h,ChangeAlpha?(byte)231:alpha);
            }
            internal override bool Matches(IntPtr h,byte alpha)
            {
                if(RefuseReadback)throw new InvalidOperationException("Fixture read failed.");
                return base.Matches(h,alpha);
            }
        }

        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(ok,label)=>{
                if(!ok)throw new InvalidOperationException("Start opacity test failed: "+label);
                count++;
            };
            check(StartGlassHost.KnownClass("Windows.UI.Core.CoreWindow") &&
                  StartGlassHost.KnownClass("XamlExplorerHostIslandWindow"),"Start classes");
            check(!StartGlassHost.KnownClass("Shell_TrayWnd") &&
                  !StartGlassHost.KnownClass("Windows.UI.Core.CoreWindow.extra"),"other classes");
            string image=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"SystemApps\Microsoft.Windows.StartMenuExperienceHost_cw5n1h2txyewy\StartMenuExperienceHost.exe");
            check(StartGlassHost.KnownImage(image.ToLowerInvariant()) &&
                  !StartGlassHost.KnownImage(@"C:\Temp\StartMenuExperienceHost.exe") &&
                  !StartGlassHost.KnownImage(image+".old"),"exact Windows image");
            check(StartGlassHost.Incompatible(0,0)==null,"ordinary window");
            check(StartGlassHost.Incompatible(0x00200000,0)==null,"composed Start can try alpha");
            check(StartGlassHost.Incompatible(0x20,0)!=null &&
                  StartGlassHost.Incompatible(0,0x20)!=null &&
                  StartGlassHost.Incompatible(0,0x40)!=null,"incompatible styles");

            var f=new Fixture();
            IntPtr h=f.Window=CreateWindowEx(0,"STATIC","VantaGlass hidden test",0x80000000,
                0,0,400,400,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
            check(h!=IntPtr.Zero,"invisible local window");
            try {
                var real=new StartGlassHost();
                uint pid;
                check(StartGlassHost.WindowThread(h,out pid)!=0 && !real.IsStart(h,pid) && !real.Visible(h),
                    "production rejects the test process and window");
                uint original=StartGlassHost.ReadStyle(h);
                uint layered=original|StartGlassHost.Layered;
                long ms=0;
                using(var g=new StartGlass(f,()=>ms)){
                    g.Preview(74);check(!g.Running,"lower bound");
                    g.Preview(100);check(!g.Running,"upper bound");
                    f.Block="Conflict";
                    check(g.Preview(88)==f.Block && !g.Running,"existing styler");
                    f.Block=null; f.Open=false;
                    g.Preview(88);g.Keep();
                    check(g.Previewing && !g.CanKeep && !g.Applied && g.Seconds==30,"wait for observed Start");
                    ms=30000;g.Tick();
                    check(!g.Running && !g.Verified && StartGlassHost.ReadStyle(h)==original,"no menu timeout");
                    f.Reason="Start is visible but another window has focus.";
                    int before=f.Diagnoses;
                    g.Preview(88);g.Tick();g.Tick();
                    check(g.Status==f.Reason && !g.CanKeep && f.Diagnoses==before+1,
                        "read-only reason is displayed and rate limited");
                    f.Reason=null;ms+=1000;g.Tick();ms+=29000;g.Tick();
                    check(!g.Running && g.Status.Contains("another window") && StartGlassHost.ReadStyle(h)==original,
                        "last refusal survives menu close and trial expiry");
                    f.OwnRenderer=true;f.Reason=StartGlassHost.SystemGlass;
                    check(g.CheckRenderer(),"detect system-managed Start");
                    g.Preview(88);g.Tick();
                    check(!g.Running && !g.CanKeep && g.SystemGlassOnly && StartGlassHost.ReadStyle(h)==original,
                        "offer Windows glass when the compositor owns Start");
                    f.OwnRenderer=false;f.Reason=null;
                    check(!g.CheckRenderer(),"refresh capability when the host changes");
                    f.Open=true;f.Recognized=false;g.Preview(88);g.Tick();
                    check(!g.Verified && !g.Applied && StartGlassHost.ReadStyle(h)==original,"unknown owner");
                    f.Recognized=true;
                    g.Stop();
                    g.Resume(0);check(!g.Running,"ignore invalid saved opacity");
                    f.Block="Conflict";g.Resume(80);check(!g.Running,"conflict blocks resume");f.Block=null;
                    f.Open=false;g.Resume(80);ms+=31000;g.Tick();
                    check(g.Running && !g.Previewing && !g.CanKeep && !g.Applied,"resume waits for Start");
                    f.Open=true;g.Tick();check(g.Applied && real.Matches(h,204),"resume verified Start");
                    f.Open=false;g.Tick();check(g.Running && !g.Applied && StartGlassHost.ReadStyle(h)==original,"resume releases hidden Start");
                    f.Open=true;g.Tick();check(g.Applied && real.Matches(h,204),"repeat opening");
                    g.Stop();g.Preview(88);
                    f.Block="Late conflict";g.Tick();
                    check(!g.Running && g.Status==f.Block && StartGlassHost.ReadStyle(h)==original,"late conflict");
                    f.Block=null;g.Preview(88);g.Tick();
                    check(g.Applied && g.Verified && g.CanKeep && g.Opacity==88 &&
                        StartGlassHost.ReadStyle(h)==layered && real.Matches(h,224),"verified 88% opacity");
                    ms+=29999;g.Tick();check(g.Seconds==1 && g.CanKeep,"last second");
                    ms++;g.Keep();
                    check(!g.Running && StartGlassHost.ReadStyle(h)==original,"Keep cannot bypass expiry");
                    g.Preview(75);g.Tick();
                    check(g.Verified && real.Matches(h,191),"75% opacity");
                    f.Open=false;g.Tick();
                    check(g.CanKeep && !g.Applied && StartGlassHost.ReadStyle(h)==original,"release on menu close");
                    g.Keep();ms+=60000;g.Tick();
                    check(g.Running && !g.Previewing && !g.Applied,"session while closed");
                    f.Open=true;g.Tick();
                    check(g.Applied && real.Matches(h,191),"reapply on reopen");
                    f.WriteStyle(h,layered|0x80); // Simulate an unrelated metadata change.
                    g.Stop();
                    check(!g.Running && StartGlassHost.ReadStyle(h)==(original|0x80),"preserve unrelated style");
                    f.WriteStyle(h,original);
                    f.RefuseAlpha=true;g.Preview(90);g.Tick();
                    check(!g.Running && !g.Verified && StartGlassHost.ReadStyle(h)==original,"failed alpha rollback");
                    f.RefuseAlpha=false;f.RefuseReadback=true;g.Preview(90);g.Tick();
                    check(!g.Running && !g.Verified && StartGlassHost.ReadStyle(h)==original,"failed readback rollback");
                    f.RefuseReadback=false;g.Preview(99);g.Tick();
                    check(g.Applied && real.Matches(h,252),"99% opacity");
                    f.Contrast=true;g.Tick();
                    check(!g.Running && StartGlassHost.ReadStyle(h)==original,"accessibility change");
                    f.Contrast=false;g.Preview(80);g.Tick();
                    f.RefuseReset=true;g.Stop();
                    check(g.Running && !g.CanKeep && g.Status.Contains("Stop"),"failed restore retained");
                    f.RefuseReset=false;g.Tick();
                    check(!g.Running && StartGlassHost.ReadStyle(h)==original,"restore retry");
                    g.Preview(88);g.Tick();f.RefuseReadback=true;g.Stop();
                    check(g.Running && real.Matches(h,224),"unverified reset retains ownership");
                    f.RefuseReadback=false;g.Tick();
                    check(!g.Running && StartGlassHost.ReadStyle(h)==original,"reset after read recovery");
                    f.ChangeAlpha=true;g.Preview(88);g.Tick();
                    check(!g.Running && !g.Verified && real.Matches(h,231),"conflict on first read");
                    f.ChangeAlpha=false;f.WriteStyle(h,original);
                    g.Preview(88);g.Tick();check(f.SetAlpha(h,232),"simulate concurrent change");
                    g.Tick();
                    check(!g.Running && real.Matches(h,232),"respect another writer");
                    g.Preview(88);g.Tick();
                    check(!g.Running && !g.Verified && real.Matches(h,232),"refuse pre-layered");
                    f.WriteStyle(h,original);
                    g.Preview(90);g.Tick();
                    check(g.Verified && g.Applied,"dispose fixture armed");
                }
                check(StartGlassHost.ReadStyle(h)==original,"dispose restores style");
            }
            finally { DestroyWindow(h); }
            var local=new Options{SavedStartOpacity=80};
            local.Validate();
            check(local.SavedStartOpacity==80,"valid remembered preference");
            check(!Look.Capture(local).Encode().Contains("SavedStartOpacity"),"Start choice stays local");
            foreach(int invalid in new[]{-1,74,100}){
                local.SavedStartOpacity=invalid;local.Validate();
                check(local.SavedStartOpacity==0,"invalid preference "+invalid);
            }
            string previous=Store.Root;
            string temp=Path.Combine(Path.GetTempPath(),"VantaGlass-start-"+Guid.NewGuid().ToString("N"));
            try{
                Store.Root=temp;
                Store.Save(new Options{SavedStartOpacity=88});
                check(Store.Load().SavedStartOpacity==88,"saved Start survives restart");
                Store.Save(new Options());
                check(Store.Load().SavedStartOpacity==0,"forget survives restart");
            }finally{
                Store.Root=previous;
                if(Directory.Exists(temp)){
                    File.Delete(Path.Combine(temp,"settings.json"));
                    File.Delete(Path.Combine(temp,"settings.json.bak"));
                    Directory.Delete(temp);
                }
            }
            return count;
        }
    }
}
