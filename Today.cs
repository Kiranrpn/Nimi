using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
public class LiveItem{
    public string Title;
    public DateTime End;
}
partial class Island{
    static readonly string activityFile=Path.Combine(dir,"activity.bin");
    static int SendActivity(string[] args){
        try{
            int minutes;
            if(args.Length!=3||args[1].Length>120||!int.TryParse(args[2],out minutes)||minutes<0||minutes>1440)return 2;
            var item=new LiveItem{Title=args[1].Replace("\r"," ").Replace("\n"," "),End=DateTime.UtcNow.AddMinutes(minutes)};
            Directory.CreateDirectory(dir);
            byte[] raw=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(item));
            File.WriteAllBytes(activityFile,ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser));return 0;
        }catch{return 1;}
    }
    LiveItem live;
    DateTime activityStamp;
    TextBlock activityTime,meetingTime;
    DateTime agendaStart;
    bool agendaOpen;
    void LiveTick(){
        if(privacy||testMode)return;
        try{
            if(File.Exists(activityFile)&&File.GetLastWriteTimeUtc(activityFile)!=activityStamp){
                if(new FileInfo(activityFile).Length>8192)return;
                var time=File.GetLastWriteTimeUtc(activityFile);
                var raw=ProtectedData.Unprotect(File.ReadAllBytes(activityFile),null,DataProtectionScope.CurrentUser);
                live=json.Deserialize<LiveItem>(Encoding.UTF8.GetString(raw));activityStamp=time;
                if(live!=null&&live.End>DateTime.UtcNow)Glance(live.Title,"Live activity");
                if(agendaOpen&&expanded)Render();
            }
        }catch(IOException){}catch(CryptographicException){}catch(ArgumentException){}catch(InvalidOperationException){}
        if(live!=null&&live.End<=DateTime.UtcNow){live=null;if(agendaOpen&&expanded)Render();}
        if(!expanded||!agendaOpen)return;
        if(live!=null&&activityTime!=null)activityTime.Text=Duration((live.End-DateTime.UtcNow).TotalSeconds);
        var m=Next();
        if((m==null?DateTime.MinValue:m.Start)!=agendaStart){Render();return;}
        if(m!=null&&meetingTime!=null)meetingTime.Text="UP NEXT   ·   "+When(m);
        if(data.Alarm!=default(DateTime)&&alarmLabel!=null)alarmLabel.Text="In "+Duration((data.Alarm-DateTime.Now).TotalSeconds);
    }
    string When(Meeting m){
        double left=(m.Start-DateTime.Now).TotalMinutes;
        return left<=0?"Now":left<60?"In "+Math.Ceiling(left)+" min":m.Start.ToString("ddd d MMM");
    }
    void EventList(){
        agendaOpen=false;ClearDetail();
        var a=Row();body.Children.Add(a);Btn(a,"‹ Today",Render);Btn(a,"Import .ics",Import);Btn(a,"Google",CalendarSetup);
        if(data.CalendarFiles.Count>0)Btn(a,"Stop syncing",()=>{data.CalendarFiles.Clear();Changed();EventList();});
        var list=new StackPanel();body.Children.Add(Scroll(list));
        foreach(var ev in data.Events.Concat(outlook).Concat(google).Where(z=>z.End>DateTime.Now).OrderBy(z=>z.Start)){
            var m=ev;var line=Row();list.Children.Add(line);
            line.Children.Add(Label(m.Start.ToString("ddd d")+"  "+ClockText(m.Start)+"    "+m.Name,13,white,311));
            if(m.Url!=null)Btn(line,"Join",()=>Launch(m.Url),true);
            if(!outlook.Contains(m)&&!google.Contains(m))Btn(line,"×",()=>{data.Events.Remove(m);Changed();EventList();});
        }
        status.Text="Import replaces the list and syncs changes from the selected files.";
    }
    bool syncing;
    double syncAt;
    async void SyncFiles(){
        if(testMode||syncing||privacy||data.CalendarFiles.Count==0||clock.Elapsed.TotalSeconds<syncAt)return;
        syncAt=clock.Elapsed.TotalSeconds+30;syncing=true;
        var sources=data.CalendarFiles.ToArray();
        try{
            var fresh=await Task.Run(()=>{
                if(!sources.Any(f=>File.GetLastWriteTimeUtc(f)>data.CalendarRead))return null;
                var all=new List<Meeting>();
                foreach(string f in sources){
                    if(new FileInfo(f).Length>2000000)return null;
                    string contents=File.ReadAllText(f);
                    if(!contents.Contains("END:VCALENDAR"))return null;
                    all.AddRange(Meeting.Read(contents));
                }
                return all.Where(m=>m.End>DateTime.Now).OrderBy(m=>m.Start).Take(500).ToList();
            });
            if(fresh!=null&&sources.SequenceEqual(data.CalendarFiles)){
                data.Events=fresh;data.CalendarRead=DateTime.UtcNow;Changed();if(agendaOpen&&expanded)Render();
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}finally{syncing=false;}
    }
}
