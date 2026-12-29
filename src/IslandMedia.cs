using System;
using System.Management;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.Media.Control;

namespace VantaGlass
{
    // One instance per expansion. No media history, global listeners or background playback.
    internal sealed class IslandMedia : IDisposable
    {
        IslandCard card;
        GlobalSystemMediaTransportControlsSessionManager manager;
        GlobalSystemMediaTransportControlsSession session;
        IAudioEndpointVolume output;
        bool reading, sending, probing;
        DateTime refreshLight;
        int pendingLight;
        internal bool UsesShellControls { get; private set; }

        internal IslandMedia(IslandCard target)
        {
            card = target;
            card.VolumeChanged += ChangeVolume;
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
            if (reading || sending || UsesShellControls) return;
            reading = true;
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
                    card.SetMedia("Nothing playing", "Open a media app", false, false, false, false);
                    return;
                }
                var request = current.TryGetMediaPropertiesAsync();
                await Platform.WaitFor((IAsyncInfo)request);
                if (card == null) return;
                var metadata = request.GetResults();
                var state = current.GetPlaybackInfo();
                var controls = state.Controls;
                bool playing = state.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                bool playPause = controls.IsPlayPauseToggleEnabled ||
                    (playing ? controls.IsPauseEnabled : controls.IsPlayEnabled);
                session = current;
                card.SetMedia(Line(metadata.Title, "Windows media"), Line(metadata.Artist, playing ? "Playing" : "Paused"),
                    playing, playPause, controls.IsPreviousEnabled, controls.IsNextEnabled);
            }
            catch (Exception)
            {
                manager = null;
                session = null;
                // Some Windows configurations restrict access to media titles. Leave
                // metadata alone and expose only the shell's standard player commands.
                UsesShellControls = true;
                if (card != null) card.SetMedia("Windows media", "System controls", false, true, true, true, true);
            }
            finally { reading = false; }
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
                int? value = await Task.Run(() => PanelBrightness(delta));
                if (card != null)
                {
                    refreshLight = DateTime.UtcNow.AddSeconds(value.HasValue ? 10 : 90);
                    card.SetBrightness(value);
                }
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

        // Core Audio output only. Resolve the default endpoint on refresh so Bluetooth
        // and headphone changes are picked up without registering a device listener.
        void ReadVolume()
        {
            ReleaseOutput();
            IMMDeviceEnumerator devices = null;
            IMMDevice device = null;
            try
            {
                devices = (IMMDeviceEnumerator)new DeviceEnumerator();
                devices.GetDefaultAudioEndpoint(0, 1, out device); // eRender, eMultimedia
                Guid id = typeof(IAudioEndpointVolume).GUID;
                device.Activate(ref id, 23, IntPtr.Zero, out output);
                float level;
                int muted;
                output.GetMasterVolumeLevelScalar(out level);
                output.GetMute(out muted);
                card.SetVolume(level, muted != 0);
            }
            catch (COMException) { card.SetVolume(null, false); ReleaseOutput(); }
            catch (UnauthorizedAccessException) { card.SetVolume(null, false); ReleaseOutput(); }
            finally
            {
                if (device != null) Marshal.ReleaseComObject(device);
                if (devices != null) Marshal.ReleaseComObject(devices);
            }
        }

        void ChangeVolume(double value)
        {
            if (output == null) return;
            try { output.SetMasterVolumeLevelScalar((float)value, IntPtr.Zero); }
            catch (COMException) { ReadVolume(); }
            catch (UnauthorizedAccessException) { ReadVolume(); }
        }

        internal void ToggleMute()
        {
            if (output == null) return;
            try
            {
                int muted;
                output.GetMute(out muted);
                output.SetMute(muted == 0 ? 1 : 0, IntPtr.Zero);
            }
            catch (COMException) { }
            catch (UnauthorizedAccessException) { }
            ReadVolume();
        }

        void ReleaseOutput()
        {
            if (output != null) Marshal.ReleaseComObject(output);
            output = null;
        }

        public void Dispose()
        {
            if (card == null) return;
            card.VolumeChanged -= ChangeVolume;
            card.SetMedia("Nothing playing", "Open a media app", false, false, false, false);
            card.SetVolume(null, false);
            card = null;
            session = null;
            manager = null;
            ReleaseOutput();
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
