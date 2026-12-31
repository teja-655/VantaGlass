using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    // Both surfaces belong to this process. Never modifies Explorer windows.
    internal sealed class ShellStyle : IDisposable
    {
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetStyle(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetStyle(IntPtr hwnd, int index, int style);
        [DllImport("shell32.dll")]
        static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
        static extern IntPtr DefWindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);

        IslandSettings style = new IslandSettings();
        string[] targets = new string[9], exceptions = new string[0];
        string fingerprint;
        bool moveAside;
        DateTime manualUntil;
        int beat;
        readonly DispatcherTimer tick = new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer hover = new DispatcherTimer(DispatcherPriority.Input);
        Action<string> dispatch;
        Window strip, wheel;
        IslandCard card;
        IslandMedia media;
        Color accent = ClockArt.Accent(null);
        bool disposed, translucent, enabled, twentyFour = true;

        public string Status
        {
            get {
                if(strip==null || !strip.IsVisible)return Suppressed()?"Island hidden by a full-screen app or visibility rule.":"Island closed.";
                return (card.Expanded?"Expanded":"Compact")+" island open · "+style.Anchor+
                    (enabled?"":" · Hides automatically after 8 seconds away.");
            }
        }

        public ShellStyle()
        {
            tick.Interval = TimeSpan.FromSeconds(1.5);
            tick.Tick += Update;
            hover.Tick += Hover;
        }

        public void Configure(bool bar, string tint, bool glass, Action<string> command, bool twentyFourHour = true)
        {
            Configure(bar, tint, glass, command, twentyFourHour, new IslandSettings(), new string[9], new string[0]);
        }

        internal void Configure(bool bar, string tint, bool glass, Action<string> command, bool twentyFourHour,
            IslandSettings preferences, string[] paths, string[] appRules)
        {
            if (disposed) return;
            string nextKey = new JavaScriptSerializer().Serialize(new object[] { preferences, paths, appRules, twentyFourHour });
            bool refresh = nextKey != fingerprint;
            fingerprint = nextKey;
            if (refresh)
            {
                style = preferences.Copy();
                targets = (string[])paths.Clone();
                exceptions = (string[])appRules.Clone();
                CloseWheel();
            }
            dispatch = command;
            bool turnedOff = enabled && !bar;
            enabled = bar;
            twentyFour = twentyFourHour;
            Color next = ClockArt.Accent(style.Accent == "Scene" ? tint : style.Accent);
            bool changed = next != accent || translucent != glass;
            accent = next;
            translucent = glass;
            if (changed || turnedOff || refresh) CloseStrip();
            if (enabled && strip == null) OpenStrip();
            else if (strip != null) Position();
        }

        static Window Surface(string title, double width, double height)
        {
            var view = new Window {
                Title = title, Width = width, Height = height,
                WindowStartupLocation = WindowStartupLocation.Manual, WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, AllowsTransparency = true,
                Background = Brushes.Transparent, UseLayoutRounding = true
            };
            TextOptions.SetTextFormattingMode(view, TextFormattingMode.Display);
            return view;
        }

        internal static Button ActionButton(string name, object content, Action onClick, Brush fill, double radius)
        {
            var shape = new FrameworkElementFactory(typeof(Border));
            shape.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            shape.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            shape.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            shape.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var inner = new FrameworkElementFactory(typeof(ContentPresenter));
            inner.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            inner.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            shape.AppendChild(inner);
            shape.Name = "Surface";
            var template = new ControlTemplate(typeof(Button)) { VisualTree = shape };
            foreach (var attribute in new [] { UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty })
            {
                var trigger = new Trigger { Property = attribute, Value = true };
                // Template triggers target the named border so local button colors still allow hover feedback.
                trigger.Setters.Add(new Setter(Border.BackgroundProperty,
                    ClockArt.Brush(Color.FromArgb(42, 255, 255, 255)), "Surface"));
                trigger.Setters.Add(new Setter(Border.BorderBrushProperty,
                    ClockArt.Brush(Color.FromArgb(125, 255, 255, 255)), "Surface"));
                template.Triggers.Add(trigger);
            }
            var button = new Button {
                Style = null, Template = template, Cursor = Cursors.Hand, Content = content,
                Background = fill, BorderBrush = Brushes.Transparent, ToolTip = name
            };
            AutomationProperties.SetName(button, name);
            button.Click += delegate { onClick(); };
            return button;
        }

        bool MatchApp()
        {
            if (exceptions.Length == 0) return false;
            int id;
            GetWindowThreadProcessId(GetForegroundWindow(), out id);
            if (id <= 0) return false;
            try
            {
                using (var process = Process.GetProcessById(id))
                    return exceptions.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception) { return false; }
        }

        bool Suppressed()
        {
            // Locked, full-screen, exclusive Direct3D or presentation mode.
            int state;
            bool matched = MatchApp();
            moveAside = matched && !style.HideInApps;
            return (matched && style.HideInApps) || (SHQueryUserNotificationState(out state) == 0 &&
                (state == 1 || (style.HideFullscreen && state >= 2 && state <= 4 && DateTime.UtcNow>=manualUntil)));
        }

        void OpenStrip()
        {
            card = new IslandCard(accent, translucent, IslandAction, style);
            var view = Surface("VantaGlass island", card.Width, card.Height);
            strip = view;
            view.Content = new Viewbox { Child = card };
            view.Topmost = true;
            view.ShowActivated = false;
            view.SourceInitialized += delegate {
                var hwnd = new WindowInteropHelper(view).Handle;
                SetStyle(hwnd, -20, GetStyle(hwnd, -20) | 0x08000080); // no activation, tool window
            };
            card.Trigger.MouseEnter += delegate {
                if (strip == view && style.Hover && !card.Expanded) Delay(style.HoverDelay);
            };
            card.Trigger.MouseLeave += delegate {
                if (strip == view && !card.Expanded) hover.Stop();
            };
            card.SizeChanged += delegate { if (strip == view) Position(); };
            view.MouseEnter += delegate {
                if (strip != view) return;
                if (card.Expanded) hover.Stop();
            };
            view.MouseLeave += delegate {
                if (strip != view) return;
                hover.Stop();
                if (card.Expanded && style.Hover) Delay(style.CloseDelay);
            };
            Update(null, EventArgs.Empty);
            tick.Start();
        }

        void Delay(int milliseconds)
        {
            hover.Stop();
            hover.Interval = TimeSpan.FromMilliseconds(milliseconds);
            hover.Start();
        }

        void Hover(object sender, EventArgs e)
        {
            hover.Stop();
            if (strip == null || !strip.IsVisible) return;
            if (strip.IsMouseCaptureWithin) { Delay(350); return; }
            if (card.OverTrigger && !card.Expanded && style.Hover) Expand();
            else if (!strip.IsMouseOver && card.Expanded) Collapse();
        }

        public void ToggleIsland(bool fromEditor=false)
        {
            if (disposed) return;
            if (card != null && card.Expanded) { Collapse(); return; }
            if(fromEditor)manualUntil=DateTime.UtcNow.AddSeconds(8);
            if (Suppressed()) return;
            if (strip == null) OpenStrip();
            if (!strip.IsVisible) strip.Show();
            Expand();
        }

        void Expand()
        {
            hover.Stop();
            if (card.Expanded) return;
            card.Expanded = true;
            Position();
            if (media == null) media = new IslandMedia(card);
            else media.Refresh();
            if (!strip.IsMouseOver && (style.Hover || !enabled)) Delay(8000); // Give a hotkey user time to reach the island.
        }

        void Collapse()
        {
            manualUntil=DateTime.MinValue;hover.Stop();
            if (!enabled) { CloseStrip(); return; }
            if (media != null && !style.Media) { media.Dispose(); media = null; }
            card.Expanded = false;
            Position();
        }

        void IslandAction(string key)
        {
            if (strip == null) return;
            switch (key)
            {
                case "expand": Expand(); return;
                case "collapse": Collapse(); return;
                case "darker": case "brighter":
                    if (media != null) media.AdjustLight(key == "darker" ? -10 : 10);
                    return;
                case "mute": if (media != null) media.ToggleMute(); return;
                case "previous": case "play": case "next":
                    if (media == null) return;
                    if (media.UsesShellControls)
                    {
                        // WM_APPCOMMAND through our own window. No input simulation.
                        int command = key == "previous" ? 12 : key == "next" ? 11 : 14;
                        var hwnd = new WindowInteropHelper(strip).Handle;
                        DefWindowProc(hwnd, 0x0319, hwnd, new IntPtr(command << 16));
                    }
                    else media.Transport(key);
                    return;

                default: Collapse(); Invoke(key); return;
            }
        }

        void Update(object sender, EventArgs e)
        {
            if (strip == null) return;
            if (Suppressed())
            {
                if (card.Expanded) Collapse();
                if (media != null) { media.Dispose(); media = null; }
                if (strip != null && strip.IsVisible) { card.Animate(false); strip.Hide(); }
                return;
            }
            Position();
            if (!strip.IsVisible) strip.Show();
            if (media == null && style.Media) media = new IslandMedia(card);
            else if (media != null && (card.Expanded || ++beat % 4 == 0)) media.Refresh();
        }

        void Position()
        {
            var area = SystemParameters.WorkArea;
            Rect target = Place(area, new Size(card.Width, card.Height), style, moveAside);
            strip.Width = target.Width;
            strip.Height = target.Height;
            strip.Top = target.Top;
            strip.Left = target.Left;
            var status = Forms.SystemInformation.PowerStatus;
            bool plugged = status.PowerLineStatus == Forms.PowerLineStatus.Online;
            card.Animate(!style.PowerSaver || plugged);
            var flags = status.BatteryChargeStatus;
            var level = status.BatteryLifePercent;
            string power;
            if (flags == Forms.BatteryChargeStatus.Unknown ||
                (flags & Forms.BatteryChargeStatus.NoSystemBattery) != 0 || level < 0 || level > 1)
                power = plugged ? "AC power" : "Desktop";
            else power = Math.Round(level * 100) + "%" + (plugged ? " AC" : "");
            var now = DateTime.Now;
            card.SetClock(now.ToString(twentyFour ? "HH:mm" : "h:mm tt"), now.ToString("ddd, d MMM"), power);
        }

        internal static Rect Place(Rect area, Size size, IslandSettings preferences, bool opposite)
        {
            double scale = Math.Min(preferences.Scale / 100.0, Math.Min(area.Width / size.Width, area.Height / size.Height));
            double w = size.Width * scale, h = size.Height * scale;
            bool bottom = preferences.Anchor.StartsWith("Bottom") ^ opposite;
            double gap = preferences.Shape == "Notch" ? 0 : 6;
            double x = preferences.Anchor.EndsWith("left") ? area.Left + 12 :
                preferences.Anchor.EndsWith("right") ? area.Right - w - 12 : area.Left + (area.Width - w) / 2;
            double y = bottom ? area.Bottom - h - gap : area.Top + gap;
            x = Math.Max(area.Left, Math.Min(area.Right - w, Math.Round(x + preferences.X)));
            y = Math.Max(area.Top, Math.Min(area.Bottom - h, Math.Round(y + preferences.Y)));
            return new Rect(x, y, w, h);
        }

        internal static readonly string[] Icons = {
            "M1,1 L8,1 8,8 1,8 Z M14,1 L21,1 21,8 14,8 Z M1,14 L8,14 8,21 1,21 Z M14,14 L21,14 21,21 14,21 Z",
            "M11,6 A5,5 0 1 1 10.99,6 M11,0 L11,2 M11,20 L11,22 M0,11 L2,11 M20,11 L22,11 M3,3 L5,5 M17,17 L19,19 M3,19 L5,17 M17,5 L19,3",
            "M1,8 L1,1 8,1 M14,1 L21,1 21,8 M21,14 L21,21 14,21 M8,21 L1,21 1,14 M11,8 A3,3 0 1 1 10.99,8",
            "M1,3 L1,19 M6,3 L6,19 M12,3 L21,11 12,19 Z",
            "M1,2 L21,2 21,16 1,16 Z M11,16 L11,20 M6,20 L16,20 M11,5 L11,9 14,11",
            "M12,1 A10,10 0 1 0 21,15 A9,9 0 0 1 12,1 Z",
            "M1,4 L21,4 21,18 1,18 Z M9,8 L14,11 9,14 Z",
            "M1,4 L8,4 11,7 21,7 21,19 1,19 Z M1,10 L21,10",
            "M1,5 L6,5 M10,5 L21,5 M1,16 L13,16 M17,16 L21,16 M8,3 A2,2 0 1 1 7.99,3 M15,14 A2,2 0 1 1 14.99,14",
            "M1,2 L21,2 21,16 1,16 Z M11,16 L11,20 M6,20 L16,20",
            "M1,8 L6,8 12,3 12,19 6,14 1,14 Z M15,8 Q18,11 15,14 M18,5 Q24,11 18,17",
            "M4,5 L18,16 11,21 11,1 18,6 4,17",
            "M1,6 Q11,-2 21,6 M4,10 Q11,4 18,10 M7,14 Q11,10 15,14 M10,18 L12,18",
            "M11,1 L11,11 M6,4 A9,9 0 1 0 16,4",
            "M6,5 L16,5 A6,6 0 0 1 16,17 L6,17 A6,6 0 0 1 6,5 Z",
            "M11,1 A10,10 0 1 1 10.99,1 M11,7 A4,4 0 1 1 10.99,7",
            "M1,2 L21,2 21,20 1,20 Z M1,9 L21,9 M9,9 L9,20"
        };

        internal static Canvas Actions(Color tint, Action<string> run)
        {
            return Actions(tint, new IslandSettings(), new string[9], i => run(IslandSettings.WheelDefault[i]), -1);
        }

        internal static string SlotLabel(IslandSettings config, string[] paths, int slot)
        {
            if (!String.IsNullOrEmpty(paths[slot]))
            {
                string label = Path.GetFileNameWithoutExtension(paths[slot]);
                return String.IsNullOrWhiteSpace(label) ? paths[slot] : label;
            }
            return IslandSettings.Captions[Array.IndexOf(IslandSettings.Commands, config.Wheel[slot])];
        }

        internal static Canvas Actions(Color tint, IslandSettings config, string[] paths, Action<int> run, int selected)
        {
            var layout = new Canvas { Width = 368, Height = 368 };
            var ring = new Border {
                Width = 368, Height = 368, CornerRadius = new CornerRadius(184),
                BorderThickness = new Thickness(1), BorderBrush = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .35, 126)),
                Background = new RadialGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .18, 251),
                    ClockArt.Mix(ClockArt.Ink, tint, .015, 246))
            };
            layout.Children.Add(ring);
            for (int i = 0; i < config.Wheel.Length; i++)
            {
                bool center = i == 8;
                double angle = i * Math.PI / 4;
                double x = center ? 184 : 184 + 126 * Math.Sin(angle);
                double y = center ? 184 : 184 - 126 * Math.Cos(angle);
                int index = Array.IndexOf(IslandSettings.Commands, config.Wheel[i]);
                if (!String.IsNullOrEmpty(paths[i])) index = paths[i].EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? 0 : 7;
                var icon = ClockArt.Icon(Icons[index], center ? 24 : 19);
                icon.Stroke = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .42));
                var contents = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                icon.Margin = new Thickness(0, 0, 0, 7);
                contents.Children.Add(icon);
                string caption = SlotLabel(config, paths, i);
                var label = ClockArt.Label(caption, 12, Brushes.White);
                label.MaxWidth = center ? 70 : 78;
                contents.Children.Add(label);
                int slot = i;
                var fill = center || i == selected ? ClockArt.Brush(ClockArt.Mix(ClockArt.Ink, tint, i == selected ? .5 : .3)) : Brushes.Transparent;
                var button = ActionButton(caption, contents, delegate { run(slot); }, fill, center ? 41 : 18);
                if (i == selected) button.BorderBrush = Brushes.White;
                button.Width = 82;
                button.Height = center ? 82 : 68;
                Canvas.SetLeft(button, Math.Round(x - button.Width / 2));
                Canvas.SetTop(button, Math.Round(y - button.Height / 2));
                layout.Children.Add(button);
            }
            return layout;
        }

        public void Wheel()
        {
            if (disposed) return;
            if (wheel != null) { CloseWheel(); return; }
            var popup = Surface("VantaGlass quick actions", 368, 368);
            wheel = popup;
            popup.Topmost = true;
            var buttons = Actions(accent, style, targets, LaunchSlot, -1);
            popup.Content = new Viewbox { Child = buttons };
            if (style.Dwell)
            {
                // Only arm after movement. The center is always click-only so opening
                // the wheel cannot launch the application under a stationary pointer.
                var delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(style.DwellDelay) };
                Button armed = null;
                foreach (Button item in buttons.Children.OfType<Button>().Take(8))
                {
                    var button = item;
                    button.MouseMove += delegate {
                        if (armed == button) return;
                        delay.Stop(); armed = button; delay.Start();
                    };
                    button.MouseLeave += delegate { if (armed == button) { delay.Stop(); armed = null; } };
                }
                delay.Tick += delegate {
                    delay.Stop();
                    if (armed != null && armed.IsMouseOver && popup.IsActive && wheel == popup)
                        armed.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                };
                popup.Closed += delegate { delay.Stop(); armed = null; };
            }
            popup.PreviewKeyDown += delegate(object sender, KeyEventArgs args) {
                if (args.Key == Key.Escape) { args.Handled = true; CloseWheel(); }
            };
            popup.Closed += delegate { if (wheel == popup) wheel = null; };
            popup.Deactivated += delegate { if (wheel == popup) CloseWheel(); };
            var cursor = Forms.Cursor.Position;
            var area = Forms.Screen.FromPoint(cursor).WorkingArea;
            var pixels = HwndSource.FromHwnd(new WindowInteropHelper(popup).EnsureHandle()).CompositionTarget.TransformFromDevice;
            Point pointer = pixels.Transform(new Point(cursor.X, cursor.Y));
            Point start = pixels.Transform(new Point(area.Left, area.Top));
            Point end = pixels.Transform(new Point(area.Right, area.Bottom));
            double size = Math.Min(style.WheelRadius * 2, Math.Min(end.X - start.X, end.Y - start.Y));
            popup.Width = popup.Height = size;
            popup.Left = Math.Max(start.X, Math.Min(pointer.X - size / 2, end.X - size));
            popup.Top = Math.Max(start.Y, Math.Min(pointer.Y - size / 2, end.Y - size));
            popup.Show();
            if (wheel == popup) popup.Activate();
        }

        void LaunchSlot(int slot)
        {
            string target = targets[slot];
            if (String.IsNullOrEmpty(target)) { Invoke(style.Wheel[slot]); return; }
            CloseWheel();
            try
            {
                if (!IslandSettings.ValidTarget(target)) throw new InvalidOperationException();
                if (Directory.Exists(target))
                    Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                else if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(target))
                    Process.Start(new ProcessStartInfo(target) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(target) });
                else throw new FileNotFoundException();
            }
            catch (Exception)
            {
                MessageBox.Show("This item could not be opened. Choose its new location in Action wheel.", "VantaGlass");
            }
        }

        void Invoke(string key)
        {
            CloseWheel();
            if (key == "wheel") { Wheel(); return; }
            if (key == "island") { ToggleIsland(); return; }
            string uri = key == "display" ? "display" : key == "sound" ? "sound" : key == "network" ? "network-status" :
                key == "bluetooth" ? "bluetooth" : key == "power" ? "powersleep" : "";
            if (uri.Length > 0)
            {
                try { Process.Start("ms-settings:" + uri); }
                catch (Exception) { MessageBox.Show("Windows Settings could not open this page.", "VantaGlass"); }
                return;
            }
            if (dispatch != null) dispatch(key);
        }

        void CloseWheel()
        {
            var old = wheel;
            wheel = null;
            if (old != null) old.Close();
        }

        void CloseStrip()
        {
            manualUntil=DateTime.MinValue;tick.Stop();
            hover.Stop();
            if (media != null) { media.Dispose(); media = null; }
            var old = strip;
            strip = null;
            card = null;
            if (old != null) old.Close();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CloseWheel();
            CloseStrip();
            tick.Tick -= Update;
            hover.Tick -= Hover;
            dispatch = null;
        }
    }
}
