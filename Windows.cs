using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

[ComImport,Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A")]class Desktops{}
[ComImport,Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDesktops{
    [PreserveSig]int IsWindowOnCurrentVirtualDesktop(IntPtr h,out int current);
    [PreserveSig]int GetWindowDesktopId(IntPtr h,out Guid id);
    [PreserveSig]int MoveWindowToDesktop(IntPtr h,ref Guid id);
}
partial class Island {
    delegate bool EnumProc(IntPtr h,IntPtr param);
    [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc proc,IntPtr param);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int mode);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder buffer,int length);
    class AppWindow{public IntPtr handle;public int pid;public string title;public Guid desktop;public bool current;}
    static List<AppWindow> WindowsList(){
        var list=new List<AppWindow>();
        IDesktops virtuals=null;try{virtuals=(IDesktops)new Desktops();}catch(COMException){}
        int me=Process.GetCurrentProcess().Id;
        EnumWindows(delegate(IntPtr w,IntPtr p){
            if(!IsWindowVisible(w)||(GetStyle(w,-20)&0x80)!=0)return true;
            int pid;GetWindowThreadProcessId(w,out pid);if(pid==me)return true;
            var title=new StringBuilder(256);GetWindowText(w,title,256);
            if(title.Length==0||title.ToString()=="Program Manager")return true;
            Guid id=Guid.Empty;int here=1;
            if(virtuals!=null){
                if(virtuals.GetWindowDesktopId(w,out id)!=0||id==Guid.Empty)return true;
                virtuals.IsWindowOnCurrentVirtualDesktop(w,out here);
            }
            list.Add(new AppWindow{pid=pid,handle=w,title=title.ToString(),desktop=id,current=here!=0});return true;
        },IntPtr.Zero);
        if(virtuals!=null)Marshal.ReleaseComObject(virtuals);return list;
    }
    async void DesktopList(){
        if(privacy)return;
        ClearDetail();var top=Row();body.Children.Add(top);
        Btn(top,"‹ Settings",Render);Btn(top,"Task View",TaskView);Btn(top,"Refresh",DesktopList);
        var panel=new WrapPanel{Width=418};var list=new StackPanel();list.Children.Add(panel);body.Children.Add(Scroll(list));
        status.Text="Finding desktops…";
        var windows=await Task.Run(()=>WindowsList());
        if(privacy||!expanded||!top.IsVisible)return;
        int count=0;
        foreach(var group in windows.GroupBy(a=>a.desktop).OrderByDescending(g=>g.Any(a=>a.current))){
            var column=new StackPanel{Width=206};panel.Children.Add(column);
            count++;column.Children.Add(Label(group.Any(z=>z.current)?"Current desktop":"Desktop group "+count,12,mint));
            foreach(var item in group){
                var w=item;
                var b=Btn(column,w.title,()=>{
                    int id;GetWindowThreadProcessId(w.handle,out id);if(id!=w.pid)return;
                    Collapse();if(IsIconic(w.handle))ShowWindowAsync(w.handle,9);
                    if(!SetForegroundWindow(w.handle))TaskView();
                },false,199,w.title);
                b.Margin=new Thickness(0,3,5,0);AttachPreview(b,w);
            }
        }
        status.Text="Hover to preview   ·   Click to switch   ·   Task View to move";
    }
    Dictionary<int,string> watched=new Dictionary<int,string>();
    List<string> closedApps=new List<string>();
    bool watching;
    async void WatchApps(){
        if(privacy||!data.Reopen||testMode||watching)return;
        watching=true;
        try{
            var h=GetForegroundWindow();int pid;GetWindowThreadProcessId(h,out pid);
            int self=Process.GetCurrentProcess().Id;
            var snapshot=watched.Keys.ToArray();
            var result=await Task.Run(()=>{
                var ended=new List<int>();
                foreach(int id in snapshot){
                    try{using(var process=Process.GetProcessById(id)){if(process.HasExited)ended.Add(id);}}
                    catch(ArgumentException){ended.Add(id);}catch(System.ComponentModel.Win32Exception){}
                }
                string app=null;
                if(pid>0&&pid!=self&&!snapshot.Contains(pid)&&(GetStyle(h,-20)&0x80)==0){
                    try{using(var proc=Process.GetProcessById(pid)){
                        var path=proc.MainModule.FileName;
                        if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase)&&!path.StartsWith(@"\\"))app=path;
                    }}catch(Exception){}
                }
                return new{ended,app};
            });
            if(privacy||!data.Reopen)return;
            foreach(int id in result.ended){
                string path=watched[id];watched.Remove(id);
                closedApps.Remove(path);closedApps.Insert(0,path);if(closedApps.Count>10)closedApps.RemoveAt(10);
            }
            if(result.app!=null)watched[pid]=result.app;
        }finally{watching=false;}
    }
    void UndoPage(){
        if(privacy)return;
        ClearDetail();var a=Row();body.Children.Add(a);
        Btn(a,"‹ Settings",Render);
        Btn(a,"Track closed apps",()=>{data.Reopen=!data.Reopen;watched.Clear();closedApps.Clear();Changed();UndoPage();},data.Reopen);
        Btn(a,"Recycle Bin",Recovery);
        if(undo!=null)Btn(a,"Restore",Undo,true);
        var list=new StackPanel();body.Children.Add(Scroll(list));
        foreach(var recent in renamed){
            var rename=recent;var entry=Row();entry.Margin=new Thickness(0,4,0,0);list.Children.Add(entry);
            Btn(entry,"Restore "+Path.GetFileName(rename.before),()=>RestoreRename(rename),false,376,rename.after+" → "+rename.before);
        }
        foreach(var item in closedApps){
            string path=item;var row=Row();row.Margin=new Thickness(0,4,0,0);list.Children.Add(row);
            Btn(row,"Reopen "+Path.GetFileNameWithoutExtension(path),()=>{if(File.Exists(path)){Launch(path);closedApps.Remove(path);UndoPage();}},false,365,path);
        }
        if(closedApps.Count==0&&renamed.Count==0)list.Children.Add(Label(data.Reopen?"\nNo recently closed apps yet.":"\nEnable tracking to remember apps during this session.",14,muted));
        status.Text="Reopening starts the app without restoring its previous documents.";
    }
}
