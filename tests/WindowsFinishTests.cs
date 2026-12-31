using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VantaGlass
{
    // Synthetic images and in-memory drafts only. No Windows profile changes.
    internal static class WindowsFinishTests
    {
        static BitmapSource Poster(Func<int,int,Color> at)
        {
            const int w=64,h=48;
            var data=new byte[4*w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++){
                var c=at(x,y);
                int p=4*(y*w+x);
                data[p]=c.B;data[p+1]=c.G;data[p+2]=c.R;data[p+3]=c.A;
            }
            return BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,4*w);
        }
        internal static int Run()
        {
            int count=0;
            Action<bool,string> check=(valid,detail)=>{
                if(!valid)throw new InvalidOperationException("Windows finish failed "+detail);
                count++;
            };
            var catalog=WindowsFinish.All;
            check(catalog.Length==6 && catalog.Select(f=>f.Name).Distinct().Count()==6,"preset catalog");
            foreach(var finish in catalog){
                var data=new Dictionary<string,int?>{
                    {WindowsFinish.Mode,finish.Light},{WindowsFinish.Glass,finish.Transparent},{WindowsFinish.Tint,finish.Accent}};
                check(WindowsFinish.Available(data) && data.All(p=>ShellOption.For(p.Key).Group==ShellOption.Colors &&
                    ShellOption.For(p.Key).Valid(p.Value.Value)) && finish.Light+finish.Accent<=1,
                    finish.Name+" valid Windows colors only");
                check(catalog.Single(x=>x.Matches(id=>data[id].Value))==finish,finish.Name+" unique colors");
                data.Remove(WindowsFinish.Tint);
                check(!WindowsFinish.Available(data),finish.Name+" unavailable setting");
            }
            var horizontal=Poster((x,y)=>y<24?Colors.Black:Colors.White);
            var vertical=Poster((x,y)=>x<32?Colors.Black:Colors.White);
            check(WindowsFinish.Match(horizontal,"Top edge",null).Name=="Dark glass","top");
            check(WindowsFinish.Match(horizontal,"Bottom edge",null).Name=="Light glass","bottom");
            check(WindowsFinish.Match(vertical,"Left edge",null).Name=="Dark glass","left");
            check(WindowsFinish.Match(vertical,"Right edge",null).Name=="Light glass","right");
            check(WindowsFinish.Match(vertical,"Bottom edge",null).Name=="Dark solid","busy edge");
            check(WindowsFinish.Match(Poster((x,y)=>x<12?Colors.Black:Colors.White),"Bottom edge",null).Name=="Light solid","bright busy edge");
            var red=Poster((x,y)=>Color.FromRgb(205,0,16));
            check(WindowsFinish.Match(red,"Bottom edge",Color.FromRgb(255,9,0)).Name=="Accent glass","hue wraps around red");
            check(WindowsFinish.Match(red,"Bottom edge",Colors.Blue).Name=="Dark glass","hue mismatch");
            check(WindowsFinish.Match(red,"Bottom edge",Colors.Gray).Name=="Dark glass","neutral accent");
            check(WindowsFinish.Match(red,"Bottom edge",null).Name=="Dark glass","missing accent");
            check(WindowsFinish.Match(Poster((x,y)=>x<32?Colors.DarkRed:Colors.White),"Bottom edge",Colors.Red).Name=="Accent solid","accent busy edge");
            foreach(var image in new[]{null,Poster((x,y)=>Colors.Transparent)}){
                bool refused=false;
                try { WindowsFinish.Match(image,"Bottom edge",null); } catch(InvalidOperationException){refused=true;}
                check(refused,"unavailable scene");
            }
            return count;
        }
    }

    internal sealed partial class Studio
    {
        void TestWindowsFinishes()
        {
            if(!test || win.IsVisible)throw new InvalidOperationException("Isolated Windows finish editor required.");
            shellTab="Taskbar";TestPage(15);
            TestClick("Alignment Left");
            OpenWindowsFinishes();
            TestAssert(page==15 && shellTab=="Colors & glass","open Windows finish editor");
            foreach(var finish in WindowsFinish.All){
                TestClick("Finish "+finish.Name);
                TestAssert(finish.Matches(WindowsValue) && WindowsValue("TaskbarAl")==0 &&
                    WindowsPlan().All(p=>p.Id=="TaskbarAl" || p.Option.Group==ShellOption.Colors),
                    finish.Name+" keeps unrelated layout edits");
            }
            TestClick("Match scene");
            var cached=Poster(Active) as ImageBrush;
            var match=WindowsFinish.Match(cached.ImageSource as BitmapSource,barEdge,ReadWindowsPalette().Accent);
            TestAssert(match.Matches(WindowsValue) && WindowsValue("TaskbarAl")==0,"match poster while preserving taskbar layout");
            TestAssert(!Get<TextBlock>("Message").Text.StartsWith("This scene") && changes==null,"no Windows writes");
            TestClick("Discard",Tools);
            TestAssert(staged.Count==0 && changes==null && !TestFind<Button>("Apply",Tools).IsEnabled,"discard finish and layout");
        }
    }
}
