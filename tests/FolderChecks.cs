using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace VantaGlass
{
    internal static class FolderChecks
    {
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(ok,note)=>{
                if(!ok)throw new InvalidOperationException("Folder rotation: "+note);
                count++;
            };
            string folder=Path.Combine(Path.GetTempPath(),"VantaGlass-folders-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string[] names={"A.png","b.mp4","b.jpg","D.gif","e.txt","z.png","Nested\\ignored.jpg","Nested\\b.jpg","Nested\\deep\\D.mp4","Nested\\deep\\D.png","Hidden\\private.jpg"};
            try{
                check(FolderIndex.Canonical(@"\\host\share")=="" && FolderIndex.Canonical(@"C:\")=="" &&
                    FolderIndex.Canonical(@"C:\Folder\..")=="" && FolderIndex.Canonical("relative")=="" &&
                    FolderIndex.Canonical(@"\\?\C:\Pictures")=="","reject nonlocal and root paths");
                check(FolderIndex.Read(folder,"All media").Files.Count==0,"empty");
                Directory.CreateDirectory(Path.Combine(folder,"Nested","deep"));
                Directory.CreateDirectory(Path.Combine(folder,"Hidden"));
                File.SetAttributes(Path.Combine(folder,"Hidden"),FileAttributes.Hidden);
                foreach(var name in names)File.WriteAllText(Path.Combine(folder,name),name=="z.png"?"":"test");
                var all=FolderIndex.Read(folder,"All media");
                check(all.Files.Count==3 && all.Problem=="","include top level only");
                check(!new Options().IncludeSubfolders,"subfolders are opt-in");
                foreach(var unsafeFlag in new[]{FileAttributes.Hidden,FileAttributes.System,FileAttributes.Offline,FileAttributes.ReparsePoint})
                    check(FolderIndex.Skip(FileAttributes.Directory | unsafeFlag),"skip unsafe directory");
                var nested=FolderIndex.Read(folder,"All media",true);
                check(nested.Files.Count==6 && nested.Find(Path.Combine(folder,"Nested","ignored.jpg"))>=0 &&
                    nested.Find(Path.Combine(folder,"Hidden","private.jpg"))==-1,"include nested files and skip hidden directories");
                check(nested.Find(Path.Combine(folder,"Nested","b.jpg"))>=0 && nested.Find(Path.Combine(folder,"D.gif"))>=0,
                    "sidecar in another directory is a separate scene");
                check(nested.Files.Single(x=>x.Path.EndsWith("D.mp4")).Poster==Path.Combine(folder,"Nested","deep","D.png"),
                    "poster stays within its directory");
                check(FolderIndex.Read(folder,"Images",true).Files.Count==6 &&
                    FolderIndex.Read(folder,"Videos",true).Files.Count==2,"subfolder filtering");
                var singleDir=FolderIndex.Read(folder,"All media",true,null,1);
                check(singleDir.Limited && singleDir.Files.Count==3,"enforce directory budget");
                var onlyOne=FolderIndex.Read(folder,"All media",true,null,256,1);
                check(onlyOne.Limited && onlyOne.Files.Count<=1,"enforce total entry budget");
                check(FolderIndex.Read(folder,"All media",true,()=>true).Files.Count==0,"stop a superseded scan");
                check(all.Files.Select(x=>Path.GetFileName(x.Path)).SequenceEqual(new[]{"A.png","b.mp4","D.gif"}),"stable ordering");
                check(all.Files[1].Poster==Path.Combine(folder,"b.jpg"),"matching poster");
                check(all.Matches(FolderIndex.Read(folder,"All media")),"unchanged scan");
                check(FolderIndex.Read(folder,"Images").Files.Count==3,"image filter");
                check(FolderIndex.Read(folder,"Videos").Files.Count==1,"video filter");
                var scene=all.Files[1].Create();
                check(scene.Video && scene.Available && scene.Poster==all.Files[1].Poster && !scene.BuiltIn,"runtime scene");
                check(all.Find(Path.Combine(folder,"B.MP4"))==1,"case insensitive");
                check(all.Step(2,1,false,null)==0 && all.Step(0,-1,false,null)==2,"wrap");
                var rand=new Random(40);
                for(int i=0;i<6;i++)check(all.Step(i%3,0,true,rand)!=i%3,"shuffle without repeats");
                File.AppendAllText(Path.Combine(folder,"A.png"),"changed");
                check(!all.Matches(FolderIndex.Read(folder,"All media")),"file replaced");
                File.Delete(Path.Combine(folder,"b.jpg"));
                check(FolderIndex.Read(folder,"Videos").Files.Single().Poster==Path.Combine(Store.Media,"Sakura-Crossing.png"),"poster fallback");
                File.Delete(Path.Combine(folder,"b.mp4"));
                check(FolderIndex.Read(folder,"Videos").Problem!="","removed last video");
                File.WriteAllText(Path.Combine(folder,"z.png"),"new");
                check(FolderIndex.Read(folder,"Images").Files.Count==3,"file added");
                var o=new Options{Cycle=true,ByTheme=true,FolderMode=true,WallpaperFolder=folder,FolderFilter="Videos",IncludeSubfolders=true};
                var j=new JavaScriptSerializer();o=j.Deserialize<Options>(j.Serialize(o));o.Validate();
                check(o.FolderMode && !o.ByTheme && !o.Cycle && o.WallpaperFolder==folder && o.FolderFilter=="Videos" && o.IncludeSubfolders,"saved source");
                check(!Look.Capture(o).Encode().Contains("VantaGlass-folders-"),"path excluded from look");
                check(!FolderIndex.Hold(o,true,false,false,false) && FolderIndex.Hold(o,true,false,true,false) &&
                    FolderIndex.Hold(o,false,true,false,false) && FolderIndex.Hold(o,false,false,false,true),"pause conditions");
                o.OnlyPlugged=true;check(FolderIndex.Hold(o,true,false,false,false),"AC only");
                o.OnlyPlugged=false;o.Battery="Pause";check(FolderIndex.Hold(o,true,false,false,false),"battery pause");
                var schedule=new Options{Day="sakura",Night="eclipse",StartDay=420,StartNight=1200,Weekends=false,FolderMode=true,LockSource="Follow"};
                var morning=new DateTime(2026,1,5,7,0,0);
                check(schedule.LockId(morning.AddSeconds(-1),"single","single")=="eclipse" && schedule.LockId(morning,"single","single")=="sakura","folder lock at day boundary");
                check(schedule.LockId(morning.AddHours(13),"single","single")=="eclipse","single-file lock at night boundary");
                check(schedule.LockId(morning,"override","single")=="override","temporary override still follows");
                schedule.LockSource="Fixed";schedule.LockChoice="eclipse";
                check(schedule.LockId(morning,"single","single")=="eclipse","fixed lock with folder rotation");
                o.FolderFilter=null;o.WallpaperFolder="relative";o.Validate();
                check(!o.FolderMode && !o.IncludeSubfolders && o.WallpaperFolder=="" && o.FolderFilter=="All media","invalid settings");
            }
            finally{
                foreach(var name in names)File.Delete(Path.Combine(folder,name));
                if(Directory.Exists(Path.Combine(folder,"Hidden")))Directory.Delete(Path.Combine(folder,"Hidden"));
                if(Directory.Exists(Path.Combine(folder,"Nested","deep")))Directory.Delete(Path.Combine(folder,"Nested","deep"));
                if(Directory.Exists(Path.Combine(folder,"Nested")))Directory.Delete(Path.Combine(folder,"Nested"));
                Directory.Delete(folder);
            }
            return count;
        }
    }
}
