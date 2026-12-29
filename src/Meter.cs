using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    // Desktop-only HUD. Read the system counters directly, without enumerating processes.
    internal sealed class Meter : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatus
        {
            internal uint Size, Load;
            internal ulong Total, Available, PageTotal, PageAvailable, VirtualTotal, VirtualAvailable, Extended;
        }

        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus info);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetStyle(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetStyle(IntPtr hwnd, int index, int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

        readonly DispatcherTimer sampler = new DispatcherTimer(DispatcherPriority.Background);
        readonly TextBlock[] numbers = new TextBlock[3];
        readonly Border[] bars = new Border[3];
        long lastIdle, lastTotal;
        const double TrackWidth = 204;

        internal Meter(string accent, Action<string> command)
        {
            Title = "VantaGlass performance";
            Width = 238;
            Height = 156;
            WindowStartupLocation = WindowStartupLocation.Manual;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = ShowActivated = false;
            AllowsTransparency = UseLayoutRounding = true;
            Background = Brushes.Transparent;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            var tint = ClockArt.Accent(accent);
            var signal = ClockArt.Brush(ClockArt.Mix(tint, Colors.White, .35));
            var body = new StackPanel { Margin = new Thickness(16, 10, 16, 12) };
            var header = new Grid { Height = 22 };
            var label = ClockArt.Label("System", 14, Brushes.White);
            label.HorizontalAlignment = HorizontalAlignment.Left;
            header.Children.Add(label);
            var pulse = ClockArt.Icon("M1,9 L7,9 10,2 15,16 18,9 25,9", 22);
            pulse.Stroke = signal;
            pulse.HorizontalAlignment = HorizontalAlignment.Right;
            header.Children.Add(pulse);
            body.Children.Add(header);
            var names = new[] { "CPU", "RAM used", "Battery" };
            for (int index = 0; index < names.Length; index++)
            {
                var row = new Grid { Height = 32 };
                var name = ClockArt.Label(names[index], 12, ClockArt.Brush(Color.FromRgb(195, 198, 215)));
                name.HorizontalAlignment = HorizontalAlignment.Left;
                numbers[index] = ClockArt.Label("—", 12, Brushes.White);
                numbers[index].HorizontalAlignment = HorizontalAlignment.Right;
                row.Children.Add(name);
                row.Children.Add(numbers[index]);
                body.Children.Add(row);
                var line = new Grid { Height = 3, Width = TrackWidth };
                line.Children.Add(new Border { Background = ClockArt.Brush(Color.FromArgb(40, 255, 255, 255)),
                    CornerRadius = new CornerRadius(2) });
                bars[index] = new Border { Width = 0, HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new LinearGradientBrush(tint, signal.Color, 0),
                    CornerRadius = new CornerRadius(2) };
                line.Children.Add(bars[index]);
                body.Children.Add(line);
            }
            Content = new Border { Child = body, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(1),
                BorderBrush = ClockArt.Brush(ClockArt.Mix(Colors.White, tint, .5, 90)),
                Background = new LinearGradientBrush(ClockArt.Mix(ClockArt.Ink, tint, .12, 222),
                    ClockArt.Mix(ClockArt.Ink, tint, .015, 242), 55), ToolTip = "Right-click to open Studio" };
            MouseRightButtonUp += delegate { if (command != null) command("studio"); };
            SourceInitialized += delegate {
                var hwnd = new WindowInteropHelper(this).Handle;
                SetStyle(hwnd, -20, GetStyle(hwnd, -20) | 0x08000080); // no activation, tool window
            };
            Loaded += delegate {
                SetWindowPos(new WindowInteropHelper(this).Handle, new IntPtr(1), 0, 0, 0, 0, 0x13);
            };
            sampler.Interval = TimeSpan.FromSeconds(3);
            sampler.Tick += Sample;
            IsVisibleChanged += delegate {
                if (IsVisible) { lastTotal = 0; Sample(null, EventArgs.Empty); sampler.Start(); }
                else sampler.Stop();
            };
            Closed += delegate { sampler.Stop(); sampler.Tick -= Sample; };
            Position();
        }

        void Position()
        {
            var area = SystemParameters.WorkArea;
            Left = Math.Max(area.Left, area.Right - Width - 24);
            Top = Math.Max(area.Top, Math.Min(area.Top + 224, area.Bottom - Height - 16));
        }

        void Set(int index, string value, double share)
        {
            numbers[index].Text = value;
            bars[index].Width = TrackWidth * Math.Max(0, Math.Min(1, share));
        }

        void Sample(object sender, EventArgs e)
        {
            Position();
            long idle, kernel, user;
            if (GetSystemTimes(out idle, out kernel, out user))
            {
                // Kernel time includes idle. The first sample establishes a baseline.
                long total = kernel + user;
                if (lastTotal > 0 && total > lastTotal)
                {
                    double busy = 1 - (idle - lastIdle) / (double)(total - lastTotal);
                    busy = Math.Max(0, Math.Min(1, busy));
                    Set(0, Math.Round(100 * busy) + "%", busy);
                }
                else Set(0, "Sampling…", 0);
                lastTotal = total;
                lastIdle = idle;
            }
            else { lastTotal = 0; Set(0, "Unavailable", 0); }
            var ram = new MemoryStatus { Size = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            if (GlobalMemoryStatusEx(ref ram) && ram.Total > 0 && ram.Available <= ram.Total)
            {
                const double gib = 1073741824.0;
                double used = ram.Total - ram.Available;
                Set(1, String.Format("{0:0.0} / {1:0.0} GiB", used / gib, ram.Total / gib), used / ram.Total);
            }
            else Set(1, "Unavailable", 0);
            var supply = Forms.SystemInformation.PowerStatus;
            var flags = supply.BatteryChargeStatus;
            double level = supply.BatteryLifePercent;
            bool plugged = supply.PowerLineStatus == Forms.PowerLineStatus.Online;
            if (flags == Forms.BatteryChargeStatus.Unknown || (flags & Forms.BatteryChargeStatus.NoSystemBattery) != 0 ||
                level < 0 || level > 1) Set(2, plugged ? "AC power" : "Unavailable", 0);
            else Set(2, Math.Round(level * 100) + "%" + (plugged ? " · AC" : ""), level);
        }
    }
}
