using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace VantaGlass
{
    // Pure UI, also used by the offscreen preview. Only the host can act on commands.
    internal sealed class IslandCard : Border
    {
        const string Wave = "M1,8 L1,13 M5,4 L5,17 M9,1 L9,20 M13,6 L13,15 M17,3 L17,18 M21,8 L21,13";
        const string Play = "M3,1 L19,11 3,21 Z";
        const string Pause = "M3,2 L8,2 8,20 3,20 Z M14,2 L19,2 19,20 14,20 Z";
        const string Speaker = "M1,8 L6,8 12,3 12,19 6,14 1,14 Z ";
        const string Audible = Speaker + "M15,8 Q18,11 15,14 M18,5 Q24,11 18,17";
        const string Muted = Speaker + "M16,8 L22,14 M22,8 L16,14";
        const double Rail = 165;
        readonly Action<string> command;
        readonly Brush signal, faint, wash;
        readonly StackPanel compact;
        readonly IslandSettings style;
        readonly TextBlock smallDate, smallTrack;
        readonly Button compactTrigger;
        readonly Color tint;
        readonly Button darker, brighter;
        readonly TextBlock brightness;
        readonly StackPanel lightRow;
        bool? animating;
        internal bool OverTrigger { get { return compactTrigger.IsMouseOver; } }
        internal Button Trigger { get { return compactTrigger; } }
        internal bool ReadTrack { get { return style.Media; } }
        readonly StackPanel details;
        readonly TextBlock smallTime, smallPower, time, power, date, title, artist, percent;
        readonly Button previous, toggle, next, sound;
        readonly Slider slider;
        readonly Border level, thumb;
        bool updating, muted, playing, genericControls;

        public event Action<double> VolumeChanged;
        internal bool AdjustingVolume { get { return slider.IsMouseCaptureWithin; } }

        internal bool Expanded
        {
            get { return Child == details; }
            set
            {
                double corner = style.Shape == "Panel" ? 8 : value ? 24 : SmallHeight / 2;
                Width = value ? 392 : smallWidth;
                Height = value ? (style.Shelf ? 198 : 162) + (lightRow.Visibility == Visibility.Visible ? 36 : 0) : SmallHeight;
                CornerRadius = style.Shape == "Notch" ?
                    (style.Anchor.StartsWith("Top") ? new CornerRadius(0, 0, corner, corner) : new CornerRadius(corner, corner, 0, 0)) :
                    new CornerRadius(corner);
                Child = value ? (UIElement)details : compact;
                if (value && IsLoaded && SystemParameters.ClientAreaAnimation)
                {
                    var slide = new TranslateTransform();
                    details.RenderTransform = slide;
                    var duration = TimeSpan.FromMilliseconds(145);
                    slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-7, 0, duration)
                        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
                    details.BeginAnimation(OpacityProperty, new DoubleAnimation(.5, 1, duration));
                }
            }
        }

        readonly double smallWidth;
        double SmallHeight { get { return style.Shape == "Compact" ? 28 : style.Shape == "Wide" ? 40 : 34; } }

        internal void Animate(bool allowed)
        {
            bool motion = allowed && SystemParameters.ClientAreaAnimation;
            if (animating == motion) return;
            animating = motion;
            if (style.Glow == "Off") { BorderBrush = wash; return; }
            if (style.Glow == "Aurora")
            {
                var rim = new LinearGradientBrush();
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
            else
            {
                var rim = new SolidColorBrush(ClockArt.Mix(Colors.White, tint, .72, 168));
                if (style.Glow == "Pulse" && motion)
                {
                    var breath = new DoubleAnimation(.25, 1, TimeSpan.FromSeconds(style.Period / 2.0))
                        { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                    Timeline.SetDesiredFrameRate(breath, 15);
                    rim.BeginAnimation(Brush.OpacityProperty, breath);
                }
                BorderBrush = rim;
            }
        }

        internal IslandCard(Color tint, bool glass, Action<string> run) : this(tint, glass, run, new IslandSettings()) {}
        internal IslandCard(Color tint, bool glass, Action<string> run, IslandSettings options)
        {
            style = options;
            this.tint = tint;
            command = run;
            signal = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .38));
            faint = ClockArt.Brush(Color.FromRgb(193, 195, 212));
            wash = ClockArt.Brush(Color.FromArgb(17, 255, 255, 255));
            Animate(false);
            BorderThickness = new Thickness(style.Glow == "Aurora" || style.Glow == "Pulse" ? 1.5 : 1);
            int alpha = glass ? (int)Math.Round(2.55 * style.Opacity) : 255;
            Background = new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .12, (byte)alpha),
                ClockArt.Mix(ClockArt.Ink, tint, .015, (byte)(glass ? Math.Min(255, alpha + 16) : alpha)), 67);
            smallTime = ClockArt.Label("", 13, Brushes.White);
            smallTime.Width = 66;
            smallPower = ClockArt.Label("", 12, signal);
            smallPower.Width = 62;
            smallTrack = ClockArt.Label("", 12, Brushes.White);
            smallTrack.Width = style.Shape == "Wide" ? 158 : 111;
            smallDate = ClockArt.Label("", 12, faint);
            smallDate.Width = 92;
            var pill = Row();
            string motif = Wave;
            if (style.Motif == "Cat") motif = "M1,2 L6,6 Q11,4 16,6 L21,2 21,13 Q21,20 11,20 Q1,20 1,13 Z M7,11 L7,13 M15,11 L15,13 M10,15 L11,16 12,15";
            if (style.Motif == "Moon") motif = ShellStyle.Icons[5];
            if (style.Motif == "Orbit") motif = "M11,2 A9,9 0 1 1 10.99,2 M1,16 Q11,16 21,5";
            if (style.Motif == "Pulse") motif = "M1,11 L6,11 9,3 13,19 16,11 21,11";
            if (style.Motif != "None") pill.Children.Add(Glyph(motif, 17, signal));
            if (style.Clock) pill.Children.Add(smallTime);
            if (style.Date) pill.Children.Add(smallDate);
            if (style.Media) pill.Children.Add(smallTrack);
            if (style.Battery) pill.Children.Add(smallPower);
            if (pill.Children.Count == 0) pill.Children.Add(ClockArt.Label("VantaGlass", 12, signal));
            pill.Children.Add(Gap(4));
            pill.Children.Add(Glyph(style.Anchor.StartsWith("Top") ? "M1,1 L6,6 11,1" : "M1,6 L6,1 11,6", 10, faint));
            pill.Measure(new Size(Double.PositiveInfinity, Double.PositiveInfinity));
            double inset = style.Shape == "Wide" ? 62 : style.Shape == "Compact" ? 12 : 32;
            double width = Math.Ceiling(pill.DesiredSize.Width) + inset;
            compactTrigger = ButtonFor("Expand island", "expand", pill, width, SmallHeight - 4, Brushes.Transparent);
            compactTrigger.ToolTip = null;
            compact = Row(compactTrigger);
            smallWidth = width + 5;
            if (style.CompactActions)
            {
                compact.Children.Insert(0, CompactShortcut(style.Shortcuts[0]));
                compact.Children.Add(CompactShortcut(style.Shortcuts[1]));
                smallWidth += 64;
            }

            details = new StackPanel { Margin = new Thickness(12, 3, 12, 10) };
            time = ClockArt.Label("", 14, Brushes.White);
            date = ClockArt.Label("", 12, faint);
            date.MaxWidth = 132;
            power = ClockArt.Label("", 12, signal);
            var header = new Grid { Height = 36, Margin = new Thickness(8, 0, 0, 0) };
            var clock = Row(time, Gap(12), date);
            clock.HorizontalAlignment = HorizontalAlignment.Left;
            var state = Row(power, Gap(8), ButtonFor("Collapse island", "collapse",
                Glyph("M1,6 L6,1 11,6", 12, Brushes.White), 32, 30, Brushes.Transparent));
            state.HorizontalAlignment = HorizontalAlignment.Right;
            header.Children.Add(clock);
            header.Children.Add(state);
            details.Children.Add(header);

            title = LeftLabel(14, Brushes.White);
            artist = LeftLabel(12, faint);
            var track = new StackPanel { Width = 166, VerticalAlignment = VerticalAlignment.Center };
            track.Children.Add(title);
            track.Children.Add(artist);
            var mark = new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(12),
                Background = new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .5),
                    ClockArt.Mix(ClockArt.Ink, tint, .16), 52), Child = Glyph(Wave, 21, Brushes.White) };
            previous = ButtonFor("Previous track", "previous", Glyph("M3,2 L3,20 M19,2 L6,11 19,20 Z", 15, Brushes.White),
                32, 34, Brushes.Transparent);
            next = ButtonFor("Next track", "next", Glyph("M19,2 L19,20 M3,2 L16,11 3,20 Z", 15, Brushes.White),
                32, 34, Brushes.Transparent);
            toggle = ButtonFor("Play or pause", "play", Glyph(Play, 16, Brushes.White), 38, 38,
                ClockArt.Brush(ClockArt.Mix(ClockArt.Ink, tint, .68)));
            details.Children.Add(new Border { CornerRadius = new CornerRadius(16), Height = 60,
                Background = wash, Child = Row(mark, Gap(10), track, Gap(12), previous, Gap(3), toggle, Gap(3), next) });

            sound = ButtonFor("Mute or unmute", "mute", Glyph(Audible, 18, Brushes.White), 34, 32, Brushes.Transparent);
            percent = ClockArt.Label("", 12, faint);
            percent.Width = 42;
            var rail = new Grid { Width = Rail + 16, Height = 32, Background = Brushes.Transparent };
            rail.Children.Add(new Border { Width = Rail, Height = 4, CornerRadius = new CornerRadius(2),
                Background = ClockArt.Brush(Color.FromArgb(44, 255, 255, 255)) });
            level = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = signal,
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(8, 0, 0, 0) };
            thumb = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6),
                HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.White };
            rail.Children.Add(level);
            rail.Children.Add(thumb);
            // A native slider handles capture, click-to-seek, dragging and accessibility.
            slider = new Slider { Minimum = 0, Maximum = 100, IsMoveToPointEnabled = true,
                IsSnapToTickEnabled = true, TickFrequency = 1, Opacity = 0, Focusable = false, Cursor = Cursors.Hand };
            AutomationProperties.SetName(slider, "System output volume");
            slider.ValueChanged += delegate {
                if (updating) return;
                DrawVolume();
                if (VolumeChanged != null) VolumeChanged(slider.Value / 100);
            };
            rail.Children.Add(slider);
            var display = Shortcut("Display", "display", ShellStyle.Icons[1], 89, 32);
            var mix = Row(sound, Gap(2), rail, Gap(2), percent, Gap(11), display);
            mix.Height = 49;
            details.Children.Add(mix);
            darker = ButtonFor("Decrease display brightness", "darker", Glyph("M1,5 L11,5", 13, Brushes.White), 38, 30, wash);
            brighter = ButtonFor("Increase display brightness", "brighter", Glyph("M1,6 L11,6 M6,1 L6,11", 13, Brushes.White), 38, 30, wash);
            brightness = ClockArt.Label("", 12, signal);
            brightness.Width = 55;
            lightRow = Row(Glyph(ShellStyle.Icons[1], 17, signal), Gap(9), ClockArt.Label("Brightness", 12, faint),
                Gap(112), darker, brightness, brighter);
            lightRow.Height = 36;
            lightRow.Visibility = Visibility.Collapsed;
            details.Children.Add(lightRow);
            if (style.Shelf)
            {
                var shelf = Row();
                foreach (string key in style.Shortcuts)
                {
                    int id = Array.IndexOf(IslandSettings.Commands, key);
                    if (shelf.Children.Count > 0) shelf.Children.Add(Gap(6));
                    shelf.Children.Add(Shortcut(IslandSettings.Captions[id], key, ShellStyle.Icons[id], 86, 36));
                }
                details.Children.Add(shelf);
            }
            SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            SetVolume(null, false);
            Expanded = false;
        }

        Button CompactShortcut(string key)
        {
            int id = Array.IndexOf(IslandSettings.Commands, key);
            return ButtonFor(IslandSettings.Captions[id], key, Glyph(ShellStyle.Icons[id], 14, signal),
                32, SmallHeight - 4, Brushes.Transparent);
        }

        internal void SetBrightness(int? amount)
        {
            bool visible = amount.HasValue;
            brightness.Text = visible ? amount.Value + "%" : "";
            if (visible == (lightRow.Visibility == Visibility.Visible)) return;
            lightRow.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (Expanded) Height += visible ? 36 : -36;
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
            return ButtonFor(label, key, Row(Glyph(icon, 14, signal), Gap(5), ClockArt.Label(label, label.Length > 7 ? 10 : 12, Brushes.White)),
                width, height, wash);
        }

        internal void SetClock(string stamp, string day, string battery)
        {
            time.Text = smallTime.Text = stamp;
            date.Text = smallDate.Text = day;
            power.Text = smallPower.Text = battery;
        }

        static void Enable(UIElement control, bool enabled)
        {
            control.IsEnabled = enabled;
            control.Opacity = enabled ? 1 : .35;
        }

        internal void SetMedia(string name, string by, bool active, bool canPlay, bool canPrev, bool canNext,
            bool generic = false)
        {
            title.Text = smallTrack.Text = name;
            artist.Text = by;
            if (active != playing || generic != genericControls)
            {
                playing = active;
                genericControls = generic;
                toggle.Content = Glyph(generic ? ShellStyle.Icons[3] : playing ? Pause : Play, 16, Brushes.White);
            }
            Enable(previous, canPrev);
            Enable(toggle, canPlay);
            Enable(next, canNext);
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
