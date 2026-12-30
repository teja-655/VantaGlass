using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        void DockPage()
        {
            var canvas=Banner(Active,170);
            canvas.Children.Add(new Border {Background=Paint("#40111019")});
            var sample=new Viewbox{StretchDirection=StretchDirection.DownOnly,IsHitTestVisible=false};
            Action redraw=delegate{
                sample.HorizontalAlignment=o.DockAnchor=="Left"?HorizontalAlignment.Left:
                    o.DockAnchor=="Right"?HorizontalAlignment.Right:HorizontalAlignment.Center;
                sample.VerticalAlignment=o.DockEdge=="Top"?VerticalAlignment.Top:VerticalAlignment.Bottom;
                sample.Margin=new Thickness(o.DockFloat?o.DockGap:0);
                sample.Child=DockAppearance.Preview(o);
            };
            redraw();canvas.Children.Add(sample);
            var caption=Space(Text("DOCK PREVIEW",11,ink,true),17,13,0,13);
            caption.VerticalAlignment=o.DockEdge=="Top"?VerticalAlignment.Bottom:VerticalAlignment.Top;
            canvas.Children.Add(caption);
            Body.Children.Add(Space(canvas,0,0,0,12));
            DashboardSettings();
            Toggle("VantaGlass dock","Show a separate app strip. Pin apps with the star in the library.",o.ShowDock,v=>o.ShowDock=v);
            Setting("Shape","Choose a single bar or separate groups.",Choice(Options.BarShapes,o.DockShape,v=>o.DockShape=v));
            Setting("Windows taskbar","Explorer controls the native bar. Windows 11 may ignore or reset these effects. Select Windows to restore.",
                Choice(new[]{"Windows","Clear","Frost","Tint"},o.Taskbar,v=>o.Taskbar=v));

            Section("Dock appearance");
            Setting("Accent","Match the scene or choose a colour.",Swatches(o.DockColor,v=>o.DockColor=v));
            Setting("Screen edge","Position inside the main work area.",Choice(new[]{"Bottom","Top"},o.DockEdge,v=>o.DockEdge=v));
            Setting("Alignment","Align at the chosen edge.",Choice(new[]{"Left","Center","Right"},o.DockAnchor,v=>o.DockAnchor=v));
            Track("Button size","Icons scale with their buttons.",o.DockSize,32,72,2," px",v=>o.DockSize=v,redraw);
            Toggle("Compact mode","Cap button size at 36 px.",o.DockSmall,v=>o.DockSmall=v);
            Track("Background opacity","Clear hides the plate entirely.",o.DockOpacity,10,100,5,"%",v=>o.DockOpacity=v,redraw);
            Track("Corner radius","Round the background plates.",o.DockRadius,0,40,1," px",v=>o.DockRadius=v,redraw);
            Toggle("Outline","Show a fine rim around the plates.",o.DockBorder,v=>o.DockBorder=v);
            Track("Rim glow","Adjust the outline colour and glow.",o.DockRim,0,100,5,"%",v=>o.DockRim=v,redraw);
            Toggle("Floating dock","Leave space between the dock and the edge.",o.DockFloat,v=>o.DockFloat=v);
            Track("Edge gap","Used by the floating dock.",o.DockGap,0,50,1," px",v=>o.DockGap=v,redraw);
            Section("Dock behaviour");
            Toggle("Show time","Display local time in the dock.",o.DockTime,v=>o.DockTime=v);
            Toggle("Search shortcut","Open the app library with search focused.",o.DockSearch,v=>o.DockSearch=v);
            Toggle("Keep above apps","Applies to the VantaGlass dock only.",o.DockAlways,v=>o.DockAlways=v);
            Toggle("Auto-hide","After three seconds, hover the small handle to expand.",o.DockAuto,v=>o.DockAuto=v);
            Toggle("Solid when maximized","Use an opaque backing when the foreground window is maximized.",o.DockSolidMax,v=>o.DockSolidMax=v);

            Section("Start launcher   /   VantaGlass app library");
            var cover=Banner(Active,287);
            cover.Children.Add(new Border {Background=Paint("#67100C15")});
            var libraryView=DockAppearance.LibraryView(o);
            libraryView.IsHitTestVisible=false;
            libraryView.HorizontalAlignment=HorizontalAlignment.Center;
            libraryView.VerticalAlignment=VerticalAlignment.Center;
            foreach(var name in new[]{"All apps","Pinned","Desktop apps","Start menu","Store apps"})
                ((StackPanel)libraryView.FindName("Sources")).Children.Add(Space(Text(name,16,ink,true),12,11,0,12));
            foreach(var name in new[]{"Desktop","Downloads","Videos","Pictures"})
                ((StackPanel)libraryView.FindName("Folders")).Children.Add(Space(Text(name,16,mute),12,11,0,12));
            string[] names={"Calculator","Calendar","Camera","Clock","Documents","Files","Mail","Maps","Music","Notes","Photos","Settings"};
            ((ListBox)libraryView.FindName("GridApps")).ItemsSource=names.Select(n=>new LaunchEntry(n,n,"Preview")).ToList();
            ((TextBlock)libraryView.FindName("Count")).Text=names.Length.ToString();
            Action preview=delegate{
                DockAppearance.ApplyLibrary(libraryView,o);
                libraryView.Height=2.05*o.LauncherSize;
                libraryView.Width=libraryView.Height*958/618;
            };
            preview();cover.Children.Add(libraryView);Body.Children.Add(Space(cover,0,0,0,11));
            Setting("Launcher theme","Applies when you next open the library. The Windows Start menu stays unchanged.",
                Choice(new[]{"Midnight","Crimson","Indigo","Smoke"},o.StartStyle,v=>o.StartStyle=v));
            Track("Launcher scale","Automatically fits inside the work area.",o.LauncherSize,70,135,5,"%",v=>o.LauncherSize=v,preview);
            Track("Background opacity","Keep app labels fully visible.",o.LauncherOpacity,65,100,5,"%",v=>o.LauncherOpacity=v,preview);
            Track("Corner radius","Round the outer frame.",o.LauncherRadius,0,50,1," px",v=>o.LauncherRadius=v,preview);
            Toggle("Folder shortcuts","Show Desktop, Downloads, Videos and Pictures.",!o.HideLocations,v=>o.HideLocations=!v);
            Toggle("Search field","Type or press Ctrl+F to reveal a hidden field.",!o.HideStartSearch,v=>o.HideStartSearch=!v);
        }
    }
}
