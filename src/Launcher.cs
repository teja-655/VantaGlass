using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace VantaGlass
{
    // The launcher only executes entries discovered locally. Pin strings from settings
    // are lookup keys and never become commands or arbitrary shell arguments.
    internal sealed class LaunchEntry : INotifyPropertyChanged
    {
        internal string Key, Group;
        internal bool IconRequested;
        public string Name { get; private set; }
        public string Initial { get { return System.Globalization.StringInfo.GetNextTextElement(Name).ToUpperInvariant(); } }
        public string Description { get { return Name + "   /   " + Group; } }
        public string PinLabel { get { return (IsPinned ? "Unpin " : "Pin ") + Name; } }
        public bool IsPinned { get; private set; }
        public ImageSource Icon { get; private set; }
        public event PropertyChangedEventHandler PropertyChanged;

        internal LaunchEntry(string key, string name, string group)
        {
            Key = key;
            Name = name;
            Group = group;
        }
        internal void Pin(bool value)
        {
            if (IsPinned == value) return;
            IsPinned = value;
            Changed("IsPinned");
            Changed("PinLabel");
        }
        internal void SetIcon(ImageSource source)
        {
            Icon = source;
            Changed("Icon");
        }
        void Changed(string name)
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
        internal void Open()
        {
            if (Group == "Store apps")
            {
                string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                Process.Start(new ProcessStartInfo(explorer, Key) { UseShellExecute = false });
            }
            else
            {
                if (!File.Exists(Key)) throw new FileNotFoundException();
                Process.Start(new ProcessStartInfo(Key) { UseShellExecute = true });
            }
        }
    }

    internal static class LaunchCatalog
    {
        internal static List<LaunchEntry> Entries = new List<LaunchEntry>();
        internal static bool Reading;
        internal static event Action Updated;
        internal static readonly StringComparer ById = StringComparer.OrdinalIgnoreCase;
        static DateTime refreshed;
        static readonly Queue<Action> tasks = new Queue<Action>();
        static bool running;

        // A short-lived STA extracts only visible icons. Slow Shell icon providers
        // never block keyboard navigation, searching or a catalog refresh.
        static void Submit(Action task)
        {
            lock (tasks)
            {
                tasks.Enqueue(task);
                if (running) return;
                running = true;
                var thread = new Thread(Consume) { IsBackground = true, Name = "VantaGlass app index" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
        }
        static void Consume()
        {
            for (;;)
            {
                Action task;
                lock (tasks)
                {
                    if (tasks.Count == 0) { running = false; return; }
                    task = tasks.Dequeue();
                }
                try { task(); }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
            }
        }
        internal static void Load(Dispatcher ui, bool force)
        {
            if (Reading || (!force && DateTime.UtcNow - refreshed < TimeSpan.FromMinutes(2))) return;
            Reading = true;
            bool firstScan = Entries.Count == 0;
            // Publish file shortcuts first. Windows may take seconds to enumerate
            // installed packages, especially after sign-in or a Store update.
            var scan = new Thread(new ThreadStart(delegate
            {
                var result = new List<LaunchEntry>();
                try
                {
                    AddFiles(Environment.SpecialFolder.DesktopDirectory, result, false);
                    AddFiles(Environment.SpecialFolder.CommonDesktopDirectory, result, false);
                    AddFiles(Environment.SpecialFolder.Programs, result, true);
                    AddFiles(Environment.SpecialFolder.CommonPrograms, result, true);
                    if (firstScan && result.Count != 0) Publish(ui, result, false);
                    AddPackages(result);
                }
                catch (Exception ex) { Debug.WriteLine(ex.Message); }
                finally
                {
                    Publish(ui, result, true);
                }
            }));
            scan.IsBackground = true;
            scan.Name = "VantaGlass shortcut discovery";
            scan.SetApartmentState(ApartmentState.STA);
            scan.Start();
        }
        static void Publish(Dispatcher ui, List<LaunchEntry> result, bool complete)
        {
            var snapshot = result.GroupBy(e => e.Key, ById).Select(g => g.First())
                .OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (ui.HasShutdownStarted) return;
            ui.BeginInvoke(new Action(delegate
            {
                Entries = snapshot;
                if (complete)
                {
                    refreshed = DateTime.UtcNow;
                    Reading = false;
                }
                if (Updated != null) Updated();
            }));
        }
        static void AddFiles(Environment.SpecialFolder folder, List<LaunchEntry> result, bool recurse)
        {
            string root = Environment.GetFolderPath(folder);
            if (String.IsNullOrWhiteSpace(root)) return;
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count != 0)
            {
                var dir = pending.Pop();
                try
                {
                    foreach (var file in new DirectoryInfo(dir).EnumerateFileSystemInfos())
                    {
                        if ((file.Attributes & (FileAttributes.System | FileAttributes.Hidden)) != 0) continue;
                        if ((file.Attributes & FileAttributes.Directory) != 0)
                        {
                            if (recurse && (file.Attributes & FileAttributes.ReparsePoint) == 0)
                                pending.Push(file.FullName);
                            continue;
                        }
                        string ext = file.Extension.ToLowerInvariant();
                        if (ext != ".lnk" && ext != ".url" && ext != ".appref-ms") continue;
                        string name = Path.GetFileNameWithoutExtension(file.Name).Trim();
                        if (name.Length == 0 || name.StartsWith("Uninstall ", StringComparison.OrdinalIgnoreCase)) continue;
                        result.Add(new LaunchEntry(file.FullName, name, recurse ? "Start menu" : "Desktop apps"));
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static object Invoke(object instance, string name, params object[] args)
        {
            return instance.GetType().InvokeMember(name,
                BindingFlags.InvokeMethod | BindingFlags.GetProperty, null, instance, args);
        }
        static void Release(object obj)
        {
            if (obj != null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
        }
        static void AddPackages(List<LaunchEntry> target)
        {
            object shell = null, folder = null, items = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                folder = Invoke(shell, "NameSpace", "shell:AppsFolder");
                if (folder == null) return;
                items = Invoke(folder, "Items");
                int count = Convert.ToInt32(Invoke(items, "Count"));
                for (int i = 0; i < count; i++)
                {
                    object item = null;
                    try
                    {
                        item = Invoke(items, "Item", i);
                        if (item == null) continue;
                        string id = Convert.ToString(Invoke(item, "Path"));
                        if (String.IsNullOrEmpty(id) || id.IndexOf('!') <= 0 ||
                            !id.All(c => Char.IsLetterOrDigit(c) || "!.-_".Contains(c))) continue;
                        string name = Convert.ToString(Invoke(item, "Name"));
                        if (!String.IsNullOrWhiteSpace(name))
                            target.Add(new LaunchEntry(@"shell:AppsFolder\" + id, name, "Store apps"));
                    }
                    catch (COMException) { }
                    catch (TargetInvocationException) { }
                    finally { Release(item); }
                }
            }
            catch (Exception ex) { Debug.WriteLine("AppsFolder unavailable. " + ex.Message); }
            finally { Release(items); Release(folder); Release(shell); }
        }

        [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory
        {
            [PreserveSig] int GetImage(System.Drawing.Size size, uint flags, out IntPtr bitmap);
        }
        [DllImport("shell32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory image);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
        static BitmapSource IconOf(string key)
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            IShellItemImageFactory item = null;
            IntPtr handle = IntPtr.Zero;
            try
            {
                if (SHCreateItemFromParsingName(key, IntPtr.Zero, ref iid, out item) != 0 || item == null) return null;
                const uint iconOnly = 4;
                if (item.GetImage(new System.Drawing.Size(48, 48), iconOnly, out handle) != 0 ||
                    handle == IntPtr.Zero) return null;
                var icon = Imaging.CreateBitmapSourceFromHBitmap(handle, IntPtr.Zero,
                    Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                icon.Freeze();
                return icon;
            }
            finally
            {
                if (handle != IntPtr.Zero) DeleteObject(handle);
                Release(item);
            }
        }
        internal static void Request(Dispatcher ui, LaunchEntry entry)
        {
            if (entry.IconRequested) return;
            entry.IconRequested = true;
            Submit(delegate
            {
                BitmapSource source = IconOf(entry.Key);
                if (source != null && !ui.HasShutdownStarted)
                    ui.BeginInvoke(DispatcherPriority.Background, new Action(delegate { entry.SetIcon(source); }));
            });
        }
        internal static string Downloads()
        {
            var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
            IntPtr value = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out value) == 0)
                    return Marshal.PtrToStringUni(value);
            }
            finally { Marshal.FreeCoTaskMem(value); }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(
            ref Guid id, uint flags, IntPtr token, out IntPtr path);
        internal static Brush Paint(string color)
        {
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color);
            brush.Freeze();
            return brush;
        }
    }

    internal sealed class Launcher : Window
    {
        readonly Viewbox view;
        readonly TextBox search;
        readonly ListBox tiles;
        readonly TextBlock note;
        readonly Action<List<string>> onChanged;
        readonly List<string> pins;
        readonly Dictionary<string, Button> navigation = new Dictionary<string, Button>();
        string group;
        bool disposed;
        LaunchEntry pressed;
        const string All = "All apps", Pinned = "Pinned";
        const int Columns = 6, RowHeight = 98;
        const string Hint = "Enter   Open      •      Ctrl+D   Pin or unpin      •      Esc   Back";
        T Find<T>(string name) where T : class { return (T)view.FindName(name); }
        public Launcher(List<string> pins, Action<List<string>> changed)
        {
            this.pins = (pins ?? new List<string>()).Distinct(LaunchCatalog.ById).ToList();
            onChanged = changed;
            Title = "VantaGlass  ·  App library";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var area = SystemParameters.WorkArea;
            double scale = Math.Min(1, Math.Min((area.Width - 20) / 958, (area.Height - 20) / 618));
            Width = 958 * scale;
            Height = 618 * scale;
            using (var s = typeof(Launcher).Assembly.GetManifestResourceStream("Launcher.xaml"))
                view = (Viewbox)XamlReader.Load(s);
            Content = view;
            search = Find<TextBox>("Query");
            tiles = Find<ListBox>("GridApps");
            note = Find<TextBlock>("Note");

            AddSource(All, "\uECA5");
            AddSource(Pinned, "\uE735");
            AddSource("Desktop apps", "\uE7F4");
            AddSource("Start menu", "\uE8FD");
            AddSource("Store apps", "\uE719");
            AddFolder("Desktop", "\uE8B7", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            AddFolder("Downloads", "\uE896", LaunchCatalog.Downloads());
            AddFolder("Videos", "\uE714", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
            AddFolder("Pictures", "\uE91B", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
            Find<Button>("Exit").Click += delegate { Close(); };
            Find<Button>("Clear").Click += delegate { search.Clear(); search.Focus(); };
            Find<Button>("Refresh").Click += delegate { RefreshCatalog(); };
            Find<TextBlock>("Heading").MouseLeftButtonDown += DragHeader;
            Find<StackPanel>("Brand").MouseLeftButtonDown += DragHeader;
            Find<Border>("SearchBox").PreviewMouseLeftButtonDown += delegate { search.Focus(); };
            search.TextChanged += delegate { Draw(); };
            tiles.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(
                delegate(object sender, ScrollChangedEventArgs e) { LoadVisible(e.VerticalOffset); }));
            tiles.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnPin));
            tiles.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                pressed = ClickedItem(e.OriginalSource as DependencyObject);
            };
            tiles.PreviewMouseLeftButtonUp += OnOpen;
            PreviewKeyDown += Keys;
            PreviewTextInput += delegate(object sender, TextCompositionEventArgs e)
            {
                if (search.IsKeyboardFocused || String.IsNullOrEmpty(e.Text) || Char.IsControl(e.Text[0])) return;
                search.Focus();
                search.SelectedText = e.Text;
                search.CaretIndex = search.Text.Length;
                e.Handled = true;
            };
            Loaded += delegate { search.Focus(); };
            Closed += delegate { disposed = true; LaunchCatalog.Updated -= IndexReady; };
            LaunchCatalog.Updated += IndexReady;
            LaunchCatalog.Load(Dispatcher, false);
            IndexReady();
        }
        void DragHeader(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && !(e.OriginalSource is TextBox))
                DragMove();
        }
        Button NavButton(string name, string symbol)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 15, Width = 30,
                Text = symbol, VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            var button = new Button
            {
                Content = panel, Height = 40, Margin = new Thickness(0, 1, 0, 1),
                Padding = new Thickness(13, 0, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Left
            };
            AutomationProperties.SetName(button, name);
            return button;
        }
        void AddSource(string name, string symbol)
        {
            var button = NavButton(name, symbol);
            button.Click += delegate
            {
                group = name;
                if (search.Text.Length == 0) Draw(); else search.Clear();
                search.Focus();
            };
            navigation.Add(name, button);
            Find<StackPanel>("Sources").Children.Add(button);
        }
        void AddFolder(string name, string symbol, string path)
        {
            var button = NavButton(name, symbol);
            button.Click += delegate
            {
                try
                {
                    if (!Directory.Exists(path)) throw new DirectoryNotFoundException();
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    Close();
                }
                catch (Exception) { note.Text = name + " is unavailable. Check its location in File Explorer."; }
            };
            Find<StackPanel>("Folders").Children.Add(button);
        }
        void RefreshCatalog()
        {
            LaunchCatalog.Load(Dispatcher, true);
            Find<Button>("Refresh").IsEnabled = false;
            note.Text = "Refreshing your app library…";
        }
        void IndexReady()
        {
            if (disposed) return;
            if (group == null && LaunchCatalog.Entries.Count > 0)
                group = LaunchCatalog.Entries.Any(e => pins.Contains(e.Key, LaunchCatalog.ById)) ? Pinned :
                    LaunchCatalog.Entries.Any(e => e.Group == "Desktop apps") ? "Desktop apps" : All;
            Draw();
        }
        void Draw()
        {
            bool typing = search.Text.Length > 0;
            string scope = typing ? All : (group ?? All);
            Find<TextBlock>("Hint").Visibility = typing ? Visibility.Hidden : Visibility.Visible;
            Find<Button>("Clear").Visibility = typing ? Visibility.Visible : Visibility.Collapsed;
            Find<TextBlock>("Heading").Text = typing ? "Results" : scope;
            Find<Button>("Refresh").IsEnabled = !LaunchCatalog.Reading;
            foreach (var pair in navigation)
            {
                bool active = pair.Key == scope;
                pair.Value.Background = active ? LaunchCatalog.Paint("#49202D") : Brushes.Transparent;
                pair.Value.BorderBrush = active ? LaunchCatalog.Paint("#722A3B") : Brushes.Transparent;
                pair.Value.Foreground = active ? LaunchCatalog.Paint("#FFE6EA") : LaunchCatalog.Paint("#D8D5E0");
            }
            var indexed = LaunchCatalog.Entries;
            foreach (LaunchEntry entry in indexed)
                entry.Pin(pins.Contains(entry.Key, LaunchCatalog.ById));
            IEnumerable<LaunchEntry> subset;
            if (scope == Pinned)
                subset = indexed.Where(e => e.IsPinned).OrderBy(e => pins.FindIndex(k => LaunchCatalog.ById.Equals(k, e.Key)));
            else if (scope == All)
                subset = indexed.GroupBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(g => g.FirstOrDefault(e => e.IsPinned) ?? g.First());
            else subset = indexed.Where(e => e.Group == scope);
            string query = search.Text.Trim();
            if (query.Length != 0)
                subset = subset.Where(e => e.Name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    .OrderBy(e => e.Name.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1);
            var results = subset.ToList();
            tiles.ItemsSource = results;
            if (results.Count != 0)
            {
                tiles.SelectedIndex = 0;
                tiles.ScrollIntoView(results[0]);
            }
            Find<TextBlock>("Count").Text = results.Count.ToString();
            var empty = Find<TextBlock>("Empty");
            empty.Visibility = results.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            empty.Text = LaunchCatalog.Reading ? "Reading your local app shortcuts…" :
                typing ? "No results. Try a shorter name or refresh apps." :
                scope == Pinned ? "Choose All apps and select a star to pin an app here and on the dock." :
                "No shortcuts found here. Choose All apps to see the rest of your library.";
            note.Text = LaunchCatalog.Reading ? "Refreshing your app library…" : Hint;
            LoadVisible(0);
        }
        void LoadVisible(double y)
        {
            int start = Math.Max(0, (int)(y / RowHeight) * Columns);
            for (int i = start; i < tiles.Items.Count && i < start + Columns * 6; i++)
                LaunchCatalog.Request(Dispatcher, (LaunchEntry)tiles.Items[i]);
        }
        void OnOpen(object sender, MouseButtonEventArgs e)
        {
            var item = ClickedItem(e.OriginalSource as DependencyObject);
            bool activate = item != null && pressed == item;
            pressed = null;
            if (activate)
            {
                e.Handled = true;
                Open(item);
            }
        }
        LaunchEntry ClickedItem(DependencyObject source)
        {
            for (var p = source; p is Visual && p != tiles; p = VisualTreeHelper.GetParent(p))
            {
                if (p is ButtonBase || p is ScrollBar) return null;
                var item = p as ListBoxItem;
                if (item != null) return item.DataContext as LaunchEntry;
            }
            return null;
        }
        void Open(LaunchEntry item)
        {
            if (item == null || disposed) return;
            try { item.Open(); Close(); }
            catch (Exception) { note.Text = "Could not open this shortcut. Refresh apps and try again."; }
        }
        void OnPin(object sender, RoutedEventArgs e)
        {
            var pin = e.OriginalSource as Button;
            if (pin == null || pin.Name != "Pin") return;
            e.Handled = true;
            SetPin(pin.DataContext as LaunchEntry);
        }
        void SetPin(LaunchEntry item)
        {
            if (item == null) return;
            bool remove = item.IsPinned;
            if (remove) pins.RemoveAll(key => LaunchCatalog.ById.Equals(key, item.Key));
            else pins.Add(item.Key);
            item.Pin(!remove);
            if (onChanged != null) onChanged(new List<string>(pins));
            if (group == Pinned && search.Text.Length == 0) Draw();
            note.Text = (remove ? "Unpinned  " : "Pinned  ") + item.Name;
        }
        void Keys(object sender, KeyEventArgs e)
        {
            var control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            var selected = tiles.SelectedItem as LaunchEntry;
            if (e.Key == Key.Escape) { if (search.Text.Length > 0) search.Clear(); else Close(); }
            else if (control && e.Key == Key.F) { search.Focus(); search.SelectAll(); }
            else if (control && e.Key == Key.D) SetPin(selected);
            else if (e.Key == Key.F5) RefreshCatalog();
            else if (e.Key == Key.Enter && (search.IsKeyboardFocused || tiles.IsKeyboardFocusWithin)) Open(selected);
            else if (tiles.Items.Count > 0 && (e.Key == Key.Down || e.Key == Key.Up ||
                (!search.IsKeyboardFocused && (e.Key == Key.Left || e.Key == Key.Right))))
            {
                int delta = e.Key == Key.Down ? Columns : e.Key == Key.Up ? -Columns : e.Key == Key.Right ? 1 : -1;
                int index = search.IsKeyboardFocused ? 0 : Math.Max(0, Math.Min(tiles.Items.Count - 1, tiles.SelectedIndex + delta));
                tiles.SelectedIndex = index;
                tiles.ScrollIntoView(tiles.SelectedItem);
                tiles.UpdateLayout();
                var element = tiles.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
                if (element != null) element.Focus();
            }
            else return;
            e.Handled = true;
        }
    }

    internal sealed class AppDock : Window
    {
        readonly Action<string> command;
        readonly StackPanel row;
        readonly ControlTemplate template;
        List<string> pins = new List<string>();
        const string ButtonXaml = @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
          <Border Name='Surface' CornerRadius='11' Background='{TemplateBinding Background}' BorderBrush='Transparent' BorderThickness='1'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Surface' Property='Background' Value='#453340'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='#FF7892'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='Surface' Property='Background' Value='#663246'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>";

        public AppDock(List<string> pins, Action<string> command)
        {
            this.command = command;
            Title = "VantaGlass  ·  Dock";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            UseLayoutRounding = true;
            row = new StackPanel { Orientation = Orientation.Horizontal };
            template = (ControlTemplate)XamlReader.Parse(ButtonXaml);
            Content = new Border
            {
                Child = row, CornerRadius = new CornerRadius(18), Padding = new Thickness(5),
                Background = LaunchCatalog.Paint("#E615151C"), BorderBrush = LaunchCatalog.Paint("#624E4654"), BorderThickness = new Thickness(1)
            };
            SizeChanged += delegate { Position(); };
            Loaded += delegate { Position(); };
            LaunchCatalog.Updated += Rebuild;
            SystemParameters.StaticPropertyChanged += WorkAreaChanged;
            Closed += delegate
            {
                LaunchCatalog.Updated -= Rebuild;
                SystemParameters.StaticPropertyChanged -= WorkAreaChanged;
            };
            LaunchCatalog.Load(Dispatcher, false);
            RefreshPins(pins);
        }
        public void RefreshPins(List<string> pins)
        {
            this.pins = (pins ?? new List<string>()).Distinct(LaunchCatalog.ById).ToList();
            Rebuild();
        }
        void WorkAreaChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "WorkArea") Dispatcher.BeginInvoke(new Action(delegate { Rebuild(); Position(); }));
        }
        void Position()
        {
            Rect area = SystemParameters.WorkArea;
            Left = Math.Round(area.Left + (area.Width - ActualWidth) / 2);
            Top = Math.Round(area.Bottom - ActualHeight - 11);
        }
        Button Add(string tip, string glyph, bool primary)
        {
            var b = new Button
            {
                Height = 42, Width = 42, Margin = new Thickness(2, 0, 2, 0), Template = template,
                Cursor = Cursors.Hand, Content = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 19, ToolTip = tip, Foreground = LaunchCatalog.Paint(primary ? "#FF90A3" : "#F0EBF2"),
                Background = primary ? LaunchCatalog.Paint("#552130") : Brushes.Transparent
            };
            AutomationProperties.SetName(b, tip);
            row.Children.Add(b);
            return b;
        }
        void Rebuild()
        {
            row.Children.Clear();
            Add("App library", "\uECA5", true).Click += delegate { command("apps"); };
            int limit = Math.Max(0, Math.Min(12, (int)((SystemParameters.WorkArea.Width - 150) / 46)));
            int shown = 0;
            foreach (string key in pins)
            {
                if (shown == limit) break;
                var item = LaunchCatalog.Entries.FirstOrDefault(app => LaunchCatalog.ById.Equals(key, app.Key));
                if (item == null) continue;
                var b = Add(item.Name, "", false);
                var content = new Grid { Width = 31, Height = 31 };
                var initial = new TextBlock
                {
                    Text = item.Initial, VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new FontFamily("Segoe UI"), FontSize = 16
                };
                var style = new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed));
                var missing = new DataTrigger { Binding = new Binding("Icon") { Source = item }, Value = null };
                missing.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible));
                style.Triggers.Add(missing);
                initial.Style = style;
                content.Children.Add(initial);
                var image = new Image();
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                image.SetBinding(Image.SourceProperty, new Binding("Icon") { Source = item });
                content.Children.Add(image);
                b.Content = content;
                LaunchCatalog.Request(Dispatcher, item);
                b.Click += delegate
                {
                    try { item.Open(); }
                    catch (Exception) { MessageBox.Show("This shortcut is unavailable. Open the app library and refresh apps.", "VantaGlass"); }
                };
                shown++;
            }
            row.Children.Add(new Border
            {
                Width = 1, Height = 22, Background = LaunchCatalog.Paint("#53505E"),
                Margin = new Thickness(6, 0, 6, 0)
            });
            Add("Open VantaGlass", "\uE713", false).Click += delegate { command("studio"); };
        }
    }
}
