using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

partial class Island {
    void Help(){
        ClearDetail();
        var line=Row();body.Children.Add(line);
        Btn(line,"‹ Options",Options);line.Children.Add(Label("  Nimi 0.9.6   ·   Keyboard & gestures",14,white));
        var lines=new StackPanel();body.Children.Add(Scroll(lines));
        foreach(string entry in new[]{
            Shortcut(0)+"    Show or hide the island",
            Shortcut(1)+"    Search copies     ·     "+Shortcut(2)+"    Float note",
            Shortcut(4)+"    Restore or open Undo",
            Shortcut(3)+"    Toggle privacy     ·     Esc    Close",
            "Music    Scroll sideways to skip or right-click artwork for players",
            "Drop left to keep files or right to send.",
            "Notes    Paste an image with Ctrl + V. Right-click it to remove.",
            "Copies    Enter pastes the selection. Ctrl + P pins it.",
            "Alt + Enter    Paste with source     ·     Add Shift for a reference",
            "Ctrl + O    Open the saved source when available"}){
            var tip=Label(entry,13,white);tip.Margin=new Thickness(0,5,0,2);lines.Children.Add(tip);
        }
        status.Text="Enable source capture under Options before copying from a web page.";
    }
    static void Feedback(Border b){
        var size=new ScaleTransform();b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=size;
        var owner=Application.Current==null?null:Application.Current.MainWindow as Island;
        Action<double,double> move=(value,opacity)=>{
            if(owner!=null&&owner.data.Reduce){b.Opacity=opacity;return;}
            var time=TimeSpan.FromMilliseconds(value<1?72:145);
            var motion=new DoubleAnimation(value,time){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
            size.BeginAnimation(ScaleTransform.ScaleXProperty,motion);size.BeginAnimation(ScaleTransform.ScaleYProperty,motion);
            b.BeginAnimation(OpacityProperty,new DoubleAnimation(opacity,time));
        };
        b.MouseEnter+=delegate{move(1.035,.92);};
        b.MouseLeave+=delegate{move(1,1);};
        b.PreviewMouseLeftButtonDown+=delegate{move(.95,.74);};
        b.PreviewMouseLeftButtonUp+=delegate{move(1,1);};
    }
    static TextBlock Glyph(string text,double size,Brush ink,double width){
        var t=Label(text,size,ink,width);t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.TextAlignment=TextAlignment.Center;return t;
    }
    void DayCards(){
        agendaOpen=true;dayRendered=DateTime.Today;emptyAgenda=live==null&&Next()==null&&data.Alarm==default(DateTime);
        var tone=Paint("#14FFFFFF");
        if(live!=null){
            var a=Row();a.Children.Add(Glyph("\uE945",16,mint,36));a.Children.Add(Label(live.Title,14,white,252));
            activityTime=Label(Duration((live.End-DateTime.UtcNow).TotalSeconds),13,mint,108);a.Children.Add(activityTime);
            IconButton(a,"\uE711","Dismiss",()=>{live=null;Render();},28);
            body.Children.Add(Box(a,tone,13,3));
        }
        var m=Next();agendaStart=m==null?DateTime.MinValue:m.Start;
        var row=Row();var detail=new StackPanel{Width=310};
        var stripe=Box(null,Paint("#80B7FF"),2,0);stripe.Width=3;stripe.Height=38;stripe.Margin=new Thickness(8,0,12,0);row.Children.Add(stripe);
        meetingTime=Label(m==null?"TODAY":"UP NEXT   ·   "+When(m),10,Paint("#99C8FF"),288);
        meetingTime.FontWeight=FontWeights.SemiBold;detail.Children.Add(meetingTime);
        var name=Label(m==null?DateTime.Now.ToString("dddd, MMMM d"):m.Name,14,white,300);
        name.FontWeight=FontWeights.SemiBold;detail.Children.Add(name);
        if(m!=null)detail.Children.Add(Label(ClockText(m.Start)+" – "+ClockText(m.End),11,muted));
        row.Children.Add(detail);
        if(m!=null&&m.Url!=null){var join=Btn(row,"Join",()=>Launch(m.Url),true,78,m.Url);join.Height=29;join.CornerRadius=new CornerRadius(15);join.VerticalAlignment=VerticalAlignment.Center;}
        else Btn(row,m==null?"Import .ics":"Events",m==null?(Action)Import:EventList,false,94);
        var card=Box(row,tone,13,5);card.Margin=new Thickness(0,4,0,4);body.Children.Add(card);
        var r=Row();r.Children.Add(Glyph("\uE916",15,Paint("#FFB45B"),34));
        var alarm=Btn(r,data.Alarm==default(DateTime)?"Add alarm":"Alarm   "+ClockText(data.Alarm),AlarmEditor);
        alarm.Background=Brushes.Transparent;
        alarmLabel=Label(data.Alarm==default(DateTime)?"":"In "+Duration((data.Alarm-DateTime.Now).TotalSeconds),12,muted,101);r.Children.Add(alarmLabel);
        IconButton(r,"\uEA8F","Recent alerts",RecentAlerts);
        IconButton(r,"\uE8FD","All events",EventList);
        IconButton(r,"\uE8B5","Import calendar",Import);
        IconButton(r,"\uE753","Google Calendar",CalendarSetup);
        IconButton(r,"\uE713","Calendar options",()=>{Open(6,true);Options();});
        body.Children.Add(Box(r,tone,13,2));
        status.Text=live!=null?"":data.CalendarFiles.Count>0?"Calendar sync enabled":"";
    }
}
