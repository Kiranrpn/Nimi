using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

sealed class Dial:FrameworkElement {
    double fraction;
    static readonly Pen rail=new Pen(new SolidColorBrush(Color.FromRgb(65,66,72)),3);
    static readonly Pen ink=new Pen(Brushes.White,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    public Dial(double size){Width=Height=size;VerticalAlignment=VerticalAlignment.Center;}
    public void Set(double f){f=Math.Min(1,Math.Max(0,f));if(Math.Abs(f-fraction)<.0001)return;fraction=f;InvalidateVisual();}
    protected override void OnRender(DrawingContext c){
        double m=Width/2,r=m-2,angle=fraction*2*Math.PI;
        c.DrawEllipse(null,rail,new Point(m,m),r,r);
        if(fraction>=.9999)c.DrawEllipse(null,ink,new Point(m,m),r,r);
        else if(fraction>0){
            var arc=new StreamGeometry();using(var geo=arc.Open()){
                geo.BeginFigure(new Point(m,2),false,false);
                geo.ArcTo(new Point(m+r*Math.Sin(angle),m-r*Math.Cos(angle)),new Size(r,r),0,fraction>.5,SweepDirection.Clockwise,true,false);
            }arc.Freeze();c.DrawGeometry(null,ink,arc);
        }
    }
}
partial class Island {
    readonly Dial miniDial=new Dial(23);
    Dial focusDial;
    bool waitForExit;
    void PauseTimer(){
        if(remaining<=0||privacy)return;
        running=!running;stamp=clock.Elapsed.TotalSeconds;Awake();UpdateSummary();if(expanded&&tab==2)Render();
    }
    void UpdateDial(){
        double fraction=total>0?remaining/total:0;
        miniDial.Set(fraction);if(focusDial!=null&&expanded&&tab==2)focusDial.Set(fraction);
    }
    void CountText(TextBlock target,string value){
        if(target.Text==value)return;
        target.Text=value;
        if(data.Reduce||testMode||!target.IsVisible||animating||suppressed)return;
        var shift=new TranslateTransform();target.RenderTransform=shift;
        shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(2,0,TimeSpan.FromMilliseconds(145)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
    }
    readonly Grid departingPanel=new Grid{IsHitTestVisible=false,Height=206,Width=456,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,52,0,0),ClipToBounds=true};
    int transition;
    void Depart(){
        int id=++transition;departingPanel.Children.Clear();
        if(data.Reduce||privacy||animating||slideDirection==0||tab==4||tab==5||InSubpanel())return;
        var old=new StackPanel{VerticalAlignment=VerticalAlignment.Top};
        while(body.Children.Count>0){var child=body.Children[0];body.Children.RemoveAt(0);old.Children.Add(child);}
        departingPanel.Children.Add(old);
        var tr=new TranslateTransform();old.RenderTransform=tr;
        tr.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(0,-slideDirection*23,TimeSpan.FromMilliseconds(130)));
        var fade=new DoubleAnimation(.74,0,TimeSpan.FromMilliseconds(108));
        fade.Completed+=delegate{if(id==transition)departingPanel.Children.Clear();};old.BeginAnimation(OpacityProperty,fade);
    }
    void CloseByButton(){waitForExit=shell.IsMouseOver;Collapse();}
    void AlarmActions(string name){
        if(privacy||expanded||shaken||fullScreen||data.NoAlarms||data.QuietPeeks)return;
        banner.Children.Clear();var alarmName=Label(name,14,white,123);banner.Children.Add(alarmName);Pop(alarmName);
        Btn(banner,"+5 min",()=>{data.Alarms.Add(new AlarmItem{Due=DateTime.Now.AddMinutes(5),Name=name});OrderAlarms();Changed();HidePreview();},true);
        Btn(banner,"Dismiss",HidePreview);banner.IsHitTestVisible=true;Banner(false,14000);
    }
    static bool AlarmTime(string input,DateTime now,out DateTime due){
        due=now;string text=input.Trim().ToLowerInvariant();
        bool tomorrow=text.EndsWith(" tomorrow")||text.StartsWith("tomorrow ");
        if(tomorrow)text=text.Replace("tomorrow","").Trim();
        DateTime parsed;
        if(!DateTime.TryParseExact(text,new[]{"H:mm","h:mm tt","h:mmtt","h tt","htt"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out parsed))return false;
        due=tomorrow?now.Date.AddDays(1)+parsed.TimeOfDay:Upcoming(now,parsed.TimeOfDay);return true;
    }
}
