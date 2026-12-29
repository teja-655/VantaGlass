using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        // Keep the draft in memory across navigation, including a timer completing
        // while the user is typing. Only submitted tasks go into saved settings.
        string taskDraft="";
        WorkItem deletedTask;
        int deletedIndex;

        string Countdown()
        {
            TimeSpan span=finish.HasValue ? finish.Value-DateTime.UtcNow :
                remaining>TimeSpan.Zero ? remaining : TimeSpan.FromMinutes(o.FocusMinutes);
            int seconds=(int)Math.Ceiling(Math.Max(0,span.TotalSeconds));
            return String.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}",seconds/60,seconds%60);
        }

        void SetTimer(bool reset)
        {
            DateTime now=DateTime.UtcNow;
            // Tick owns completion and the daily count, even at the last second.
            if(finish.HasValue && finish.Value<=now)return;
            if(reset)
            {
                finish=null;
                remaining=TimeSpan.Zero;
            }
            else if(finish.HasValue)
            {
                remaining=finish.Value-now;
                finish=null;
            }
            else
            {
                finish=now+(remaining>TimeSpan.Zero?remaining:TimeSpan.FromMinutes(o.FocusMinutes));
                remaining=TimeSpan.Zero;
            }
            Policy();
            ClockUpdate();
            Navigate(5,true);
        }

        void Focus()
        {
            bool running=finish.HasValue, held=remaining>TimeSpan.Zero;
            var hero=Banner(Active,203);
            hero.Children.Add(Shade());
            hero.Children.Add(new Border {Background=new LinearGradientBrush(
                Color.FromArgb(20,8,7,12),Color.FromArgb(139,8,7,12),90)});

            string state=running?"IN FOCUS":held?"PAUSED":"FOCUS TIMER";
            string count=o.Completed+(o.Completed==1?" session today":" sessions today");
            var label=Row(new System.Windows.Shapes.Ellipse {Width=7,Height=7,Fill=Paint(running?"#5AE7BF":red)},
                Space(Text(state,12,ink,true),8),Space(Text("·    "+count,13,"#DDD9E2"),13));
            countdown=Text(Countdown(),67,ink,true);
            Typography.SetNumeralAlignment(countdown,FontNumeralAlignment.Tabular);
            AutomationProperties.SetName(countdown,"Time remaining");
            var start=Btn(running?"Pause":held?"Resume":"Start focus",()=>SetTimer(false),true);
            start.MinWidth=114;
            var actions=Row(start);
            if(running || held)actions.Children.Add(Space(Btn("Reset",()=>SetTimer(true)),8));
            var clockPanel=Stack(label,Space(countdown,-3,0,0,9),actions);
            clockPanel.HorizontalAlignment=HorizontalAlignment.Left;
            hero.Children.Add(Space(clockPanel,25));

            FrameworkElement options;
            if(running || held)
            {
                string hint=running?"Ends at "+finish.Value.ToLocalTime().ToString(o.TwentyFour?"HH:mm":"h:mm tt"):
                    "Reset to change the duration";
                options=Box(Text(o.FocusMinutes+" min    ·    "+hint,13,ink,true),"#DC17151D",10,12);
            }
            else
            {
                var minutes=Row();
                foreach(int value in new[]{15,25,45,60,90})
                {
                    var button=Btn(value+" min",delegate{
                        o.FocusMinutes=value;
                        Save();
                        Navigate(5,true);
                    },false,value==o.FocusMinutes);
                    button.Padding=new Thickness(12,8,12,8);
                    minutes.Children.Add(Space(button,5));
                }
                options=minutes;
            }
            options.HorizontalAlignment=HorizontalAlignment.Right;
            options.VerticalAlignment=VerticalAlignment.Bottom;
            hero.Children.Add(Space(options,0,0,22,24));
            Body.Children.Add(Space(hero,0,0,0,11));
            Toggle("Pause live wallpaper during focus","Resume normal playback when the timer pauses or ends.",
                o.PauseForFocus,v=>o.PauseForFocus=v);

            var heading=Stack();
            var rows=Stack();
            Body.Children.Add(Space(heading,0,9,0,12));
            var editor=new TextBox {
                Text=taskDraft,FontSize=14,MaxLength=180,Foreground=Paint(ink),CaretBrush=Paint(red),
                Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,
                Padding=new Thickness(7,0,8,0)
            };
            AutomationProperties.SetName(editor,"New task");
            var prompt=Space(Text("What will you work on?",14,mute),9);
            prompt.IsHitTestVisible=false;
            var field=new Grid();
            field.Children.Add(editor);
            field.Children.Add(prompt);
            Action submit=delegate{
                string title=editor.Text.Trim();
                if(title.Length==0)return;
                o.Tasks.Insert(0,new WorkItem {Title=title});
                if(deletedTask!=null)deletedIndex++;
                editor.Clear();
                Save();
                RenderTasks(heading,rows);
                editor.Focus();
            };
            var add=Btn("+   Add task",submit,true);
            Action update=delegate{
                taskDraft=editor.Text;
                prompt.Visibility=taskDraft.Length==0?Visibility.Visible:Visibility.Collapsed;
                add.IsEnabled=!String.IsNullOrWhiteSpace(taskDraft);
            };
            editor.TextChanged+=delegate{update();};
            editor.KeyDown+=delegate(object sender,KeyEventArgs args){
                if(args.Key!=Key.Enter)return;
                args.Handled=true;
                submit();
            };
            update();
            var input=Box(Pair(field,add),panel,12,8);
            editor.GotKeyboardFocus+=delegate{input.BorderBrush=Paint(red);};
            editor.LostKeyboardFocus+=delegate{input.BorderBrush=Paint(edge);};
            Body.Children.Add(input);
            Body.Children.Add(Space(rows,0,9));
            RenderTasks(heading,rows);
        }

        void RenderTasks(StackPanel heading,StackPanel rows)
        {
            heading.Children.Clear();
            rows.Children.Clear();
            int done=o.Tasks.Count(t=>t.Done);
            var summary=Row(Text("Tasks",19,ink,true));
            if(o.Tasks.Count!=0)summary.Children.Add(Space(Text(done+" of "+o.Tasks.Count+" done",13,mute),13,2));
            var actions=Row();
            if(deletedTask!=null)
            {
                var undo=Btn("Undo delete",delegate{
                    o.Tasks.Insert(Math.Min(deletedIndex,o.Tasks.Count),deletedTask);
                    deletedTask=null;
                    Save();
                    RenderTasks(heading,rows);
                });
                undo.Padding=new Thickness(10,4,10,4);
                actions.Children.Add(undo);
            }
            heading.Children.Add(Pair(summary,actions));
            if(o.Tasks.Count==0)
            {
                rows.Children.Add(Space(Text("Press Enter to add a task. Your list is saved on this PC.",13,mute),2,6));
                return;
            }
            foreach(var task in o.Tasks)
            {
                var toggle=Btn((task.Done?"Reopen ":"Complete ")+task.Title,delegate{
                    task.Done=!task.Done;
                    Save();
                    RenderTasks(heading,rows);
                });
                var mark=Text(task.Done?"\uE73E":"\uECCA",17,task.Done?"#5AE7BF":mute);
                mark.FontFamily=new FontFamily("Segoe MDL2 Assets");
                var title=Text(task.Title,14,task.Done?mute:ink);
                title.MaxWidth=706;
                title.TextWrapping=TextWrapping.Wrap;
                if(task.Done)title.TextDecorations=TextDecorations.Strikethrough;
                toggle.Content=Row(mark,Space(title,13));
                toggle.HorizontalContentAlignment=HorizontalAlignment.Left;
                toggle.Background=Brushes.Transparent;
                toggle.BorderBrush=Brushes.Transparent;
                toggle.Padding=new Thickness(11,8,8,8);
                var remove=Btn("Delete "+task.Title,delegate{
                    deletedIndex=o.Tasks.IndexOf(task);
                    deletedTask=task;
                    o.Tasks.Remove(task);
                    Save();
                    RenderTasks(heading,rows);
                });
                remove.Content="\uE74D";
                remove.FontFamily=new FontFamily("Segoe MDL2 Assets");
                remove.ToolTip="Delete task";
                remove.Padding=new Thickness(10,8,10,8);
                remove.Background=Brushes.Transparent;
                remove.BorderBrush=Brushes.Transparent;
                remove.Foreground=Paint(mute);
                rows.Children.Add(Space(Box(Pair(toggle,remove),"#16161C",11,5),0,0,0,6));
            }
        }
    }
}
