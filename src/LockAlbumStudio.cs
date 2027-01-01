using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        CancellationTokenSource albumWork;
        readonly LockAlbumPower albumPower=new LockAlbumPower();
        readonly Stopwatch albumClock=Stopwatch.StartNew();
        string albumLast="",albumStatus="Off. Windows lock settings stay under your control.";
        bool albumRequested;
        DateTime albumCheck;
        string albumFile="";
        TextBlock albumReport;
        Button albumOpen,albumRefresh;

        void DisposeAlbum()
        {
            if(albumWork!=null)albumWork.Cancel();
        }
        void AlbumReport(string status)
        {
            albumStatus=status;
            if(page!=9 || albumReport==null || quitting)return;
            albumReport.Text=status;
            albumRefresh.IsEnabled=o.LockAlbumEnabled && albumWork==null && !o.SyncLock;
            albumOpen.IsEnabled=!test && LockAlbum.CanOpen(Store.Root);
        }
        void RestartAlbum()
        {
            DisposeAlbum();
            albumLast="";
            albumRequested=o.LockAlbumEnabled;
            if(!o.LockAlbumEnabled)AlbumReport("Updates stopped. The last pictures remain in the album.");
            AlbumTick();
        }
        void ToggleAlbum()
        {
            if(test || settingLock)return;
            if(!o.LockAlbumEnabled){
                if(MessageBox.Show(win,"Save pictures of the selected scene in a local slideshow folder? Windows can show them to anyone at the lock screen once you select this folder. Imported files need separate permission. "+
                    "The folder stays after you stop updates."+(o.SyncLock?" This switches off automatic still-picture sync.":""),
                    "Follow the lock scene",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                o.SyncLock=false;
                o.LockAlbumEnabled=true;
                o.LockAlbumImports=false;
            }else{
                o.LockAlbumEnabled=false;
                o.LockAlbumImports=false;
            }
            Save();RestartAlbum();Navigate(9,true);
        }
        void AlbumPanel()
        {
            var toggle=Btn(o.LockAlbumEnabled?"Stop updates":"Follow scene",ToggleAlbum,!o.LockAlbumEnabled);
            var title=Stack(Text("Automatic lock slideshow",16,ink,true),
                Space(Text("Follows the selected scene while VantaGlass runs, even in the tray.",13,mute),0,3));
            var content=Stack(Pair(title,toggle));
            if(o.LockAlbumEnabled){
                var explain=Text("Choose Slideshow in Windows once and add the LockAlbum folder. Videos supply 12 stills and pictures supply three crops. Windows controls timing. Half mode on battery uses six video frames.",13,mute);
                explain.TextWrapping=TextWrapping.Wrap;
                var imports=Btn(o.LockAlbumImports?"Exclude imports":"Allow imports",delegate{
                    if(test)return;
                    if(!o.LockAlbumImports && MessageBox.Show(win,
                        "Allow pictures from all imported local scenes, including future ones, to appear in this lock album? Anyone at this computer may see them. Turning this off stops new imports and leaves the last album in place.",
                        "Include private scenes",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                    o.LockAlbumImports=!o.LockAlbumImports;
                    Save();RestartAlbum();Navigate(9,true);
                });
                content.Children.Add(Space(Pair(Space(explain,0,0,12),imports),0,10));
            }
            albumReport=Text(albumStatus,13,"#FFB8C4");
            albumReport.TextWrapping=TextWrapping.Wrap;
            albumRefresh=Btn("Refresh album",RestartAlbum);
            albumRefresh.IsEnabled=o.LockAlbumEnabled && !o.SyncLock && albumWork==null;
            albumOpen=Btn("Open album",delegate{
                if(test)return;
                if(!LockAlbum.CanOpen(Store.Root)){Say("Refresh to create the local album.");return;}
                Process.Start("explorer.exe","\""+LockAlbum.Folder(Store.Root)+"\"");
            });
            albumOpen.IsEnabled=!test && LockAlbum.CanOpen(Store.Root);
            var settings=Btn("Windows slideshow",delegate{if(!test)Process.Start("ms-settings:lockscreen");});
            content.Children.Add(Space(Pair(Space(albumReport,0,0,12),Row(albumRefresh,Space(albumOpen,7),Space(settings,7))),0,12));
            Body.Children.Add(Space(Box(content),0,0,0,10));
        }
        void AlbumTick()
        {
            if(test || quitting)return;
            if(!o.LockAlbumEnabled || o.SyncLock){
                if(albumLast!="" || albumWork!=null || albumRequested){
                    DisposeAlbum();albumRequested=false;albumLast="";
                    AlbumReport("Updates stopped. The last pictures remain in the album.");
                }
                return;
            }
            var scene=LockScene;
            bool battery=Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
            int count=LockAlbum.Count(scene,o,battery);
            string next=scene.Id+"|"+scene.Media+"|"+count;
            bool ready=albumPower.Ready(battery,albumClock.Elapsed,albumRequested);
            string problem=LockAlbum.Paused(o,battery)?"Paused on battery. Updates resume on AC.":
                !LockAlbum.Allowed(o,scene)?WebScene.IsWeb(scene.FileName)?"Web scenes are excluded. Choose a local scene.":
                    "Imported scene excluded. The previous album stays in place.":null;
            if(problem!=null){
                DisposeAlbum();albumLast="";
                if(albumStatus!=problem)AlbumReport(problem);
                return;
            }
            if(albumWork!=null){
                if(next!=albumLast)DisposeAlbum();
                return;
            }
            if(!ready && !albumRequested)return;
            if(next==albumLast && !albumRequested){
                if(DateTime.UtcNow<albumCheck || scene.BuiltIn)return;
                albumCheck=DateTime.UtcNow.AddMinutes(1);
                try{if(LockAlbum.Key(scene)==albumFile)return;}
                catch(Exception){AlbumReport("Source unavailable. Keeping the last pictures.");return;}
            }
            albumLast=next;
            albumCheck=DateTime.UtcNow.AddMinutes(1);
            bool force=albumRequested;
            albumRequested=false;
            BuildAlbum(scene,count,force);
        }
        async void BuildAlbum(Scene scene,int count,bool force)
        {
            var work=albumWork=new CancellationTokenSource();
            var token=work.Token;
            string root=Store.Root;
            AlbumReport("Preparing "+scene.Name+"…");
            string result=null,file="";
            try{
                int made=await Task.Run(delegate{
                    file=LockAlbum.Key(scene);
                    return LockAlbum.Update(root,scene,count,force,null,token);
                });
                if(!token.IsCancellationRequested)result=made==0?"Album up to date. "+scene.Name+".":
                    made+" pictures ready. Add LockAlbum in Windows Slideshow.";
            }catch(OperationCanceledException){ }
            catch(InvalidDataException e){result=e.Message;}
            catch(Exception){result="Could not refresh the album. Check the source and local folder, then try Refresh album.";}
            CompleteAlbum(work,token,result,file);
        }
        void CompleteAlbum(CancellationTokenSource work,CancellationToken token,string result,string file)
        {
            if(!win.Dispatcher.HasShutdownStarted){
                // Start can be called before Application.Run installs a UI context.
                // Always release the job and refresh its controls on the dispatcher.
                win.Dispatcher.BeginInvoke(new Action(delegate{
                    albumWork=null;
                    if(token.IsCancellationRequested)albumLast="";
                    else albumFile=file;
                    work.Dispose();
                    if(!quitting)AlbumReport(!token.IsCancellationRequested && result!=null?result:albumStatus);
                }),System.Windows.Threading.DispatcherPriority.Normal);
            }else work.Dispose();
        }
    }
}
