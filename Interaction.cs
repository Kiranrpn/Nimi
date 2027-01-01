using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;

partial class Island {
    double RestWidth {get{return data.IslandSize==2?42:data.IslandSize==1?111:222;}}
    bool Mini {get{return data.IslandSize==2;}}
    int unreadAlerts;
    readonly TextBlock trackClock=Label("",12,white);
    readonly StackPanel restBadge=Row();
    string badgeKey;
    void BadgeContents(StackPanel panel,int kind){
        panel.Children.Clear();
        if(kind==1){
            var t=Label(BatteryText().TrimStart('+'),Mini?10:12,white);
            panel.Children.Add(t);
        }else if(kind==2){
            panel.Children.Add(Glyph("\uEA8F",Mini?11:13,white,Mini?13:18));
            panel.Children.Add(Label(Mini&&AlertCount>9?"9+":AlertCount>999?"999+":AlertCount.ToString(),Mini?10:12,white));
        }
    }
    void CompactLayout(){
        bool small=data.IslandSize==1;
        bool focus=!privacy&&remaining>0;
        bool music=!privacy&&!focus&&(playing&&!Browser()||clock.Elapsed.TotalSeconds<audibleUntil);
        bool idle=!privacy&&!focus&&!music&&live==null&&!UserTask()&&!MeetingSoon(10)&&link==null;
        bool dial=Mini&&focus;
        bool resting=!privacy&&!music&&!focus;
        bool badge=!(data.HideZeroAlerts&&data.RestIndicator==2&&AlertCount==0)&&resting&&(data.RestIndicator==1||data.RestIndicator==2);
        bool barsOn=!data.HideMeter&&!privacy&&(music||resting&&data.RestIndicator==0&&!small&&!Mini);
        if(dial||Mini&&barsOn||small&&barsOn||badge&&(small||Mini))pet.Visibility=Visibility.Collapsed;
        if(dial||Mini&&barsOn)compactArt.Visibility=Visibility.Collapsed;
        if(data.NoSpark&&data.Pet==0)pet.Visibility=Visibility.Collapsed;
        pet.Width=data.Pet==0?18:26;
        miniDial.Visibility=dial?Visibility.Visible:Visibility.Collapsed;UpdateDial();
        compactMeter.Visibility=barsOn?Visibility.Visible:Visibility.Collapsed;
        Transform meterSize=Mini||small?tinyMeter:Transform.Identity;if(compactMeter.LayoutTransform!=meterSize)compactMeter.LayoutTransform=meterSize;
        restBadge.Visibility=badge?Visibility.Visible:Visibility.Collapsed;
        if(badge){
            string key=data.IslandSize+"/"+data.RestIndicator+"/"+(data.RestIndicator==1?BatteryText():AlertCount.ToString());
            if(key!=badgeKey){badgeKey=key;BadgeContents(restBadge,data.RestIndicator);if(!expanded&&!testMode&&!data.Reduce)Pop(restBadge,.9);}
        }
        string value=SummaryLine(),time=ClockText(DateTime.Now);
        bool song=music&&playing&&!Browser()&&!string.IsNullOrEmpty(title)&&value==title;
        bool showTime=song&&!small&&!Mini&&!data.NoClock;
        trackClock.Visibility=showTime?Visibility.Visible:Visibility.Collapsed;
        if(showTime)CountText(trackClock,time);
        if(idle)value=IdleText(time);
        else if(small&&focus)value=Duration(remaining);
        else if(small&&music)value=data.NoClock?"":time;
        summary.Visibility=!Mini&&value.Length>0?Visibility.Visible:Visibility.Collapsed;
        summary.FontSize=small&&music?11:13;
        CountText(summary,value);
        BalanceRow(compact,summary);
    }
    string IdleText(string time){
        bool name=data.IslandSize==0&&!data.HideName;
        return (name?"Nimi":"")+(data.NoClock?"":(name?"   ":"")+time);
    }
    void BalanceRow(StackPanel row,TextBlock text){
        // Center the natural width of the group. Only the summary may shrink.
        double available=RestWidth-(Mini?8:data.IslandSize==1?12:20);
        int count=0;
        foreach(FrameworkElement item in row.Children){
            if(item.Visibility!=Visibility.Visible)continue;
            double gap=count++==0?0:data.IslandSize==0?9:5;
            item.Margin=new Thickness(gap,0,0,0);
            if(item==text){available-=gap;continue;}
            item.Measure(new Size(double.PositiveInfinity,36));
            available-=item.DesiredSize.Width;
        }
        text.MaxWidth=Math.Max(0,Math.Floor(available));
    }
    void CompactChange(int size){
        data.IslandSize=size;UpdateSummary();
        if(!expanded&&!peeking&&!animating){
            var from=mask.Rect;Draw();
            if(!data.Reduce&&from!=mask.Rect){
                var resize=new RectAnimation(from,mask.Rect,TimeSpan.FromMilliseconds(260)){FillBehavior=FillBehavior.Stop,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
                mask.BeginAnimation(RectangleGeometry.RectProperty,resize);
            }
            WarmMotion();
        }
    }
    readonly ScaleTransform tinyMeter=new ScaleTransform(.62,.76);
    StackPanel compactMeter;
    int[] VisibleTabs(){
        var order=data.TabOrder??"012345";
        return (order+"012345").Where(c=>c>='0'&&c<='5').Select(c=>c-'0').Distinct().Where(i=>(data.HiddenTabs&(1<<i))==0).DefaultIfEmpty(1).ToArray();
    }
    int ResolveTab(int request){
        var list=VisibleTabs();return list.Contains(request)?request:list[0];
    }
    readonly DispatcherTimer tabDelay=new DispatcherTimer(DispatcherPriority.Input);
    Point tabAnchor;
    double entryTime;
    bool waitingForMovement;
    void GuardEntry(){
        entryTime=clock.Elapsed.TotalMilliseconds;tabAnchor=Mouse.GetPosition(shell);waitingForMovement=true;
    }
    double TabWait(Point p,double now){
        if(waitingForMovement&&(p-tabAnchor).Length<9)return -1;
        waitingForMovement=false;
        return Math.Max(155,entryTime+380-now);
    }
    Border pendingIcon;
    int pendingTab;
    void CancelTab(){tabDelay.Stop();pendingIcon=null;}
    bool CanHoverTab(int i){
        return expanded&&!data.ClickTabs&&!privacy&&!dialog&&!verifying&&tab!=i&&link==null&&!shelfDrag&&
            Mouse.LeftButton==MouseButtonState.Released&&Mouse.RightButton==MouseButtonState.Released;
    }
    void WatchTab(Border button,int i){
        button.MouseMove+=delegate{
            if(button==pendingIcon||!CanHoverTab(i))return;
            double delay=TabWait(Mouse.GetPosition(shell),clock.Elapsed.TotalMilliseconds);
            if(delay<0)return;
            CancelTab();pendingIcon=button;pendingTab=i;tabDelay.Interval=TimeSpan.FromMilliseconds(delay);tabDelay.Start();
        };
        button.MouseLeave+=delegate{if(button==pendingIcon)CancelTab();};
    }
    void SwitchHoveredTab(int i){
        if(!CanHoverTab(i))return;
        bool byHover=hoverOpened;
        if(data.LastTab!=i){data.LastTab=i;Changed();}
        Open(i,pinned);hoverOpened=byHover;
    }
    void SelectTab(int i){
        CancelTab();
        if(!privacy&&(data.LastTab!=i||data.LastClickedTab!=i)){data.LastClickedTab=data.LastTab=i;Changed();}
        Open(i,true);
    }
    const int LastClickedMode=8;
    void OpeningChoice(){
        // Preserve saved mode numbers 0 (last used), 1 (smart) and 2–7 (fixed).
        var modes=new[]{0,LastClickedMode,1}.Concat(VisibleTabs().Select(i=>i+2)).ToList();
        int current=data.OpenMode;
        bool hidden=current>=2&&current<8&&!modes.Contains(current);
        if(hidden)modes.Add(current);
        var labels=modes.Select(m=>m==0?"Last used tab":m==LastClickedMode?"Last clicked tab":m==1?"Smart":tabs[m-2]+(hidden&&m==current?" (hidden)":"")).ToArray();
        string detail=current==0?"Remembers tabs opened by hover or click.":
            current==LastClickedMode?"Hover previews won’t change your choice.":
            current==1?"Choose based on current activity.":
            hidden?"Hidden tab. Opens "+tabs[ResolveTab(current-2)]+" instead.":"Always opens this tab, even after hovering.";
        SelectRow("Open island to",detail,labels,modes.IndexOf(current),i=>data.OpenMode=modes[i]);
    }
    void TabPreferences(){
        OpeningChoice();
        Toggle("Switch on hover","Rest the pointer on a tab to open it.",!data.ClickTabs,()=>data.ClickTabs=!data.ClickTabs);
        var order=(data.TabOrder+"012345").Where(c=>c>='0'&&c<='5').Distinct().ToArray();
        foreach(var c in order){
            int i=c-'0',index=Array.IndexOf(order,c);
            var row=Setting(tabs[i],"Position "+(index+1)+" in the island");
            Action<int> move=delta=>ChangePref(()=>{
                int to=(index+delta+6)%6;order[index]=order[to];order[to]=c;data.TabOrder=new string(order);
            });
            Choice(row,"↑",()=>move(-1),false,34);Choice(row,"↓",()=>move(1),false,34);
            bool visible=VisibleTabs().Contains(i);
            Choice(row,visible?"Shown":"Hidden",()=>{
                if(visible&&VisibleTabs().Length==1){prefMessage.Text="Keep at least one tab visible.";return;}
                ChangePref(()=>data.HiddenTabs^=1<<i);
            },visible,78);
        }
        prefMessage.Text="Hidden tabs still work through their shortcuts.";
    }
    readonly DispatcherTimer hoverFilter=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(32)};
    bool CanHover(){
        return data.Hover&&!waitForExit&&!expanded&&!shaken&&!suppressed&&!fullScreen&&
            preferences==null&&guide==null&&!dialog&&!shelfDrag&&!ShowingUpdate&&(!peeking||dismiss.IsEnabled);
    }
    void TrackHover(){
        if(!testMode)QueueHover();
    }
    void QueueHover(){
        if(CanHover()&&!hoverFilter.IsEnabled)hoverFilter.Start();
    }
    void RecoverHover(){
        // A reveal or a monitor change can put the island under a stationary pointer.
        if(!data.Hover||expanded||shaken||suppressed||!shell.IsVisible)return;
        var cursor=System.Windows.Forms.Cursor.Position;
        var point=shell.PointFromScreen(new Point(cursor.X,cursor.Y));
        if(point.Y<0||!mask.FillContains(point)){waitForExit=false;return;}
        if(!CanHover()||hoverFilter.IsEnabled||WindowFromPoint(cursor)!=hwnd)return;
        if(!shell.IsMouseOver)Mouse.Synchronize();
        if(shell.IsMouseOver)TrackHover();
    }
    void CheckHover(){
        hoverFilter.Stop();
        if(!CanHover())return;
        if(!testMode){
            if(banner.IsHitTestVisible&&banner.Children.OfType<Border>().Any(b=>b.IsMouseOver&&b.Cursor==Cursors.Hand))return;
            if(!shell.IsMouseOver||Mouse.LeftButton!=MouseButtonState.Released||Mouse.RightButton!=MouseButtonState.Released)return;
            UpdateRule(GetForegroundWindow());
        }
        if(appMode==1||appMode==2)return;
        filterFired=clock.Elapsed.TotalMilliseconds;
        HoverIn();openPrepared=clock.Elapsed.TotalMilliseconds;
    }
    void LeaveIsland(){
        waitForExit=false;
        hoverFilter.Stop();
        if(pinned||shaken)return;
        if(expanded)Collapse();
        else if(data.HoverPeek&&peeking&&!dismiss.IsEnabled)HidePreview();
    }
    readonly ScaleTransform shellDepth=new ScaleTransform();
    void ClearDetail(){
        body.Children.Clear();
        if(expanded&&body.Height!=134){body.Height=134;Depth(1);}
    }
    static double ListExtra(int count){return Math.Min(72,Math.Max(1,count)*39-84);}
    double ExtraHeight {get{return privacy?0:tab==5?72:tab==4?ListExtra(data.Clips.Count):tab==3?ListExtra(data.Files.Count):0;}}
    void SizeResults(ScrollViewer sc,int count){
        var extra=ListExtra(count);sc.Height=91+extra;body.Height=134+extra;
        if(expanded)Depth(1+extra/222);
    }
    void ResizePanel(){
        double extra=ExtraHeight;
        if(!privacy&&tab==1&&live==null)extra=Next()==null?-30:-17;
        if(!privacy&&tab==0&&session==null)extra=-21;
        if(tab==2)extra=-14;
        body.Height=134+extra;
        if(expanded)Depth(1+extra/222);
    }
    void Depth(double target){
        if((double)shellDepth.GetAnimationBaseValue(ScaleTransform.ScaleYProperty)==target)return;
        double from=shellDepth.ScaleY;shellDepth.BeginAnimation(ScaleTransform.ScaleYProperty,null);shellDepth.ScaleY=target;
        if(!data.Reduce&&!testMode&&from!=target)
            shellDepth.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(235)){FillBehavior=FillBehavior.Stop,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    readonly double[] offsets=new double[7];
    ScrollViewer ActiveList(StackPanel list){
        var sc=Scroll(list);int i=tab;sc.Height+=ExtraHeight;double pos=offsets[i];
        sc.Loaded+=delegate{if(sc.IsVisible)sc.ScrollToVerticalOffset(pos);};
        sc.ScrollChanged+=delegate{if(sc.IsLoaded&&sc.IsVisible&&tab==i)offsets[i]=sc.VerticalOffset;};
        return sc;
    }
    bool canResume;
    DateTime dayRendered;
    bool emptyAgenda;
    bool ReadyPanel(int i){
        if(i!=tab||showDevices||privacy||pinShown||InSubpanel())return false;
        if(i==0)return reusableMusic;
        if(!canResume)return false;
        if(i==1)return emptyAgenda&&dayRendered==DateTime.Today&&live==null&&Next()==null&&data.Alarm==default(DateTime);
        return i==2||i==5||i==3&&!HasRetry();
    }
    void PrepareNextHover(){
        if(testMode||privacy||expanded||peeking||animating||!data.Hover||data.HoverPeek||!IsLoaded)return;
        int next=DefaultTab();
        if(next==4||next==6||ReadyPanel(next))return;
        tab=next;Render();canResume=true;
    }
    double filterFired,openPrepared;
    int priorSlot=-1,slideDirection;
    void PositionPill(Border b,int slot){
        int old=priorSlot;priorSlot=slot;
        if(!expanded||data.Reduce||old<0||old==slot||slideDirection==0)return;
        var t=new TranslateTransform();var stretch=new ScaleTransform();var group=new TransformGroup();
        group.Children.Add(stretch);group.Children.Add(t);b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=group;
        stretch.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,1.12,TimeSpan.FromMilliseconds(85)){AutoReverse=true,FillBehavior=FillBehavior.Stop});
        t.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation((old-slot)*31,0,TimeSpan.FromMilliseconds(185)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
}
