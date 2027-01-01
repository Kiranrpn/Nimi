using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

public partial class Meeting {
    public string Name,Url;
    public DateTime Start,End;
    static DateTime ParseDate(string key,string value){
        DateTime date;
        if(!DateTime.TryParseExact(value.TrimEnd('Z'),new[]{"yyyyMMdd'T'HHmmss","yyyyMMdd'T'HHmm","yyyyMMdd"},CultureInfo.InvariantCulture,DateTimeStyles.None,out date))return DateTime.MinValue;
        if(value.EndsWith("Z"))return DateTime.SpecifyKind(date,DateTimeKind.Utc).ToLocalTime();
        var zone=Regex.Match(key,"TZID=\"?([^;\"]+)");
        if(zone.Success){
            try{return TimeZoneInfo.ConvertTime(date,LocalZone(zone.Groups[1].Value),TimeZoneInfo.Local);}
            catch{return DateTime.MinValue;}
        }
        return date;
    }
    public static List<Meeting> Read(string text){
        var output=new List<Meeting>();
        if(text.Length>8000000)throw new InvalidDataException();
        string unfolded=Regex.Replace(text,@"\r?\n[ \t]","");
        const string begin="BEGIN:VEVENT",end="END:VEVENT";
        int cursor=0,budget=2000000,events=0;
        while((cursor=unfolded.IndexOf(begin,cursor,StringComparison.Ordinal))>=0){
            cursor+=begin.Length;
            int stop=unfolded.IndexOf(end,cursor,StringComparison.Ordinal);
            if(stop<0)throw new InvalidDataException("Incomplete calendar event");
            if(++events>20000||output.Count>=20000||stop-cursor>524288)throw new InvalidDataException("Calendar limit exceeded");
            string block=unfolded.Substring(cursor,stop-cursor);
            cursor=stop+end.Length;
            var m=new Meeting{Name="Event"};string rule=null;bool canceled=false;var excluded=new HashSet<DateTime>();
            foreach(string line in block.Split('\n')){
                int colon=line.IndexOf(':');if(colon<0)continue;
                string key=line.Substring(0,colon),val=line.Substring(colon+1).Trim();
                switch(key.Split(';')[0]){
                    case "DTSTART":m.Start=ParseDate(key,val);break;
                    case "DTEND":m.End=ParseDate(key,val);break;
                    case "STATUS":canceled=val=="CANCELLED";break;
                    case "RRULE":rule=val;break;
                    case "EXDATE":foreach(string date in val.Split(','))excluded.Add(ParseDate(key,date));break;
                    case "SUMMARY":m.Name=val.Replace("\\,",",");break;
                    case "LOCATION":case "DESCRIPTION":case "URL":
                        foreach(Match url in Regex.Matches(val,@"https://[^\s<>""\\]+")){
                            Uri link;if(!Uri.TryCreate(url.Value,UriKind.Absolute,out link)||link.UserInfo.Length!=0||!link.IsDefaultPort)continue;
                            if(new[]{"zoom.us","meet.google.com","teams.microsoft.com","teams.live.com","webex.com"}.Any(h=>link.Host==h||link.Host.EndsWith("."+h,StringComparison.OrdinalIgnoreCase)))m.Url=link.AbsoluteUri;
                        }break;
                }
            }
            if(canceled||m.Start==DateTime.MinValue)continue;
            if(m.End<=m.Start)m.End=m.Start.AddHours(1);
            if(rule!=null)Repeat(output,m,rule,excluded,ref budget);else output.Add(m);
        }
        return output.OrderBy(m=>m.Start).ToList();
    }
}
partial class Island {
    Meeting Next(){return data.Events.Concat(outlook).Concat(google).Where(m=>m.End>DateTime.Now).OrderBy(m=>m.Start).FirstOrDefault();}
    DateTime reminded;
    void MeetingTick(){
        var m=Next();if(m==null)return;
        if(m.Start!=reminded&&m.Start>DateTime.Now&&m.Start<=DateTime.Now.AddMinutes(5)){
            reminded=m.Start;if(!privacy&&!data.NoMeetings){RememberAlert(m.Name);Peek(m.Name);}
        }
    }
    void Import(){
        dialog=true;
        var picker=new Microsoft.Win32.OpenFileDialog{Filter="Calendar files|*.ics",Multiselect=true};
        string result=null;
        try{
            if(picker.ShowDialog(this)==true){
                var all=new List<Meeting>();
                foreach(var path in picker.FileNames){
                    if(new FileInfo(path).Length>2000000)throw new IOException();
                    all.AddRange(Meeting.Read(File.ReadAllText(path)));
                }
                var future=all.Where(m=>m.End>DateTime.Now).OrderBy(m=>m.Start).Take(500).ToList();
                if(future.Count>0){data.CalendarFiles=picker.FileNames.ToList();data.CalendarRead=DateTime.UtcNow;data.Events=future;Changed();result="Imported "+future.Count+" events";}
                else result="No upcoming events with supported time zones.";
            }
        }catch{result="Could not import. Use .ics files up to 2 MB each.";}
        finally{dialog=false;Open(1,true);if(result!=null)status.Text=result;}
    }
    Window noteWindow;
    TextBox floatingText;
    void FloatNote(){
        if(privacy)return;
        if(noteWindow==null){
            floatingText=Input(data.Note, double.NaN);
            floatingText.AcceptsReturn=true;floatingText.TextWrapping=TextWrapping.Wrap;floatingText.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
            BindNote(floatingText);
            noteWindow=new Window{ShowInTaskbar=false,WindowStyle=WindowStyle.ToolWindow,Title="Nimi   ·   Note",Width=data.NoteWidth,Height=data.NoteHeight,MinWidth=220,MinHeight=120,Topmost=true,Background=tile,Content=FloatingEditor(),WindowStartupLocation=WindowStartupLocation.CenterScreen};
            if(data.HasNotePosition&&data.NoteLeft+80>SystemParameters.VirtualScreenLeft&&data.NoteLeft<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-80&&data.NoteTop>=SystemParameters.VirtualScreenTop&&data.NoteTop<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-48){
                noteWindow.WindowStartupLocation=WindowStartupLocation.Manual;noteWindow.Top=data.NoteTop;noteWindow.Left=data.NoteLeft;
            }
            noteWindow.LocationChanged+=delegate{RememberWindow();};noteWindow.SizeChanged+=delegate{RememberWindow();};
            noteWindow.SourceInitialized+=delegate{BackgroundWindow(noteWindow);};noteWindow.Closed+=delegate{noteWindow=null;floatingText=null;restoreNoteButton=null;refreshFloat=null;};
            noteWindow.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)noteWindow.Close();};
        }
        Collapse();noteWindow.Show();noteWindow.Activate();floatingText.Focus();
    }
}
