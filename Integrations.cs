using System;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.IO;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Threading;

partial class Island{
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    string LoginLink(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Nimi at login.lnk");}
    string RunValue(){using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))return k==null?null:k.GetValue("Nimi") as string;}
    bool StartsAtLogin(){return File.Exists(LoginLink())||string.Equals(RunValue(),"\""+Process.GetCurrentProcess().MainModule.FileName+"\"",StringComparison.OrdinalIgnoreCase);}
    void LoginToggle(){
        if(testMode)return;
        try{
            var path=LoginLink();string exe=Process.GetCurrentProcess().MainModule.FileName;
            if(StartsAtLogin()){
                if(File.Exists(path))File.Delete(path);
                if(string.Equals(RunValue(),"\""+exe+"\"",StringComparison.OrdinalIgnoreCase)){
                    using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey,true))key.DeleteValue("Nimi",false);
                }
            }else{
                dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic link=sh.CreateShortcut(path);link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);link.Save();
            }
            if(preferences==null)Options();
        }catch{if(prefMessage!=null)prefMessage.Text="Windows blocked the startup change.";else status.Text="Windows blocked the startup change.";}
    }
    void Options(){agendaOpen=false;
        ClearDetail();var r=Row();body.Children.Add(r);
        Btn(r,"‹ Settings",Render);
        Btn(r,"Start at login",LoginToggle,StartsAtLogin());
        Btn(r,"Windows desktops",TaskView);
        Btn(r,"Power",()=>Launch("ms-settings:powersleep"));
        var a=Row();a.Margin=new Thickness(0,10,0,8);body.Children.Add(a);
        Btn(a,"Classic Outlook",()=>{data.Outlook=!data.Outlook;outlookAt=0;outlook.Clear();Changed();UpdateOutlook();Options();},data.Outlook);
        Btn(a,"Watch file changes",ChooseFolder,!string.IsNullOrEmpty(data.WatchFolder));
        if(!string.IsNullOrEmpty(data.WatchFolder))Btn(a,"Stop watching",()=>{data.WatchFolder=null;BeginWatching();Changed();Options();});
        var b=Row();body.Children.Add(b);
        Btn(b,"Save clip sources",()=>{data.Sources=!data.Sources;Changed();Options();},data.Sources);
        Btn(b,"Still browser meter",()=>{data.CalmBrowser=!data.CalmBrowser;Changed();Options();},data.CalmBrowser);
        Btn(b,"Help",Help);
        status.Text=data.Outlook?outlookMessage:data.WatchFolder??"Startup and integrations are optional.";
    }
    List<Meeting> outlook=new List<Meeting>();
    string outlookMessage="Reads the next 7 days from an open classic Outlook session.";
    bool readingOutlook;
    double outlookAt;
    static List<Meeting> OutlookWeek(){
        dynamic app=Marshal.GetActiveObject("Outlook.Application");
        dynamic calendar=app.Session.GetDefaultFolder(9);
        dynamic items=calendar.Items;items.Sort("[Start]");items.IncludeRecurrences=true;
        string filter="[Start] < '"+DateTime.Now.AddDays(7).ToString("g")+"' AND [End] > '"+DateTime.Now.ToString("g")+"'";
        dynamic upcoming=items.Restrict(filter);var found=new List<Meeting>();
        dynamic item=upcoming.GetFirst();
        while(item!=null&&found.Count<100){
            DateTime when=item.Start,finish=item.End;
            string title=item.Subject??"Meeting",location=item.Location??"";
            var entry=new Meeting{Name=title,Start=when,End=finish};
            string description=location;
            try{description+=" "+(string)item.Body;}catch(COMException){}
            var match=System.Text.RegularExpressions.Regex.Match(description,@"https://(?:[a-z0-9-]+\.)*(?:zoom\.us|meet\.google\.com|teams\.microsoft\.com|teams\.live\.com|webex\.com)/[^\s<>""']+",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if(match.Success)entry.Url=match.Value;
            found.Add(entry);Marshal.ReleaseComObject(item);item=upcoming.GetNext();
        }
        Marshal.ReleaseComObject(upcoming);Marshal.ReleaseComObject(items);Marshal.ReleaseComObject(calendar);Marshal.ReleaseComObject(app);
        return found;
    }
    async void UpdateOutlook(){
        if(testMode||privacy||!data.Outlook||readingOutlook||clock.Elapsed.TotalSeconds<outlookAt)return;
        readingOutlook=true;outlookAt=clock.Elapsed.TotalSeconds+120;
        try{
            var entries=await Task.Run(()=>OutlookWeek());
            if(!data.Outlook||privacy)return;
            outlook=entries;outlookMessage="Outlook   ·   "+entries.Count+" upcoming events";
            if(agendaOpen&&expanded)Render();
        }catch(Exception){outlookMessage="Open classic Outlook to sync your calendar.";}
        finally{readingOutlook=false;}
    }
    class RenameRecord {public string before,after;}
    readonly List<RenameRecord> renamed=new List<RenameRecord>();
    FileSystemWatcher folder;
    void ChooseFolder(){
        if(privacy)return;
        using(var choice=new System.Windows.Forms.FolderBrowserDialog{Description="Choose one folder for rename and move undo",ShowNewFolderButton=false}){
            dialog=true;
            try{if(choice.ShowDialog()==System.Windows.Forms.DialogResult.OK){
                data.WatchFolder=choice.SelectedPath;BeginWatching();Changed();
            }}finally{dialog=false;Open(6,true);Options();}
        }
    }
    void BeginWatching(){
        if(folder!=null){folder.Dispose();folder=null;}
        renamed.Clear();
        if(testMode||privacy||string.IsNullOrEmpty(data.WatchFolder))return;
        try{
            folder=new FileSystemWatcher(data.WatchFolder){NotifyFilter=NotifyFilters.FileName,IncludeSubdirectories=true};
            folder.Renamed+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{
                if(s!=folder||privacy||!File.Exists(e.FullPath))return;
                if(renamed.Any(r=>r.before==e.FullPath&&r.after==e.OldFullPath)){renamed.RemoveAll(r=>r.before==e.FullPath&&r.after==e.OldFullPath);return;}
                renamed.Insert(0,new RenameRecord{before=e.OldFullPath,after=e.FullPath});
                if(renamed.Count>25)renamed.RemoveAt(25);
            }));
            folder.EnableRaisingEvents=true;
        }catch(Exception){status.Text="Could not watch this folder.";}
    }
    void RestoreRename(RenameRecord record){
        if(privacy||!renamed.Contains(record))return;
        if(!File.Exists(record.after)||File.Exists(record.before)||!Directory.Exists(Path.GetDirectoryName(record.before))){
            status.Text="Source missing or destination already exists.";return;
        }
        dialog=true;
        try{
            if(MessageBox.Show(this,"Move this file back?\n\n"+record.after+"\n\nTo\n"+record.before,"Nimi",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            File.Move(record.after,record.before);
            UndoPage();
        }catch(Exception){status.Text="Could not move the file back.";}finally{dialog=false;}
    }
}
