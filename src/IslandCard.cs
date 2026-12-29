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
        readonly Button compact;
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
                Width = value ? 392 : 206;
                Height = value ? 198 : 34;
                CornerRadius = new CornerRadius(value ? 24 : 17);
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

        internal IslandCard(Color tint, bool glass, Action<string> run)
        {
            command = run;
            signal = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .38));
            faint = ClockArt.Brush(Color.FromRgb(193, 195, 212));
            wash = ClockArt.Brush(Color.FromArgb(17, 255, 255, 255));
            BorderBrush = ClockArt.Brush(ClockArt.Mix(Colors.White, tint, .52, 95));
            BorderThickness = new Thickness(1);
            Background = new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .12, glass ? (byte)217 : (byte)255),
                ClockArt.Mix(ClockArt.Ink, tint, .015, glass ? (byte)240 : (byte)255), 67);
            smallTime = ClockArt.Label("", 13, Brushes.White);
            smallPower = ClockArt.Label("", 12, signal);
            var pill = Row(Glyph(Wave, 18, signal), Gap(10), smallTime, Gap(11),
                new Border { Width = 1, Height = 13, Background = BorderBrush }, Gap(11),
                smallPower, Gap(11), Glyph("M1,1 L6,6 11,1", 10, faint));
            compact = ButtonFor("Expand island", "expand", pill, 201, 30, Brushes.Transparent);
            // A tooltip at the hover target would cover the expanded controls.
            compact.ToolTip = null;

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
            details.Children.Add(Row(Shortcut("Apps", "apps", ShellStyle.Icons[0], 86, 36), Gap(6),
                Shortcut("Focus", "focus", ShellStyle.Icons[2], 86, 36), Gap(6),
                Shortcut("Wheel", "wheel", "M11,1 A10,10 0 1 1 10.99,1 M11,7 A4,4 0 1 1 10.99,7", 86, 36),
                Gap(6), Shortcut("Studio", "studio", ShellStyle.Icons[8], 86, 36)));
            SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            SetVolume(null, false);
            Expanded = false;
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
            return ButtonFor(label, key, Row(Glyph(icon, 14, signal), Gap(6), ClockArt.Label(label, 12, Brushes.White)),
                width, height, wash);
        }

        internal void SetClock(string stamp, string day, string battery)
        {
            time.Text = smallTime.Text = stamp;
            date.Text = day;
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
            title.Text = name;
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
