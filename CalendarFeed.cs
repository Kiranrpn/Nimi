using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Globalization;

public partial class Meeting{
    [DllImport("icu.dll",CharSet=CharSet.Unicode,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern int ucal_getWindowsTimeZoneID(string zone,int length,StringBuilder output,int capacity,ref int error);
    static TimeZoneInfo LocalZone(string zone){
        if(!zone.Contains("/"))return TimeZoneInfo.FindSystemTimeZoneById(zone);
        var name=new StringBuilder(256);int status=0;
        if(ucal_getWindowsTimeZoneID(zone,zone.Length,name,name.Capacity,ref status)<=0||status>0)throw new TimeZoneNotFoundException();
        return TimeZoneInfo.FindSystemTimeZoneById(name.ToString());
    }
    static void Repeat(List<Meeting> output,Meeting m,string rule,HashSet<DateTime> excluded,ref int budget){
        if(rule.Length>4096)throw new InvalidDataException("Recurrence rule too long");
        var fields=new Dictionary<string,string>();
        foreach(string part in rule.Split(';')){
            string[] pair=part.Split('=');
            if(pair.Length==2)fields[pair[0]]=pair[1];
        }
        if(!fields.ContainsKey("FREQ")||!(fields["FREQ"]=="DAILY"||fields["FREQ"]=="WEEKLY")||
            fields.Keys.Except(new[]{"FREQ","COUNT","INTERVAL","UNTIL","BYDAY","WKST"}).Any()){output.Add(m);return;}
        int step=1,count=int.MaxValue;
        if(fields.ContainsKey("INTERVAL")&&(!int.TryParse(fields["INTERVAL"],out step)||step<1))return;
        if(fields.ContainsKey("COUNT")&&!int.TryParse(fields["COUNT"],out count))return;
        var end=DateTime.Today.AddDays(366);
        if(fields.ContainsKey("UNTIL")){var limit=ParseDate("",fields["UNTIL"]);if(limit<end)end=limit;}
        string[] day={"SU","MO","TU","WE","TH","FR","SA"};
        bool weekly=fields["FREQ"]=="WEEKLY";
        int offset=((int)m.Start.DayOfWeek+6)%7;
        var allowed=new HashSet<string>(fields.ContainsKey("BYDAY")?fields["BYDAY"].Split(','):weekly?new[]{day[(int)m.Start.DayOfWeek]}:day);
        if(m.Start>end&& !fields.ContainsKey("UNTIL")){output.Add(m);return;}
        int n=0;
        for(int i=0;i<=Math.Min(36500,(int)(end-m.Start).TotalDays)&&n<count&&output.Count<20000;i++){
            if(--budget<0)throw new InvalidDataException("Calendar recurrence limit exceeded");
            if((weekly?(offset+i)/7:i)%step!=0)continue;
            var date=m.Start.AddDays(i);if(!allowed.Contains(day[(int)date.DayOfWeek]))continue;
            n++;
            if(excluded.Contains(date)||date+(m.End-m.Start)<DateTime.Now)continue;
            output.Add(new Meeting{Name=m.Name,Url=m.Url,Start=date,End=date+(m.End-m.Start)});
        }
    }
}
partial class Island{
    List<Meeting> google=new List<Meeting>();
    bool loadingFeed;
    double nextFeed;
    string feedState="Paste a Google Calendar iCal address, not an account password.";
    static bool ValidFeed(string address){
        Uri uri;
        return Uri.TryCreate(address,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo==""&&
          uri.Host=="calendar.google.com"&&uri.AbsolutePath.StartsWith("/calendar/ical/",StringComparison.Ordinal)&&uri.AbsolutePath.EndsWith(".ics",StringComparison.OrdinalIgnoreCase);
    }
    static List<Meeting> FetchFeed(string url){
        if(!ValidFeed(url))throw new ArgumentException();
        var request=(HttpWebRequest)WebRequest.Create(url);
        request.Timeout=12000;request.ReadWriteTimeout=12000;request.AllowAutoRedirect=false;request.UserAgent="Nimi Calendar";
        using(var response=(HttpWebResponse)request.GetResponse())
        using(var stream=response.GetResponseStream())
        using(var bytes=new MemoryStream()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>8000000)throw new IOException();
            var buffer=new byte[32768];int n;
            while((n=stream.Read(buffer,0,buffer.Length))>0){
                if(bytes.Length+n>8000000)throw new IOException();bytes.Write(buffer,0,n);
            }
            var text=Encoding.UTF8.GetString(bytes.ToArray());
            if(!text.Contains("END:VCALENDAR"))throw new IOException();
            return Meeting.Read(text).Where(m=>m.End>DateTime.Now).Take(500).ToList();
        }
    }
    async void SyncGoogle(){
        if(testMode||privacy||!ValidFeed(data.Feed)||loadingFeed||clock.Elapsed.TotalSeconds<nextFeed)return;
        loadingFeed=true;nextFeed=clock.Elapsed.TotalSeconds+900;
        string url=data.Feed;
        try{
            var entries=await Task.Run(()=>FetchFeed(url));
            if(data.Feed!=url||privacy)return;
            google=entries;feedState="Google Calendar   ·   "+entries.Count+" upcoming   ·   "+ClockText(DateTime.Now);
            if(agendaOpen&&expanded)Render();
        }catch{feedState="Sync failed. Check the iCal address and your connection.";}
        finally{
            loadingFeed=false;
            if(expanded&&!privacy&&feedPanel!=null&&feedPanel.IsVisible&&data.Feed==url)status.Text=feedState;
        }
    }
    StackPanel feedPanel;
    void CalendarSetup(){
        if(privacy)return;
        agendaOpen=false;ClearDetail();
        var a=Row();feedPanel=a;body.Children.Add(a);
        Btn(a,"‹ Today",()=>Open(1,true));a.Children.Add(Label("Google Calendar",15,white,190));
        if(data.Feed!=null){
            Btn(a,"Sync",()=>{nextFeed=0;SyncGoogle();});Btn(a,"Remove",()=>{data.Feed=null;google.Clear();Changed();feedState="Subscription removed.";CalendarSetup();});
        }
        var r=Row();r.Margin=new Thickness(0,9,0,10);body.Children.Add(r);
        var address=new PasswordBox{Width=310,Background=tile,Foreground=white,Padding=new Thickness(6),MaxLength=2048};
        r.Children.Add(address);
        Btn(r,"Subscribe",()=>{
            if(!ValidFeed(address.Password.Trim())){status.Text="Use an HTTPS iCal link from calendar.google.com.";return;}
            data.Feed=address.Password.Trim();address.Clear();google.Clear();Changed();nextFeed=0;feedState="Connecting…";CalendarSetup();SyncGoogle();
        },true);
        body.Children.Add(Label("Google fetches run every 15 minutes. Keep the link private.\nNimi saves it on this PC with your Windows user protection.",13,muted));
        status.Text=feedState;
    }
}
