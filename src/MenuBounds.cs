using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Threading.Tasks;

namespace VantaGlass
{
    // Start often owns a monitor-sized transparent host. Request bounding
    // rectangles only, in physical pixels, without names or input patterns.
    internal sealed class MenuBounds
    {
        internal readonly Rect Content,Companion;
        internal MenuBounds(Rect host,IEnumerable<Rect> items,double scale=1)
        {
            var boxes=items.Where(x=>!x.IsEmpty && x.Width>0 && x.Height>0 && host.Contains(x)
                && (x.Width<host.Width*.94 || x.Height<host.Height*.90)).Distinct()
                .OrderByDescending(x=>x.Width*x.Height).ToList();
            Content=Companion=Rect.Empty;
            foreach(var b in boxes) {
                if(b.Width<280||b.Height<280||b.Width>host.Width*.93||b.Height>host.Height*.985)continue;
                if(b.Width/b.Height>2.2 || b.Height/b.Width>2.1)continue;
                // The main scroll viewer can exclude the search row and account
                // row. Include nearby controls in its column but not a sidecar.
                double top=b.Top,bottom=b.Bottom;
                foreach(var part in boxes){
                    if(part.Left<b.Left-3*scale||part.Right>b.Right+3*scale || part.Height>96*scale)continue;
                    if(part.Bottom<=b.Top+2*scale && part.Top>=b.Top-100*scale)top=Math.Min(top,part.Top);
                    if(part.Top>=b.Bottom-2*scale && part.Bottom<=b.Bottom+100*scale)bottom=Math.Max(bottom,part.Bottom);
                }
                if(top<b.Top)top=Math.Max(host.Top,top-16*scale);
                if(bottom>b.Bottom)bottom=Math.Min(host.Bottom,bottom+16*scale);
                Content=new Rect(b.Left,top,b.Width,bottom-top);
                // Some Windows builds expose a tall companion card beside the main
                // column. Only accept an adjacent panel in this same Start host.
                foreach(var p in boxes){
                    if(p.Width<160*scale || p.Width>Math.Min(380*scale,b.Width*.68) ||
                        p.Height<Content.Height*.78 || p.Height>Content.Height*1.2 ||
                        Math.Abs(p.Top-top)>58*scale || Math.Abs(p.Bottom-bottom)>100*scale)continue;
                    double gap=Math.Max(p.Left-b.Right,b.Left-p.Right);
                    if(gap<0 || gap>36*scale)continue;
                    // The accessible card sometimes omits its header and footer.
                    // Match the main column if it shares a top edge, and include
                    // controls directly below the card in the same column.
                    double edge=p.Bottom;
                    foreach(var child in boxes){
                        if(child.Left<p.Left || child.Right>p.Right || child.Height>90*scale)continue;
                        if(child.Top>=p.Bottom-2*scale && child.Bottom<=p.Bottom+90*scale)
                            edge=Math.Max(edge,child.Bottom+12*scale);
                    }
                    double y=Math.Min(top,p.Top);
                    edge=Math.Min(host.Bottom,Math.Max(bottom,edge));
                    Companion=new Rect(p.Left,y,p.Width,edge-y);break;
                }
                break;
            }
        }
        internal static Task<MenuBounds> Measure(IntPtr h,Rect host,double scale)
        {
            return Task.Run(delegate{
                try{
                    return new MenuBounds(host,Rectangles(h),scale);
                }catch(Exception){return new MenuBounds(host,new Rect[0]);}
            });
        }
        internal static IEnumerable<Rect> Rectangles(IntPtr h)
        {
            var element=AutomationElement.FromHandle(h);
            if(element==null)return new Rect[0];
            var request=new CacheRequest{AutomationElementMode=AutomationElementMode.None,TreeScope=TreeScope.Element};
            request.Add(AutomationElement.BoundingRectangleProperty);
            var rects=new List<Rect>();
            using(request.Activate()){
                var nodes=element.FindAll(TreeScope.Descendants,System.Windows.Automation.Condition.TrueCondition);
                for(int i=0;i<Math.Min(500,nodes.Count);i++){
                    var value=nodes[i].GetCachedPropertyValue(AutomationElement.BoundingRectangleProperty,true);
                    if(value is Rect)rects.Add((Rect)value);
                }
            }
            return rects;
        }
    }
}
