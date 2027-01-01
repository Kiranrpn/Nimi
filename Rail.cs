using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

sealed class Rail:FrameworkElement{
    readonly Action<double> change;
    readonly bool live;
    public double Maximum=100,Value;
    public Rail(string label,double width,bool immediate,Action<double> handler){
        Width=width;Height=22;live=immediate;change=handler;Focusable=true;Cursor=Cursors.Hand;
        AutomationProperties.SetName(this,label);if(!live)System.Windows.Controls.ToolTipService.SetInitialShowDelay(this,80);
        MouseLeftButtonDown+=(s,e)=>{Focus();CaptureMouse();Move(e);e.Handled=true;};
        MouseMove+=(s,e)=>{
            if(IsMouseCaptured)Move(e);
            if(!live&&IsEnabled){var stamp=TimeSpan.FromSeconds(Math.Max(0,Math.Min(1,e.GetPosition(this).X/ActualWidth))*Maximum);ToolTip=((int)stamp.TotalMinutes)+":"+stamp.Seconds.ToString("00");}
        };
        if(live)MouseWheel+=(s,e)=>{SetLevel(Value+Math.Sign(e.Delta)*3);change(Value);e.Handled=true;};
        MouseLeftButtonUp+=(s,e)=>{if(!IsMouseCaptured)return;Move(e);ReleaseMouseCapture();change(Value);e.Handled=true;};
        MouseEnter+=delegate{InvalidateVisual();};MouseLeave+=delegate{InvalidateVisual();};
        KeyDown+=(s,e)=>{if(e.Key==Key.Left||e.Key==Key.Right){SetLevel(Value+(e.Key==Key.Left?-1:1)*Maximum*.025);change(Value);e.Handled=true;}};
    }
    void Move(MouseEventArgs e){SetLevel(e.GetPosition(this).X/ActualWidth*Maximum);if(live)change(Value);}
    public void SetLevel(double value){var next=Math.Max(0,Math.Min(Maximum,value));if(Value==next)return;Value=next;InvalidateVisual();}
    static readonly Brush track=new SolidColorBrush(Color.FromRgb(61,62,66));
    protected override void OnRender(DrawingContext dc){
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        double h=IsMouseOver||IsKeyboardFocused?6:4,top=(Height-h)*.5;
        dc.DrawRoundedRectangle(track,null,new Rect(0,top,ActualWidth,h),3,3);
        if(Maximum>0)dc.DrawRoundedRectangle(Brushes.White,null,new Rect(0,top,ActualWidth*Value/Maximum,h),3,3);
    }
}
