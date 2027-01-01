using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;

partial class Island{
    readonly List<Window> strips=new List<Window>();
    void ClearLights(){foreach(var window in strips)window.Close();strips.Clear();}
    void Light(int kind){
        if(fullScreen||data.NoLight||data.Reduce||!IsVisible||testMode&&kind!=3)return;
        ClearLights();
        var screen=Forms.Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==data.Display)??Forms.Screen.PrimaryScreen;
        var scale=VisualTreeHelper.GetDpi(this);
        double x0=screen.Bounds.Left/scale.DpiScaleX,y0=screen.Bounds.Top/scale.DpiScaleY;
        double w=screen.Bounds.Width/scale.DpiScaleX,h=screen.Bounds.Height/scale.DpiScaleY;
        Color color=kind==1?Color.FromRgb(255,155,73):kind==2?Color.FromRgb(122,174,255):Color.FromRgb(93,245,190);
        double d=w*.5/(h+w);
        for(int side=0;side<2;side++){
            bool right=side==1;
            TraceEdge(x0+side*w*.5,y0+h-10,w*.5,10,false,!right,true,color,0,d);
            TraceEdge(x0+(right?w-10:0),y0+10,10,h-20,true,true,right,color,d,1-2*d);
            TraceEdge(x0+side*w*.5,y0,w*.5,10,false,right,false,color,1-d,d);
        }
    }
    void TraceEdge(double left,double top,double w,double h,bool vertical,bool reverse,bool flip,Color ink,double start,double span){
        var window=new Window{
            Left=left,Top=top,Height=h,Width=w,AllowsTransparency=true,Background=Brushes.Transparent,
            ShowInTaskbar=false,ShowActivated=false,Focusable=false,IsHitTestVisible=false,Topmost=true,
            WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize
        };
        window.SourceInitialized+=delegate{
            BackgroundWindow(window);
            var handle=new WindowInteropHelper(window).Handle;
            SetStyle(handle,-20,GetStyle(handle,-20)|0x20|0x08000000);
        };
        var clear=Color.FromArgb(0,ink.R,ink.G,ink.B);
        var edge=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=vertical?new Point(0,1):new Point(1,0)};
        edge.GradientStops.Add(new GradientStop(clear,0));
        edge.GradientStops.Add(new GradientStop(ink,.56));
        edge.GradientStops.Add(new GradientStop(Colors.White,.76));
        edge.GradientStops.Add(new GradientStop(clear,1));
        if(reverse){var temp=edge.EndPoint;edge.EndPoint=edge.StartPoint;edge.StartPoint=temp;}
        double length=.30/span;
        var move=new TranslateTransform();var transform=new TransformGroup();
        transform.Children.Add(new ScaleTransform(vertical?1:length,vertical?length:1));transform.Children.Add(move);
        edge.RelativeTransform=transform;
        var mask=new LinearGradientBrush{StartPoint=vertical?new Point(flip?1:0,0):new Point(0,flip?1:0),EndPoint=vertical?new Point(flip?0:1,0):new Point(0,flip?0:1)};
        mask.GradientStops.Add(new GradientStop(Colors.White,0));mask.GradientStops.Add(new GradientStop(Color.FromArgb(100,255,255,255),.35));mask.GradientStops.Add(new GradientStop(Colors.Transparent,1));
        window.Content=new Border{Background=edge,OpacityMask=mask,IsHitTestVisible=false};
        strips.Add(window);window.Show();
        var pass=new DoubleAnimation(reverse?1:-length,reverse?-length:1,TimeSpan.FromMilliseconds(830*(span+.3))){BeginTime=TimeSpan.FromMilliseconds(start*830)};
        pass.Completed+=delegate{if(strips.Remove(window))window.Close();};
        if(vertical)move.Y=reverse?1:-length;else move.X=reverse?1:-length;
        move.BeginAnimation(vertical?TranslateTransform.YProperty:TranslateTransform.XProperty,pass);
    }
}
