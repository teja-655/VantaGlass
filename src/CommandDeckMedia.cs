using System;
using Windows.Foundation;
using Windows.Media.Control;

namespace VantaGlass
{
    // Desktop-only media metadata. No collection or persistence. The dashboard
    // reuses the studio pulse and stops issuing requests as soon as it closes.
    internal sealed class CommandDeckMedia : IDisposable
    {
        GlobalSystemMediaTransportControlsSessionManager manager;
        GlobalSystemMediaTransportControlsSession session;
        CommandDeck view;
        DateTime next;
        bool reading,sending;
        int generation;

        // A wallpaper may register a Windows transport session for its video.
        // Never mistake those sessions for the user's music or video player.
        internal static bool AcceptMedia(string appId)
        {
            if(String.IsNullOrWhiteSpace(appId))return false;
            foreach(var name in new[]{"VantaGlass","LiteWallpaper","Lite Wallpaper","LivelyWallpaper",
                "Lively Wallpaper","Lively.Player","wallpaper32","wallpaper64","Wallpaper Engine","wallpaper_engine"})
                if(appId.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0)return false;
            return true;
        }
        internal CommandDeckMedia(CommandDeck target){view=target;}
        public void Dispose(){view=null;manager=null;session=null;++generation;}
        static string Line(string text,string fallback)
        {
            if(String.IsNullOrWhiteSpace(text))return fallback;
            string line=text.Replace('\n',' ').Replace('\r',' ').Trim();
            if(line.Length<=160)return line;
            return line.Substring(0,Char.IsHighSurrogate(line[159])?159:160);
        }
        internal async void Tick()
        {
            if(view==null || sending || reading || DateTime.UtcNow<next)return;
            int request=generation;
            reading=true;
            next=DateTime.UtcNow.AddSeconds(2);
            try{
                if(manager==null){
                    var op=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                    await Platform.WaitFor((IAsyncInfo)op);
                    if(request!=generation)return;
                    manager=op.GetResults();
                }
                var current=manager.GetCurrentSession();
                if(current==null || !AcceptMedia(current.SourceAppUserModelId)){
                    session=null;
                    view.Media("No active player","Start a supported app",false,false,false,false);
                    return;
                }
                var read=current.TryGetMediaPropertiesAsync();
                await Platform.WaitFor((IAsyncInfo)read);
                if(request!=generation)return;
                var data=read.GetResults();
                var state=current.GetPlaybackInfo();
                var controls=state.Controls;
                bool playing=state.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                session=current;
                view.Media(Line(data.Title,"Windows media"),Line(data.Artist,playing?"Playing":"Paused"),playing,
                    controls.IsPlayPauseToggleEnabled||(playing?controls.IsPauseEnabled:controls.IsPlayEnabled),
                    controls.IsPreviousEnabled,controls.IsNextEnabled);
            }catch(Exception){
                if(request!=generation)return;
                manager=null;session=null;next=DateTime.UtcNow.AddSeconds(15);
                view.Media("Media unavailable","Check your player",false,false,false,false);
            }finally{reading=false;}
        }
        internal async void Send(string key)
        {
            if(view==null||session==null||sending)return;
            var current=session;int request=++generation;
            sending=true;
            try{
                if(!AcceptMedia(current.SourceAppUserModelId))throw new InvalidOperationException();
                IAsyncOperation<bool> op;
                if(key=="track-next")op=current.TrySkipNextAsync();
                else if(key=="track-previous")op=current.TrySkipPreviousAsync();
                else if(key=="track-toggle"){
                    var state=current.GetPlaybackInfo();
                    if(state.Controls.IsPlayPauseToggleEnabled)op=current.TryTogglePlayPauseAsync();
                    else if(state.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                        op=current.TryPauseAsync();
                    else op=current.TryPlayAsync();
                }else return;
                await Platform.WaitFor((IAsyncInfo)op);
                if(request!=generation)return;
                if(!op.GetResults())throw new InvalidOperationException();
                next=DateTime.MinValue;
            }catch(Exception){
                if(request!=generation)return;
                view.Media("Control unavailable","Check your player",false,false,false,false);
                next=DateTime.UtcNow.AddSeconds(3);
            }finally{sending=false;}
            Tick();
        }
    }
}
