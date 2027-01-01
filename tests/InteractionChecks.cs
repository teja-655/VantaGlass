using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace VantaGlass
{
    // Invoked by --test-controls after creating the WPF application. Do not start
    // the tray, show a window or enumerate-and-click controls indiscriminately.
    internal static class InteractionChecks
    {
        internal static int Run()
        {
            string previous = Store.Root, warning = Store.Warning;
            string scratch = Path.Combine(Path.GetTempPath(), "VantaGlass-controls-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            try
            {
                Store.Root = scratch;
                Store.Warning = "";
                using (var studio = new Studio(new Options(), true)) studio.CheckInteractions();
                return 0;
            }
            finally
            {
                Store.Root = previous;
                Store.Warning = warning;
                File.Delete(Path.Combine(scratch, "settings.json"));
                File.Delete(Path.Combine(scratch, "settings.json.bak"));
                Directory.Delete(scratch);
            }
        }
    }

    internal sealed partial class Studio
    {
        int uiAssertions, uiClicks, uiRanges, uiFields;
        readonly HashSet<int> testedPages = new HashSet<int>();

        static IEnumerable<T> TestControls<T>(DependencyObject node) where T : FrameworkElement
        {
            var element = node as UIElement;
            if (element != null && (element.Visibility != Visibility.Visible || !element.IsHitTestVisible)) yield break;
            if (node is T) yield return (T)node;
            foreach (var item in LogicalTreeHelper.GetChildren(node))
            {
                var child = item as DependencyObject;
                if (child != null) foreach (var result in TestControls<T>(child)) yield return result;
            }
        }

        T TestFind<T>(string name, DependencyObject root = null, int occurrence = 0) where T : FrameworkElement
        {
            var found = TestControls<T>(root ?? Body).Where(x => AutomationProperties.GetName(x) == name).Skip(occurrence).FirstOrDefault();
            if (found == null) throw new InvalidOperationException(pages[page] + " is missing " + name);
            return found;
        }

        void TestAssert(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(pages[page] + " failed " + detail);
            uiAssertions++;
        }

        void TestClick(string name, DependencyObject root = null, int occurrence = 0)
        {
            TestPress(TestFind<Button>(name, root, occurrence));
        }

        void TestPress(Button button)
        {
            if (!button.IsEnabled) throw new InvalidOperationException("Disabled control " + AutomationProperties.GetName(button));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
            uiClicks++;
        }

        void TestEnter(string field, string text)
        {
            TestFind<TextBox>(field).Text = text;
            uiFields++;
        }

        void TestToggle(string label, Func<bool> value)
        {
            bool before = value();
            TestClick(label + (before ? " on" : " off"));
            TestAssert(value() != before, label);
        }

        void TestRange(string label, double minimum, double maximum, Func<double> read, int index = 0)
        {
            foreach (double target in new[] { minimum, maximum })
            {
                var control = TestFind<Slider>(label, Body, index);
                TestAssert(control.Minimum == minimum && control.Maximum == maximum && control.IsEnabled, label + " bounds");
                control.Value = target;
                // A local WPF release also commits a drag if the physical mouse is down.
                if (Math.Abs(read() - target) > .0001)
                    control.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                        { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
                TestAssert(Math.Abs(read() - target) < .0001, label + " at " + target);
                uiRanges++;
            }
        }

        void TestPage(int index)
        {
            TestClick(pages[index], Get<StackPanel>("Nav"));
            var frame = (FrameworkElement)win.Content;
            frame.Measure(new Size(1124, 734));
            frame.Arrange(new Rect(0, 0, 1124, 734));
            frame.UpdateLayout();
            TestAssert(page == index && Body.Children.Count > 0 && Get<TextBlock>("Heading").Text == pages[index],
                "navigation to " + pages[index]);
            testedPages.Add(index);
        }

        internal void CheckInteractions()
        {
            if (!test || win.IsVisible || o.Enabled) throw new InvalidOperationException("An isolated test studio is required.");
            TestGalleryAndSchedule();
            TestClockControls();
            TestIslandControls();
            TestPointersAndFocus();
            TestSettingsAndDock();
            TestWidgetControls();
            TestLockAndWheel();
            TestPlaybackControls();
            TestStatsAndRules();
            TestSavedControls();
            TestNativeStudio();
            TestShellEditor();
            TestWindowsFinishes();
            TestFrames();
            TestDesktopSetup();
            TestAssert(!o.Enabled && !win.IsVisible && tray == null && clock == null && dock == null && meter == null &&
                standby == null && registered.Count == 0 && desktopWidgets.Count == 0 && !style.PointersActive &&
                preview == null && !pulse.IsEnabled, "isolation");
            Console.WriteLine("Controls passed on {0} pages. {1} assertions, {2} routed clicks, {3} slider endpoints, {4} text edits.",
                testedPages.Count, uiAssertions, uiClicks, uiRanges, uiFields);
        }

        void TestGalleryAndSchedule()
        {
            TestPage(0);
            TestClick("Browse");
            TestAssert(browseOnly, "manual wallpaper browsing");
            TestClick("Midnight Sakura");
            TestClick("Enable click to play");
            TestAssert(!browseOnly && o.Selected=="sakura", "direct wallpaper clicks");
            TestClick("Favorite"); TestClick("Pin"); TestClick("+ Playlist");
            TestAssert(o.Selected == "sakura" && o.Favorites.Single() == "sakura" &&
                o.Starred.Single() == "sakura" && o.Queue.Single() == "sakura", "favorite, pin and queue");
            TestClick("Unfavorite"); TestClick("Unpin"); TestClick("Remove from playlist");
            TestAssert(o.Favorites.Count == 0 && o.Starred.Count == 0 && o.Queue.Count == 0, "reverse gallery actions");
            TestClick("Favorite"); TestClick("Pin"); TestClick("+ Playlist");
            foreach (string filter in new[] { "Pinned", "Favorites", "Still", "Live", "All" })
            {
                TestClick(filter);
                int cards = TestControls<Button>(Body).Count(x => x.ToolTip as string == AutomationProperties.GetName(x));
                int expected = filter == "Live" ? 2 : filter == "All" ? 3 : 1;
                TestAssert(galleryFilter == filter && cards == expected, "filter " + filter);
            }
            TestEnter("Search wallpaper names", "crossing"); TestClick("Search");
            TestClick("Sakura Crossing");
            TestAssert(o.Selected == "crossing" && query == "crossing", "search and selection");
            TestClick("Clear"); TestClick("Move left");
            TestAssert(query == "" && Sorted()[1].Id == "crossing", "clear and reorder");
            TestClick("Move right");
            TestAssert(Sorted()[2].Id == "crossing", "restore order");
            TestClick("Move right");
            TestAssert(Sorted()[2].Id == "crossing" && Get<TextBlock>("Message").Text.Contains("edge"), "stop at group edge");
            TestClick("Adjust display"); TestAssert(page == 11, "display link");
            TestClick("Wallpapers"); TestAssert(page == 0, "back to gallery");
            TestClick("Edit schedule");
            TestAssert(page == 1, "gallery link");
            TestPage(1);
            TestEnter("Day begins", "24:00"); TestClick("Save hours");
            TestAssert(o.StartDay == 420 && Get<TextBlock>("Message").Text.Contains("24-hour"), "invalid day rejected");
            TestEnter("Day begins", "20:00"); TestClick("Save hours");
            TestAssert(o.StartDay == 420 && o.StartNight == 1200, "equal times rejected");
            TestEnter("Day begins", "00:00"); TestEnter("Night begins", "23:59");
            TestToggle("Weekend hours", () => o.Weekends);
            TestAssert(TestFind<TextBox>("Day begins").Text == "00:00", "draft survives weekend toggle");
            TestEnter("Weekend day begins", "06:45"); TestEnter("Weekend night begins", "21:30");
            TestClick("Save hours");
            TestAssert(o.StartDay == 0 && o.StartNight == 1439 && o.WeekendDay == 405 && o.WeekendNight == 1290, "saved hours");
            TestClick("›"); TestClick("›", Body, 1);
            TestAssert(o.Day == "crossing" && o.Night == "sakura", "both scene selectors");
            TestClick("Resume schedule", Tools);
            TestAssert(!o.Cycle && !o.ByTheme && o.Override == "", "resume schedule");
        }

        void TestClockControls()
        {
            TestPage(2);
            TestClick("Day");
            foreach (string face in Options.Faces) { TestClick(face); TestAssert(o.ClockFace == face, face); }
            TestEnter("Custom clock color", "xyz"); TestClick("Set");
            TestAssert(o.ClockTint == "Scene", "invalid color rejected");
            TestEnter("Custom clock color", "ab125f"); TestClick("Set");
            TestClick("Copy day to night");
            TestAssert(o.NightTint == "#AB125F" && o.ClockFace == o.NightFace, "profile copy");
            TestClick("Night"); TestClick("Analog"); TestClick("#7ACDFF");
            TestAssert(o.ClockFace == "Outline" && o.NightFace == "Analog" && o.NightTint == "#7ACDFF", "independent profiles");
            TestClick("Copy night to day"); TestAssert(o.ClockFace == "Analog" && o.ClockTint == "#7ACDFF", "reverse profile copy");
            foreach (var font in Options.Fonts) { TestClick(font); TestAssert(o.ClockFont == font, font); }
            foreach (var date in Options.Dates) { TestClick(date); TestAssert(o.ClockDate == date, "date " + date); }
            foreach (var zone in Options.Zones) { TestClick(zone, Body, zone == "Off" ? 1 : 0); TestAssert(o.ClockZone == zone, zone); }
            TestClick("Rose"); TestAssert(o.Color == "Rose", "desktop color");
            TestToggle("Clock with live desktop", () => o.ShowClock);
            TestToggle("Lock position", () => o.ClockLocked);
            TestToggle("Shortcut strip", () => o.ClockShortcuts);
            TestRange("Clock size", .45, 2.75, () => o.Scale);
            TestClick("Larger clock"); TestAssert(o.Scale == 2.75, "upper scale limit");
            TestClick("Smaller clock"); TestAssert(o.Scale == 2.70, "scale step");
            TestClick("12 hour"); TestClick("35%"); TestClick("Tokyo"); TestClick("Pinned");
            TestToggle("Seconds", () => o.ClockSeconds);
            TestEnter("Clock caption", "  Lunar watch  "); TestClick("Save");
            TestAssert(!o.TwentyFour && o.ClockZone == "Tokyo" && o.ClockOpacity == .35 &&
                o.ClockCaption == "Lunar watch" && o.ClockCalendar == "Pinned", "format, opacity, caption, zone and calendar");
            foreach (string place in Options.Anchors) { TestClick(place); TestAssert(o.ClockAnchor == place && o.X < 0 && o.Y < 0, place); }
            TestClick("Clock only"); TestAssert(o.ClockOnly && clock == null, "clock-only preference");
            TestClick("Stop clock only");
            TestClick("Reset clock", Tools);
            TestAssert(!o.ClockOnly && o.ClockFace == "Glass" && o.NightFace == "Cinema" &&
                o.Scale == 1.5 && o.ClockCaption == "" && !o.ClockSeconds, "reset clock");
        }

        void TestIslandControls()
        {
            TestPage(3);
            var c = o.IslandStyle;
            TestToggle("Show island on desktop", () => o.ShowIsland);
            TestClick("Obsidian"); TestAssert(c.Glow == "Pulse" && c.Shape == "Notch", "Obsidian preset");
            TestClick("Minimal"); TestAssert(!c.Battery && c.Scale == 90, "Minimal preset");
            TestClick("Midnight"); TestAssert(c.CompactActions && c.Motif == "Cat", "Midnight preset");
            TestClick("Cinema");
            TestAssert(c.Media && c.Motif == "Pulse" && c.Accent == "#FF3559" && c.Opacity == 95, "Cinema preset");
            TestClick("Scene"); TestAssert(c.Accent == "Scene" && c.Shape == "Pill", "Scene preset");
            TestClick("Aurora");
            TestAssert(c.Media && c.Glow == "Aurora" && c.Shape == "Wide", "Aurora preset");
            TestClick("#FF214E"); TestAssert(c.Accent == "#FF214E", "island accent");
            TestClick("Solid"); TestAssert(!o.Glass && !TestControls<Slider>(Body).Any(x => AutomationProperties.GetName(x) == "Opacity"), "solid surface");
            TestClick("Glass"); TestToggle("Save power", () => c.PowerSaver);
            TestClick("Preview expanded"); TestAssert(expandedSample, "expanded preview");
            foreach (string shape in IslandSettings.Shapes) { TestClick(shape); TestAssert(c.Shape == shape, shape); }
            TestRange("Opacity", 35, 100, () => c.Opacity);
            TestRange("Glow cycle", 2, 16, () => c.Period);
            TestClick("Position");
            foreach (var anchor in IslandSettings.Anchors) { TestClick(anchor); TestAssert(c.Anchor == anchor, anchor); }
            TestRange("Scale", 70, 160, () => c.Scale);
            TestRange("Horizontal offset", -2000, 2000, () => c.X);
            TestRange("Vertical offset", -1200, 1200, () => c.Y);
            var area = new Rect(0, 0, 800, 600);
            TestAssert(c.Anchor == "Bottom right" && area.Contains(ShellStyle.Place(area, new Size(392, 234), c, false)), "clamped position");
            TestClick("Reset"); TestClick("Content");
            foreach (var motif in IslandSettings.Motifs) { TestClick(motif); TestAssert(c.Motif == motif, motif); }
            TestClick("Cat");
            TestToggle("Time", () => c.Clock);
            TestToggle("Date", () => c.Date);
            TestToggle("Battery", () => c.Battery);
            TestToggle("Now playing", () => c.Media);
            TestToggle("Quick banks", () => c.QuickBanks);
            TestToggle("Cover art", () => c.ShowArtwork);
            TestToggle("Track position", () => c.ShowTimeline);
            TestToggle("Expanded shelf", () => c.Shelf);
            TestToggle("Compact shortcuts", () => c.CompactActions);
            TestClick("Shortcuts"); TestClick("2   Focus"); TestClick("Sound");
            TestAssert(c.Shortcuts[1] == "sound" && c.Motif == "Cat" && c.X == 0 && c.Scale == 100, "shortcut and placement reset");
            TestClick("Behavior");
            TestRange("Open delay", 50, 1200, () => c.HoverDelay);
            TestRange("Close delay", 150, 2500, () => c.CloseDelay);
            TestToggle("Panel motion", () => c.Motion);
            TestToggle("Hide in full screen", () => c.HideFullscreen);
            TestClick("Click"); TestClick("Move");
            TestAssert(!c.Hover && !c.HideInApps && !TestControls<Slider>(Body).Any(), "trigger and foreground rule");

            // A separate card has a command recorder in place of the real host.
            var sent = new List<string>();
            var card = new IslandCard(IslandTint(), true, sent.Add);
            TestClick("Expand island", card);
            card.Expanded = true;
            card.SetBrightness(60); card.SetMedia("Test", "Artist", true, true, true, true);
            double volume = -1;
            card.VolumeChanged += v => volume = v;
            card.SetVolume(.4, false);
            TestAssert(volume < 0, "reading volume sends no change");
            TestFind<Slider>("System output volume", card).Value = 27;
            TestAssert(Math.Abs(volume - .27) < .001, "volume callback");
            foreach (string action in new[] { "Previous track", "Play or pause", "Next track", "Mute or unmute", "Display",
                "Decrease display brightness", "Increase display brightness", "Apps", "Focus", "Wheel", "Studio", "Collapse island" })
                TestClick(action, card);
            TestAssert(String.Join(" ", sent) == "expand previous play next mute display darker brighter apps focus wheel studio collapse",
                "recorded island commands");

            sent.Clear();
            var cinema = new IslandSettings();
            cinema.Preset("Cinema");
            card = new IslandCard(IslandTint(), true, sent.Add, cinema);
            double idleWidth = card.Width;
            card.SetClock("10:37 PM", "Thu, 31 Dec", "96% AC");
            card.SetMedia("A long sample title that should stay inside the island", "Artist", true, true, true, true);
            TestAssert(card.Width > idleWidth, "compact media appears when a player is available");
            TestClick("Compact play or pause", card);
            card.Expanded = true;
            var panelSize = new Size(card.Width, card.Height);
            card.SetBrightness(63);
            var cover = IslandMedia.DecodeCover(File.ReadAllBytes(Path.Combine(
                Store.Media, "Crimson-Eclipse.png")));
            TestAssert(cover != null && cover.IsFrozen && Math.Max(cover.PixelWidth, cover.PixelHeight) <= 144,
                "bounded in-memory media cover");
            card.SetArtwork(cover);
            card.SetTimeline(32, 128, true);
            var seek = TestFind<Slider>("Playback position", card);
            double requested = -1;
            card.SeekRequested += x => requested = x;
            TestAssert(seek.IsEnabled && seek.Value == 25, "media timeline");
            seek.Value = 50;
            TestAssert(requested < 0, "no seek before drag release");
            seek.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            TestAssert(requested == .5, "seek release");
            card.SetTimeline(110, 128, false);
            TestAssert(!seek.IsEnabled, "read-only timeline");
            card.SetBrightness(null);
            TestAssert(panelSize.Height == card.Height, "brightness discovery keeps buttons in place");
            foreach (string name in new[] { "Desktop bank", "Day", "Night", "Pause", "Standby",
                "Settings bank", "Network", "Bluetooth", "Power", "Display", "Shortcuts bank", "Focus" })
                TestClick(name, card);
            card.SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            TestClick("Videos", card);
            TestClick("Files", card);
            TestAssert(String.Join(" ", sent) == "play day night pause standby network bluetooth power display focus videos files",
                "compact, desktop, settings and idle routes");
            card.Expanded = false;
            TestAssert(card.Width == idleWidth, "compact idle width restored");
        }

        void TestPointersAndFocus()
        {
            TestPage(4);
            foreach (var pack in Options.Packs) { TestClick(pack); TestAssert(o.PointerPack == pack, pack); }
            TestClick("#FF254F"); TestAssert(o.PointerColor == "#FF254F", "pointer color");
            TestClick("Slow"); TestAssert(o.PointerSpeed == 10, "slow animation");
            TestClick("Smooth"); TestAssert(o.PointerSpeed == 6, "medium animation");
            TestClick("24"); TestAssert(o.PointerSize == 24, "smallest cursor");
            TestClick("72"); TestClick("Quick");
            TestToggle("Animate", () => o.Animated);
            TestToggle("Click ripple", () => o.Ripple);
            TestToggle("Motion trail", () => o.Trails);
            TestAssert(o.PointerSize == 72 && o.PointerSpeed == 3 && !style.PointersActive && glow == null, "pointer preview only");
            TestPage(5);
            TestClick("90 min"); TestAssert(o.FocusMinutes == 90, "long focus");
            TestToggle("Pause live wallpaper during focus", () => o.PauseForFocus);
            TestClick("15 min");
            var beforeStart = DateTime.UtcNow;
            TestClick("Start focus");
            TestAssert(finish.HasValue && finish.Value >= beforeStart.AddMinutes(15) &&
                finish.Value <= DateTime.UtcNow.AddMinutes(15), "start focus");
            TestClick("Pause");
            TestAssert(!finish.HasValue && remaining.TotalSeconds > 0, "pause focus");
            TestClick("Resume"); TestAssert(finish.HasValue, "resume focus");
            TestClick("Reset"); TestAssert(remaining == TimeSpan.Zero && !finish.HasValue, "reset focus");
            TestEnter("New task", "   "); TestAssert(!TestFind<Button>("+   Add task").IsEnabled, "blank task rejected");
            TestEnter("New task", "  Test task  "); TestClick("+   Add task");
            TestClick("Complete Test task"); TestAssert(o.Tasks.Single().Done, "task complete");
            TestClick("Reopen Test task"); TestClick("Delete Test task");
            TestAssert(o.Tasks.Count == 0, "task delete");
            TestEnter("New task", "Second"); TestClick("+   Add task"); TestClick("Undo delete");
            TestAssert(o.Tasks.Count == 2 && o.Tasks[1].Title == "Test task" && !o.Tasks[1].Done, "undo retains task order");
            TestEnter("New task", "Unsent draft");
            TestClick("Start focus");
            finish = DateTime.UtcNow.AddSeconds(-1);
            Tick(); Tick();
            TestAssert(!finish.HasValue && o.Completed == 1, "completion counted once");
            TestAssert(TestFind<TextBox>("New task").Text == "Unsent draft" && o.Tasks.Count == 2, "unsent draft survives completion");
        }

        void TestSettingsAndDock()
        {
            TestPage(6);
            TestClick("Reload"); TestAssert(Get<TextBlock>("Message").Text.Contains("Start desktop"), "reload disabled desktop");
            TestToggle("Wallpaper player", () => o.Wallpaper);
            TestToggle("Pause behind apps", () => o.PauseCovered);
            foreach (var battery in new[] { "Normal", "Half", "Pause" })
            {
                TestClick(battery); TestAssert(o.Battery == battery, "battery mode " + battery);
            }
            TestToggle("Still images only", () => o.AlwaysStill);
            TestToggle("Global shortcuts", () => o.Keys);
            TestClick("Customize"); TestAssert(page == 9, "standby link");
            TestPage(7);
            TestToggle("VantaGlass dock", () => o.ShowDock);
            foreach (var shape in Options.BarShapes) { TestClick(shape); TestAssert(o.DockShape == shape, shape); }
            TestClick("Top"); TestClick("Right");
            TestAssert(o.Taskbar == "Windows" && o.DockEdge == "Top" && o.DockAnchor == "Right", "edge and alignment");
            TestClick("#44C6FF"); TestAssert(o.DockColor == "#44C6FF", "dock accent");
            TestRange("Button size", 32, 72, () => o.DockSize);
            TestToggle("Compact mode", () => o.DockSmall);
            TestRange("Background opacity", 10, 100, () => o.DockOpacity);
            TestRange("Corner radius", 0, 40, () => o.DockRadius);
            TestToggle("Outline", () => o.DockBorder);
            TestRange("Rim glow", 0, 100, () => o.DockRim);
            TestToggle("Floating dock", () => o.DockFloat);
            TestRange("Edge gap", 0, 50, () => o.DockGap);
            TestToggle("Show time", () => o.DockTime);
            TestToggle("Search shortcut", () => o.DockSearch);
            TestToggle("Keep above apps", () => o.DockAlways);
            TestToggle("Auto-hide", () => o.DockAuto);
            TestToggle("Solid when maximized", () => o.DockSolidMax);
            foreach (var theme in new[] { "Midnight", "Smoke", "Crimson", "Indigo" })
                { TestClick(theme); TestAssert(o.StartStyle == theme, theme); }
            TestRange("Launcher scale", 70, 135, () => o.LauncherSize);
            TestRange("Background opacity", 65, 100, () => o.LauncherOpacity, 1);
            TestRange("Corner radius", 0, 50, () => o.LauncherRadius, 1);
            TestToggle("Folder shortcuts", () => !o.HideLocations);
            TestToggle("Search field", () => !o.HideStartSearch);
            TestAssert(o.StartStyle == "Indigo" && dock == null && library == null, "launcher preference isolated");
        }

        void TestWidgetControls()
        {
            TestPage(8);
            TestClick("Packs");
            TestClick("Add Remote work pack");
            TestAssert(o.Widgets.Select(w => w.Kind).SequenceEqual(new[] { "meeting", "week", "note" }) &&
                widgetGroup == "Mine", "starter pack created");
            TestClick("Packs");
            TestAssert(!TestFind<Button>("Add Remote work pack").IsEnabled, "pack duplicates blocked");
            TestClick("My widgets  3");
            TestClick("Undo pack");
            TestAssert(o.Widgets.Count == 0, "remove only newly created pack");
            foreach (string category in WidgetLibrary.Groups)
            {
                TestClick(category);
                TestAssert(widgetGroup == category && TestControls<Button>(Body).Count(x =>
                    AutomationProperties.GetName(x) == "+   Add") == WidgetLibrary.Items.Count(k => k.Group == category),
                    "widget gallery " + category);
            }
            var item = WidgetLibrary.Find("count").Create();
            o.Widgets.Add(item);
            Navigate(8);
            TestClick("My widgets  1"); TestClick("Hide");
            TestAssert(item.Hidden, "hide widget");
            TestClick("Show"); TestClick("Remove");
            TestAssert(o.Widgets.Count == 0, "remove widget");
            TestClick("Undo");
            TestAssert(o.Widgets.Single() == item && !item.Hidden, "restore widget");
            int saves = 0;
            var commands = new List<string>();
            Func<WidgetSetting, WidgetView> local = settings => new WidgetView(settings, o, Tint, WidgetButtons,
                delegate { saves++; }, commands.Add, delegate { }, false);
            var tally = local(item);
            var plannerSetting = WidgetLibrary.Find("meeting").Create();
            plannerSetting.Zone = "UTC";
            var meeting = local(plannerSetting);
            var instant = new DateTime(2026, 12, 31, 23, 45, 0, DateTimeKind.Utc);
            TestClick("+30 min", meeting);
            meeting.Tick(instant, true);
            TestAssert(TestControls<TextBlock>(meeting).Any(x => x.Text.StartsWith("Fri 1 Jan  +00:00")), "meeting next day");
            TestClick("−30 min", meeting);
            meeting.Tick(instant, true);
            TestAssert(TestControls<TextBlock>(meeting).Any(x => x.Text.StartsWith("Thu 31 Dec  +00:00")), "meeting backward");
            TestClick("−30 min", meeting); TestClick("Now", meeting);
            TestAssert(TestControls<TextBlock>(meeting).Any(x => x.Text == "Current time"), "meeting reset");
            TestClick("−1", tally); TestAssert(item.Count == 0, "tally lower bound");
            TestClick("+1", tally); TestClick("+10", tally);
            TestAssert(item.Count == 11 && saves == 3, "tally increments");
            TestClick("Reset", tally); TestAssert(item.Count == 0, "tally reset");
            var list = WidgetLibrary.Find("list").Create();
            list.Body = "First\nSecond";
            var checklist = local(list);
            TestClick("First", checklist); TestClick("Second", checklist); TestClick("First", checklist);
            TestAssert(list.Count == 2, "independent checklist states");
            var controls = local(WidgetLibrary.Find("controls").Create());
            TestClick("Play / pause", controls); TestClick("Island", controls); TestClick("Studio", controls);
            var scenes = local(WidgetLibrary.Find("scene").Create());
            TestClick("Day", scenes); TestClick("Night", scenes);
            var tasks = local(WidgetLibrary.Find("tasks").Create());
            TestClick("Open focus board", tasks);
            TestAssert(String.Join(" ", commands) == "pause island studio day night focus", "widget command routing");
            var calculator = local(WidgetLibrary.Find("calc").Create());
            foreach (var key in new[] { "1", "2", "×", "3", "=" }) TestClick(key, calculator);
            TestAssert(TestControls<TextBlock>(calculator).Any(x => x.Text == "36"), "calculator product");
            TestClick("÷", calculator); TestClick("0", calculator); TestClick("=", calculator);
            TestAssert(TestControls<TextBlock>(calculator).Any(x => x.Text == "Error"), "calculator handles division by zero");
            TestClick("AC", calculator); TestClick("7", calculator);
            TestAssert(TestControls<TextBlock>(calculator).Any(x => x.Text == "7"), "calculator recovery");
            var flashcards = WidgetLibrary.Find("cards").Create();
            flashcards.Body = "Question A | Answer A\nQuestion B | Answer B";
            var cards = local(flashcards);
            TestClick("Flip", cards);
            TestAssert(TestControls<TextBlock>(cards).Any(x => x.Text == "Answer A"), "reveal card");
            TestClick("Next", cards);
            TestAssert(TestControls<TextBlock>(cards).Any(x => x.Text == "Question B"), "next card begins on question");
            var streak = WidgetLibrary.Find("streak").Create();
            var habit = local(streak);
            TestClick("Check in", habit); TestClick("Check in", habit);
            TestAssert(streak.Count == 1, "one check-in per day");
            foreach (string kind in new[] { "timer", "watch" })
            {
                var setting = WidgetLibrary.Find(kind).Create();
                var view = local(setting);
                var start = TestFind<Button>("Start", view);
                TestPress(start);
                TestAssert(setting.Mark > 0 && (string)start.Content == "Pause", kind + " starts");
                setting.Mark -= TimeSpan.TicksPerSecond;
                TestClick("Pause", view);
                TestAssert(setting.Mark == 0 && setting.Held >= TimeSpan.TicksPerSecond && (string)start.Content == "Resume", kind + " pauses");
                TestClick("Resume", view);
                if (kind == "timer")
                {
                    setting.Mark -= TimeSpan.FromMinutes(setting.Goal + 1).Ticks;
                    view.Tick(DateTime.Now, true);
                    TestAssert(setting.Mark == 0 && setting.Held == TimeSpan.FromMinutes(setting.Goal).Ticks, "timer reaches limit");
                    TestClick("Again", view);
                    TestAssert(setting.Mark > 0 && setting.Held == 0, "timer restart");
                }
                TestClick("Reset", view);
                TestAssert(setting.Mark == 0 && setting.Held == 0 && (string)start.Content == "Start", kind + " resets");
            }
        }

        void TestLockAndWheel()
        {
            TestPage(9);
            TestClick("Fixed"); TestClick("Midnight Sakura");
            TestAssert(o.LockSource == "Fixed" && LockScene.Id == "sakura", "fixed source");
            TestClick("60"); TestAssert(o.IdleMinutes == 60, "idle delay");
            TestClick("Off"); TestClick("Follow");
            TestAssert(LockScene.Id == Active.Id && o.IdleMinutes == 0, "follow source");
            TestToggle("Play video scenes", () => !o.StillLock);
            TestClick("Windows lock screen");
            TestAssert(TestFind<Button>("Choose frame").IsEnabled == (LockScene.Video && LockScene.Available), "video-only frame picker");
            TestAssert(!o.LockAlbumEnabled && !o.LockAlbumImports && !TestFind<Button>("Refresh album").IsEnabled,"lock album opt-in");
            TestClick("Screen saver");
            TestAssert(lockTab=="Screen saver" && TestFind<Button>("Save VantaGlass.scr")!=null,"screen saver export");
            TestClick("Edit standby");
            TestAssert(lockTab=="Standby" && !o.SyncLock && !o.LockAlbumEnabled,"standby editor restored");
            foreach (var effect in Options.Atmospheres)
            {
                TestClick(effect);
                TestAssert(o.StandbyAtmosphere == effect, "ambient effect " + effect);
                if(effect!="None"){TestClick("Play here");TestAssert(stopMotion==null,"no live decoder in test studio");}
            }
            foreach (var face in new[] { "Classic", "Minimal", "Cinema", "Stack" })
            {
                TestClick(face); TestAssert(o.LockFace == face, face);
            }
            TestRange("Clock size", 50, 200, () => o.LockSize);
            TestRange("Dim background", 0, 85, () => o.LockShade);
            TestToggle("Time", () => o.LockTime);
            TestToggle("Date", () => o.LockDate);
            TestToggle("Battery", () => o.LockPower);
            TestAssert(!o.SyncLock && !settingLock && standby == null, "Windows lock screen untouched");
            TestPage(10);
            string[] slots = { "Apps", "Day", "Focus", "Pause", "Standby", "Night", "Videos", "Files", "Studio" };
            for (int i = 0; i < slots.Length; i++)
            {
                var ring = TestControls<Canvas>(Body).First(x => x.Children.OfType<Button>().Count() == 9);
                TestClick(slots[i], ring);
                TestAssert(editingSlot == i, "wheel selection " + i);
            }
            TestClick("Bluetooth");
            TestAssert(o.IslandStyle.Wheel[8] == "bluetooth", "assign center action");
            TestRange("Wheel radius", 138, 290, () => o.IslandStyle.WheelRadius);
            TestToggle("Launch on dwell", () => o.IslandStyle.Dwell);
            TestRange("Dwell time", 450, 2000, () => o.IslandStyle.DwellDelay);
            TestClick("Reset wheel");
            TestAssert(!o.IslandStyle.Dwell && o.IslandStyle.WheelRadius == 184 &&
                o.IslandStyle.Wheel.SequenceEqual(IslandSettings.WheelDefault), "wheel defaults");
        }

        void TestPlaybackControls()
        {
            TestPage(11);
            foreach (var mode in Options.Fits) { TestClick(mode); TestAssert(o.Fit == mode, "framing " + mode); }
            foreach (int degrees in new[] { 0, 90, 180, 270 })
                { TestClick(degrees + "°"); TestAssert(o.Rotation == degrees, "rotation " + degrees); }
            foreach (int ms in new[] { 0, 300, 500, 1000 })
                { TestClick(ms == 0 ? "Off" : ms + " ms"); TestAssert(o.FadeTime == ms, "fade " + ms); }
            TestAssert(o.Rotation == 270 && o.FadeTime == 1000, "rotation and fade");
            TestRange("Speed", 10, 400, () => o.Speed);
            TestRange("Brightness", -100, 100, () => o.Brightness);
            TestRange("Contrast", -100, 100, () => o.Contrast);
            TestRange("Saturation", -100, 100, () => o.Saturation);
            TestRange("Hue", -180, 180, () => o.Hue);
            TestRange("Sharpness", 0, 100, () => o.Sharpen);
            TestClick("Reset adjustments", Tools);
            TestAssert(o.Speed == 100 && o.Brightness == 0 && o.Contrast == 0 && o.Saturation == 0 && o.Hue == 0 &&
                o.Sharpen == 0 && o.Rotation == 0 && o.FadeTime == 500 && o.Fit == "Fill", "display reset");
            foreach (string mode in new[] { "Primary", "Mirror", "Span", "Separate" })
                { TestClick(mode); TestAssert(o.Monitors == mode, "wallpaper layout " + mode); }
            TestClick("Next scene");
            TestAssert(o.Monitors == "Separate" && o.OtherScene == "eclipse", "secondary wallpaper preference");
            TestToggle("Mute", () => o.Muted);
            TestRange("Volume", 0, 100, () => o.Volume);
            TestToggle("Mute in full screen", () => o.MuteFull);
            TestToggle("Mute under other audio", () => o.MuteOthers);
            TestPage(12);
            TestClick("Clear"); TestAssert(!o.Cycle && o.Queue.Count == 0, "clear playlist");
            TestAssert(!TestFind<Button>("Next scene").IsEnabled, "cannot advance empty playlist");
            TestClick("Add"); TestAssert(o.Queue.Single() == "eclipse", "playlist add");
            TestClick("Remove"); TestAssert(o.Queue.Count == 0, "playlist remove");
            TestClick("Select all"); TestClick("Playlist");
            TestAssert(o.Cycle && !o.ByTheme && o.Queue.Count == 3, "playlist mode");
            TestAssert(!TestFind<Button>("Up").IsEnabled, "cannot move first item up");
            TestClick("Down");
            TestAssert(o.Queue[0] == "sakura" && o.Queue[1] == "eclipse", "reorder");
            TestClick("1"); TestAssert(o.Interval == 1, "minimum interval");
            TestClick("120"); TestToggle("Shuffle", () => o.Shuffle);
            TestClick("Next scene");
            TestAssert(o.Interval == 120 && o.Queue.Contains(playingItem) && Active.Id == playingItem, "manual advance");
            TestClick("Windows theme");
            TestAssert(!o.Cycle && o.ByTheme && Active.Id == (light ? o.Day : o.Night), "theme mode");
            TestClick("Schedule"); TestAssert(!o.Cycle && !o.ByTheme, "return to schedule");
            TestClick("Folder");
            TestAssert(o.FolderMode && TestFind<Button>("Choose folder").IsEnabled, "folder picker entry");
            o.WallpaperFolder = Store.Root;
            Navigate(12, true);
            TestToggle("Include subfolders", () => o.IncludeSubfolders);
            foreach (string filter in new[] { "Videos", "Images", "All media" }) {
                TestClick(filter); TestAssert(o.FolderFilter == filter && o.IncludeSubfolders, "subfolder filter " + filter);
            }
            TestClick("Rescan");
            TestAssert(!scanning && !TestFind<Button>("Next scene").IsEnabled && !TestFind<Button>("Previous").IsEnabled,
                "empty rotation and no live scan");
            TestClick("Forget");
            TestAssert(!o.FolderMode && o.WallpaperFolder == "" && !o.IncludeSubfolders, "forget clears the path and consent");
        }

        void TestStatsAndRules()
        {
            TestPage(13);
            TestClick("Enable monitor");
            TestAssert(o.ShowMeter && meter == null, "monitor preference");
            foreach (string layout in new[] { "Solid", "Glass", "Compact" })
                { TestClick(layout); TestAssert(o.MeterStyle == layout, "monitor style " + layout); }
            foreach (string anchor in Options.Positions)
                { TestClick(anchor); TestAssert(o.MeterAnchor == anchor, "monitor position " + anchor); }
            TestClick("1 s"); TestAssert(o.MeterRefresh == 1, "fastest refresh");
            TestClick("15 s");
            TestToggle("Processor", () => o.MeterCPU);
            TestToggle("Memory", () => o.MeterRAM);
            TestToggle("Battery", () => o.MeterPower);
            TestAssert(!TestFind<Button>("Test readings").IsEnabled, "cannot sample an empty panel");
            TestToggle("Graphics", () => o.MeterGPU);
            TestToggle("Network", () => o.MeterNetwork);
            TestToggle("Disk activity", () => o.MeterDisk);
            TestToggle("Local time", () => o.MeterClock);
            TestAssert(TestFind<Button>("Test readings").IsEnabled, "readings available again");
            TestAssert(o.MeterStyle == "Compact" && o.MeterAnchor == "Lower right" && o.MeterRefresh == 15, "monitor layout");
            TestClick("Turn off"); TestAssert(!o.ShowMeter, "disable monitor");
            TestPage(14);
            TestToggle("Pause in full screen", () => o.PauseFull);
            TestToggle("Pause behind a window", () => o.PauseCovered);
            TestToggle("Play only on AC", () => o.OnlyPlugged);
            TestToggle("Pause during focus sessions", () => o.PauseForFocus);
            TestEnter("Executable names separated by commas", "  sample.exe, editor.exe  "); TestClick("Save rules");
            TestAssert(o.PausedApps == "sample.exe, editor.exe", "trim app rules");
        }

        void TestFrames()
        {
            TestPage(16);
            foreach (string value in SurfaceLook.Sets) {
                TestClick("Pair " + value);
                var expected = SurfaceLook.Preset(value);
                TestAssert(draft.Bar == expected.Bar && draft.Menu == expected.Menu && draft.Accent == expected.Accent, "pair " + value);
            }
            foreach (string value in SurfaceLook.Bars) {
                TestClick("Bar " + value);
                TestAssert(draft.Bar == value, "bar " + value);
            }
            TestClick("Bar Tiles"); TestClick("Fit Manual");
            TestAssert(!draft.FitButtons, "manual spacing");
            TestRange("Edge gap", 0, 9, () => draft.Gap);
            TestRange("Center span", 30, 80, () => draft.Width);
            TestRange("Center offset", -35, 35, () => draft.Offset);
            TestRange("Tile count", 3, 32, () => draft.Tiles);
            TestClick("Fit Auto"); TestAssert(draft.FitButtons, "automatic spacing");
            TestClick("Start menu");
            foreach (string value in SurfaceLook.Menus) {
                TestClick("Menu " + value);
                TestAssert(draft.Menu == value, "menu " + value);
            }
            TestClick("Companion Auto"); TestAssert(draft.Companion, "automatic Start companion frame");
            TestClick("Companion Off"); TestAssert(!draft.Companion, "companion frame off");
            TestRange("Menu clearance", 0, 32, () => draft.Inset);
            TestClick("Color & glow");
            foreach (var color in new[] { "Scene", "#F53E5C", "#FF593F", "#F29AD6", "#B99DFF", "#48DAFF", "#5CE2BB", "#D5E5FF" }) {
                TestClick("Color " + color);
                TestAssert(draft.Accent == color, "frame color " + color);
            }
            TestRange("Rim glow", 0, 100, () => draft.Glow);
            TestRange("Tint strength", 0, 20, () => draft.Wash);
            TestRange("Stroke", 1, 4, () => draft.Line);
            TestRange("Corner radius", 0, 32, () => draft.Radius);
            TestClick("Other windows");
            TestClick("Explorer On"); TestClick("Panels On"); TestClick("Saver Off");
            TestAssert(draft.Explorer && draft.Panels && !draft.Quiet, "optional frames and normal cadence");
            TestClick("Reset draft", Tools);
            TestAssert(!draft.Explorer && !draft.Panels && draft.Quiet && draft.Offset == o.Edges.Offset &&
                draft.Tiles == o.Edges.Tiles && draft.Accent == o.Edges.Accent && !o.RunEdges && !surfaces.Running, "discard styles");
            TestClick("Taskbar"); TestClick("Bar Off"); TestClick("Start menu"); TestClick("Menu Off");
            TestAssert(!TestFind<Button>("Apply styles", Tools).IsEnabled && !TestFind<Button>("Try 45 s", Tools).IsEnabled, "empty style");
            TestClick("Reset draft", Tools);
            TestClick("Start layout");
            TestAssert(page == 15 && shellTab == "Start menu", "open the native Start layout");
            TestPage(16); TestClick("Windows layout");
            TestAssert(page == 15, "open native layouts");
            TestClick("Layout Compact");
            TestAssert(WindowsValue("TaskbarSize") == 1 && WindowsValue("StartMenuSize") == 1 && WindowsValue("SearchboxTaskbarMode") == 1, "compact draft");
            TestClick("Layout Library");
            TestAssert(WindowsValue("TaskbarSize") == 0 && WindowsValue("TaskbarAl") == 0 && WindowsValue("ShowPinnedSection") == 0 && WindowsValue("StartMenuSize") == 2, "library draft");
            TestClick("Layout Focus");
            TestAssert(WindowsValue("ShowPinnedSection") == 1 && WindowsValue("ShowAllAppsSection") == 0 && WindowsValue("EnableTransparency") == 0, "focus draft");
            TestClick("Layout Accent");
            TestAssert(WindowsValue("ShowAllAppsSection") == 1 && WindowsValue("ColorPrevalence") == 1 && WindowsValue("StartMenuSize") == 0, "accent draft");
            TestAssert(!staged.ContainsKey("AutoHide") && changes == null && WindowsPlan().Count > 0, "native layouts keep auto-hide");
            TestClick("Discard", Tools);
        }

        bool testSystemStart;
        void TestNativeStudio()
        {
            testSystemStart=true;
            OpenNativeStudio();
            TestClick("Compare glass");
            TestClick("Try solid 30 s");
            TestAssert(staged.Count==1 && staged[WindowsFinish.Glass]==0 && !compareGlass.IsEnabled,"isolated Windows comparison");
            TestClick("Discard",Tools);
            testSystemStart=false;
            OpenStartGlass();
            TestClick("Start opacity 80");
            TestAssert(opacityDraft==80 && !TestFind<Button>("Remember").IsEnabled,"Start tab shares the guarded opacity controls");
            TestClick("Try Start 30 s");
            OpenNativeStudio();
            TestPage(15);
            TestAssert(shellTab=="Live styles" && !TestFind<Button>("Keep shape").IsEnabled &&
                !TestFind<Button>("Keep opacity").IsEnabled, "no unverified session effects");
            foreach(var name in NativeTaskbarShape.Styles)
            {
                TestClick("Shape "+name);
                TestAssert(shapeDraft==name && !shapes.Active && !shapeTrial.IsRunning,"select "+name);
            }
            TestClick("Try shape 30 s");
            TestRange("Start opacity",75,99,()=>opacityDraft);
            foreach(int preset in new[]{80,95,88})
            {
                TestClick("Start opacity "+preset);
                TestAssert(opacityDraft==preset,"opacity preset "+preset);
            }
            TestClick("Try Start 30 s");
            TestClick("Restore both",Tools);
            TestAssert(!startGlass.Running && !shapes.Active && !glassPulse.IsEnabled && changes==null, "test isolation");
            testSystemStart=true;
            foreach(var finish in WindowsFinish.All.Where(x=>x.Transparent==1)){
                OpenNativeStudio();TestClick("Check again");TestClick("Draft "+finish.Name);
                TestAssert(shellTab=="Colors & glass" && finish.Matches(WindowsValue) &&
                    staged.Keys.All(x=>ShellOption.For(x).Group==ShellOption.Colors) && changes==null,"supported finish "+finish.Name);
                if(staged.Count>0)TestClick("Discard",Tools);
            }
            testSystemStart=false;
            TestClick("Taskbar");TestClick("Alignment Left");
            TestClick("Live styles");TestClick("Windows glass",Tools);
            TestAssert(shellTab=="Colors & glass" && staged.Count==1 && WindowsValue("TaskbarAl")==0, "keep draft through live tabs");
            TestClick("Discard",Tools);
            TestClick("Taskbar");TestClick("Auto-hide On");
            TestClick("Live styles");TestClick("Draft Midnight Glass");
            TestAssert(shellTab=="Colors & glass" && WindowsFinish.All[0].Matches(WindowsValue) &&
                WindowsValue("TaskbarAl")==1 && WindowsValue("SearchboxTaskbarMode")==1 &&
                WindowsValue("AutoHide")==1 && changes==null, "Midnight Glass preserves the separate auto-hide draft");
            TestClick("Discard",Tools);
        }

        void TestShellEditor()
        {
            shellTab="Taskbar";TestPage(15);
            TestAssert(!TestFind<Button>("Apply", Tools).IsEnabled && !TestFind<Button>("Undo", Tools).IsEnabled, "clean draft");
            TestClick("Refresh", Tools);
            foreach (var tab in shellTabs)
            {
                TestClick(tab);
                foreach (var option in ShellOption.All)
                {
                    string section = option.Group == ShellOption.Start ? "Start menu" :
                        option.Group == ShellOption.Colors ? "Colors & glass" : "Taskbar";
                    if (section != tab) continue;
                    for (int i = 0; i < option.Labels.Length; i++)
                    {
                        bool selected = WindowsValue(option.Key) == i;
                        TestClick(option.Name + " " + option.Labels[i] + (selected ? " selected" : ""));
                        TestAssert(WindowsValue(option.Key) == i, option.Name + " draft selection");
                        bool dirty = observed[option.Key] != i;
                        TestAssert(TestFind<Button>("Preview 30 s", Tools).IsEnabled == dirty &&
                            TestFind<Button>("Apply", Tools).IsEnabled == dirty, option.Name + " draft actions");
                        if (dirty)
                        {
                            var item = WindowsPlan().Single();
                            TestAssert(item.Id == option.Key && item.After == i && item.Before == observed[option.Key], "planned " + option.Name);
                            TestClick("Reset " + option.Name);
                            TestAssert(staged.Count == 0 && !TestFind<Button>("Apply", Tools).IsEnabled, "reset " + option.Name);
                        }
                    }
                }
            }
            TestClick("Windows mode Light");
            TestClick("Use accent color On");
            TestAssert(WindowsValue("SystemUsesLightTheme") == 0 && WindowsValue("ColorPrevalence") == 1, "accent selects dark mode");
            TestClick("Windows mode Light");
            TestAssert(WindowsValue("ColorPrevalence") == 0, "light mode clears accent");
            TestClick("Start menu");
            TestClick("Pinned Hide"); TestClick("All apps Hide");
            bool refused = false;
            try { WindowsPlan(); } catch (InvalidOperationException) { refused = true; }
            TestAssert(refused && staged.Count == 3, "prevent empty app list across tabs");
            TestClick("Discard", Tools);
            TestAssert(staged.Count == 0 && changes == null, "discard and stay isolated from the Windows profile");
        }

        void TestSavedControls()
        {
            TestAssert(!File.Exists(Store.PathName), "test studio never writes settings");
            Store.Save(o);
            var first = Store.Load();
            TestAssert(first.WeekendDay == 405 && first.Tasks.Count == 2 && first.Tasks[1].Title == "Test task" &&
                first.IslandStyle.Shortcuts[1] == "sound" && first.PointerPack == "Rune" && first.PointerSize == 72 &&
                first.Widgets.Single().Kind == "count" && first.DockEdge == "Top" && first.LauncherSize == 135 &&
                first.LockFace == "Stack" && first.PausedApps == o.PausedApps && first.Queue.SequenceEqual(o.Queue), "settings round trip");
            first.IslandStyle.Scale = 10000;
            first.IslandStyle.Shortcuts = null;
            first.PointerSize = 1;
            first.ClockOpacity = -1;
            first.DockRadius = 999;
            first.LockShade = -5;
            first.Volume = -10;
            Store.Save(first);
            var repaired = Store.Load();
            TestAssert(repaired.IslandStyle.Scale == 160 && repaired.IslandStyle.Shortcuts.Length == 4 &&
                repaired.PointerSize == 24 && repaired.ClockOpacity == 1 && repaired.DockRadius == 40 &&
                repaired.LockShade == 0 && repaired.Volume == 0 && Store.Warning == "", "repair invalid saved preferences");
        }
    }
}
