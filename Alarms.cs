using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

public class AlarmItem{
    public DateTime Due;
    public string Name;
    public bool Daily;
}
partial class Island{
    readonly List<string> recentAlerts=new List<string>();
    void RememberAlert(string text){
        if(privacy)return;
        unreadAlerts=Math.Min(20,unreadAlerts+1);recentAlerts.Insert(0,ClockText(DateTime.Now)+"     "+text);
        if(recentAlerts.Count>20)recentAlerts.RemoveAt(20);
    }
    void OrderAlarms(){
        data.Alarms.Sort((a,b)=>a.Due.CompareTo(b.Due));
        data.Alarm=data.Alarms.Count==0?default(DateTime):data.Alarms[0].Due;
    }
    void MigrateAlarm(){
        if(data.Alarm!=default(DateTime)&&data.Alarms.Count==0)data.Alarms.Add(new AlarmItem{Due=data.Alarm,Name="Alarm"});
        OrderAlarms();
    }
    static DateTime Upcoming(DateTime now,TimeSpan time){
        DateTime due=now.Date+time;
        return due<=now?due.AddDays(1):due;
    }
    List<AlarmItem> TakeDue(DateTime now){
        var due=data.Alarms.Where(a=>a.Due<=now).ToList();
        foreach(var alarm in due){
            if(alarm.Daily)alarm.Due=Upcoming(now,alarm.Due.TimeOfDay);
            else data.Alarms.Remove(alarm);
        }
        OrderAlarms();return due;
    }
    void CheckAlarms(){
        if(data.Alarm==default(DateTime)||DateTime.Now<data.Alarm)return;
        var due=TakeDue(DateTime.Now);Changed();
        if(due.Count!=0&&!data.NoAlarms){
            var title=privacy?"Alarm":string.Join("  ·  ",due.Select(a=>a.Name).Take(3));
            Alert(title);AlarmActions(title);
        }
        if(expanded&&tab==1&&agendaOpen)Render();
    }
    void RecentAlerts(){
        if(privacy)return;
        unreadAlerts=0;UpdateSummary();ClearDetail();agendaOpen=false;
        var row=Row();body.Children.Add(row);
        Btn(row,"‹ Today",Render);Btn(row,"Clear",()=>{recentAlerts.Clear();RecentAlerts();});
        row.Children.Add(Label("  Recent alerts",14,mint));
        var list=new StackPanel();body.Children.Add(Scroll(list));
        if(recentAlerts.Count==0)list.Children.Add(Label("\nNo alerts this session.",14,muted));
        foreach(var text in recentAlerts){
            var t=Label(text,13,white,410);t.Margin=new Thickness(4,6,0,4);list.Children.Add(t);
        }
        status.Text="Alarms, focus sessions and meeting reminders   ·   This session only";
    }
    void AlarmEditor(){
        if(privacy)return;
        agendaOpen=false;ClearDetail();
        var row=Row();body.Children.Add(row);
        IconButton(row,"\uE72B","Today",Render);
        var time=Input(ClockText(DateTime.Now.AddHours(1)),131);HintName(time,"7:30 tomorrow or 2:30 PM");row.Children.Add(time);
        var name=Input("Alarm",95);name.MaxLength=36;HintName(name,"Alarm name");row.Children.Add(name);
        bool daily=false;
        Border repeat=null;
        repeat=Btn(row,"Once",()=>{daily=!daily;((TextBlock)repeat.Child).Text=daily?"Daily":"Once";},false,70);
        Btn(row,"Add",()=>{
            DateTime t;
            if(!AlarmTime(time.Text,DateTime.Now,out t)){status.Text="Try 7:30 tomorrow, 2:30 PM or 14:30.";return;}
            var alarm=new AlarmItem{Name=string.IsNullOrWhiteSpace(name.Text)?"Alarm":name.Text.Trim(),Due=t,Daily=daily};
            data.Alarms.Add(alarm);OrderAlarms();Changed();AlarmEditor();
        },true,70);
        var list=new StackPanel();body.Children.Add(Scroll(list));
        if(data.Alarms.Count==0)list.Children.Add(Label("\nSet a time, choose Once or Daily, then select Add.",14,muted));
        foreach(var item in data.Alarms){
            var alarm=item;var r=Row();r.Margin=new Thickness(4,4,0,0);list.Children.Add(r);
            r.Children.Add(Label(ClockText(alarm.Due),15,mint,98));r.Children.Add(Label(alarm.Name,14,white,190));
            r.Children.Add(Label(alarm.Daily?"Daily":alarm.Due.Date==DateTime.Today?"Today":"Tomorrow",12,muted,94));
            IconButton(r,"\uE711","Remove alarm",()=>{data.Alarms.Remove(alarm);OrderAlarms();Changed();AlarmEditor();});
        }
        status.Text="Keep Nimi running and your PC awake for alerts.";
    }
}
