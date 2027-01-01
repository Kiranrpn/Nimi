using System;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;

partial class Island {
    double remaining,total;
    bool running;
    double stamp;
    string power="";bool low;
    TextBlock timerLabel,alarmLabel;
    ProgressBar progress;
    void Peek(string text){Glance(text,ClockText(DateTime.Now));}
    string Duration(double seconds){return TimeSpan.FromSeconds(Math.Max(0,Math.Ceiling(seconds))).ToString(seconds>=3600?@"h\:mm\:ss":@"mm\:ss");}
    string ClockText(DateTime time){return time.ToString(data.Twelve?"h:mm tt":"HH:mm",System.Globalization.CultureInfo.InvariantCulture);}
    string Header(){return DateTime.Now.ToString("ddd, d MMM   ·   ")+ClockText(DateTime.Now);}
    void UpdateSummary(){
        UpdateArt();if(headerTime!=null){var label=ClockText(DateTime.Now);if(headerTime.Text!=label)headerTime.Text=label;}
        CompactLayout();
    }
    void Tick(){
        double now=clock.Elapsed.TotalSeconds;
        if(running){
            double elapsed=now-stamp;
            if(data.FocusEnd!=default(DateTime)&&elapsed>3)remaining=Math.Min(remaining,(data.FocusEnd-DateTime.UtcNow).TotalSeconds+elapsed);
            remaining=Math.Max(0,remaining-elapsed);stamp=now;
            if(remaining==0){running=false;Awake();bool done=!data.Break;data.Break=false;if(!data.NoFocus)Alert(done?"Focus complete":"Break complete");if(done&&!data.NoFocus)BreakOffer();if(expanded&&tab==2)Render();}
        }
        CheckAlarms();
        if(expanded&&tab==2&&remaining>0&&timerLabel!=null){CountText(timerLabel,Duration(remaining));UpdateDial();progress.Value=total==0?0:100*(1-remaining/total);}
        RefreshCount(false);ExpireTransfer();LiveTick();SyncGoogle();SyncFiles();UpdateOutlook();WatchApps();
        PresentationCheck();UpdateTick();if(!animating){TrayProgress();UpdateSummary();MediaTick();HudTick();CheckVolume();MeetingTick();}
        if((int)now%60==0){int n=data.Clips.Count;Prune();if(n!=data.Clips.Count)Changed();}
    }
    void Alert(string message){
        RememberAlert(message);Peek(message);System.Media.SystemSounds.Exclamation.Play();
        if(tray!=null&&!privacy&&!fullScreen&&!shaken&&!expanded&&!data.QuietPeeks&&!peeking)tray.ShowBalloonTip(4000,"Nimi",message,Forms.ToolTipIcon.Info);
    }
    void Awake(){StoreFocus();Changed();SetThreadExecutionState(running&&data.Awake?0x80000003u:0x80000000u);}
    void StoreFocus(){
        data.FocusLeft=remaining;data.FocusTotal=total;
        data.FocusEnd=running?DateTime.UtcNow.AddSeconds(remaining):default(DateTime);
    }
    void RestoreFocus(){
        total=data.FocusTotal;
        remaining=data.FocusEnd==default(DateTime)?data.FocusLeft:Math.Max(0,(data.FocusEnd-DateTime.UtcNow).TotalSeconds);
        running=remaining>0&&data.FocusEnd!=default(DateTime);
        stamp=clock.Elapsed.TotalSeconds;Awake();
    }
    void Begin(double minutes,bool rest=false){if(!rest)data.LastFocus=(int)minutes;data.Break=rest;remaining=total=minutes*60;stamp=clock.Elapsed.TotalSeconds;running=true;Awake();Render();UpdateSummary();}
    void FocusPage(){
        var a=Row();a.Margin=new Thickness(0,5,0,0);body.Children.Add(a);
        focusDial=new Dial(44){Margin=new Thickness(0,0,12,0)};
        if(remaining>0){a.Children.Add(focusDial);UpdateDial();}
        timerLabel=Label(Duration(remaining),30,white,130);a.Children.Add(timerLabel);
        if(remaining>0){
            Btn(a,running?"Pause":"Resume",PauseTimer,true);
            Btn(a,"+5 min",()=>{remaining+=300;total+=300;StoreFocus();Changed();Render();});
            Btn(a,"End",()=>{remaining=total=0;data.Break=false;running=false;Awake();Render();UpdateSummary();});
        }else{
            a.Children.Clear();
            a.Children.Add(Glyph("\uE916",22,mint,36));
            var intro=new StackPanel{Width=310};intro.Children.Add(Heading("Focus session",17));
            intro.Children.Add(Label("Choose a preset or enter minutes to start.",13,subInk));a.Children.Add(intro);
            Btn(a,"Keep awake",()=>{data.Awake=!data.Awake;Awake();Refresh();},data.Awake,105);
        }
        progress=new ProgressBar{Height=4,Foreground=mint,Background=tile,BorderThickness=new Thickness(0),Margin=new Thickness(0,10,10,14),Value=total==0?0:100*(1-remaining/total)};
        if(remaining>0)a.Margin=new Thickness(0,4,0,14);
        var b=Row();body.Children.Add(b);
        if(remaining==0){
            b.Margin=new Thickness(0,19,0,0);
            foreach(int d in new[]{15,25,50}){int m=d;var preset=Btn(b,d+" min",()=>Begin(m),m==25,82);preset.Height=36;preset.CornerRadius=new CornerRadius(18);}
            b.Children.Add(Label("",12,muted,29));
            var input=Input(data.FocusMinutes.ToString(),56);HintName(input,"Custom minutes");b.Children.Add(input);
            Action start=()=>{int m;if(int.TryParse(input.Text,out m)&&m>0&&m<1440){data.FocusMinutes=m;Begin(m);}else status.Text="Enter 1–1439 minutes.";};
            input.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;start();}};
            input.MouseWheel+=(s,e)=>{int m;if(!int.TryParse(input.Text,out m))m=data.FocusMinutes;input.Text=Math.Max(1,Math.Min(1439,m+Math.Sign(e.Delta))).ToString();e.Handled=true;};
            Btn(b,"Start",start,false,94);
        }
        if(remaining>0)Btn(b,"Restart",()=>Begin(data.Break?5:data.LastFocus,data.Break));
        if(remaining>0)Btn(b,"Keep awake",()=>{data.Awake=!data.Awake;Awake();Refresh();},data.Awake);
        status.Text=data.Break?"Break in progress":remaining==0?"Scroll to adjust custom minutes   ·   Enter to start":"Sessions resume automatically when Nimi reopens.";
    }
    ManagementEventWatcher brightness;
    void InitHud(){
        Task.Run(()=>{try{
            brightness=new ManagementEventWatcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessEvent");
            brightness.EventArrived+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>Hud("Brightness",Convert.ToInt32(e.NewEvent["Brightness"]))));
            brightness.Start();
        }catch(ManagementException){}catch(UnauthorizedAccessException){}});
    }
    void HudTick(){
        var p=Forms.SystemInformation.PowerStatus;
        string value=p.BatteryLifePercent>1?"AC power":(p.PowerLineStatus==Forms.PowerLineStatus.Online?"Plugged in  ":"Battery  ")+Math.Round(p.BatteryLifePercent*100)+"%";
        bool warning=p.BatteryLifePercent>0&&p.BatteryLifePercent<=.20&&p.PowerLineStatus==Forms.PowerLineStatus.Offline;
        if(!data.NoPower&&power!=""&&power.StartsWith("Plugged")!=value.StartsWith("Plugged")){Light(0);Glance(value,"Power source changed",null,"\uE83E",(int)Math.Round(p.BatteryLifePercent*100));}
        else if(!data.NoPower&&warning&&!low&&power!=""){Light(1);Glance(value,"Low battery",null,"\uE850",(int)Math.Round(p.BatteryLifePercent*100));}
        power=value;low=warning;
    }
}


