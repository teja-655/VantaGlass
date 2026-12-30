using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace VantaGlass
{
    // Relative edges of the longest run of app-sized controls. Never inspect titles or pins.
    internal sealed class BarMap
    {
        internal readonly double[] Cuts;
        internal BarMap(Rect bar,IEnumerable<Rect> boxes)
        {
            double h=bar.Height;
            Cuts=new double[0];
            if(h<16||bar.Width<h*4)return;
            var cells=boxes.Where(p=>!p.IsEmpty && p.Left>=bar.Left && p.Right<=bar.Right &&
                p.Height>=h*.54 && p.Height<=h*1.05 && p.Width>=h*.47 && p.Width<=h*1.65 &&
                p.Top<=bar.Top+h*.48 && p.Bottom>=bar.Bottom-h*.48)
                .Distinct().OrderBy(p=>p.Left).ThenByDescending(p=>p.Width);
            var run=new List<Rect>();
            var best=new List<Rect>();
            foreach(var cell in cells){
                if(run.Count>0){
                    var last=run.Last();
                    if(cell.Left<last.Right-h*.18)continue;
                    if(cell.Left>last.Right+h*.38)run.Clear();
                }
                run.Add(cell);
                if(run.Count>best.Count)best=run.ToList();
                if(best.Count>64)return;
            }
            if(best.Count<3 || best.Last().Right<bar.Left+bar.Width*.17 || best.First().Left>bar.Left+bar.Width*.68)return;
            var edges=new List<double>{best[0].Left};
            for(int i=1;i<best.Count;i++)edges.Add((best[i].Left+best[i-1].Right)*.5);
            edges.Add(best.Last().Right);
            Cuts=edges.Select(x=>(x-bar.Left)/bar.Width).ToArray();
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string type,string caption);
        static List<Rect> Sample(IntPtr h,Rect bar)
        {
            var rects=new List<Rect>();
            // Windows 11 can isolate its XAML controls in a child input island.
            foreach(string cls in new[]{"Windows.UI.Composition.DesktopWindowContentBridge","XamlExplorerHostIslandWindow","MSTaskSwWClass"}){
                var next=IntPtr.Zero;
                for(int i=0;i<10;i++){
                    next=FindWindowEx(h,next,cls,null);
                    if(next==IntPtr.Zero)break;
                    try{rects.AddRange(MenuBounds.Rectangles(next));}catch(Exception){}
                }
            }
            return rects;
        }
        internal static Task<BarMap> Measure(IntPtr h,Rect bar)
        {
            return Task.Run(delegate{
                try {
                    var first=new BarMap(bar,MenuBounds.Rectangles(h));
                    if(first.Cuts.Length>0)return first;
                } catch(Exception){}
                try {return new BarMap(bar,Sample(h,bar));}
                catch(Exception){return new BarMap(bar,new Rect[0]);}
            });
        }
    }
}
