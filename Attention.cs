using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Linq;
using Forms=System.Windows.Forms;

partial class Island{
    [StructLayout(LayoutKind.Sequential)]struct NativeBounds{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out NativeBounds bounds);
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
    readonly DispatcherTimer attentionTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(350)};
    bool suppressed,fullScreen;
    string monitorId;
    Forms.Screen IslandScreen(){
        if(data.Follow)return Forms.Screen.FromPoint(Forms.Cursor.Position);
        return Forms.Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==data.Display)??Forms.Screen.PrimaryScreen;
    }
    void Place(){
        var screen=IslandScreen();monitorId=screen.DeviceName;
        var scale=VisualTreeHelper.GetDpi(this);
        var bounds=screen.Bounds;
        if(hwnd==IntPtr.Zero){
            Top=bounds.Top/scale.DpiScaleY;Left=(bounds.Left+bounds.Width*.5)/scale.DpiScaleX-Width/2;
        }else SetWindowPos(hwnd,IntPtr.Zero,bounds.Left+(bounds.Width-(int)Math.Round(Width*scale.DpiScaleX))/2,bounds.Top,0,0,0x15);
    }
    static bool CoversDisplay(IntPtr window,Forms.Screen screen){
        NativeBounds b;if(window==IntPtr.Zero||window==GetShellWindow()||!IsWindowVisible(window)||IsIconic(window)||!GetWindowRect(window,out b))return false;
        int style=GetStyle(window,-16);
        if((style&0xC00000)==0xC00000)return false;
        var area=screen.Bounds;
        return b.Left<=area.Left+1&&b.Top<=area.Top+1&&b.Right>=area.Right-1&&b.Bottom>=area.Bottom-1;
    }
    void SetConcealed(bool hidden){
        if(hidden==suppressed||(!hidden&&shaken))return;
        double from=Opacity;
        suppressed=hidden;IsHitTestVisible=!hidden;
        var target=hidden?0:1;
        BeginAnimation(OpacityProperty,null);Opacity=target;
        if(!data.Reduce&&!fullScreen)BeginAnimation(OpacityProperty,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(shaken?85:135)){FillBehavior=FillBehavior.Stop});
        if(hidden){ClosePreview();ClearLights();}
        UpdatePet();
    }
    bool NearIsland(Forms.Screen screen){
        var cursor=Forms.Cursor.Position;var area=screen.Bounds;var dpi=VisualTreeHelper.GetDpi(this);
        return Math.Abs(cursor.X-area.Left-area.Width*.5)<124*dpi.DpiScaleX&&cursor.Y>=area.Top&&cursor.Y<area.Top+54*dpi.DpiScaleY;
    }
    void ObserveDisplay(){
        if(testMode||hwnd==IntPtr.Zero)return;
        var screen=IslandScreen();
        if(screen.DeviceName!=monitorId&&!expanded&&!animating)Place();
        var fg=GetForegroundWindow();
        UpdateRule(fg);fullScreen=appMode==2||(!data.AllowFullscreen&&fg!=hwnd&&CoversDisplay(fg,screen));
        if(fullScreen&&expanded&&!dialog)Collapse();
        if(shaken||expanded||dialog||animating)return;
        bool idle=data.IdleHide&&!playing&&clock.Elapsed.TotalSeconds>=audibleUntil&&remaining==0&&live==null&&!peeking&&!UserTask()&&!MeetingSoon(10);
        SetConcealed(fullScreen||(idle&&!NearIsland(screen)));
        RecoverHover();
        var interval=(data.Follow||data.IdleHide)?180:600;
        if(attentionTimer.Interval.TotalMilliseconds!=interval)attentionTimer.Interval=TimeSpan.FromMilliseconds(interval);
    }
    bool UserTask(){return data.TaskPinned&&!string.IsNullOrWhiteSpace(data.Note);}
    bool MeetingSoon(double minutes){
        var m=Next();return m!=null&&m.Start<=DateTime.Now.AddMinutes(minutes)&&m.Start>=DateTime.Now.AddMinutes(-5);
    }
    static int Priority(bool imminent,bool activeFocus,bool activity,bool upcoming,bool music,bool task,bool paused){
        if(imminent)return 1;
        if(activeFocus)return 2;
        if(activity||upcoming)return 1;
        if(music)return 0;
        if(task)return 5;
        return paused?2:0;
    }
    int PreferredTab(){
        if(privacy)return remaining>0?2:6;
        if(appMode==3)return ResolveTab(0);
        if(data.OpenMode==0)return ResolveTab(data.LastTab);
        if(data.OpenMode==LastClickedMode)return ResolveTab(data.LastClickedTab);
        if(data.OpenMode>=2)return ResolveTab(data.OpenMode-2);
        return ResolveTab(Priority(MeetingSoon(3),running,live!=null,MeetingSoon(10),playing&&!Browser(),UserTask(),remaining>0));
    }

    string SummaryLine(){
        if(privacy)return data.HideName?"Private":"Nimi   •   Private";
        if(link!=null&&!link.Finished)return link.Progress();
        var m=Next();
        if(m!=null&&MeetingSoon(3))return When(m)+"   "+m.Name;
        if(running)return (data.Break?"Break  ":"Focus  ")+Duration(remaining);
        if(live!=null)return live.Title;
        if(m!=null&&MeetingSoon(10))return When(m)+"   "+m.Name;
        if(playing&&!Browser()&&!string.IsNullOrEmpty(title))return title;
        if(UserTask())return data.Note.Split('\n')[0];
        if(remaining>0)return "Paused  "+Duration(remaining);
        return (data.HideName?"":"Nimi     ")+ClockText(DateTime.Now);
    }
}
