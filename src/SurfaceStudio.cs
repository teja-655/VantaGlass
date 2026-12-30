using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        readonly SurfaceHost surfaces=new SurfaceHost();
        SurfaceLook draft;
        string surfaceTab="Taskbar";
        DateTime surfaceUntil;
        TextBlock surfaceStatus,surfaceHistory;
        Grid surfaceSample;
        bool TryingEdges {get{return surfaceUntil!=DateTime.MinValue;}}
        void SurfaceBoot()
        {
            if(o.Edges==null)o.Edges=new SurfaceLook();
            o.Edges.Validate();
            if(!test && o.RunEdges)surfaces.Run(o.Edges,Tint);
        }
        void SurfaceStatus()
        {
            if(TryingEdges && DateTime.UtcNow>=surfaceUntil){
                CancelEdges();Say("Preview ended. Your previous edge styles are back.");
            }
            if(page!=16 || surfaceStatus==null)return;
            string seconds=TryingEdges?"Trial  ·  "+Math.Max(0,(int)Math.Ceiling((surfaceUntil-DateTime.UtcNow).TotalSeconds))+" s    /    ":"";
            surfaceStatus.Text=seconds+(test?"Design preview":surfaces.State);
            var seen=surfaces.Running?surfaces.Confirmed:"";
            surfaceHistory.MaxWidth=520;surfaceHistory.Text=seen.Length>0?"Placed on   "+seen+(surfaces.Matched>0?"    ·    "+surfaces.Matched+" button bounds":seen.Contains("Taskbar") && draft.FitButtons && (draft.Bar=="Tiles"||draft.Bar=="Islands")?"    ·    Manual spacing fallback":""):"Reveal the taskbar or open Start during the trial.";
        }
        void StopEdges()
        {
            surfaceUntil=DateTime.MinValue;surfaces.Stop();o.RunEdges=false;Save();
            if(page==16)Navigate(16,true);
            Say("Edge styles off. Native Windows preferences are unchanged.");
        }
        void CancelEdges()
        {
            surfaceUntil=DateTime.MinValue;surfaces.Stop();
            if(o.RunEdges&&!test)surfaces.Run(o.Edges,Tint);
            if(page==16)Navigate(16,true);
        }
        void RunEdges(bool keep)
        {
            if(test)return;
            draft.Validate();
            if(!draft.Any){Say("Choose a frame or enable a window type first.");return;}
            surfaces.Run(draft,Tint);
            if(!surfaces.Running){Say(surfaces.State);return;}
            if(keep){
                surfaceUntil=DateTime.MinValue;
                o.Edges=draft.Copy();o.RunEdges=true;Save();
            }else surfaceUntil=DateTime.UtcNow.AddSeconds(45);
            Navigate(16,true);
            Say(keep?"Saved. These frames run while VantaGlass is open. Stop them here or from the tray.":
                "Open Start or reveal the taskbar. The trial returns to your previous styles after 45 seconds.");
        }
        void FrameChanged(bool rebuild)
        {
            if(TryingEdges&&!test)surfaces.Run(draft,Tint);
            if(rebuild)Navigate(16,true);else DrawSurfaceSample();
            Say(TryingEdges?"Updated the active trial. Apply styles to keep it.":"Draft only. Try 45 s to preview on the real Windows surfaces.");
        }
        StackPanel EdgeButtons(string label,string[] values,string current,Action<string> change)
        {
            var row=Row();
            foreach(var v in values){
                var b=Btn(v,()=>{change(v);FrameChanged(true);},false,current==v);
                b.Padding=new Thickness(10,7,10,7);
                AutomationProperties.SetName(b,label+" "+v);
                row.Children.Add(Space(b,4));
            }
            return row;
        }
        void EdgeRange(string name,string note,int from,int to,int current,string suffix,Action<int> update)
        {
            var s=new Slider{Minimum=from,Maximum=to,Value=current,Width=250,IsMoveToPointEnabled=true,
                IsSnapToTickEnabled=true,TickFrequency=1,VerticalAlignment=VerticalAlignment.Center};
            AutomationProperties.SetName(s,name);
            var value=Space(Text(current+suffix,14,"#FF9EB0",true),15);value.Width=58;
            s.ValueChanged+=delegate{
                int v=(int)s.Value;update(v);value.Text=v+suffix;DrawSurfaceSample();
                if(!s.IsMouseCaptureWithin)FrameChanged(false);
            };
            s.LostMouseCapture+=delegate{FrameChanged(false);};
            Setting(name,note,Row(s,value));
        }
        void DrawSurfaceSample()
        {
            if(surfaceSample==null)return;
            var g=surfaceSample;g.Children.Clear();
            g.Children.Add(new Border{Background=Paint("#59100A13")});
            var left=Stack(Text("WINDOWS   /   STYLE PREVIEW",11,"#FFA6B8",true),
                Space(Text(draft.Bar+"   +   "+draft.Menu,22,ink,true),0,5),
                Space(Text("Sample icons   ·   Native controls stay clickable",12,"#D7D1DC"),0,4));
            left.HorizontalAlignment=HorizontalAlignment.Left;
            g.Children.Add(Space(left,20,0,0,46));
            var menu=new Grid{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Width=264,Height=115};
            var menuInside=Stack(Text("Pinned",11,ink,true));
            var icons=Row();
            foreach(var c in new[]{"#68A6EF","#F9C676","#B9ACFF","#BDEBE1","#FF96A6","#EBEFF9"}){
                icons.Children.Add(Space(new Border{Width=15,Height=15,CornerRadius=new CornerRadius(4),Background=Paint(c)},0,8,11));
            }
            menuInside.Children.Add(icons);
            menuInside.Children.Add(Space(Text("All apps    ›",11,"#E9E5F0"),0,8));
            menu.Children.Add(Space(Box(menuInside,"#CC111117",13,11),6,6,6,6));
            menu.Children.Add(new SurfaceArt(draft,Tint,"Start"));g.Children.Add(Space(menu,0,6,82));
            var bar=new Grid{Height=46,Background=Paint("#C3121118"),VerticalAlignment=VerticalAlignment.Bottom};
            var iconsBar=Row(Space(Panes("#77B7FB"),0,0,16));
            foreach(string glyph in new[]{"\uE721","\uE8B7","\uE713","\uE774","\uE768","\uE7C4"}){
                var symbol=Text(glyph,15);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");
                iconsBar.Children.Add(Space(symbol,10,0,10));
            }
            iconsBar.HorizontalAlignment=HorizontalAlignment.Center;
            var now=Text("20:00",12,ink,true);now.HorizontalAlignment=HorizontalAlignment.Right;
            bar.Children.Add(iconsBar);bar.Children.Add(Space(now,0,0,24));
            bar.Children.Add(new SurfaceArt(draft,Tint,"Taskbar"));g.Children.Add(bar);
        }
        void EdgePage()
        {
            if(draft==null)draft=(o.Edges??new SurfaceLook()).Copy();
            WindowsHeader("Reset draft",()=>{draft=o.Edges.Copy();FrameChanged(true);});
            if(TryingEdges)WindowsHeader("End trial",()=>{CancelEdges();Say("Trial ended. Your previous frame settings are back.");});
            else WindowsHeader("Try 45 s",()=>RunEdges(false),draft.Any);
            WindowsHeader("Stop styles",StopEdges,o.RunEdges||TryingEdges);
            WindowsHeader("Apply styles",()=>RunEdges(true),draft.Any,true);
            surfaceSample=Banner(Active,176);DrawSurfaceSample();
            Body.Children.Add(surfaceSample);
            surfaceStatus=Text("",13,"#FFAABA",true);
            surfaceHistory=Text("",12,mute);
            Body.Children.Add(Space(Pair(surfaceStatus,surfaceHistory),2,8,2,9));
            SurfaceStatus();
            var nav=Row();
            foreach(string name in new[]{"Taskbar","Start menu","Color & glow","Other windows"})
                nav.Children.Add(Space(Btn(name,()=>{surfaceTab=name;Navigate(16);},false,surfaceTab==name),0,0,6));
            Body.Children.Add(Space(Pair(nav,Btn("Windows layout",()=>Navigate(15))),0,0,0,10));
            Setting("Paired styles","Set a taskbar and Start frame together.",
                EdgeButtons("Pair",SurfaceLook.Sets,"",v=>{
                    var next=SurfaceLook.Preset(v);next.Companion=draft.Companion;next.Explorer=draft.Explorer;next.Panels=draft.Panels;next.Quiet=draft.Quiet;next.FitButtons=draft.FitButtons;draft=next;
                }));
            if(surfaceTab=="Taskbar"){
                Setting("Taskbar frame","Draws on the visible bar.",EdgeButtons("Bar",SurfaceLook.Bars,draft.Bar,v=>draft.Bar=v));
                Setting("Button spacing","Islands and Tiles can follow a detected row on a horizontal bar.",EdgeButtons("Fit",new[]{"Manual","Auto"},draft.FitButtons?"Auto":"Manual",v=>draft.FitButtons=v=="Auto"));
                EdgeRange("Edge gap","Inset the decoration from the edge.",0,9,draft.Gap," px",v=>draft.Gap=v);
                EdgeRange("Center span","Used with Manual spacing or when button bounds are unavailable.",30,80,draft.Width,"%",v=>draft.Width=v);
                EdgeRange("Center offset","Shift the manual center section. The ends stay inside the bar.",-35,35,draft.Offset,"%",v=>draft.Offset=v);
                EdgeRange("Tile count","Number of manual tiles between the end sections.",3,32,draft.Tiles,"",v=>draft.Tiles=v);
            }else if(surfaceTab=="Start menu"){
                Setting("Start frame","Follows the open Windows menu.",EdgeButtons("Menu",SurfaceLook.Menus,draft.Menu,v=>draft.Menu=v));
                EdgeRange("Menu clearance","Expand the frame around the Start surface.",0,32,draft.Inset," px",v=>draft.Inset=v);
                Setting("Companion panel","Match an adjacent phone panel when Start exposes its bounds.",EdgeButtons("Companion",new[]{"Off","Auto"},draft.Companion?"Auto":"Off",v=>draft.Companion=v=="Auto"));
                Setting("Windows Start layout","For real menu size and section visibility, edit the Windows preferences.",Btn("Start layout",()=>{shellTab="Start menu";Navigate(15);}));
            }else if(surfaceTab=="Color & glow"){
                var colors=EdgeButtons("Color",new[]{"Scene","#F53E5C","#FF593F","#F29AD6","#B99DFF","#48DAFF","#5CE2BB","#D5E5FF"},draft.Accent,v=>draft.Accent=v);
                foreach(Button b in colors.Children){
                    string hex=(string)b.Content;
                    if(hex!="Scene")b.Content=new Border{Width=18,Height=18,CornerRadius=new CornerRadius(9),Background=Paint(hex)};
                    b.ToolTip=hex;
                }
                colors.Children.Add(Space(Btn("Custom",delegate{
                    if(test)return;
                    using(var dlg=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(draft.Accent=="Scene"?Tint:draft.Accent)}){
                        if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK){draft.Accent="#"+(dlg.Color.ToArgb()&0xffffff).ToString("X6");FrameChanged(true);}
                    }
                }),4));
                Setting("Frame color","Scene follows your active wallpaper accent.",colors);
                EdgeRange("Rim glow","Feather light along each edge.",0,100,draft.Glow,"%",v=>draft.Glow=v);
                EdgeRange("Tint strength","Keep the controls below the frame legible.",0,20,draft.Wash,"%",v=>draft.Wash=v);
                EdgeRange("Stroke","Thickness of the edge.",1,4,draft.Line," px",v=>draft.Line=v);
            }else{
                var states=new[]{"Off","On"};
                Setting("File Explorer","Corner accents on the frontmost, unmaximized folder window.",EdgeButtons("Explorer",states,draft.Explorer?"On":"Off",v=>draft.Explorer=v=="On"));
                Setting("Shell panels","Frame supported foreground Windows shell flyouts. Availability varies by build.",EdgeButtons("Panels",states,draft.Panels?"On":"Off",v=>draft.Panels=v=="On"));
                Setting("Battery saver","Check for window movements less often on battery.",EdgeButtons("Saver",states,draft.Quiet?"On":"Off",v=>draft.Quiet=v=="On"));
            }
            EdgeRange("Corner radius","Applies to rounded frames and the Cove profile.",0,32,draft.Radius," px",v=>draft.Radius=v);
            var note=Text("Frames follow Windows using transparent, click-through windows. Button matching is approximate. Windows keeps control of the underlying layout and blur. Exit VantaGlass to remove all frames.",13,mute);
            note.TextWrapping=TextWrapping.Wrap;Body.Children.Add(Space(note,0,6));
        }
    }
}
