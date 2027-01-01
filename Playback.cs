using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;

partial class Island{
    BitmapImage lastCover;
    string lastPlayer;
    bool metadataDirty=true;
    double metadataAt;
    int mediaGeneration;
    void MediaChanged(bool artwork=false){
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(async ()=>{
            if(artwork)artworkDirty=true;int generation=++mediaGeneration;
            await System.Threading.Tasks.Task.Delay(90);
            if(generation!=mediaGeneration||!IsLoaded)return;
            metadataDirty=true;
            if(!animating&&!reading)MediaTick();
        }));
    }
    void ObserveTrack(GlobalSystemMediaTransportControlsSession sender,MediaPropertiesChangedEventArgs e){MediaChanged(true);}
    void ObservePlayback(GlobalSystemMediaTransportControlsSession sender,PlaybackInfoChangedEventArgs e){MediaChanged();}
    void WatchPlayer(GlobalSystemMediaTransportControlsSession player){
        if(session==player)return;
        if(session!=null)try{session.MediaPropertiesChanged-=ObserveTrack;session.PlaybackInfoChanged-=ObservePlayback;}catch(Exception){}
        if(player!=null)try{player.MediaPropertiesChanged+=ObserveTrack;player.PlaybackInfoChanged+=ObservePlayback;}catch(Exception){}
    }
    TranslateTransform titleMotion;
    double titleOverflow;
    FrameworkElement TrackName(string text){
        var label=Label(text,17,white);label.FontWeight=FontWeights.SemiBold;
        label.Measure(new Size(double.PositiveInfinity,28));
        titleOverflow=Math.Max(0,label.DesiredSize.Width-326);
        var container=new Canvas{Width=328,Height=27,ClipToBounds=true};
        container.Children.Add(label);
        titleMotion=new TranslateTransform();label.RenderTransform=titleMotion;
        if(data.NoScroll||data.Reduce){label.Width=326;titleOverflow=0;}
        else if(titleOverflow>0){
            var fade=new LinearGradientBrush();
            fade.StartPoint=new Point(0,.5);fade.EndPoint=new Point(1,.5);
            fade.GradientStops.Add(new GradientStop(Colors.Black,0));fade.GradientStops.Add(new GradientStop(Colors.Black,.965));fade.GradientStops.Add(new GradientStop(Colors.Transparent,1));
            container.OpacityMask=fade;
        }
        return container;
    }
    void TitleScroll(bool start){
        if(titleMotion==null)return;
        titleMotion.BeginAnimation(TranslateTransform.XProperty,null);titleMotion.X=0;
        if(!start||!expanded||titleOverflow<=0||data.NoScroll||data.Reduce||tab!=0||privacy||!reusableMusic)return;
        double run=Math.Max(1.7,titleOverflow/34);
        var movement=new DoubleAnimationUsingKeyFrames{RepeatBehavior=RepeatBehavior.Forever,AutoReverse=true};
        movement.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.7))));
        movement.KeyFrames.Add(new LinearDoubleKeyFrame(-titleOverflow-8,KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.7+run))));
        movement.KeyFrames.Add(new LinearDoubleKeyFrame(-titleOverflow-8,KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3+run))));
        titleMotion.BeginAnimation(TranslateTransform.XProperty,movement);
    }
    void CoverTransition(Border art){
        if(lastCover==null||lastCover==cover||data.Reduce||!expanded||animating)return;
        var old=Box(null,new ImageBrush(lastCover){Stretch=Stretch.UniformToFill},13,0);
        old.IsHitTestVisible=false;
        var layer=new Grid();
        var existing=art.Child;art.Child=null;
        if(existing!=null)layer.Children.Add(existing);
        layer.Children.Add(old);art.Child=layer;
        var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(260)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseInOut}};
        fade.Completed+=delegate{layer.Children.Remove(old);};
        old.BeginAnimation(OpacityProperty,fade);
        var scale=new ScaleTransform();art.RenderTransformOrigin=new Point(.5,.5);art.RenderTransform=scale;
        var push=new DoubleAnimation(.94,1,TimeSpan.FromMilliseconds(295)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,push);scale.BeginAnimation(ScaleTransform.ScaleYProperty,push);
    }
    bool waveRunning;
    double waveStamp;
    TimeSpan lastWaveFrame=TimeSpan.MinValue;
    void WaveFrame(object sender,EventArgs args){
        var frame=(RenderingEventArgs)args;
        if(frame.RenderingTime==lastWaveFrame)return;
        lastWaveFrame=frame.RenderingTime;
        var now=clock.Elapsed.TotalSeconds;
        double dt=Math.Max(0,Math.Min(.09,now-waveStamp));waveStamp=now;
        if(now>=audibleUntil||suppressed||privacy||expanded&&tab!=0&&!animating||data.Reduce||data.HideMeter||!IsVisible){
            CompositionTarget.Rendering-=WaveFrame;waveRunning=false;
            DrawBars(1,false);return;
        }
        if(data.Pet!=0&&!expanded&&!peeking&&pet.IsVisible)pet.Step(now);
        DrawBars(1-Math.Exp(-dt*(now>audibleUntil-.48?10:25)),true);
    }
    void DrawBars(double blend,bool moving){
        double gain=moving?.86*(testMode?1:Math.Min(1,Math.Max(0,(audibleUntil-clock.Elapsed.TotalSeconds)/.48))):0;
        for(int i=0;i<bars.Length;i++){
            double target=.14+gain*peaks[i];
            double value=bars[i].ScaleY+(target-bars[i].ScaleY)*blend;
            if(Math.Abs(value-bars[i].ScaleY)>.0005)bars[i].ScaleY=value;
            if((peeking||animating||testMode)&&previewBars[i]!=null&&Math.Abs(previewBars[i].ScaleY-value)>.0005)previewBars[i].ScaleY=value;
            if((expanded||animating||testMode)&&largeBars[i]!=null&&Math.Abs(largeBars[i].ScaleY-value)>.0005)largeBars[i].ScaleY=value;
        }
    }
}
