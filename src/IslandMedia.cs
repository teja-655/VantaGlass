using System;
using System.IO;
using System.Management;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace VantaGlass
{
    // One active player, with artwork held in memory only. The host supplies the refresh cadence.
    internal sealed class IslandMedia : IDisposable
    {
        IslandCard card;
        GlobalSystemMediaTransportControlsSessionManager manager;
        GlobalSystemMediaTransportControlsSession session;
        bool reading, sending, probing;
        DateTime retrySession;
        // These are shared by consecutive expansions on the studio dispatcher.
        static DateTime refreshLight;
        static int? cachedLight;
        static Task<int?> lightRead;
        string coverKey;
        int revision;
        int pendingLight;
        internal bool UsesShellControls { get; private set; }

        internal IslandMedia(IslandCard target)
        {
            card = target;
            card.VolumeChanged += ChangeVolume;
            card.SeekRequested += Seek;
            if (DateTime.UtcNow < refreshLight) card.SetBrightness(cachedLight);
            // Let the new window size render before querying audio and Windows media.
            card.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(Refresh));
        }

        internal async void Refresh()
        {
            if (card == null) return;
            if (card.Expanded)
            {
                if (!card.AdjustingVolume) ReadVolume();
                if (!probing && DateTime.UtcNow >= refreshLight) AdjustLight(0);
            }
            else if (!card.ReadTrack) return;
            if (reading || sending || (UsesShellControls && DateTime.UtcNow < retrySession)) return;
            reading = true;
            int before = revision;
            try
            {
                if (manager == null)
                {
                    var op = GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                    await Platform.WaitFor((IAsyncInfo)op);
                    if (card == null) return;
                    manager = op.GetResults();
                }
                var current = manager.GetCurrentSession();
                if (current == null)
                {
                    session = null;
                    coverKey = null;
                    UsesShellControls = false;
                    card.SetMedia("Nothing playing", "Open a media app", false, false, false, false);
                    return;
                }
                var request = current.TryGetMediaPropertiesAsync();
                await Platform.WaitFor((IAsyncInfo)request);
                if (card == null || before != revision) return;
                var metadata = request.GetResults();
                var state = current.GetPlaybackInfo();
                var controls = state.Controls;
                bool playing = state.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                bool playPause = controls.IsPlayPauseToggleEnabled ||
                    (playing ? controls.IsPauseEnabled : controls.IsPlayEnabled);
                session = current;
                UsesShellControls = false;
                string title = Line(metadata.Title, "Windows media"), artist = Line(metadata.Artist, "");
                card.SetMedia(title, artist.Length > 0 ? artist : playing ? "Playing" : "Paused",
                    playing, playPause, controls.IsPreviousEnabled, controls.IsNextEnabled);
                if (card.Expanded && card.ReadTimeline) UpdateTimeline(current, state, playing);
                if (card.ReadArtwork)
                {
                    string key = title + "\n" + artist;
                    try { key += "\n" + current.SourceAppUserModelId; }
                    catch (Exception) { /* The player name is optional. */ }
                    if (coverKey != key)
                    {
                        if (coverKey != null) card.SetArtwork(null);
                        coverKey = null;
                        if (card.Expanded)
                        {
                            coverKey = key;
                            LoadCover(metadata, key);
                        }
                    }
                }
            }
            catch (Exception)
            {
                manager = null;
                session = null;
                coverKey = null;
                // Some Windows configurations restrict access to media titles. Leave
                // metadata alone and expose only the shell's standard player commands.
                UsesShellControls = true;
                retrySession = DateTime.UtcNow.AddSeconds(30);
                if (card != null) card.SetMedia("Windows media", "System controls", false, true, true, true, true);
            }
            finally { reading = false; }
        }

        // Thumbnail decoding never blocks transport routing or writes a file.
        async void LoadCover(GlobalSystemMediaTransportControlsSessionMediaProperties media, string key)
        {
            try
            {
                var source = media.Thumbnail;
                if (source == null) return;
                var open = source.OpenReadAsync();
                await Platform.WaitFor((IAsyncInfo)open);
                byte[] data;
                using (var stream = open.GetResults())
                {
                    if (stream == null || card == null || key != coverKey || stream.Size == 0 || stream.Size > 4194304) return;
                    using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        var load = reader.LoadAsync((uint)stream.Size);
                        await Platform.WaitFor((IAsyncInfo)load);
                        data = new byte[load.GetResults()];
                        reader.ReadBytes(data);
                    }
                }
                if (card == null || key != coverKey) return;
                var bitmap = await Task.Run(() => DecodeCover(data));
                if (card != null && key == coverKey && bitmap != null) card.SetArtwork(bitmap);
            }
            catch (Exception) { /* Missing or unreadable covers keep the vector waveform. */ }
        }

        internal static BitmapImage DecodeCover(byte[] data)
        {
            using (var input = new MemoryStream(data))
            {
                var bounds = BitmapFrame.Create(input, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                int w = bounds.PixelWidth, h = bounds.PixelHeight;
                if (w < 1 || h < 1 || w > 8192 || h > 8192 || (long)w * h > 16777216) return null;
                input.Position = 0;
                var image = new BitmapImage();
                image.BeginInit();
                image.StreamSource = input;
                image.CacheOption = BitmapCacheOption.OnLoad;
                if (w >= h) image.DecodePixelWidth = Math.Min(144, w);
                else image.DecodePixelHeight = Math.Min(144, h);
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        void UpdateTimeline(GlobalSystemMediaTransportControlsSession player,
            GlobalSystemMediaTransportControlsSessionPlaybackInfo state, bool playing)
        {
            try
            {
                var range = player.GetTimelineProperties();
                double duration = (range.EndTime - range.StartTime).TotalSeconds;
                if (duration <= 0 || duration > 360000) { card.SetTimeline(0, 0, false); return; }
                double position = (range.Position - range.StartTime).TotalSeconds;
                // Some players publish a timestamp only when playback starts or seeks.
                var age = (DateTimeOffset.UtcNow - range.LastUpdatedTime).TotalSeconds;
                double rate = state.PlaybackRate.GetValueOrDefault(1);
                if (playing && age > 0 && age < duration && rate > 0 && rate <= 16)
                    position += age * rate;
                card.SetTimeline(position, duration, state.Controls.IsPlaybackPositionEnabled);
            }
            catch (Exception) { card.SetTimeline(0, 0, false); }
        }

        async void Seek(double fraction)
        {
            if (card == null || !card.Expanded || sending || session == null) return;
            sending = true;
            revision++;
            try
            {
                var range = session.GetTimelineProperties();
                long start = range.StartTime.Ticks, end = range.EndTime.Ticks;
                if (end <= start || !session.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled) return;
                long target = start + (long)((end - start) * Math.Max(0, Math.Min(1, fraction)));
                if (range.MaxSeekTime > range.MinSeekTime)
                    target = Math.Max(range.MinSeekTime.Ticks, Math.Min(target, range.MaxSeekTime.Ticks));
                var request = session.TryChangePlaybackPositionAsync(target);
                await Platform.WaitFor((IAsyncInfo)request);
                if (!request.GetResults()) throw new InvalidOperationException();
            }
            catch (Exception) { if (card != null) card.SetTimeline(0, 0, false); }
            finally { sending = false; }
            Refresh();
        }

        static string Line(string text, string fallback)
        {
            if (String.IsNullOrWhiteSpace(text)) return fallback;
            return text.Substring(0, Math.Min(text.Length, 256)).Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        internal async void Transport(string action)
        {
            if (session == null || sending || card == null) return;
            sending = true;
            revision++;
            try
            {
                IAsyncOperation<bool> op;
                if (action == "previous") op = session.TrySkipPreviousAsync();
                else if (action == "next") op = session.TrySkipNextAsync();
                else
                {
                    var state = session.GetPlaybackInfo();
                    if (state.Controls.IsPlayPauseToggleEnabled) op = session.TryTogglePlayPauseAsync();
                    else if (state.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                        op = session.TryPauseAsync();
                    else op = session.TryPlayAsync();
                }
                await Platform.WaitFor((IAsyncInfo)op);
                if (!op.GetResults()) throw new InvalidOperationException();
            }
            catch (Exception)
            {
                if (card != null) card.SetMedia("Control unavailable", "Check your player", false, false, false, false);
                return;
            }
            finally { sending = false; }
            Refresh();
        }

        // An unavailable laptop panel leaves the Display shortcut in place. External
        // screens are never addressed through vendor-specific brightness controls.
        internal async void AdjustLight(int delta)
        {
            if (card == null || !card.Expanded) return;
            if (probing) { pendingLight = IslandSettings.Clamp(pendingLight + delta, -100, 100); return; }
            probing = true;
            try
            {
                int? value;
                if (delta == 0)
                {
                    if (lightRead == null) lightRead = Task.Run(() => PanelBrightness(0));
                    var read = lightRead;
                    value = await read;
                    if (lightRead == read) lightRead = null;
                }
                else value = await Task.Run(() => PanelBrightness(delta));
                cachedLight = value;
                refreshLight = DateTime.UtcNow.AddSeconds(value.HasValue ? 10 : 90);
                if (card != null) card.SetBrightness(value);
            }
            finally { probing = false; }
            if (pendingLight != 0)
            {
                int amount = pendingLight; pendingLight = 0;
                AdjustLight(amount);
            }
        }

        static int? PanelBrightness(int delta)
        {
            try
            {
                var scope = new ManagementScope(@"\\.\root\wmi");
                scope.Options.Timeout = TimeSpan.FromSeconds(2);
                using (var query = new ManagementObjectSearcher(scope, new ObjectQuery(
                    "SELECT CurrentBrightness, InstanceName FROM WmiMonitorBrightness WHERE Active = True")))
                using (var panels = query.Get())
                foreach (ManagementObject panel in panels)
                using (panel)
                {
                    int current = Convert.ToInt32(panel["CurrentBrightness"]);
                    if (delta == 0) return current;
                    int amount = IslandSettings.Clamp(current + delta, 5, 100);
                    using (var writer = new ManagementObjectSearcher(scope, new ObjectQuery(
                        "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active = True")))
                    using (var outputs = writer.Get())
                    foreach (ManagementObject output in outputs)
                    using (output)
                    {
                        if (!Object.Equals(panel["InstanceName"], output["InstanceName"])) continue;
                        object result = output.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)amount });
                        return Convert.ToUInt32(result) == 0 ? amount : current;
                    }
                }
            }
            catch (Exception) { /* No standard WMI brightness provider on this device. */ }
            return null;
        }

        // Each operation owns and releases its endpoint on the same worker thread.
        // While a drag is in progress only the newest requested volume needs writing.
        bool audioBusy, pendingMute;
        double? pendingVolume;
        struct AudioState
        {
            internal double? Volume;
            internal bool Muted;
        }

        void ChangeVolume(double value) { pendingVolume = value; ReadVolume(); }

        internal void ToggleMute() { pendingMute = !pendingMute; ReadVolume(); }

        async void ReadVolume()
        {
            if (audioBusy || card == null) return;
            audioBusy = true;
            try
            {
                do
                {
                    double? volume = pendingVolume;
                    bool toggle = pendingMute;
                    pendingVolume = null;
                    pendingMute = false;
                    var state = await Task.Run(() => Audio(volume, toggle));
                    if (card == null) return;
                    if (!pendingVolume.HasValue && !pendingMute && card.Expanded)
                        card.SetVolume(state.Volume, state.Muted);
                }
                while (pendingVolume.HasValue || pendingMute);
            }
            finally { audioBusy = false; }
        }

        static AudioState Audio(double? volume, bool toggle)
        {
            IMMDeviceEnumerator devices = null;
            IMMDevice device = null;
            IAudioEndpointVolume output = null;
            try
            {
                devices = (IMMDeviceEnumerator)new DeviceEnumerator();
                devices.GetDefaultAudioEndpoint(0, 1, out device);
                Guid id = typeof(IAudioEndpointVolume).GUID;
                device.Activate(ref id, 23, IntPtr.Zero, out output);
                if (volume.HasValue) output.SetMasterVolumeLevelScalar((float)volume.Value, IntPtr.Zero);
                float level;
                int muted;
                output.GetMasterVolumeLevelScalar(out level);
                output.GetMute(out muted);
                if (toggle)
                {
                    muted = muted == 0 ? 1 : 0;
                    output.SetMute(muted, IntPtr.Zero);
                }
                return new AudioState { Volume = level, Muted = muted != 0 };
            }
            catch (Exception) { return new AudioState(); }
            finally
            {
                if (output != null) Marshal.ReleaseComObject(output);
                if (device != null) Marshal.ReleaseComObject(device);
                if (devices != null) Marshal.ReleaseComObject(devices);
            }
        }

        public void Dispose()
        {
            if (card == null) return;
            card.VolumeChanged -= ChangeVolume;
            card.SeekRequested -= Seek;
            card.SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            card.SetVolume(null, false);
            card = null;
            session = null;
            manager = null;
            coverKey = null;
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class DeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            void EnumAudioEndpoints(int flow, int mask, out IntPtr collection);
            void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            void Activate(ref Guid id, int context, IntPtr parameters, out IAudioEndpointVolume volume);
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            void RegisterControlChangeNotify(IntPtr callback);
            void UnregisterControlChangeNotify(IntPtr callback);
            void GetChannelCount(out uint count);
            void SetMasterVolumeLevel(float level, IntPtr context);
            void SetMasterVolumeLevelScalar(float level, IntPtr context);
            void GetMasterVolumeLevel(out float level);
            void GetMasterVolumeLevelScalar(out float level);
            void SetChannelVolumeLevel(uint index, float level, IntPtr context);
            void SetChannelVolumeLevelScalar(uint index, float level, IntPtr context);
            void GetChannelVolumeLevel(uint index, out float level);
            void GetChannelVolumeLevelScalar(uint index, out float level);
            void SetMute(int muted, IntPtr context);
            void GetMute(out int muted);
        }
    }
}
