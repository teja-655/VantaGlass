using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.UI.ViewManagement;

namespace VantaGlass
{
    // These are combinations of the existing Windows preferences. All actual
    // writes, preview expiry and recovery go through the same ShellChanges journal.
    internal sealed class WindowsFinish
    {
        internal const string Mode="SystemUsesLightTheme", Glass="EnableTransparency", Tint="ColorPrevalence";
        internal readonly string Name;
        internal readonly int Light, Transparent, Accent;
        WindowsFinish(string name,int light,int transparent,int accent)
        {Name=name;Light=light;Transparent=transparent;Accent=accent;}
        internal static readonly WindowsFinish[] All={
            new WindowsFinish("Dark glass",0,1,0), new WindowsFinish("Light glass",1,1,0), new WindowsFinish("Accent glass",0,1,1),
            new WindowsFinish("Dark solid",0,0,0), new WindowsFinish("Light solid",1,0,0), new WindowsFinish("Accent solid",0,0,1)
        };
        internal static bool Available(IDictionary<string,int?> observed)
        {
            return observed.ContainsKey(Mode) && observed.ContainsKey(Glass) && observed.ContainsKey(Tint);
        }
        internal bool Matches(Func<string,int> value)
        { return value(Mode)==Light && value(Glass)==Transparent && value(Tint)==Accent; }

        // Downsample just the poster already held by the studio. No desktop capture
        // or continuous polling. Examine the area nearest the Windows taskbar.
        internal static WindowsFinish Match(BitmapSource poster,string edge,Color? accent)
        {
            if(poster==null || poster.PixelWidth<1 || poster.PixelHeight<1)
                throw new InvalidOperationException("This scene needs a poster. Choose a finish manually.");
            const int w=32,h=24;
            var small=new TransformedBitmap(poster,new ScaleTransform((double)w/poster.PixelWidth,(double)h/poster.PixelHeight));
            var sample=new FormatConvertedBitmap(small,PixelFormats.Bgra32,null,0);
            int width=sample.PixelWidth,height=sample.PixelHeight;
            if(width<1 || width>w+1 || height<1 || height>h+1)throw new InvalidOperationException("Unable to sample this poster.");
            var pixels=new byte[width*height*4];
            sample.CopyPixels(pixels,width*4,0);
            double total=0,squares=0;
            int visible=0,aligned=0;
            var swatch=accent.GetValueOrDefault();
            float hue=System.Drawing.Color.FromArgb(swatch.R,swatch.G,swatch.B).GetHue();
            bool chromatic=accent.HasValue && Range(swatch.R,swatch.G,swatch.B)>=36;
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++){
                bool inBand=edge=="Left edge"?x<width*.35:edge=="Right edge"?x>=width*.65:
                    edge=="Top edge"?y<height*.35:y>=height*.65;
                if(!inBand)continue;
                int offset=(y*width+x)*4;
                if(pixels[offset+3]<128)continue;
                int r=pixels[offset+2],g=pixels[offset+1],b=pixels[offset];
                double brightness=(.2126*r+.7152*g+.0722*b)/255;
                total+=brightness;squares+=brightness*brightness;visible++;
                if(chromatic && Range(r,g,b)>=36){
                    float gap=Math.Abs(System.Drawing.Color.FromArgb(r,g,b).GetHue()-hue);
                    if(Math.Min(gap,360-gap)<=28)aligned++;
                }
            }
            if(visible==0)throw new InvalidOperationException("This poster has no visible edge. Choose a finish manually.");
            double mean=total/visible;
            // Prefer solid material over a busy edge, and a matching Windows
            // accent only when enough of the image shares its hue.
            int glass=squares/visible-mean*mean>.045?0:1;
            int light=mean>.60?1:0;
            int tint=light==0 && aligned>=visible*.25?1:0;
            return All.Single(f=>f.Light==light && f.Transparent==glass && f.Accent==tint);
        }
        static int Range(int r,int g,int b){return Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b));}
    }

    internal sealed partial class Studio
    {
        sealed class WindowsPalette
        {
            internal Color? Accent;
            internal string Dark="#423F4C";
            internal bool? Effects;
            internal bool HighContrast;
            internal string Report
            {
                get {
                    if(HighContrast)return "High contrast is active. Finish presets are paused.";
                    if(!Effects.HasValue)return "Windows effects status unavailable";
                    return Effects.Value?"Windows transparency on":"Windows transparency off";
                }
            }
        }
        static string FinishHex(Color color){return String.Format("#{0:X2}{1:X2}{2:X2}",color.R,color.G,color.B);}
        WindowsPalette ReadWindowsPalette()
        {
            if(test)return new WindowsPalette{Accent=Color.FromRgb(221,61,86),Dark="#552438",Effects=true};
            var palette=new WindowsPalette{HighContrast=SystemParameters.HighContrast};
            try {
                var ui=new UISettings();
                var a=ui.GetColorValue(UIColorType.Accent);
                var b=ui.GetColorValue(UIColorType.AccentDark3);
                palette.Accent=Color.FromRgb(a.R,a.G,a.B);
                palette.Dark=FinishHex(Color.FromRgb(b.R,b.G,b.B));
                palette.Effects=ui.AdvancedEffectsEnabled;
            } catch(Exception) { /* Windows can withhold an effect or color in remote sessions. */ }
            return palette;
        }
        string WindowsAccentSketch(){return ReadWindowsPalette().Dark;}
        void OpenWindowsFinishes()
        {
            shellTab="Colors & glass";
            Navigate(15);
        }
        void StageFinish(WindowsFinish finish,bool matched)
        {
            if(previewActive || shellProblem!="" || !WindowsFinish.Available(observed))return;
            if(!test && SystemParameters.HighContrast){Say("High contrast is active. Your draft is unchanged.");return;}
            StageWindows(WindowsFinish.Mode,finish.Light);
            StageWindows(WindowsFinish.Glass,finish.Transparent);
            StageWindows(WindowsFinish.Tint,finish.Accent);
            Navigate(15,true);
            Say((matched?"Scene match   /   ":"")+finish.Name+
                (staged.Count==0?" is already selected.":" draft. Try Preview 30 s or select Apply to keep all draft changes."));
        }
        void WindowsFinishPanel()
        {
            var palette=ReadWindowsPalette();
            bool available=WindowsFinish.Available(observed);
            bool canStage=available && !palette.HighContrast && shellProblem=="" && !previewActive;
            var match=Btn("Match scene",delegate {
                var brush=Poster(Active) as ImageBrush;
                StageFinish(WindowsFinish.Match(brush==null?null:brush.ImageSource as BitmapSource,barEdge,palette.Accent),true);
            });
            match.IsEnabled=canStage;
            match.ToolTip="Check brightness, contrast and accent near the taskbar in the current VantaGlass scene. This creates one draft.";
            var swatches=new UniformGrid{Columns=3,Rows=2};
            foreach(var finish in WindowsFinish.All){
                bool chosen=available && finish.Matches(WindowsValue);
                string shade=finish.Light==1?"#E9E8ED":finish.Accent==1?palette.Dark:"#22212C";
                var swatch=new Border{Width=27,Height=18,CornerRadius=new CornerRadius(5),
                    Background=Paint(shade),BorderBrush=Paint("#797784"),BorderThickness=new Thickness(1),
                    Opacity=finish.Transparent==1?.80:1};
                var button=Btn(finish.Name,()=>StageFinish(finish,false),false,chosen);
                button.IsEnabled=canStage;
                button.Content=Row(swatch,Space(Text(finish.Name,14,chosen?"#FFADBA":ink,chosen),10),
                    Space(Text(chosen?"✓":"",13,"#FFADBA",true),8));
                AutomationProperties.SetName(button,"Finish "+finish.Name);
                AutomationProperties.SetHelpText(button,(chosen?"Selected. ":"")+"Draft only. Keeps any other taskbar and Start layout choices.");
                swatches.Children.Add(Space(button,3,3,3,3));
            }
            var subtitle=Text("Windows controls the amount of glass. These system settings can affect other surfaces too.",13,mute);
            subtitle.TextWrapping=TextWrapping.Wrap;
            var title=Pair(Stack(Text("Taskbar and Start finish",15,ink,true),Space(subtitle,0,3,10)),match);
            string status=available?palette.Report:"Some Windows settings are unavailable. Refresh to retry.";
            string color=palette.Accent.HasValue?(test?"Sample accent   ":"Windows accent   ")+FinishHex(palette.Accent.Value):"Windows accent unavailable";
            var footer=Pair(Text(status,12,mute),Row(new Border{Width=11,Height=11,Background=Paint(palette.Accent.HasValue?FinishHex(palette.Accent.Value):mute),CornerRadius=new CornerRadius(6)},Space(Text(color,12,mute),7)));
            Body.Children.Add(Space(Box(Stack(title,Space(swatches,0,10),Space(footer,3,8,3))),0,0,0,9));
        }
    }
}
