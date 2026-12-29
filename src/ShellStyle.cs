using System;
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
            get { return strip == null ? "Island off" : (translucent ? "Glass island" : "Solid island"); }
        }

        public ShellStyle()
        {
            tick.Interval = TimeSpan.FromSeconds(1.5);
            tick.Tick += Update;
            hover.Tick += Hover;
        }

        public void Configure(bool bar, string tint, bool glass, Action<string> command, bool twentyFourHour = true)
        {
            if (disposed) return;
            dispatch = command;
            bool turnedOff = enabled && !bar;
            enabled = bar;
            twentyFour = twentyFourHour;
            Color next = ClockArt.Accent(tint);
            bool changed = next != accent || translucent != glass;
            accent = next;
            translucent = glass;
            if (changed || turnedOff) CloseStrip();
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

        static bool Suppressed()
        {
            // Locked, full-screen, exclusive Direct3D or presentation mode.
            int state;
            return SHQueryUserNotificationState(out state) == 0 && state >= 1 && state <= 4;
        }

        void OpenStrip()
        {
            card = new IslandCard(accent, translucent, IslandAction);
            var view = Surface("VantaGlass island", card.Width, card.Height);
            strip = view;
            view.Content = new Viewbox { Child = card };
            view.Topmost = true;
            view.ShowActivated = false;
            view.SourceInitialized += delegate {
                var hwnd = new WindowInteropHelper(view).Handle;
                SetStyle(hwnd, -20, GetStyle(hwnd, -20) | 0x08000080); // no activation, tool window
            };
            view.MouseEnter += delegate {
                if (strip != view) return;
                hover.Stop();
                if (!card.Expanded) Delay(190);
            };
            view.MouseLeave += delegate {
                if (strip != view) return;
                hover.Stop();
                if (card.Expanded) Delay(420);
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
            if (strip.IsMouseOver && !card.Expanded) Expand();
            else if (!strip.IsMouseOver && card.Expanded) Collapse();
        }

        public void ToggleIsland()
        {
            if (disposed) return;
            if (card != null && card.Expanded) { Collapse(); return; }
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
            media = new IslandMedia(card);
            if (!strip.IsMouseOver) Delay(8000); // Give a hotkey user time to reach the island.
        }

        void Collapse()
        {
            hover.Stop();
            if (!enabled) { CloseStrip(); return; }
            if (media != null) { media.Dispose(); media = null; }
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
                case "display":
                    try { System.Diagnostics.Process.Start("ms-settings:display"); }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        MessageBox.Show("Open Windows Settings, then System and Display.", "Display settings");
                    }
                    Collapse();
                    return;
                case "wheel": Collapse(); Wheel(); return;
                default: Collapse(); Invoke(key); return;
            }
        }

        void Update(object sender, EventArgs e)
        {
            if (strip == null) return;
            if (Suppressed())
            {
                if (card.Expanded) Collapse();
                if (strip != null && strip.IsVisible) strip.Hide();
                return;
            }
            Position();
            if (!strip.IsVisible) strip.Show();
            if (media != null) media.Refresh();
        }

        void Position()
        {
            var area = SystemParameters.WorkArea;
            double scale = Math.Min(1, Math.Min(area.Width / card.Width, Math.Max(1, area.Height - 5) / card.Height));
            strip.Width = card.Width * scale;
            strip.Height = card.Height * scale;
            strip.Top = area.Top + 5;
            strip.Left = area.Left + Math.Max(0, Math.Round((area.Width - strip.Width) * .5));
            var status = Forms.SystemInformation.PowerStatus;
            bool plugged = status.PowerLineStatus == Forms.PowerLineStatus.Online;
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

        static readonly string[] Keys = { "apps", "day", "focus", "pause", "standby", "night", "videos", "files", "studio" };
        static readonly string[] Labels = { "Apps", "Day", "Focus", "Pause / play", "Standby", "Night", "Videos", "Files", "Studio" };
        internal static readonly string[] Icons = {
            "M1,1 L8,1 8,8 1,8 Z M14,1 L21,1 21,8 14,8 Z M1,14 L8,14 8,21 1,21 Z M14,14 L21,14 21,21 14,21 Z",
            "M11,6 A5,5 0 1 1 10.99,6 M11,0 L11,2 M11,20 L11,22 M0,11 L2,11 M20,11 L22,11 M3,3 L5,5 M17,17 L19,19 M3,19 L5,17 M17,5 L19,3",
            "M1,8 L1,1 8,1 M14,1 L21,1 21,8 M21,14 L21,21 14,21 M8,21 L1,21 1,14 M11,8 A3,3 0 1 1 10.99,8",
            "M1,3 L1,19 M6,3 L6,19 M12,3 L21,11 12,19 Z",
            "M1,2 L21,2 21,16 1,16 Z M11,16 L11,20 M6,20 L16,20 M11,5 L11,9 14,11",
            "M12,1 A10,10 0 1 0 21,15 A9,9 0 0 1 12,1 Z",
            "M1,4 L21,4 21,18 1,18 Z M9,8 L14,11 9,14 Z",
            "M1,4 L8,4 11,7 21,7 21,19 1,19 Z M1,10 L21,10",
            "M1,5 L6,5 M10,5 L21,5 M1,16 L13,16 M17,16 L21,16 M8,3 A2,2 0 1 1 7.99,3 M15,14 A2,2 0 1 1 14.99,14"
        };

        internal static Canvas Actions(Color tint, Action<string> run)
        {
            var layout = new Canvas { Width = 368, Height = 368 };
            var ring = new Border {
                Width = 368, Height = 368, CornerRadius = new CornerRadius(184),
                BorderThickness = new Thickness(1), BorderBrush = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .35, 126)),
                Background = new RadialGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .18, 251),
                    ClockArt.Mix(ClockArt.Ink, tint, .015, 246))
            };
            layout.Children.Add(ring);
            for (int i = 0; i < Keys.Length; i++)
            {
                bool center = i == 8;
                double angle = i * Math.PI / 4;
                double x = center ? 184 : 184 + 126 * Math.Sin(angle);
                double y = center ? 184 : 184 - 126 * Math.Cos(angle);
                var icon = ClockArt.Icon(Icons[i], center ? 24 : 19);
                icon.Stroke = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .42));
                var contents = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                icon.Margin = new Thickness(0, 0, 0, 7);
                contents.Children.Add(icon);
                contents.Children.Add(ClockArt.Label(Labels[i], 12, Brushes.White));
                string key = Keys[i];
                var fill = center ? ClockArt.Brush(ClockArt.Mix(ClockArt.Ink, tint, .3)) : Brushes.Transparent;
                var button = ActionButton(Labels[i], contents, delegate { run(key); }, fill, center ? 41 : 18);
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
            popup.Content = new Viewbox { Child = Actions(accent, Invoke) };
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
            double size = Math.Min(368, Math.Min(end.X - start.X, end.Y - start.Y));
            popup.Width = popup.Height = size;
            popup.Left = Math.Max(start.X, Math.Min(pointer.X - size / 2, end.X - size));
            popup.Top = Math.Max(start.Y, Math.Min(pointer.Y - size / 2, end.Y - size));
            popup.Show();
            if (wheel == popup) popup.Activate();
        }

        void Invoke(string key)
        {
            CloseWheel();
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
            tick.Stop();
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
