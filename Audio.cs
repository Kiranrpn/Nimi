using System;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class AudioDevices {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Enumerator {
    void EnumAudioEndpoints(int flow,int mask,out Endpoints list);
    void GetDefaultAudioEndpoint(int flow,int role,out Endpoint device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint {
    void Activate(ref Guid id,uint context,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)] out object obj);
    void OpenPropertyStore(uint mode,out SoundProperties props);
    void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Meter {void GetPeakValue(out float value);}
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
    void RegisterControlChangeNotify(IntPtr callback);
    void UnregisterControlChangeNotify(IntPtr callback);
    void GetChannelCount(out uint n);
    void SetMasterVolumeLevel(float level,ref Guid ctx);
    void SetMasterVolumeLevelScalar(float level,ref Guid ctx);
    void GetMasterVolumeLevel(out float level);
    void GetMasterVolumeLevelScalar(out float level);
    void SetChannelVolumeLevel(uint c,float level,ref Guid ctx);
    void SetChannelVolumeLevelScalar(uint c,float level,ref Guid ctx);
    void GetChannelVolumeLevel(uint c,out float level);
    void GetChannelVolumeLevelScalar(uint c,out float level);
    void SetMute(int mute,ref Guid ctx);
    void GetMute(out int mute);
}
partial class Island {
    Volume volume;
    Meter meter;
    int level=-2;
    double refreshAt;
    readonly System.Windows.Media.ScaleTransform[] bars=new System.Windows.Media.ScaleTransform[7],largeBars=new System.Windows.Media.ScaleTransform[7];

    readonly DispatcherTimer levels=new DispatcherTimer();
    readonly double[] peaks=new double[7];
    double audioCeiling=.12;
    double audibleUntil,shiftAt,volumeAt;
    StackPanel MeterView(System.Windows.Media.ScaleTransform[] transforms){
        var r=Row();
        for(int i=0;i<transforms.Length;i++){
            var b=Box(null,System.Windows.Media.Brushes.White,1.5,0);b.Height=22;b.Width=3;b.Margin=new Thickness(0,0,i==transforms.Length-1?0:3,0);
            b.RenderTransformOrigin=new Point(.5,.5);
            b.RenderTransform=transforms[i]=new System.Windows.Media.ScaleTransform(1,.15);
            r.Children.Add(b);
        }
        return r;
    }
    void MakeMeter(){
        compact.Children.Add(compactMeter=MeterView(bars));
        levels.Interval=TimeSpan.FromMilliseconds(100);
        levels.Tick+=delegate{
            float peak=0;
            try{if(!data.HideMeter&&meter!=null&&level!=-1)meter.GetPeakValue(out peak);}
            catch(COMException){meter=null;refreshAt=0;}
            Sample(peak,clock.Elapsed.TotalSeconds);if(clock.Elapsed.TotalSeconds>=volumeAt){volumeAt=clock.Elapsed.TotalSeconds+.125;ReadVolume();}
        };
    }
    void Sample(double peak,double now){
        if(data.HideMeter||(data.CalmBrowser&&WebPlayer())){peak=0;audibleUntil=0;}
        if(peak>.0001){bool start=now>=audibleUntil;audibleUntil=now+.6;if(start)UpdateSummary();}
        bool active=now<audibleUntil;
        int period=suppressed?480:active&&!data.Reduce&&(!expanded||tab==0)&&!privacy?32:200;
        if(levels.Interval.TotalMilliseconds!=period)levels.Interval=TimeSpan.FromMilliseconds(period);
        if(now>=shiftAt){
            Array.Copy(peaks,1,peaks,0,6);shiftAt=now+.047;peaks[6]=0;
        }
        audioCeiling=Math.Max(.05,Math.Max(peak,audioCeiling*.98));
        peaks[6]=Math.Max(peaks[6],Math.Pow(Math.Min(1,Math.Max(0,peak)/Math.Sqrt(audioCeiling)),.43));
        if(testMode){DrawBars(1,active);return;}
        if(active&&!waveRunning&&!suppressed&&!data.Reduce&&!privacy&&(!expanded||tab==0||animating)){
            waveRunning=true;waveStamp=now;System.Windows.Media.CompositionTarget.Rendering+=WaveFrame;
        }
    }
    void CheckVolume(){
        try{
            if(clock.Elapsed.TotalSeconds>=refreshAt){
                refreshAt=clock.Elapsed.TotalSeconds+(playing||expanded?3:9);
                Endpoint ep;((Enumerator)new AudioDevices()).GetDefaultAudioEndpoint(0,1,out ep);
                object o;Guid id=typeof(Volume).GUID;ep.Activate(ref id,23,IntPtr.Zero,out o);volume=(Volume)o;
                id=typeof(Meter).GUID;ep.Activate(ref id,23,IntPtr.Zero,out o);meter=(Meter)o;
            }
            if(!levels.IsEnabled){levels.Start();ReadVolume();}
        }catch(COMException){volume=null;meter=null;refreshAt=clock.Elapsed.TotalSeconds+1;level=-2;}
    }
    void ReadVolume(){
        try{if(volume==null)return;
            int mute;float value;volume.GetMute(out mute);volume.GetMasterVolumeLevelScalar(out value);
            int next=mute!=0?-1:(int)Math.Round(100*value);
            if(level!=-2&&level!=next)Hud(next==-1?"Muted":"Volume",next);
            level=next;if(sound!=null&&!sound.IsMouseCaptureWithin)sound.SetLevel(next);
            if(!levels.IsEnabled)levels.Start();
        }catch(COMException){volume=null;meter=null;refreshAt=clock.Elapsed.TotalSeconds+1;level=-2;}
    }
}
