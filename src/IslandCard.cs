using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace VantaGlass
{
    // The studio and the desktop share one view. Only the host can run a command.
    internal sealed class IslandCard : Border
    {
        const string Wave = "M1,8 L1,13 M5,4 L5,17 M9,1 L9,20 M13,6 L13,15 M17,3 L17,18 M21,8 L21,13";
        const string Play = "M3,1 L19,11 3,21 Z";
        const string Pause = "M3,2 L8,2 8,20 3,20 Z M14,2 L19,2 19,20 14,20 Z";
        const string Speaker = "M1,8 L6,8 12,3 12,19 6,14 1,14 Z ";
        const string Audible = Speaker + "M15,8 Q18,11 15,14 M18,5 Q24,11 18,17";
        const string Muted = Speaker + "M16,8 L22,14 M22,8 L16,14";
        const double Rail = 214, BodyWidth = 400;
        readonly Action<string> command;
        readonly Brush signal, faint, wash, selected;
        readonly StackPanel compact, details, lightRow, bank = Row(), transport, idle;
        readonly IslandSettings style;
        readonly TextBlock smallDate, smallTrack, smallTime, time, date, title, artist, percent, brightness;
        readonly Button compactTrigger, compactPlay, previous, toggle, next, sound, powerLink;
        readonly Color tint;
        readonly Slider slider, seek;
        readonly Border level, thumb, cover, progress;
        readonly FrameworkElement timeline;
        readonly TextBlock elapsed, duration;
        readonly Button[] tabs = new Button[3];
        readonly BatteryGauge gauge, smallGauge;
        readonly double smallWidth;
        double durationSeconds;
        bool? animating;
        bool updating, muted, playing, genericControls, hasSession;
        string mediaName;
        internal bool OverTrigger { get { return compactTrigger.IsMouseOver; } }
        internal Button Trigger { get { return compactTrigger; } }
        internal bool ReadTrack { get { return style.Media; } }
        internal bool ReadArtwork { get { return style.ShowArtwork; } }
        internal bool ReadTimeline { get { return style.ShowTimeline; } }
        public event Action<double> VolumeChanged;
        public event Action<double> SeekRequested;
        internal bool AdjustingVolume { get { return slider.IsMouseCaptureWithin; } }
        double SmallHeight { get { return style.Shape == "Compact" ? 30 : style.Shape == "Wide" ? 44 : 38; } }
        double FullHeight { get { return 212 + (style.Shelf ? (style.QuickBanks ? 94 : 62) : 0); } }
        double SmallWidth { get { return smallWidth + (compactPlay.Visibility == Visibility.Visible ? SmallHeight - 6 : 0) - HiddenLabel; } }
        double HiddenLabel { get { return style.Media && !hasSession && (style.Clock || style.Date || style.Battery) ? smallTrack.Width : 0; } }

        internal bool Expanded
        {
            get { return Child == details; }
            set
            {
                double corner = style.Shape == "Panel" ? 10 : value ? 26 : SmallHeight / 2;
                bool top = style.Anchor.StartsWith("Top");
                Width = value ? Math.Max(432, SmallWidth) : SmallWidth;
                Height = value ? FullHeight : SmallHeight;
                CornerRadius = style.Shape == "Notch" ?
                    (top ? new CornerRadius(0, 0, corner, corner) : new CornerRadius(corner, corner, 0, 0)) :
                    new CornerRadius(corner);
                var content = value ? details : compact;
                Child = content;
                if (!IsLoaded || !style.Motion || !SystemParameters.ClientAreaAnimation) return;
                // Animate the contents once, never the window bounds. Per-frame resize
                // would invoke the host's placement, clock and power checks every frame.
                var scale = new ScaleTransform();
                content.RenderTransform = scale;
                content.RenderTransformOrigin = new Point(.5, top ? 0 : 1);
                var interval = TimeSpan.FromMilliseconds(value ? 175 : 110);
                var reveal = new DoubleAnimation(value ? .91 : .97, 1, interval) {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, reveal);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, reveal);
                content.BeginAnimation(OpacityProperty, new DoubleAnimation(.45, 1, interval) { FillBehavior = FillBehavior.Stop });
            }
        }

        internal void Animate(bool allowed)
        {
            bool motion = allowed && SystemParameters.ClientAreaAnimation;
            if (animating == motion) return;
            animating = motion;
            if (style.Glow == "Off") { BorderBrush = wash; return; }
            if (style.Glow == "Aurora")
            {
                var rim = new LinearGradientBrush { StartPoint = new Point(0,0), EndPoint = new Point(1,0) };
                rim.GradientStops.Add(new GradientStop(tint, 0));
                rim.GradientStops.Add(new GradientStop(Color.FromRgb(105, 237, 229), .27));
                rim.GradientStops.Add(new GradientStop(Color.FromRgb(171, 120, 255), .62));
                rim.GradientStops.Add(new GradientStop(tint, 1));
                rim.SpreadMethod = GradientSpreadMethod.Repeat;
                if (motion)
                {
                    var shift = new TranslateTransform();
                    rim.RelativeTransform = shift;
                    var glide = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(style.Period))
                        { RepeatBehavior = RepeatBehavior.Forever };
                    Timeline.SetDesiredFrameRate(glide, 15);
                    shift.BeginAnimation(TranslateTransform.XProperty, glide);
                }
                BorderBrush = rim;
            }
            else if (style.Glow == "Pulse" && motion)
            {
                var rim = new SolidColorBrush(ClockArt.Mix(Colors.White, tint, .72, 168));
                var breath = new DoubleAnimation(.35, 1, TimeSpan.FromSeconds(style.Period / 2.0))
                    { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                Timeline.SetDesiredFrameRate(breath, 15);
                rim.BeginAnimation(Brush.OpacityProperty, breath);
                BorderBrush = rim;
            }
            else
            {
                BorderBrush = new LinearGradientBrush(ClockArt.Mix(tint, Colors.White, .43, 202),
                    ClockArt.Mix(tint, ClockArt.Ink, .15, 128), 62);
            }
        }

        internal IslandCard(Color tint, bool glass, Action<string> run) : this(tint, glass, run, new IslandSettings()) {}
        internal IslandCard(Color tint, bool glass, Action<string> run, IslandSettings options)
        {
            style = options;
            this.tint = tint;
            command = run;
            signal = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .45));
            faint = ClockArt.Brush(Color.FromRgb(196, 197, 214));
            wash = ClockArt.Brush(Color.FromArgb(20, 255, 255, 255));
            selected = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .12, 61));
            Animate(false);
            BorderThickness = new Thickness(style.Glow == "Aurora" || style.Glow == "Pulse" ? 1.5 : 1);
            byte alpha = glass ? (byte)Math.Round(2.55 * style.Opacity) : (byte)255;
            var ink = Color.FromRgb(4, 5, 10);
            var surface = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(.95, .8) };
            surface.GradientStops.Add(new GradientStop(ClockArt.Mix(ink, tint, .17, alpha), 0));
            surface.GradientStops.Add(new GradientStop(ClockArt.Mix(ink, tint, .018, alpha), .42));
            surface.GradientStops.Add(new GradientStop(ClockArt.Mix(ink, tint, .055, alpha), 1));
            Background = surface;

            smallTime = ClockArt.Label("", 14, Brushes.White);
            smallTime.Width = 71;
            smallTrack = ClockArt.Label("", 12, faint);
            smallTrack.Width = style.Shape == "Wide" ? 151 : 110;
            smallDate = ClockArt.Label("", 12, faint);
            smallDate.Width = 88;
            smallGauge = new BatteryGauge(signal);
            var pill = Row();
            string motif = Wave;
            if (style.Motif == "Cat") motif = "M1,2 L6,6 Q11,4 16,6 L21,2 21,13 Q21,20 11,20 Q1,20 1,13 Z M7,11 L7,13 M15,11 L15,13 M10,15 L11,16 12,15";
            if (style.Motif == "Moon") motif = ShellStyle.Icons[5];
            if (style.Motif == "Orbit") motif = "M11,2 A9,9 0 1 1 10.99,2 M1,16 Q11,16 21,5";
            if (style.Motif == "Pulse") motif = "M1,11 L6,11 9,3 13,19 16,11 21,11";
            if (style.Motif != "None") pill.Children.Add(Glyph(motif, 18, signal));
            if (style.Clock) pill.Children.Add(smallTime);
            if (style.Date) pill.Children.Add(smallDate);
            if (style.Media) pill.Children.Add(smallTrack);
            if (style.Battery) pill.Children.Add(smallGauge);
            if (pill.Children.Count == 0) pill.Children.Add(ClockArt.Label("VantaGlass", 12, signal));
            pill.Children.Add(Gap(7));
            pill.Children.Add(Glyph(style.Anchor.StartsWith("Top") ? "M1,1 L6,6 11,1" : "M1,6 L6,1 11,6", 10, faint));
            pill.Measure(new Size(Double.PositiveInfinity, Double.PositiveInfinity));
            double inset = style.Shape == "Wide" ? 40 : style.Shape == "Compact" ? 14 : 24;
            double width = Math.Ceiling(pill.DesiredSize.Width) + inset;
            compactTrigger = ButtonFor("Expand island", "expand", pill, width, SmallHeight - 4, Brushes.Transparent);
            compactTrigger.ToolTip = null;
            compactPlay = ButtonFor("Compact play or pause", "play", Glyph(Play, 12, Brushes.White),
                SmallHeight - 6, SmallHeight - 6, selected);
            compact = Row(compactTrigger, compactPlay);
            smallWidth = width + 8;
            if (style.CompactActions)
            {
                compact.Children.Insert(0, CompactShortcut(style.Shortcuts[0]));
                compact.Children.Add(CompactShortcut(style.Shortcuts[1]));
                smallWidth += 64;
            }

            details = new StackPanel { Width = BodyWidth, VerticalAlignment = VerticalAlignment.Center };
            time = ClockArt.Label("", 19, Brushes.White);
            time.MaxWidth = 119;
            date = ClockArt.Label("", 12, faint);
            date.MaxWidth = 128;
            gauge = new BatteryGauge(signal);
            var header = new Grid { Height = 42, Margin = new Thickness(5, 0, 0, 0) };
            var clock = Row(time, Gap(12), date);
            clock.HorizontalAlignment = HorizontalAlignment.Left;
            var state = Row(gauge, Gap(8), ButtonFor("Collapse island", "collapse",
                Glyph(style.Anchor.StartsWith("Top") ? "M1,6 L6,1 11,6" : "M1,1 L6,6 11,1", 12, Brushes.White), 30, 30, wash));
            state.HorizontalAlignment = HorizontalAlignment.Right;
            header.Children.Add(clock);
            header.Children.Add(state);
            details.Children.Add(header);

            title = LeftLabel(15, Brushes.White);
            artist = LeftLabel(12, faint);
            var track = new StackPanel { Width = 176, VerticalAlignment = VerticalAlignment.Center };
            track.Children.Add(title);
            track.Children.Add(artist);
            cover = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(13) };
            SetArtwork(null);
            previous = ButtonFor("Previous track", "previous", Glyph("M3,2 L3,20 M19,2 L6,11 19,20 Z", 15, Brushes.White),
                34, 34, Brushes.Transparent);
            next = ButtonFor("Next track", "next", Glyph("M19,2 L19,20 M3,2 L16,11 3,20 Z", 15, Brushes.White),
                34, 34, Brushes.Transparent);
            toggle = ButtonFor("Play or pause", "play", Glyph(Play, 16, inkBrush), 40, 40, signal);
            transport = Row(previous, Gap(4), toggle, Gap(4), next);
            idle = Row(Shortcut("Videos", "videos", ShellStyle.Icons[6], 78, 34), Gap(4),
                ButtonFor("Files", "files", Glyph(ShellStyle.Icons[7], 16, signal), 34, 34, wash));
            elapsed = ClockArt.Label("", 11, faint);
            duration = ClockArt.Label("", 11, faint);
            elapsed.Width = duration.Width = 55;
            seek = InputRail("Playback position", false);
            progress = Bar(3, signal);
            var lane = new Grid { Width = 266, Height = 23 };
            lane.Children.Add(Bar(3, wash));
            lane.Children.Add(progress);
            lane.Children.Add(seek);
            progress.HorizontalAlignment = HorizontalAlignment.Left;
            seek.ValueChanged += delegate { DrawTimeline(); };
            seek.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(delegate {
                if (seek.IsEnabled && durationSeconds > 0 && SeekRequested != null)
                    SeekRequested(seek.Value / 100);
            }), true);
            timeline = Row(elapsed, lane, duration);
            timeline.Visibility = Visibility.Collapsed;
            var music = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            music.Children.Add(Row(cover, Gap(12), track, Gap(16), transport, idle));
            music.Children.Add(timeline);
            details.Children.Add(new Border { CornerRadius = new CornerRadius(17), Height = 84, Child = music,
                Background = new LinearGradientBrush(ClockArt.Mix(ink, tint, .26, 214),
                    ClockArt.Mix(ink, tint, .07, 128), 26),
                BorderBrush = wash, BorderThickness = new Thickness(1) });

            sound = ButtonFor("Mute or unmute", "mute", Glyph(Audible, 18, Brushes.White), 34, 32, Brushes.Transparent);
            percent = ClockArt.Label("", 12, faint);
            percent.Width = 46;
            var rail = new Grid { Width = Rail + 16, Height = 32, Background = Brushes.Transparent };
            var baseLine = Bar(5, ClockArt.Brush(Color.FromArgb(44, 255, 255, 255)));
            baseLine.Width = Rail;
            rail.Children.Add(baseLine);
            level = Bar(5, signal);
            level.HorizontalAlignment = HorizontalAlignment.Left;
            level.Margin = new Thickness(8, 0, 0, 0);
            thumb = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6),
                HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.White };
            rail.Children.Add(level);
            rail.Children.Add(thumb);
            slider = InputRail("System output volume", true);
            slider.ValueChanged += delegate {
                if (updating) return;
                DrawVolume();
                if (VolumeChanged != null) VolumeChanged(slider.Value / 100);
            };
            rail.Children.Add(slider);
            var mix = Row(sound, rail, percent, Gap(5), Shortcut("Sound", "sound", ShellStyle.Icons[10], 83, 31));
            mix.Height = 42;
            mix.ToolTip = "Scroll here to adjust the output volume";
            mix.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs args) {
                if (!slider.IsEnabled || args.Delta == 0) return;
                slider.Value = Math.Max(0, Math.Min(100, slider.Value + Math.Sign(args.Delta) * 2));
                args.Handled = true;
            };
            details.Children.Add(mix);
            var darker = ButtonFor("Decrease display brightness", "darker", Glyph("M1,5 L11,5", 13, Brushes.White), 38, 30, wash);
            var brighter = ButtonFor("Increase display brightness", "brighter", Glyph("M1,6 L11,6 M6,1 L6,11", 13, Brushes.White), 38, 30, wash);
            brightness = ClockArt.Label("", 12, signal);
            brightness.Width = 54;
            lightRow = Row(darker, brightness, brighter);
            var lightControl = new Grid { Width = 136, Height = 32 };
            powerLink = Shortcut("Power", "power", ShellStyle.Icons[13], 130, 30);
            lightControl.Children.Add(powerLink);
            lightControl.Children.Add(lightRow);
            SetBrightness(null);
            var caption = LeftLabel(12, faint);
            caption.Text = "Display controls";
            caption.Width = 135;
            details.Children.Add(Row(Glyph(ShellStyle.Icons[1], 18, signal), Gap(10), caption, lightControl, Gap(8),
                Shortcut("Display", "display", ShellStyle.Icons[9], 83, 31)));
            if (style.Shelf)
            {
                if (style.QuickBanks)
                {
                    var nav = Row();
                    var labels = new[] { "Shortcuts", "Desktop", "Settings" };
                    for (int i = 0; i < labels.Length; i++)
                    {
                        int index = i;
                        var tab = ShellStyle.ActionButton(labels[i] + " bank", ClockArt.Label(labels[i], 12, Brushes.White),
                            delegate { ShowBank(index); }, Brushes.Transparent, 11);
                        tab.Width = 130;
                        tab.Height = 26;
                        tab.Focusable = false;
                        tabs[i] = tab;
                        nav.Children.Add(tab);
                    }
                    nav.Height = 40;
                    details.Children.Add(nav);
                }
                bank.Height = style.QuickBanks ? 54 : 62;
                details.Children.Add(bank);
                ShowBank(0);
            }
            SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            SetVolume(null, false);
            Expanded = false;
        }

        static readonly Brush inkBrush = ClockArt.Brush(Color.FromRgb(10, 8, 16));
        static readonly string[] desktop = { "day", "night", "pause", "standby" };
        static readonly string[] settings = { "network", "bluetooth", "power", "display" };

        void ShowBank(int index)
        {
            if (style.QuickBanks)
                for (int i = 0; i < tabs.Length; i++)
                    tabs[i].Background = i == index ? selected : Brushes.Transparent;
            bank.Children.Clear();
            foreach (string key in index == 0 ? style.Shortcuts : index == 1 ? desktop : settings)
            {
                int id = Array.IndexOf(IslandSettings.Commands, key);
                if (bank.Children.Count > 0) bank.Children.Add(Gap(6));
                string caption = IslandSettings.Captions[id];
                var items = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                items.Children.Add(Glyph(ShellStyle.Icons[id], 16, signal));
                items.Children.Add(ClockArt.Label(caption, 12, Brushes.White));
                var action = ButtonFor(caption, key, items, 95, 50, wash);
                if (key == "pause") action.ToolTip = "Pause or resume the wallpaper";
                if (key == "standby") action.ToolTip = "Decorative standby display";
                bank.Children.Add(action);
            }
        }

        static Slider InputRail(string name, bool snap)
        {
            var input = new Slider { Minimum = 0, Maximum = 100, IsMoveToPointEnabled = true,
                IsSnapToTickEnabled = snap, TickFrequency = 1, Opacity = 0, Focusable = false, Cursor = Cursors.Hand };
            AutomationProperties.SetName(input, name);
            return input;
        }

        static Border Bar(double height, Brush color)
        {
            return new Border { Height = height, CornerRadius = new CornerRadius(height / 2), Background = color };
        }

        sealed class BatteryGauge : StackPanel
        {
            readonly Border bar, outline;
            readonly TextBlock label;
            readonly Brush accent;
            internal BatteryGauge(Brush ink)
            {
                accent = ink;
                Orientation = Orientation.Horizontal;
                VerticalAlignment = VerticalAlignment.Center;
                Width = 72;
                label = ClockArt.Label("", 12, Brushes.White);
                label.Width = 48;
                bar = Bar(7, accent);
                bar.HorizontalAlignment = HorizontalAlignment.Left;
                outline = new Border { Width = 22, Height = 13, Child = bar, Padding = new Thickness(2),
                    BorderThickness = new Thickness(1), BorderBrush = accent, CornerRadius = new CornerRadius(4) };
                Children.Add(label);
                Children.Add(outline);
                Children.Add(new Border { Width = 2, Height = 5, CornerRadius = new CornerRadius(1), Background = accent });
            }
            internal void Display(string text)
            {
                if (text == AutomationProperties.GetName(this)) return;
                AutomationProperties.SetName(this, text);
                int value;
                int end = text.IndexOf('%');
                bool ac = text.EndsWith(" AC");
                if (end < 1 || !Int32.TryParse(text.Substring(0, end), out value))
                {
                    label.Text = text;
                    label.Width = 72;
                    outline.Visibility = Children[2].Visibility = Visibility.Collapsed;
                    return;
                }
                label.Width = 48;
                label.Text = text.Substring(0, end + 1);
                outline.Visibility = Children[2].Visibility = Visibility.Visible;
                bar.Width = 16 * IslandSettings.Clamp(value, 0, 100) / 100.0;
                bar.Background = ac ? Brushes.PaleGreen : value <= 15 ? Brushes.LightCoral : accent;
                outline.BorderBrush = bar.Background;
            }
        }

        Button CompactShortcut(string key)
        {
            int id = Array.IndexOf(IslandSettings.Commands, key);
            return ButtonFor(IslandSettings.Captions[id], key, Glyph(ShellStyle.Icons[id], 14, signal),
                32, SmallHeight - 4, Brushes.Transparent);
        }

        internal void SetBrightness(int? amount)
        {
            brightness.Text = amount.HasValue ? amount.Value + "%" : "";
            lightRow.Visibility = amount.HasValue ? Visibility.Visible : Visibility.Collapsed;
            powerLink.Visibility = amount.HasValue ? Visibility.Collapsed : Visibility.Visible;
        }

        static FrameworkElement Gap(double width) { return new Border { Width = width }; }

        static StackPanel Row(params UIElement[] items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var item in items) row.Children.Add(item);
            return row;
        }

        static TextBlock LeftLabel(double size, Brush ink)
        {
            var label = ClockArt.Label("", size, ink);
            label.HorizontalAlignment = HorizontalAlignment.Stretch;
            label.TextAlignment = TextAlignment.Left;
            return label;
        }

        static UIElement Glyph(string path, double size, Brush ink)
        {
            var glyph = ClockArt.Icon(path, size);
            glyph.Stroke = ink;
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            if (path == Play || path == Pause) glyph.Fill = ink;
            return glyph;
        }

        Button ButtonFor(string name, string key, UIElement content, double width, double height, Brush fill)
        {
            var button = ShellStyle.ActionButton(name, content, delegate { command(key); },
                fill, width > 55 && key != "expand" ? 11 : height / 2);
            button.Width = width;
            button.Height = height;
            button.Focusable = false;
            return button;
        }

        Button Shortcut(string label, string key, string icon, double width, double height)
        {
            return ButtonFor(label, key, Row(Glyph(icon, 14, signal), Gap(5), ClockArt.Label(label, 12, Brushes.White)),
                width, height, wash);
        }

        internal void SetClock(string stamp, string day, string battery)
        {
            if (time.Text != stamp) time.Text = smallTime.Text = stamp;
            if (date.Text != day) date.Text = smallDate.Text = day;
            smallGauge.Display(battery);
            gauge.Display(battery);
        }

        static void Enable(UIElement control, bool enabled)
        {
            control.IsEnabled = enabled;
            control.Opacity = enabled ? 1 : .35;
        }

        internal void SetMedia(string name, string by, bool active, bool canPlay, bool canPrev, bool canNext,
            bool generic = false)
        {
            // Keep the idle view useful even if Windows has no media session.
            bool available = active || canPlay || canPrev || canNext || generic || name != "Nothing playing";
            if (mediaName != name || (available && artist.Text != by) || hasSession != available)
            {
                if (mediaName != name || !available) SetArtwork(null);
                mediaName = name;
                hasSession = available;
                title.Text = available ? name : "Media library";
                artist.Text = available ? by : "No active player";
                smallTrack.Text = available ? name : "No media";
                smallTrack.Visibility = HiddenLabel > 0 ? Visibility.Collapsed : Visibility.Visible;
                compactTrigger.Width = smallWidth - 8 - (style.CompactActions ? 64 : 0) - HiddenLabel;
                title.ToolTip = title.Text;
                artist.ToolTip = artist.Text;
                transport.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
                idle.Visibility = available ? Visibility.Collapsed : Visibility.Visible;
                SetTimeline(0, 0, false);
            }
            if (active != playing || generic != genericControls)
            {
                playing = active;
                genericControls = generic;
                var symbol = generic ? ShellStyle.Icons[3] : playing ? Pause : Play;
                toggle.Content = Glyph(symbol, 16, inkBrush);
                compactPlay.Content = Glyph(symbol, 12, Brushes.White);
            }
            compactPlay.Visibility = style.Media && canPlay ? Visibility.Visible : Visibility.Collapsed;
            if (!Expanded) Width = SmallWidth;
            Enable(previous, canPrev);
            Enable(toggle, canPlay);
            Enable(next, canNext);
        }

        internal void SetArtwork(ImageSource image)
        {
            if (image == null)
            {
                cover.Background = new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .75),
                    ClockArt.Mix(ClockArt.Ink, tint, .16), 52);
                cover.Child = Glyph(Wave, 22, Brushes.White);
                return;
            }
            cover.Child = null;
            cover.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
        }

        internal void SetTimeline(double position, double seconds, bool canSeek)
        {
            if (seek.IsMouseCaptureWithin && seconds > 0) return;
            durationSeconds = seconds;
            bool visible = style.ShowTimeline && seconds > 0 && hasSession;
            timeline.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            seek.IsEnabled = visible && canSeek;
            seek.IsHitTestVisible = seek.IsEnabled;
            if (!visible) return;
            duration.Text = ClockText(seconds);
            seek.Value = Math.Max(0, Math.Min(100, position * 100 / seconds));
            DrawTimeline();
        }

        static string ClockText(double seconds)
        {
            var stamp = TimeSpan.FromSeconds(Math.Max(0, Math.Min(360000, seconds)));
            return stamp.TotalHours >= 1 ? (int)stamp.TotalHours + stamp.ToString(@"\:mm\:ss") : stamp.ToString(@"m\:ss");
        }

        void DrawTimeline()
        {
            elapsed.Text = ClockText(durationSeconds * seek.Value / 100);
            progress.Width = 266 * seek.Value / 100;
        }

        internal void SetVolume(double? value, bool silent)
        {
            if (AdjustingVolume) return;
            bool available = value.HasValue;
            if (muted != silent)
            {
                muted = silent;
                sound.Content = Glyph(silent ? Muted : Audible, 18, silent ? signal : Brushes.White);
            }
            Enable(sound, available);
            slider.IsEnabled = available;
            thumb.Visibility = available ? Visibility.Visible : Visibility.Hidden;
            level.Opacity = muted ? .4 : 1;
            updating = true;
            slider.Value = Math.Round(value.GetValueOrDefault() * 100);
            updating = false;
            DrawVolume();
        }

        void DrawVolume()
        {
            percent.Text = slider.IsEnabled ? slider.Value.ToString("0") + "%" : "N/A";
            level.Width = Rail * slider.Value / 100;
            thumb.Margin = new Thickness(2 + level.Width, 0, 0, 0);
        }
    }
}
