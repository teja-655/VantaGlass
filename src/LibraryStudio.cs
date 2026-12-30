using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        string galleryFilter="All",query="";
        bool importing;
        async void Import()
        {
            var dialog=new OpenFileDialog{Title="Choose local wallpapers",Multiselect=true,Filter="Wallpapers|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.mp4;*.m4v;*.wmv;*.mov;*.mkv;*.webm;*.avi"};
            if(dialog.ShowDialog(win)==true)await ImportFiles(dialog.FileNames);
        }
        async Task ImportFiles(string[] paths)
        {
            if(importing)return;
            importing=true;
            int count=o.Imports.Count,skip=0;
            try{
                foreach(string path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
                    if(quitting)break;
                    try{await AddLocal(path);}catch(Exception e){Say(e.Message);skip++;}
                }
                if(o.Imports.Count>count)Say("Added "+(o.Imports.Count-count)+" scene(s). Keep your source files in place."+(skip>0?" Skipped "+skip+".":""));
            }finally{importing=false;}
        }
        async Task AddLocal(string path)
        {
            if(!Store.ValidLocal(path)||!File.Exists(path))throw new InvalidDataException("Choose a supported local image or video.");
            var current=Store.Library(o).FirstOrDefault(x=>String.Equals(x.Media,path,StringComparison.OrdinalIgnoreCase));
            if(current!=null){
                o.Selected=current.Id;query="";galleryFilter="All";Navigate(0);Say("Already in your library.");return;
            }
            bool video=WallpaperEngine.IsVideo(path);
            Say("Reading "+Path.GetFileName(path)+"…");
            string cover=video?await MediaTools.Poster(path):path;
            if(video && !File.Exists(cover)){
                var poster=new OpenFileDialog{Title="Choose a matching poster for "+Path.GetFileName(path),Filter="Pictures|*.jpg;*.jpeg;*.png;*.bmp"};
                if(poster.ShowDialog(win)!=true || !Store.ValidLocal(poster.FileName)){Say("Video import cancelled.");return;}
                cover=poster.FileName;
            }
            var item=new Scene{Id=Guid.NewGuid().ToString("N"),Name=Path.GetFileNameWithoutExtension(path),FileName=path,Cover=cover,
                Tag=video?"Local video":path.EndsWith(".gif",StringComparison.OrdinalIgnoreCase)?"Animated GIF":"Local picture",Accent=Sample(cover)};
            o.Imports.Add(item);o.Selected=item.Id;query="";galleryFilter="All";Save();Navigate(0);Say("Added "+item.Name+".");
        }
        void ToggleItem(List<string> list,string id)
        {
            if(!list.Remove(id))list.Add(id);Save();Navigate(page,true);
        }
        List<Scene> Sorted()
        {
            return Store.Library(o).OrderByDescending(s=>o.Starred.Contains(s.Id))
              .ThenBy(s=>o.Ordering.Contains(s.Id)?o.Ordering.IndexOf(s.Id):int.MaxValue).ToList();
        }
        void GalleryHeader(Scene s)
        {
            var search=Input("Search wallpaper names",query,173,65);
            Action apply=delegate{query=search.Text;Navigate(0,true);};
            search.KeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
                if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;apply();}
            };
            var filters=Row();
            foreach(string f in new[]{"All","Favorites","Pinned","Live","Still"}){
                var b=Btn(f,delegate{galleryFilter=f;query="";Navigate(0,true);},false,f==galleryFilter);
                b.Padding=new Thickness(12,7,12,7);filters.Children.Add(Space(b,0,0,6));
            }
            Body.Children.Add(Space(Pair(filters,Row(search,Space(Btn("Search",apply),6),Space(Btn("Clear",delegate{query="";galleryFilter="All";Navigate(0,true);}),6))),0,1,0,13));
        }
        void GalleryTools(Scene s)
        {
            var controls=Row();
            Action<string,Action> add=(title,run)=>controls.Children.Add(Space(Btn(title,run),0,0,7));
            add(o.Favorites.Contains(s.Id)?"Unfavorite":"Favorite",()=>ToggleItem(o.Favorites,s.Id));
            add(o.Starred.Contains(s.Id)?"Unpin":"Pin",()=>ToggleItem(o.Starred,s.Id));
            add(o.Queue.Contains(s.Id)?"Remove from playlist":"+ Playlist",delegate{ToggleItem(o.Queue,s.Id);if(o.Queue.Count==0)o.Cycle=false;Change();});
            foreach(int index in new[]{-1,1})add(index<0?"Move left":"Move right",delegate{
                var ids=Sorted().Where(x=>o.Starred.Contains(x.Id)==o.Starred.Contains(s.Id)).Select(x=>x.Id).ToList();
                int i=ids.IndexOf(s.Id);if(i+index<0 || i+index>=ids.Count){Say("Already at the edge of this group.");return;}
                ids.RemoveAt(i);ids.Insert(i+index,s.Id);o.Ordering=ids.Concat(o.Ordering.Except(ids)).ToList();Save();Navigate(0,true);
            });
            add("Adjust display",()=>Navigate(11));
            Body.Children.Add(Space(controls,0,0,0,14));
        }
        void PlaylistPage()
        {
            var all=Store.Library(o);
            var banner=Banner(Active,136);banner.Children.Add(Shade());
            string title=o.FolderMode?"Watched folder":o.Cycle?"Rotating playlist":o.ByTheme?"Windows light and dark":"Day and night";
            banner.Children.Add(Space(Stack(Text("CURRENT MODE",11,"#FFA1B3",true),Space(Text(title,24,ink,true),0,4),
                Space(Text((o.FolderMode?folderItems.Files.Count:o.Queue.Count)+" scenes selected   ·   "+o.Interval+" min each",13),0,6)),22));
            Body.Children.Add(Space(banner,0,0,0,11));
            var mode=o.FolderMode?"Folder":o.Cycle?"Playlist":o.ByTheme?"Windows theme":"Schedule";
            Setting("Switch scenes","Choose the source of your wallpaper changes.",
                Choice(new[]{"Schedule","Windows theme","Playlist","Folder"},mode,x=>{
                    o.FolderMode=x=="Folder";
                    if(!o.FolderMode)ResetFolder();
                    else {folderDue=DateTime.UtcNow.AddMinutes(o.Interval);nextScan=DateTime.MinValue;}
                    if(x=="Playlist" && o.Queue.Count==0)o.Queue=all.Where(s=>s.Available).Select(v=>v.Id).ToList();
                    o.Resume();o.Cycle=x=="Playlist"&&o.Queue.Count>0;o.ByTheme=x=="Windows theme";
                    playingItem="";cycleAt=DateTime.Now.AddMinutes(o.Interval);
                }));
            if(o.FolderMode)FolderPanel();
            Setting("Time on each scene","Minutes before advancing to the next wallpaper.",
                Choice(new[]{"1","5","10","15","30","60","120"},o.Interval.ToString(),v=>{o.Interval=int.Parse(v);folderDue=DateTime.UtcNow.AddMinutes(o.Interval);cycleAt=DateTime.Now.AddMinutes(o.Interval);}));
            Toggle("Shuffle","Randomly select the next available scene without consecutive repeats.",o.Shuffle,x=>o.Shuffle=x);
            if(o.FolderMode)return;
            var advance=Btn("Next scene",()=>Advance(1));advance.IsEnabled=o.Cycle;
            Body.Children.Add(Space(Pair(Text("Playlist order",20,ink,true),Row(Btn("Select all",delegate{o.Queue=all.Select(x=>x.Id).ToList();Change();}),
                Space(Btn("Clear",delegate{o.Queue.Clear();o.Cycle=false;playingItem="";Change();}),7),Space(advance,7))),0,5,0,11));
            foreach(var item in all.OrderBy(x=>o.Queue.Contains(x.Id)?o.Queue.IndexOf(x.Id):100000)){
                int idx=o.Queue.IndexOf(item.Id);
                var commands=Row();
                if(idx>=0)foreach(int offset in new[]{-1,1}){
                    var step=Btn(offset<0?"Up":"Down",delegate{o.Queue.RemoveAt(idx);o.Queue.Insert(idx+offset,item.Id);Change();});
                    step.IsEnabled=idx+offset>=0 && idx+offset<o.Queue.Count;commands.Children.Add(Space(step,6));
                }
                commands.Children.Add(Space(Btn(idx<0?"Add":"Remove",delegate{
                    if(idx<0)o.Queue.Add(item.Id);else o.Queue.Remove(item.Id);
                    if(o.Queue.Count==0)o.Cycle=false;Change();
                },idx<0),6));
                var art=new Border{Background=Poster(item),Height=43,Width=74,CornerRadius=new CornerRadius(7)};
                var label=Text((idx>=0?(idx+1).ToString("00")+"     ":"")+item.Name,15,ink,true);label.MaxWidth=375;
                Body.Children.Add(Space(Box(Pair(Row(art,Space(label,14)),commands),panel,12,10),0,0,0,8));
            }
        }
    }
}
