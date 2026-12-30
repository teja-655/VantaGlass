using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        int islandTab, editingSlot, editingShortcut;
        bool expandedSample;

        void ConfigureIsland()
        {
            if (test || quitting) return;
            o.ValidateIsland();
            shell.Configure(o.Enabled && o.ShowIsland, Tint, o.Glass, Command, o.TwentyFour,
                o.IslandStyle, o.WheelPaths, o.IslandExceptions);
        }

        void SaveIsland()
        {
            o.ValidateIsland();
            Save();
            ConfigureIsland();
            Navigate(page, true);
        }

        Color IslandTint()
        {
            return ClockArt.Accent(o.IslandStyle.Accent == "Scene" ? Tint : o.IslandStyle.Accent);
        }

        // Editing one island preference must not rebuild the dock, reapply the
        // wallpaper or queue another Windows lock screen update.
        Button IslandSwitch(string label, bool value, Action<bool> write)
        {
            var button = Btn(value ? "On" : "Off", delegate { write(!value); SaveIsland(); }, false, value);
            button.Width = 79;
            AutomationProperties.SetName(button, label + (value ? " on" : " off"));
            return button;
        }

        void IslandToggle(string name, string note, bool value, Action<bool> write)
        {
            Setting(name, note, IslandSwitch(name, value, write));
        }

        StackPanel IslandChoice(string[] labels, string current, Action<string> write)
        {
            var line = Row();
            foreach (string label in labels)
            {
                var item = Btn(label, delegate { write(label); SaveIsland(); }, false, current == label);
                item.Padding = new Thickness(12, 7, 12, 7);
                line.Children.Add(Space(item, 5));
            }
            return line;
        }

        void IslandRange(string name, string note, int value, int min, int max, int step, string units, Action<int> write)
        {
            var label = Text(value + units, 13, ink, true);
            label.Width = 87;
            label.TextAlignment = TextAlignment.Right;
            var slider = new Slider { Width = 242, Minimum = min, Maximum = max, Value = value,
                TickFrequency = step, SmallChange = step, LargeChange = 5 * step, IsSnapToTickEnabled = true,
                Foreground = Paint(red), IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(slider, name);
            Action commit = delegate {
                int selected = (int)Math.Round(slider.Value);
                if (selected == value) return;
                value = selected;
                write(selected);
                SaveIsland();
            };
            slider.ValueChanged += delegate {
                label.Text = Math.Round(slider.Value) + units;
                if (!slider.IsMouseCaptureWithin && System.Windows.Input.Mouse.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
                    commit();
            };
            slider.AddHandler(UIElement.MouseLeftButtonUpEvent,
                new System.Windows.Input.MouseButtonEventHandler(delegate { commit(); }), true);
            slider.LostMouseCapture += delegate { commit(); };
            Setting(name, note, Row(slider, label));
        }

        void IslandPage()
        {
            o.ValidateIsland();
            var config = o.IslandStyle;
            var sample = new IslandCard(IslandTint(), o.Glass, delegate { }, config)
                { Expanded = expandedSample, IsHitTestVisible = false };
            sample.SetClock(o.TwentyFour ? "21:47" : "9:47 PM", "Tue, 29 Dec", "86% AC");
            sample.SetMedia("Crimson Skyline", "VantaGlass", true, true, true, true);
            sample.SetVolume(.62, false);
            sample.SetBrightness(72);
            sample.SetTimeline(74, 207, true);
            var art = Banner(Active, expandedSample ? 325 : 217);
            art.Children.Add(Shade());
            var copy = Stack(Text("ISLAND PREVIEW", 11, "#FFBDC8", true),
                Space(Text(config.Shape + "   /   " + config.Scale + "%", 23, ink, true), 0, 5),
                Space(Text(config.Anchor + "   ·   " + config.Glow, 13, "#DDDAE7"), 0, 3),
                Space(Btn(expandedSample ? "Preview compact" : "Preview expanded", delegate {
                    expandedSample = !expandedSample;
                    Navigate(page, true);
                }), 0, 16));
            copy.HorizontalAlignment = HorizontalAlignment.Left;
            copy.Margin = new Thickness(26, 0, 0, 0);
            art.Children.Add(copy);
            var preview = new Viewbox { Child = sample, Stretch = Stretch.Uniform,
                Width = Math.Min(544, sample.Width * config.Scale / 100.0),
                MaxHeight = expandedSample ? 304 : 195, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            art.Children.Add(new Grid { Margin = new Thickness(255, 0, 10, 0), Children = { preview } });
            Body.Children.Add(art);
            var tabs = Row();
            string[] names = { "Style", "Position", "Content", "Shortcuts", "Behavior" };
            for (int i = 0; i < names.Length; i++)
            {
                int id = i;
                tabs.Children.Add(Space(Btn(names[id], delegate { islandTab = id; Navigate(page); }, false, islandTab == id), 0, 0, 6));
            }
            Body.Children.Add(Space(Pair(tabs, Row(Space(Text("Show on desktop", 13, mute), 0, 0, 9),
                IslandSwitch("Show island on desktop", o.ShowIsland, x => o.ShowIsland = x))), 0, 15, 0, 14));
            if (islandTab == 0) IslandAppearance(config);
            if (islandTab == 1) IslandPosition(config);
            if (islandTab == 2) IslandContents(config);
            if (islandTab == 3) IslandShortcuts(config);
            if (islandTab == 4) IslandBehavior(config);
        }

        void IslandAppearance(IslandSettings c)
        {
            var presets = Row();
            foreach (string name in new[] { "Scene", "Obsidian", "Aurora", "Midnight", "Cinema", "Minimal" })
            {
                string key = name;
                var b = Btn(key, delegate { c.Preset(key); o.Glass = true; SaveIsland(); });
                b.Padding = new Thickness(10, 7, 10, 7);
                presets.Children.Add(Space(b, 5));
            }
            Setting("Presets", "Keep your position, actions and app rules.", presets);
            Setting("Shape", "Notch meets the screen edge at zero vertical offset.",
                IslandChoice(IslandSettings.Shapes, c.Shape, x => c.Shape = x));
            var colors = Row(Btn("Scene", delegate { c.Accent = "Scene"; SaveIsland(); }, false, c.Accent == "Scene"));
            foreach (string swatch in new[] { "#FF214E", "#FF9762", "#73F1D7", "#86CAFF", "#A799FF", "#EEEAF5" })
            {
                string color = swatch;
                var b = Btn(color, delegate { c.Accent = color; SaveIsland(); });
                b.Content = new System.Windows.Shapes.Ellipse { Fill = Paint(color), Height = 17, Width = 17 };
                b.ToolTip = color;
                b.Padding = new Thickness(8);
                if (c.Accent == color) b.BorderBrush = Brushes.White;
                colors.Children.Add(Space(b, 5));
            }
            colors.Children.Add(Space(Btn("Custom RGB", delegate {
                if (test) return;
                using (var picker = new Forms.ColorDialog { FullOpen = true, AnyColor = true })
                {
                    Color tint = IslandTint();
                    picker.Color = System.Drawing.Color.FromArgb(tint.R, tint.G, tint.B);
                    if (picker.ShowDialog() != Forms.DialogResult.OK) return;
                    c.Accent = String.Format("#{0:X2}{1:X2}{2:X2}", picker.Color.R, picker.Color.G, picker.Color.B);
                    SaveIsland();
                }
            }), 6));
            Setting("Accent", c.Accent == "Scene" ? "Follows the active scene and clock palette." : "Custom color  " + c.Accent, colors);
            Setting("Surface", "Glass lets the wallpaper show through.",
                IslandChoice(new[] { "Glass", "Solid" }, o.Glass ? "Glass" : "Solid", x => o.Glass = x == "Glass"));
            if (o.Glass) IslandRange("Opacity", "Keeps controls and text at full contrast.", c.Opacity, 35, 100, 1, "%", x => c.Opacity = x);
            Setting("Edge glow", "A tinted rim or slow, shifting colors.", IslandChoice(IslandSettings.Glows, c.Glow, x => c.Glow = x));
            if (c.Glow == "Pulse" || c.Glow == "Aurora")
            {
                IslandRange("Glow cycle", "Longer cycles move more slowly.", c.Period, 2, 16, 1, " s", x => c.Period = x);
                IslandToggle("Save power", "Keep the edge still while running on battery.", c.PowerSaver, x => c.PowerSaver = x);
            }
        }

        void IslandPosition(IslandSettings c)
        {
            var anchors = Stack();
            foreach (string edgeName in new[] { "Top", "Bottom" })
            {
                var positions = Row();
                foreach (string name in IslandSettings.Anchors.Where(x => x.StartsWith(edgeName)))
                {
                    string value = name;
                    var action = Btn(value, delegate { c.Anchor = value; c.X = c.Y = 0; SaveIsland(); }, false, c.Anchor == value);
                    action.Width = 127;
                    positions.Children.Add(Space(action, 6, 3, 0, 3));
                }
                anchors.Children.Add(positions);
            }
            Setting("Anchor", "Changing the anchor resets both offsets. The island stays in the usable screen area.", anchors);
            IslandRange("Scale", "Applies to compact and expanded controls.", c.Scale, 70, 160, 5, "%", x => c.Scale = x);
            IslandRange("Horizontal offset", "Negative moves left. Positive moves right.", c.X, -2000, 2000, 5, " px", x => c.X = x);
            IslandRange("Vertical offset", "Negative moves up. Positive moves down.", c.Y, -1200, 1200, 5, " px", x => c.Y = x);
            Setting("Restore placement", "Top center at normal size.", Btn("Reset", delegate {
                c.Anchor = "Top center"; c.X = c.Y = 0; c.Scale = 100; SaveIsland();
            }));
        }

        void IslandContents(IslandSettings c)
        {
            Setting("Signature", "Choose a compact symbol.", IslandChoice(IslandSettings.Motifs, c.Motif, x => c.Motif = x));
            IslandToggle("Time", "Uses your clock’s 12- or 24-hour setting.", c.Clock, x => c.Clock = x);
            IslandToggle("Date", "Show the local day and month.", c.Date, x => c.Date = x);
            IslandToggle("Battery", "Show the charge level or AC power status.", c.Battery, x => c.Battery = x);
            IslandToggle("Now playing", "Show the title and a play button when supported. Refreshes every six seconds while compact.", c.Media, x => c.Media = x);
            IslandToggle("Compact shortcuts", "The first two shortcuts flank the compact island.", c.CompactActions, x => c.CompactActions = x);
            IslandToggle("Expanded shelf", "Show your four shortcuts below media and volume.", c.Shelf, x => c.Shelf = x);
            if (c.Shelf) IslandToggle("Quick banks", "Switch between your shortcuts, desktop actions and Windows settings.", c.QuickBanks, x => c.QuickBanks = x);
            IslandToggle("Cover art", "Show artwork supplied by the active player while expanded.", c.ShowArtwork, x => c.ShowArtwork = x);
            IslandToggle("Track position", "Show elapsed time and seek in supported media players.", c.ShowTimeline, x => c.ShowTimeline = x);
        }

        WrapPanel ActionChoices(string selected, string omit, Action<string> choose)
        {
            var options = new WrapPanel();
            for (int i = 0; i < IslandSettings.Commands.Length; i++)
            {
                string action = IslandSettings.Commands[i];
                if (action == omit) continue;
                var item = Btn(IslandSettings.Captions[i], delegate { choose(action); }, false, action == selected);
                item.Width = 121;
                item.ToolTip = action == "pause" ? "Pause or resume the wallpaper" : IslandSettings.Captions[i];
                options.Children.Add(Space(item, 0, 0, 6, 6));
            }
            return options;
        }

        void IslandShortcuts(IslandSettings c)
        {
            var slots = Row();
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                string label = IslandSettings.Captions[Array.IndexOf(IslandSettings.Commands, c.Shortcuts[i])];
                slots.Children.Add(Space(Btn((i + 1) + "   " + label, delegate {
                    editingShortcut = slot; expandedSample = true; Navigate(page, true);
                }, false, editingShortcut == slot), 5));
            }
            Setting("Shortcut order", "Select a position, then choose an action.", slots);
            Section("Position " + (editingShortcut + 1));
            Body.Children.Add(Box(ActionChoices(c.Shortcuts[editingShortcut], "island", delegate(string key) {
                c.Shortcuts[editingShortcut] = key; c.Shelf = true; expandedSample = true; SaveIsland();
            })));
            Setting("More actions", "Assign local apps and folders to your circular menu.", Btn("Edit wheel", () => Navigate(10)));
        }

        void IslandBehavior(IslandSettings c)
        {
            Setting("Open controls", "Click mode keeps the panel open until you close it.",
                IslandChoice(new[] { "Hover", "Click" }, c.Hover ? "Hover" : "Click", x => c.Hover = x == "Hover"));
            if (c.Hover)
            {
                IslandRange("Open delay", "Ignore short passes across the island.", c.HoverDelay, 50, 1200, 25, " ms", x => c.HoverDelay = x);
                IslandRange("Close delay", "Time after the pointer leaves the panel.", c.CloseDelay, 150, 2500, 25, " ms", x => c.CloseDelay = x);
            }
            IslandToggle("Panel motion", "Animate the contents when opening and closing. Respects Windows animation settings.", c.Motion, x => c.Motion = x);
            IslandToggle("Hide in full screen", "Respond to Windows full-screen and presentation status.", c.HideFullscreen, x => c.HideFullscreen = x);
            Section("Foreground apps");
            Setting("While a listed app is active", "Move places the island at the opposite edge.",
                IslandChoice(new[] { "Hide", "Move" }, c.HideInApps ? "Hide" : "Move", x => c.HideInApps = x == "Hide"));
            Setting("Choose applications", "Match the executable name on this PC.", Btn("+  Add app", delegate {
                if (test) return;
                if (o.IslandExceptions.Length >= 64) { Say("Remove an app before adding another."); return; }
                string app = FindIslandProgram();
                if (app == null) return;
                o.IslandExceptions = o.IslandExceptions.Concat(new[] { Path.GetFileNameWithoutExtension(app) }).ToArray();
                SaveIsland();
            }));
            foreach (string app in o.IslandExceptions)
            {
                string entry = app;
                Setting(entry + ".exe", c.HideInApps ? "Hide the island" : "Move to opposite edge", Btn("Remove", delegate {
                    o.IslandExceptions = o.IslandExceptions.Where(x => x != entry).ToArray(); SaveIsland();
                }));
            }
        }

        string FindIslandProgram()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Choose an application", CheckFileExists = true,
                Filter = "Windows applications (*.exe)|*.exe" };
            return dialog.ShowDialog(win) == true ? dialog.FileName : null;
        }

        void WheelPage()
        {
            o.ValidateIsland();
            var c = o.IslandStyle;
            string[] places = { "Top", "Upper right", "Right", "Lower right", "Bottom", "Lower left", "Left", "Upper left", "Center" };
            var wheel = ShellStyle.Actions(IslandTint(), c, o.WheelPaths, delegate(int slot) {
                editingSlot = slot; Navigate(page, true);
            }, editingSlot);
            var editor = Stack(Text("EDIT POSITION", 11, red, true),
                Space(Text(places[editingSlot] + "   /   " + ShellStyle.SlotLabel(c, o.WheelPaths, editingSlot), 19, ink, true), 0, 6),
                Space(Text("Select a segment on the wheel, then assign its action.", 13, mute), 0, 5, 0, 14),
                ActionChoices(String.IsNullOrEmpty(o.WheelPaths[editingSlot]) ? c.Wheel[editingSlot] : "", "wheel", delegate(string key) {
                    c.Wheel[editingSlot] = key; o.WheelPaths[editingSlot] = null; SaveIsland();
                }));
            editor.Width = 392;
            var art = new Grid { Width = 370, Height = 388, Children = { wheel } };
            Body.Children.Add(Space(Box(Pair(art, editor)), 0, 0, 0, 10));
            string path = o.WheelPaths[editingSlot];
            Setting("Local destination", String.IsNullOrEmpty(path) ? "Choose an installed program or folder for " + places[editingSlot].ToLowerInvariant() + "." : path,
                Row(Btn("Choose app", delegate {
                    if (!test) SetWheelPath(FindIslandProgram());
                }), Space(Btn("Choose folder", delegate {
                    if (test) return;
                    using (var browser = new Forms.FolderBrowserDialog { Description = "Choose a local folder", ShowNewFolderButton = false })
                        if (browser.ShowDialog() == Forms.DialogResult.OK) SetWheelPath(browser.SelectedPath);
                }), 6)));
            IslandRange("Wheel radius", "The menu fits the monitor under your pointer.", c.WheelRadius, 138, 290, 2, " px", x => c.WheelRadius = x);
            IslandToggle("Launch on dwell", "Rest on an outer action to open it. The center always requires a click.", c.Dwell, x => c.Dwell = x);
            if (c.Dwell) IslandRange("Dwell time", "Move away to cancel.", c.DwellDelay, 450, 2000, 50, " ms", x => c.DwellDelay = x);
            Setting("Restore wheel", "Reset actions, local paths, radius and dwell settings.", Btn("Reset wheel", delegate {
                var defaults = new IslandSettings();
                c.Wheel = defaults.Wheel; c.WheelRadius = defaults.WheelRadius;
                c.Dwell = false; c.DwellDelay = defaults.DwellDelay;
                o.WheelPaths = new string[9]; SaveIsland();
            }));
        }

        void SetWheelPath(string path)
        {
            if (String.IsNullOrEmpty(path)) return;
            if (!IslandSettings.ValidTarget(path) || (!Directory.Exists(path) &&
                (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))))
            {
                Say("Select an existing folder or executable on a local drive.");
                return;
            }
            o.WheelPaths[editingSlot] = path;
            SaveIsland();
        }
    }
}
