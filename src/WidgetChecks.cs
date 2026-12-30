using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using Power=System.Windows.Forms.PowerLineStatus;

namespace VantaGlass
{
    internal static class WidgetChecks
    {
        // Preview mode performs no web requests, activates no shortcuts, and creates no windows.
        internal static int Run()
        {
            var options=new Options();
            foreach(var spec in WidgetLibrary.Items)options.Widgets.Add(spec.Create());
            var json=new JavaScriptSerializer();
            var copy=json.Deserialize<Options>(json.Serialize(options));
            copy.ValidateWidgets();
            if(copy.Widgets.Count!=WidgetLibrary.Items.Length || copy.Widgets.Select(w=>w.Kind).Distinct().Count()!=copy.Widgets.Count)
                throw new InvalidOperationException("Widget round trip failed.");
            foreach(var widget in copy.Widgets){
                var view=new WidgetView(widget,copy,"#FF4963",null,delegate{},delegate{},delegate{},true);
                view.Tick(new DateTime(2024,2,29,23,59,59),true);
                view.Measure(new Size(246,Double.PositiveInfinity));
                view.Arrange(new Rect(view.DesiredSize));
                if(view.DesiredSize.Height<55 || view.DesiredSize.Height>650 ||
                   ((StackPanel)view.Child).Children[2].Visibility==Visibility.Visible)
                    throw new InvalidOperationException("Widget preview failed for "+widget.Kind);
            }
            int checks=copy.Widgets.Count;
            Action<bool,string> check=(ok,detail)=>{
                if(!ok)throw new InvalidOperationException("Widget check failed for "+detail);
                checks++;
            };
            var planned=WidgetLibrary.Find("meeting").Create();
            planned.Zone="UTC";planned.SecondZone="Tokyo Standard Time";
            planned.Scheduled=true;planned.FromMinute=1200;planned.UntilMinute=420;planned.Power="Battery";
            planned=json.Deserialize<WidgetSetting>(json.Serialize(planned));
            planned.Validate();
            check(planned.Scheduled && planned.Power=="Battery" && planned.Zone=="UTC" &&
                planned.SecondZone==WidgetLibrary.Zone("Tokyo Standard Time").Id,"meeting options round trip");
            check(planned.VisibleAt(1200,Power.Offline) && planned.VisibleAt(419,Power.Offline) &&
                planned.VisibleAt(0,Power.Offline),"overnight range");
            check(!planned.VisibleAt(420,Power.Offline) && !planned.VisibleAt(1199,Power.Offline),"end exclusive range");
            check(!planned.VisibleAt(0,Power.Online) && !planned.VisibleAt(0,Power.Unknown),"battery filtering");
            planned.Power="Plugged in";planned.FromMinute=420;planned.UntilMinute=1200;
            check(planned.VisibleAt(420,Power.Online) && !planned.VisibleAt(1200,Power.Online) &&
                !planned.VisibleAt(0,Power.Online),"day range");
            check(!planned.VisibleAt(420,Power.Offline) && !planned.VisibleAt(420,Power.Unknown),"AC filtering");
            planned.Hidden=true;
            check(!planned.VisibleAt(420,Power.Online),"manual hide overrides rules");
            planned.Hidden=false;planned.UntilMinute=420;planned.Power="invalid";planned.SecondZone="missing";
            planned.Validate();
            check(!planned.Scheduled && planned.Power=="Always" && planned.VisibleAt(0,Power.Unknown) &&
                planned.SecondZone=="UTC","invalid schedule and zone recovery");
            foreach(var pack in WidgetLibrary.Packs){
                var owner=new Options();
                var missing=pack.Missing(owner);
                check(missing.Length>0 && missing.Length==missing.Distinct().Count() &&
                    missing.All(id=>WidgetLibrary.Find(id)!=null),"starter pack definitions");
                var first=WidgetLibrary.Find(missing[0]).Create();
                first.Hidden=true;owner.Widgets.Add(first);
                check(pack.Missing(owner).SequenceEqual(missing.Skip(1)) && first.Hidden,"starter pack preserves hidden cards");
            }
            return checks;
        }
    }
}
