using System;
using System.Linq;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

partial class Island {
    Session[] players=new Session[0];
    string preferred {get{return data.Player;}set{data.Player=value;Changed();}}

    double swipeAt=-1;
    void Swipe(int delta){
        if((expanded&&tab!=0)||privacy||delta==0||clock.Elapsed.TotalSeconds-swipeAt<.65)return;
        swipeAt=clock.Elapsed.TotalSeconds;
        Control(delta>0?2:0);
    }
    void ChoosePlayer(){reusableMusic=false;
        ClearDetail();
        var list=new StackPanel();
        var row=Row();body.Children.Add(row);
        Btn(row,"‹ Music",Render);
        Btn(row,"Follow Windows",()=>{preferred=null;Render();metadataDirty=true;MediaTick();},preferred==null);
        body.Children.Add(Scroll(list));
        foreach(var item in players){
            var name=item.SourceAppUserModelId;var r=Row();list.Children.Add(r);r.Margin=new Thickness(0,4,0,0);
            Btn(r,name,()=>{preferred=name;Render();metadataDirty=true;MediaTick();},preferred==name,410);
        }
        status.Text="Select a media app to control.";
    }
    Manager manager;
    Session session;
    string title="",artist="",mediaError="";
    bool playing,reading;
    bool seeking{get{return seek!=null&&seek.IsMouseCaptured;}}
    BitmapImage cover;
    Rail seek,sound;
    TextBlock times;
    [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    void KeyTap(byte k){keybd_event(k,0,0,UIntPtr.Zero);keybd_event(k,0,2,UIntPtr.Zero);}
    static async Task<T> Result<T>(IAsyncOperation<T> op){
        for(int i=0;op.Status==AsyncStatus.Started;i++){
            if(i>200){op.Cancel();throw new TimeoutException();}
            await Task.Delay(30);
        }
        return op.GetResults();
    }
    async void InitMedia(){
        try{manager=await Result(Manager.RequestAsync());try{manager.CurrentSessionChanged+=delegate{MediaChanged();};manager.SessionsChanged+=delegate{MediaChanged();};}catch(Exception){metadataDirty=true;}MediaTick();}
        catch(Exception ex){mediaError=ex.GetType().Name;if(expanded&&tab==0)Render();}
    }
    async void MediaTick(){
        if(manager==null||reading||animating)return;
        if(!metadataDirty&&clock.Elapsed.TotalSeconds<metadataAt){
            if(expanded&&tab==0&&!privacy&&reusableMusic)Timeline();return;
        }
        metadataDirty=false;metadataAt=clock.Elapsed.TotalSeconds+(session==null?12:5);
        reading=true;
        try{
            players=manager.GetSessions().ToArray();
            var s=ActivePlayer();
            bool play=s!=null&&s.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var info=s==null?null:await Result(s.TryGetMediaPropertiesAsync());if(metadataDirty)return;
            string name=info==null?"":info.Title??"", by=info==null?"":info.Artist??"";
            string playerId=s==null?null:s.SourceAppUserModelId;
            bool newSource=playerId!=lastPlayer;bool changed=name!=title||artist!=by||newSource;
            bool redraw=changed||play!=playing||delayedMusic;delayedMusic=false;
            bool morph=play!=playing&&expanded&&tab==0&&reusableMusic&&!animating;
            bool refresh=changed||artworkDirty||cover==null;
            int generation=mediaGeneration;
            var pending=changed?null:cover;
            if(refresh&&info!=null){
                var decoded=await ReadCover(info.Thumbnail);
                if(decoded!=null)pending=decoded;
                else if(changed&&!newSource&&cover!=null&&!string.IsNullOrEmpty(name)){
                    await Task.Delay(200);
                    if(generation!=mediaGeneration||metadataDirty)return;
                    var retry=await Result(s.TryGetMediaPropertiesAsync());
                    if(retry!=null&&retry.Title==name)pending=await ReadCover(retry.Thumbnail);
                }
            }
            var badge=appIcon;
            if(newSource)badge=s==null?null:await Task.Run(()=>Badge(playerId));
            if(generation!=mediaGeneration||metadataDirty){delayedMusic=true;return;}
            lastPlayer=playerId;WatchPlayer(s);appIcon=badge;
            playing=play;session=s;artist=by;title=name;
            artworkDirty=false;
            if(changed||pending!=cover){
                lastCover=cover;cover=pending;redraw=true;coverAttempt=0;
            }
            if(s!=null&&cover==null)RetryCover(generation);
            if(changed&&!data.NoSongs&&play&&!Browser()&&name!=""&&!testMode)Glance(name,by,cover==null?null:new ImageBrush(cover){Stretch=Stretch.UniformToFill});
            if(redraw){reusableMusic=false;UpdateSummary();delayedMusic=metadataDirty||seeking;}
            if(expanded&&tab==0&&!privacy&&!showDevices&&!pickingAudio){if(redraw&&!seeking&&!metadataDirty){animatePlay=morph;Render();animatePlay=false; }Timeline();}lastCover=null;
        }catch(Exception ex){mediaError=ex.GetType().Name;}finally{reading=false;}
    }
    void Timeline(){
        if(seeking||seek==null||session==null)return;
        try{
            var t=session.GetTimelineProperties();
            double end=t.EndTime.TotalSeconds,pos=t.Position.TotalSeconds;
            if(playing)pos+=Math.Max(0,(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds);
            seek.IsEnabled=end>0&&session.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled;
            if(end>0){playbackPosition=pos;playbackAt=clock.Elapsed.TotalSeconds;if(playing&&expanded&&reusableMusic&&!testMode)progressTick.Start();seek.Maximum=end;seek.SetLevel(pos);times.Text=Duration(seek.Value);leftTime.Text="−"+Duration(end-seek.Value);}
        }catch{seek.IsEnabled=false;}
    }
    async void Control(int op){
        try{
            if(session==null){KeyTap((byte)(op==0?177:op==1?179:176));return;}
            bool ok=await Result(op==0?session.TrySkipPreviousAsync():op==1?session.TryTogglePlayPauseAsync():op==2?session.TrySkipNextAsync():session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(seek.Value).Ticks));
            if(!ok)status.Text="This player doesn't support that command.";
            metadataDirty=true;MediaTick();
        }catch{status.Text="Player unavailable.";}
    }
    TextBlock leftTime;
    void VolumeTo(double amount){
        if(volume==null)return;
        try{Guid id=Guid.Empty;volume.SetMute(0,ref id);volume.SetMasterVolumeLevelScalar((float)(amount/100),ref id);}
        catch(COMException){refreshAt=0;}
    }
    bool animatePlay,delayedMusic;
    Border currentArtwork;
    void Music(){
        pickingAudio=false;reusableMusic=true;
        var a=Row();a.Margin=new Thickness(0,4,0,0);body.Children.Add(a);
        var art=currentArtwork=Box(Label("   ♫",24,mint),tile,13,0);art.Width=art.Height=65;
        if(cover!=null){art.Child=null;art.Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill};}
        art.Cursor=Cursors.Hand;HintName(art,"Double-click to show player   ·   Right-click to choose source");art.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){e.Handled=true;ShowPlayer();}};art.MouseRightButtonUp+=delegate{ChoosePlayer();};
        CoverTransition(art);if(!playing&&cover!=null&&!data.Reduce){art.RenderTransformOrigin=new System.Windows.Point(.5,.5);var t=new ScaleTransform();art.RenderTransform=t;var ease=new System.Windows.Media.Animation.DoubleAnimation(1,.91,TimeSpan.FromMilliseconds(210));t.BeginAnimation(ScaleTransform.ScaleXProperty,ease);t.BeginAnimation(ScaleTransform.ScaleYProperty,ease);}a.Children.Add(Artwork(art));
        var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center};a.Children.Add(details);
        details.Children.Add(TrackName(title==""?"Nothing playing":title));TitleScroll(true);
        details.Children.Add(Label(session==null?"Play music or video to get started":artist,13,muted,331));
        if(!data.Reduce&&expanded&&lastCover!=null&&lastCover!=cover)FadePane(details);
        a.Children.Add(MeterView(largeBars));
        var line=Row();line.Margin=new Thickness(0,3,0,4);if(session!=null)body.Children.Add(line);else a.Margin=new Thickness(0,4,0,9);
        times=Label("–:––",11,muted,49);line.Children.Add(times);
        seek=new Rail("Playback position",352,false,value=>Control(3)){IsEnabled=false};
        line.Children.Add(seek);leftTime=Label("–:––",11,muted,50);leftTime.TextAlignment=TextAlignment.Right;line.Children.Add(leftTime);Timeline();
        var r=Row();body.Children.Add(r);
        var speaker=IconButton(r,"\uE767","Click to mute   ·   Scroll to adjust",()=>KeyTap(173),26);
        speaker.MouseWheel+=(s,e)=>{VolumeTo(Math.Max(0,Math.Min(100,level+Math.Sign(e.Delta)*3)));e.Handled=true;};
        sound=new Rail("Volume",85,true,VolumeTo);sound.SetLevel(level);r.Children.Add(sound);
        r.Children.Add(Label("",12,white,46));
        ((TextBlock)IconButton(r,"\uE892","Previous",()=>Control(0),45).Child).Foreground=white;
        var play=IconButton(r,playing?"\uE769":"\uE768","Play or pause",()=>Control(1),50);
        play.Child=new TransportMark(playing,animatePlay&&!data.Reduce);
        ((TextBlock)IconButton(r,"\uE893","Next",()=>Control(2),45).Child).Foreground=white;
        r.Children.Add(Label("",12,white,108));
        IconButton(r,"\uE7F6","Sound output",OutputPanel,38,true);
        status.Text=mediaError!=""&&session==null?"Playback information unavailable":"";
    }
}
