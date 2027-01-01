using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

sealed class TransportMark:FrameworkElement {
    static readonly DependencyProperty Phase=DependencyProperty.Register("Phase",typeof(double),typeof(TransportMark),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    public TransportMark(bool playing,bool animate){
        Width=Height=20;HorizontalAlignment=HorizontalAlignment.Center;VerticalAlignment=VerticalAlignment.Center;
        double to=playing?1:0;SetValue(Phase,to);
        if(animate)BeginAnimation(Phase,new DoubleAnimation(1-to,to,TimeSpan.FromMilliseconds(175)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut},FillBehavior=FillBehavior.Stop});
    }
    protected override void OnRender(DrawingContext dc){
        double p=(double)GetValue(Phase),a=11-3*p,b=11+p,edge=6-2*p;
        var shape=new StreamGeometry();
        using(var g=shape.Open()){
            g.BeginFigure(new Point(4,3),true,true);
            g.LineTo(new Point(a,edge),true,false);g.LineTo(new Point(a,20-edge),true,false);g.LineTo(new Point(4,17),true,false);
            g.BeginFigure(new Point(b,edge),true,true);
            g.LineTo(new Point(18-2*p,10-7*p),true,false);g.LineTo(new Point(18-2*p,10+7*p),true,false);g.LineTo(new Point(b,20-edge),true,false);
        }
        dc.DrawGeometry(Brushes.White,null,shape);
    }
}
