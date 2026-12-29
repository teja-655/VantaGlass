using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;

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
            return copy.Widgets.Count;
        }
    }
}
