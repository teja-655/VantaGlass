using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VantaGlass
{
    // On-demand Core Audio meter snapshots only. No capture client, sample
    // buffer, application names, volume changes or background timer.
    internal sealed class AudioPolicy : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class SystemDevices { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Devices
        {
            void SkipEnum();
            [PreserveSig] int GetDefaultAudioEndpoint(int flow,int role,out Endpoint endpoint);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Endpoint
        {
            [PreserveSig] int Activate(ref Guid id,uint context,IntPtr parameters,out SessionManager manager);
        }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface SessionManager
        {
            void SkipControl(); void SkipVolume();
            [PreserveSig] int GetSessionEnumerator(out Sessions sessions);
        }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Sessions
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetSession(int index,out Session session);
        }
        [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Session
        {
            [PreserveSig] int GetState(out int state);
        }
        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface SessionProcess
        {
            void SkipState(); void SkipName(); void SkipSetName();
            void SkipIcon(); void SkipSetIcon(); void SkipGroup(); void SkipSetGroup();
            void SkipSubscribe(); void SkipUnsubscribe(); void SkipId(); void SkipInstance();
            [PreserveSig] int GetProcessId(out uint pid);
        }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface MeterInfo
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }
        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface SessionVolume
        {
            void SkipSetLevel();
            [PreserveSig] int GetMasterVolume(out float level);
            void SkipSetMute();
            [PreserveSig] int GetMute(out int muted);
        }
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(uint process,out uint session);

        readonly uint ownPid=GetCurrentProcessId();
        readonly Stopwatch age=new Stopwatch();
        bool playing,disposed;
        internal bool Available {get;private set;}

        internal bool OtherAudio()
        {
            if(disposed)return false;
            if(age.IsRunning && age.ElapsedMilliseconds<1000)return playing;
            age.Restart();
            Available=playing=false;
            try {playing=Sample();}
            catch(COMException) {Available=false;}
            catch(InvalidCastException) {Available=false;}
            catch(UnauthorizedAccessException) {Available=false;}
            catch(PlatformNotSupportedException) {Available=false;}
            return playing;
        }

        bool Sample()
        {
            uint ownSession;
            if(!ProcessIdToSessionId(ownPid,out ownSession))return false;
            Devices devices=null;
            Endpoint endpoint=null;
            SessionManager manager=null;
            Sessions sessions=null;
            try
            {
                devices=(Devices)new SystemDevices();
                // eRender, eMultimedia. Recheck the endpoint in case headphones changed.
                if(devices.GetDefaultAudioEndpoint(0,1,out endpoint)<0 || endpoint==null)return false;
                Guid id=typeof(SessionManager).GUID;
                if(endpoint.Activate(ref id,23,IntPtr.Zero,out manager)<0 || manager==null)return false;
                if(manager.GetSessionEnumerator(out sessions)<0 || sessions==null)return false;
                int count;
                if(sessions.GetCount(out count)<0)return false;
                Available=true;
                for(int i=0;i<count;i++)
                {
                    Session session=null;
                    try
                    {
                        int state;uint pid,sessionId;
                        if(sessions.GetSession(i,out session)<0 || session==null ||
                            session.GetState(out state)<0 || state!=1)continue;
                        var process=session as SessionProcess;
                        if(process==null || process.GetProcessId(out pid)<0 || pid==ownPid || pid==0 ||
                            !ProcessIdToSessionId(pid,out sessionId) || sessionId!=ownSession)continue;
                        var meter=session as MeterInfo;
                        float peak;
                        if(meter==null || meter.GetPeakValue(out peak)<0 || peak<=.0001f)continue;
                        int muted;float level;
                        var volume=session as SessionVolume;
                        if(volume!=null && ((volume.GetMute(out muted)>=0 && muted!=0) ||
                            (volume.GetMasterVolume(out level)>=0 && level<=0)))continue;
                        return true;
                    }
                    catch(COMException){ /* A session can close during enumeration. */ }
                    finally {Release(session);}
                }
                return false;
            }
            finally
            {
                Release(sessions);Release(manager);Release(endpoint);Release(devices);
            }
        }
        static void Release(object instance)
        {
            if(instance!=null && Marshal.IsComObject(instance))Marshal.ReleaseComObject(instance);
        }
        public void Dispose()
        {
            disposed=true;Available=playing=false;age.Stop();
        }
    }
}
