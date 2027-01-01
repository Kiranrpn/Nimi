using System;
using System.Windows;
using System.Windows.Media.Animation;

// Store one immutable set of spring samples per transition. WPF samples it at
// the actual display cadence, including fractional 240 Hz sample positions.
sealed class MotionSamples {
    public readonly Rect[] bounds=new Rect[129];
    public readonly double[,] values=new double[129,8];
    public int last;
    public Duration Duration {get{return new Duration(TimeSpan.FromTicks((long)Math.Round(last*(TimeSpan.TicksPerSecond/240.0))));}}
    public int Index(AnimationClock clock,out double fraction){
        double at=(clock.CurrentProgress??0)*last;
        int i=Math.Max(0,Math.Min(last-1,(int)at));
        fraction=at-i;return i;
    }
}
sealed class MotionValue:DoubleAnimationBase {
    readonly MotionSamples samples;readonly int channel;
    public MotionValue(MotionSamples data,int index){samples=data;channel=index;Duration=data.Duration;}
    protected override Freezable CreateInstanceCore(){return new MotionValue(samples,channel);}
    protected override double GetCurrentValueCore(double from,double to,AnimationClock clock){
        double f;int i=samples.Index(clock,out f);
        double a=samples.values[i,channel];return a+(samples.values[i+1,channel]-a)*f;
    }
}
sealed class MotionBounds:RectAnimationBase {
    readonly MotionSamples samples;
    public MotionBounds(MotionSamples data){samples=data;Duration=data.Duration;}
    protected override Freezable CreateInstanceCore(){return new MotionBounds(samples);}
    protected override Rect GetCurrentValueCore(Rect from,Rect to,AnimationClock clock){
        double f;int i=samples.Index(clock,out f);
        Rect a=samples.bounds[i],b=samples.bounds[i+1];
        return new Rect(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f,a.Width+(b.Width-a.Width)*f,a.Height+(b.Height-a.Height)*f);
    }
}
