using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace VantaGlass
{
    internal sealed partial class Studio
    {
        async void EditLockFrames(Scene scene)
        {
            if (test || !scene.Video || !scene.Available) return;
            var editor = new Window { Owner = win, Title = "VantaGlass  ·  Windows lock screen",
                Width = Math.Min(780, SystemParameters.WorkArea.Width), Height = Math.Min(712, SystemParameters.WorkArea.Height),
                ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = Paint("#101016"), FontFamily = new FontFamily("Segoe UI") };
            editor.Resources[typeof(Button)] = win.FindResource(typeof(Button));
            var image = new Image { Stretch = Stretch.Uniform, Height = 292 };
            var seek = new Slider { Minimum = 0, Maximum = 100, Value = 25, IsMoveToPointEnabled = true,
                SmallChange = 0.1, LargeChange = 5, TickFrequency = .1, IsSnapToTickEnabled = true, IsEnabled = false };
            AutomationProperties.SetName(seek, "Video position in percent");
            var timestamp = Text("", 14, "#FF9EB0", true);
            var status = Text("Opening video…", 13, mute);
            status.TextWrapping = TextWrapping.Wrap;
            var hint = Text("Export 12 pictures, then choose Slideshow in Windows lock screen settings and add the new folder." +
                (o.SyncLock ? " Turn picture sync off in VantaGlass before using a slideshow." : ""), 13, mute);
            hint.TextWrapping = TextWrapping.Wrap;
            var cancel = new CancellationTokenSource();
            var debounce = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(180) };
            LockFrames source = null;
            BitmapSource selected = null;
            bool reading = false, exporting = false, closed = false;
            string folder = "";
            var apply = Btn("Use this frame", delegate { editor.DialogResult = true; }, true);
            var open = Btn("Open folder", delegate {
                if (Directory.Exists(folder)) Process.Start("explorer.exe", "\"" + folder + "\"");
                else status.Text = "The exported folder has moved or was removed.";
            });
            var settings = Btn("Lock screen settings", delegate { Process.Start("ms-settings:lockscreen"); });
            var close = Btn("Close", editor.Close);
            Button export = null;
            export = Btn("Export slideshow", async delegate {
                if (exporting || reading || source == null) return;
                using (var picker = new Forms.FolderBrowserDialog {
                    Description = "Choose where to create a new folder with 12 JPEG pictures.",
                    SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) })
                {
                    if (picker.ShowDialog() != Forms.DialogResult.OK) return;
                    try
                    {
                        exporting = true;
                        apply.IsEnabled = seek.IsEnabled = export.IsEnabled = open.IsEnabled = settings.IsEnabled = false;
                        close.Content = "Cancel export";
                        status.Text = "Preparing pictures…";
                        folder = await source.Slideshow(picker.SelectedPath, n =>
                            status.Text = "Saved " + n + " of " + LockFrames.SlideCount + " pictures…", cancel.Token);
                        status.Text = "Saved 12 pictures to " + folder + ". Windows settings are unchanged.";
                    }
                    catch (OperationCanceledException) { status.Text = "Export cancelled."; }
                    catch (Exception ex) { status.Text = "Could not export the slideshow. " + ex.Message; }
                    finally
                    {
                        exporting = false;
                        apply.IsEnabled = selected != null && !o.LockAlbumEnabled;
                        seek.IsEnabled = export.IsEnabled = settings.IsEnabled = true;
                        open.IsEnabled = Directory.Exists(folder);
                        close.Content = "Close";
                        close.IsEnabled = true;
                        cancel.Dispose();
                        cancel = new CancellationTokenSource();
                    }
                }
            });
            open.IsEnabled = export.IsEnabled = apply.IsEnabled = false;
            editor.Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = Space(Stack(
                    Text("WINDOWS LOCK SCREEN   /   VIDEO FRAME", 11, "#FF9EB0", true),
                    Space(Text(scene.Name, 21, ink, true), 0, 5, 0, 10),
                    Box(image, "#09090C", 10, 0),
                    Space(Pair(seek, Space(timestamp, 12)), 0, 12, 0, 12),
                    Pair(Space(status, 0, 0, 16), apply),
                    Space(Box(Stack(hint, Space(new WrapPanel { Children = {
                        export, Space(open, 8), Space(settings, 8) } }, 0, 10))), 0, 15),
                    Space(Pair(Text("Windows manages timing, cropping and sign-in.", 12, mute), close), 0, 12)
                ), 22, 16, 22, 16) };
            Action updateTime = delegate {
                timestamp.Text = source.At(seek.Value).ToString(@"hh\:mm\:ss\.ff") + "   ·   " + seek.Value.ToString("0.#") + "%";
            };
            Action capture = async delegate {
                debounce.Stop();
                if (reading || exporting || closed || source == null) return;
                reading = true;
                double requested = seek.Value;
                try
                {
                    var frame = await source.Capture(requested);
                    if (closed || requested != seek.Value) return;
                    selected = frame;
                    image.Source = frame;
                    status.Text = frame.PixelWidth + " × " + frame.PixelHeight + "   ·   Still picture, without the standby clock.";
                    apply.IsEnabled = !o.LockAlbumEnabled;
                    if (o.LockAlbumEnabled) status.Text = "To set a single picture, stop album updates first.";
                }
                catch (Exception) { status.Text = "This frame could not be read. Try a different position or an H.264 MP4."; }
                finally
                {
                    reading = false;
                    if (!closed && requested != seek.Value) debounce.Start();
                    else export.IsEnabled = true;
                }
            };
            debounce.Tick += delegate { capture(); };
            seek.ValueChanged += delegate {
                if (source == null) return;
                updateTime();
                selected = null;
                apply.IsEnabled = export.IsEnabled = false;
                status.Text = "Reading selected frame…";
                debounce.Stop();
                debounce.Start();
            };
            editor.Loaded += async delegate {
                try
                {
                    source = await LockFrames.Open(scene.Media);
                    if (closed) return;
                    seek.IsEnabled = true;
                    updateTime();
                    capture();
                }
                catch (Exception) { status.Text = "Windows could not read this video. Try an H.264 MP4 or use the cover instead."; }
            };
            editor.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs args) {
                if (!exporting || quitting) return;
                args.Cancel = true;
                cancel.Cancel();
                status.Text = "Stopping export…";
                close.IsEnabled = false;
            };
            editor.Closed += delegate { closed = true; debounce.Stop(); cancel.Cancel(); cancel.Dispose(); };
            if (editor.ShowDialog() != true || selected == null || quitting) return;
            if (settingLock) { Say("Windows is already updating the lock picture. Please try again shortly."); return; }
            if (o.LockAlbumEnabled) { Say("Turn off automatic slideshow updates before setting a single picture."); return; }
            if (!ConfirmLock("Set " + scene.Name + " at " + timestamp.Text + " as your Windows lock picture?" +
                (o.SyncLock ? " This turns off automatic lock picture sync so this frame stays in place." : ""))) return;
            settingLock = true;
            try
            {
                string path = await LockFrames.SavePicture(selected, Path.Combine(Store.Root, "LockPictures"), Guid.NewGuid().ToString("N"));
                await Platform.SetLockPoster(path);
                lastPoster = path;
                if (o.SyncLock) { o.SyncLock = false; Save(); if (page == 9) Navigate(9, true); }
                Say("Windows accepted the selected frame from " + scene.Name + ".");
            }
            catch (Exception ex) { Say("Could not set this frame. " + ex.Message); }
            finally { settingLock = false; }
        }
    }
}
