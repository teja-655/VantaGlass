using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    internal static class LockAlbumTests
    {
        static void Require(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Lock album - "+label);
        }
        internal static int Run()
        {
            int n=0;
            Action<bool,string> check=(v,label)=>{Require(v,label);n++;};
            var o=new Options();
            var scenes=Store.Library(o);
            check(!o.LockAlbumEnabled && !o.LockAlbumImports && !LockAlbum.Allowed(o,scenes[0]),"opt-in");
            o.LockAlbumEnabled=true;
            check(LockAlbum.Allowed(o,scenes[0]) && LockAlbum.Allowed(o,scenes[2]),"bundled");
            var local=new Scene{FileName="local.png"};
            check(!LockAlbum.Allowed(o,local),"import consent required");
            o.LockAlbumImports=true;
            check(LockAlbum.Allowed(o,local),"imported photo");
            check(!LockAlbum.Allowed(o,new Scene{FileName="example.vgweb"}),"exclude web");
            check(LockAlbum.Count(scenes[0],o,true)==6 && LockAlbum.Count(scenes[0],o,false)==12,"frame budget");
            check(LockAlbum.Count(scenes[2],o,true)==3,"photo budget");
            var power=new LockAlbumPower();
            check(power.Ready(false,TimeSpan.Zero,false),"no initial power delay");
            check(!power.Ready(true,TimeSpan.FromSeconds(1),false) &&
                !power.Ready(false,TimeSpan.FromSeconds(4),false) &&
                !power.Ready(false,TimeSpan.FromSeconds(21),false) &&
                power.Ready(false,TimeSpan.FromSeconds(24),false),"wait for a stable power source");
            check(power.Ready(true,TimeSpan.FromSeconds(25),true),"manual refresh wins");
            check(!LockAlbum.Paused(o,true),"half mode");
            o.Battery="Pause";
            check(LockAlbum.Paused(o,true) && !LockAlbum.Paused(o,false),"battery pause");
            o.Battery="Normal";o.OnlyPlugged=true;
            check(LockAlbum.Paused(o,true) && !LockAlbum.Paused(o,false),"AC only");
            o.SyncLock=true;
            check(!LockAlbum.Allowed(o,local),"mutual exclusion");
            o.Validate();
            check(!o.LockAlbumEnabled,"still sync wins when loading conflicting options");
            var day=new DateTime(2026,1,8,7,0,0);
            check(o.LockId(day,o.Slot(day),null)=="sakura" && o.LockId(day.AddHours(13),o.Slot(day.AddHours(13)),null)=="eclipse","day/night selection");
            o.LockSource="Fixed";o.LockChoice="crossing";
            check(o.LockId(day,"sakura",null)=="crossing","fixed scene");
            return n;
        }
        static string[] Pictures(string dir)
        {
            return Directory.GetFiles(dir,"*.jpg").OrderBy(x=>x).ToArray();
        }
        internal static async Task Media()
        {
            var scenes=Store.Library(new Options());
            string root=Store.Root,folder=LockAlbum.Folder(root);
            if(!Path.GetFileName(root).StartsWith("VantaGlass-media-",StringComparison.Ordinal) ||
                Directory.Exists(folder))throw new InvalidOperationException("Fresh media fixture required.");
            await Task.Run(async delegate{
                var photo=scenes[2];var movie=scenes[0];
                var token=CancellationToken.None;
                int made=await LockAlbum.Update(root,photo,3,false,null,token);
                var stills=Pictures(folder);
                Require(made==3 && stills.Length==3 && LockAlbum.CanOpen(root),"three photo views");
                Require(await LockAlbum.Update(root,photo,3,false,null,token)==0 && Pictures(folder).SequenceEqual(stills),"cache");
                var user=Path.Combine(folder,"Personal.jpg");
                File.WriteAllText(user,"other content");
                bool declined=false;
                try{await LockAlbum.Update(root,photo,3,true,null,token);}
                catch(InvalidDataException){declined=true;}
                Require(declined && File.ReadAllText(user)=="other content" && stills.All(File.Exists),"ignore unknown content");
                File.Delete(user);
                using(var cts=new CancellationTokenSource()){
                    bool cancelled=false;
                    try{await LockAlbum.Update(root,movie,6,false,i=>cts.Cancel(),cts.Token);}
                    catch(OperationCanceledException){cancelled=true;}
                    Require(cancelled && Pictures(folder).SequenceEqual(stills),"cancel before publishing");
                }
                made=await LockAlbum.Update(root,movie,6,false,null,token);
                var files=Pictures(folder);
                Require(made==6 && files.Length==6 && !stills.Any(File.Exists),"atomic scene handoff");
                using(var stream=File.OpenRead(files[0])){
                    var image=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                    Require(image.PixelWidth==1920 && image.PixelHeight==1080,"full HD");
                }
                Require(!File.ReadAllBytes(files[0]).SequenceEqual(File.ReadAllBytes(files[4])),"different video moments");
                Require(await LockAlbum.Update(root,movie,12,false,null,token)==12 && Pictures(folder).Length==12,
                    "rebuild on return to full power");
                Require(await LockAlbum.Update(root,movie,12,false,null,token)==0,"reuse matching video budget");
                Require(await LockAlbum.Update(root,movie,6,false,null,token)==6 && Pictures(folder).Length==6,
                    "rebuild for half speed battery policy");
                files=Pictures(folder);
                Require(await LockAlbum.Update(root,photo,3,false,null,token)==3 && Pictures(folder).Length==3 &&
                    !files.Any(File.Exists),"old pictures retired");
                var edited=Pictures(folder).First();
                File.AppendAllText(edited,"edit");
                declined=false;
                try{await LockAlbum.Update(root,photo,3,true,null,token);}
                catch(InvalidDataException){declined=true;}
                Require(declined && File.Exists(edited),"retain externally edited image");
            });
            Console.WriteLine("PASS Automatic album photo, cache, cancellation, 1080p video, 6/12/6 power changes, return to photo and unknown-file protection.");
        }
    }
}
