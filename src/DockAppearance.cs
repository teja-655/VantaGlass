using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Effects;

namespace VantaGlass
{
    public sealed partial class Options
    {
        public string DockEdge="Bottom";
    }

    internal static class DockAppearance
    {
        static Color Colour(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
        static Brush Alpha(Color c,int alpha)
        {return new SolidColorBrush(Color.FromArgb((byte)Math.Min(255,Math.Max(0,alpha)),c.R,c.G,c.B));}
        internal static Brush Selection(Options o,int alpha)
        {
            return Alpha(Colour(o.StartStyle=="Crimson"?"#FF254F":o.StartStyle=="Indigo"?"#9F8AFF":
                o.StartStyle=="Smoke"?"#CAD1D8":"#FF6D8A"),alpha);
        }

        internal static Viewbox LibraryView(Options o)
        {
            Viewbox view;
            using(var file=typeof(Launcher).Assembly.GetManifestResourceStream("Launcher.xaml"))
                view=(Viewbox)XamlReader.Load(file);
            view.StretchDirection=StretchDirection.Both;
            ApplyLibrary(view,o);
            return view;
        }
        internal static void ApplyLibrary(Viewbox view,Options o)
        {
            var root=(Border)view.FindName("RootPlate");
            var side=(Border)view.FindName("SidePlate");
            string[] palette=o.StartStyle=="Crimson"?new[]{"#160E14","#251019"}:
                o.StartStyle=="Indigo"?new[]{"#121024","#1E1936"}:
                o.StartStyle=="Smoke"?new[]{"#212429","#2C3137"}:new[]{"#0E0E12","#141419"};
            int a=(int)Math.Round(o.LauncherOpacity*2.55);
            root.Background=Alpha(Colour(palette[0]),a);
            root.BorderBrush=Selection(o,90);
            root.CornerRadius=new CornerRadius(o.LauncherRadius);
            double r=Math.Max(0,o.LauncherRadius-1);
            side.CornerRadius=new CornerRadius(r,0,0,r);
            side.Background=Alpha(Colour(palette[1]),185);
            var horizon=(Canvas)view.FindName("Horizon");
            horizon.Visibility=o.StartStyle=="Smoke" || o.StartStyle=="Indigo"?Visibility.Collapsed:Visibility.Visible;
            horizon.Clip=new RectangleGeometry(new Rect(0,-r,196+r,74+r),r,r);
            foreach(string name in new[]{"FolderLabel","Folders"})
                ((FrameworkElement)view.FindName(name)).Visibility=o.HideLocations?Visibility.Collapsed:Visibility.Visible;
            ((Border)view.FindName("SearchBox")).Visibility=o.HideStartSearch?Visibility.Collapsed:Visibility.Visible;
            ((TextBlock)view.FindName("Count")).Foreground=Selection(o,255);
        }
        internal static int Size(Options o){return o.DockSmall?Math.Min(36,o.DockSize):o.DockSize;}
        internal static string Accent(Options o)
        {
            var scene=Store.Library(o).FirstOrDefault(s=>s.Id==o.At(DateTime.Now));
            return o.DockAccent(scene==null?"#FF4963":scene.Accent);
        }
        static Border Plate(Options o,UIElement row,Color tint,bool solid,double corner,Thickness padding)
        {
            int opacity=solid?255:(int)(o.DockOpacity*2.55);
            var backdrop=Colour("#15151D");
            var rim=Alpha(tint,(int)(o.DockRim*2.55));
            var result=new Border {Child=row,Padding=padding,CornerRadius=new CornerRadius(corner),
                Background=Alpha(backdrop,opacity),BorderThickness=new Thickness(o.DockBorder?1:0),BorderBrush=rim};
            if(o.DockRim>0 && o.DockBorder)result.Effect=new DropShadowEffect{Color=tint,ShadowDepth=0,
                BlurRadius=4+o.DockRim*.05,Opacity=.003*o.DockRim};
            return result;
        }
        internal static FrameworkElement Shape(Options o,StackPanel row,bool solid)
        {
            string shape=o.DockShape;
            Color tint=Colour(Accent(o));
            double radius=o.DockRadius;
            var strip=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            // Transfer the prepared buttons once. Grouping never duplicates click handlers.
            var controls=row.Children.Cast<FrameworkElement>().ToArray();
            row.Children.Clear();
            var pad=new Thickness(5);
            if(shape=="Islands" || shape=="Tiles"){
                StackPanel group=null;
                foreach(var child in controls){
                    bool separate=shape=="Tiles" || Equals(child.Tag,"edge");
                    if(group==null || separate){
                        group=new StackPanel{Orientation=Orientation.Horizontal};
                        var chunk=Plate(o,group,tint,solid,radius,shape=="Tiles"?new Thickness(1):pad);
                        chunk.Margin=new Thickness(shape=="Tiles"?2:4,0,shape=="Tiles"?2:4,0);
                        strip.Children.Add(chunk);
                    }
                    group.Children.Add(child);
                    if(separate)group=null;
                }
            }else{
                foreach(var child in controls)strip.Children.Add(child);
            }
            FrameworkElement result=strip;
            if(shape=="Unified" || (shape=="Clear" && solid)) result=Plate(o,strip,tint,solid,radius,pad);
            if(shape=="Notch"){
                var bar=Plate(o,strip,tint,solid,radius,new Thickness(14,5,14,5));
                bar.CornerRadius=o.DockEdge=="Top"?new CornerRadius(0,0,radius,radius):new CornerRadius(radius,radius,0,0);
                result=bar;
            }
            if(shape=="Shelf"){
                var shelf=new Grid();
                var baseplate=Plate(o,null,tint,solid,radius,new Thickness(0));
                baseplate.Height=solid?Size(o)+8:Size(o)*.52;
                baseplate.VerticalAlignment=VerticalAlignment.Bottom;
                baseplate.Margin=new Thickness(-6,0,-6,0);
                shelf.Children.Add(baseplate);shelf.Children.Add(strip);result=shelf;
            }
            result.Margin=shape=="Notch"?new Thickness(5,0,5,0):new Thickness(9,5,9,5);
            return result;
        }
        internal static void StyleButton(Button b,Options o,string accent,bool primary)
        {
            int size=Size(o);
            b.Width=b.Height=size;
            b.FontSize=size*.45;
            b.Foreground=primary?Alpha(Colour(accent),255):Brushes.White;
            b.Background=primary?Alpha(Colour(accent),56):Brushes.Transparent;
            if(o.DockShape=="Clear" || o.DockShape=="Shelf")
                b.Effect=new DropShadowEffect{BlurRadius=6,ShadowDepth=1,Opacity=.75};
        }
        internal static TextBlock Clock(Options o)
        {
            return new TextBlock{Text=DateTime.Now.ToString(o.TwentyFour?"HH:mm":"h:mm tt"),
                Margin=new Thickness(9,0,9,0),FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,
                VerticalAlignment=VerticalAlignment.Center,FontSize=13,Tag="edge"};
        }
        internal static FrameworkElement Preview(Options o)
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            string tint=Accent(o);
            foreach(string glyph in new[]{"\uECA5","\uE721","\uE8B7","\uE715","\uE91B","\uE714","\uE713"}){
                if(glyph=="\uE721" && !o.DockSearch)continue;
                bool primary=glyph=="\uECA5";
                var b=new Button {Content=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),
                    Padding=new Thickness(0),Margin=new Thickness(2,0,2,0)};
                if(primary||glyph=="\uE713")b.Tag="edge";
                StyleButton(b,o,tint,primary);row.Children.Add(b);
            }
            if(o.DockTime)row.Children.Add(Clock(o));
            return Shape(o,row,false);
        }
    }
}
