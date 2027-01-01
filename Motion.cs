using System;
using System.Windows.Media.Animation;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;

partial class Island {
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr hwnd,int index,int value);
    static void BackgroundWindow(Window win){
        var handle=new WindowInteropHelper(win).Handle;
        SetStyle(handle,-20,(GetStyle(handle,-20)|0x80)&~0x40000);
    }
    readonly StackPanel banner=Row();
    readonly DispatcherTimer dismiss=new DispatcherTimer();
    readonly ScaleTransform reveal=new ScaleTransform();
    readonly TranslateTransform lift=new TranslateTransform();
    double y,vy;
    bool peeking,hud;
    // The fixed layout stays measured. Limit the layered window surface only after motion settles.
    readonly DispatcherTimer compactSurface=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(600)};
    void SetupMotion(Grid layers){
        compactSurface.Tick+=delegate{
            compactSurface.Stop();
            if(!expanded&&!peeking&&!animating&&!shelfDrag&&!dialog){
                if(Height!=48)Height=48;
                banner.Children.Clear();hudFill=null;hudIcon=null;
                Array.Clear(previewBars,0,previewBars.Length);
            }
        };
        layers.Children.Add(banner);
        banner.HorizontalAlignment=HorizontalAlignment.Center;
        banner.RenderTransform=lift;banner.IsHitTestVisible=false;
        var group=new TransformGroup();group.Children.Add(reveal);group.Children.Add(pageOffset);
        page.RenderTransformOrigin=new Point(.5,0);page.RenderTransform=group;
        dismiss.Tick+=delegate{
            if(dialog||shelfDrag||queue.Count==0||expanded||privacy||shaken||fullScreen||data.QuietPeeks){HidePreview();return;}
            banner.IsHitTestVisible=false;var next=queue.Dequeue();dispatching=true;
            try{next();}finally{dispatching=false;}
        };
        SourceInitialized+=delegate{BackgroundWindow(this);};
    }
    bool requestPeek,dispatching;
    readonly System.Collections.Generic.Queue<Action> queue=new System.Collections.Generic.Queue<Action>();
    void HoverIn(){
        
        if(shaken||expanded||!data.Hover)return;
        if(peeking||!data.HoverPeek||privacy){Open(DefaultTab(),false);hoverOpened=true;shake.Reset();return;}
        requestPeek=true;var m=Next();
        if(remaining>0)Glance(running?"Focus":"Paused",Duration(remaining));
        else if(m!=null&&m.Start<=DateTime.Now.AddMinutes(10))Glance(m.Name,When(m));
        else if(playing&&!Browser()&&!string.IsNullOrWhiteSpace(title))Glance(title,artist,cover==null?null:new ImageBrush(cover){Stretch=Stretch.UniformToFill});
        else Glance((data.HideName?"":"Nimi    ")+ClockText(DateTime.Now),"Click to open the island");
        requestPeek=false;dismiss.Stop();
    }
    void HidePreview(){
        queue.Clear();dismiss.Stop();banner.IsHitTestVisible=false;peeking=false;Animate();
    }
    void Banner(bool small,int ms){
        hud=small;peeking=true;
        dismiss.Stop();dismiss.Interval=TimeSpan.FromMilliseconds(ms);dismiss.Start();Animate();
    }
    void Glance(string name,string detail,Brush art=null,string symbol=null,int batteryLevel=-1){
        if(expanded||privacy||fullScreen||shaken||dialog||shelfDrag||(data.QuietPeeks&&!requestPeek))return;
        if(!dispatching&&!requestPeek&&peeking&&!hud&&dismiss.IsEnabled){
            if(queue.Count>=3)queue.Dequeue();
            queue.Enqueue(()=>Glance(name,detail,art,symbol,batteryLevel));return;
        }
        if(banner.IsHitTestVisible)return;
        SetConcealed(false);
        banner.IsHitTestVisible=false;banner.Children.Clear();
        var logo=Box(art==null?(symbol==null?Label("  ✦",19,mint):Glyph(symbol,20,white,40)):null,art??tile,10,0);
        logo.Width=logo.Height=40;logo.Margin=new Thickness(0,0,12,0);
        banner.Children.Add(logo);Pop(logo);
        var stack=new StackPanel();stack.VerticalAlignment=VerticalAlignment.Center;
        stack.Children.Add(Label(name,15,white,206));stack.Children.Add(Label(detail,12,muted,206));banner.Children.Add(stack);
        if(batteryLevel>=0)banner.Children.Add(ChargeBar(batteryLevel));else if(symbol==null&&!data.HideMeter)banner.Children.Add(MeterView(previewBars));
        if(!data.Reduce&&!testMode)FadePane(stack);
        Banner(false,2300);
    }
    readonly ScaleTransform[] previewBars=new ScaleTransform[7];
    Border hudFill;
    TextBlock hudNumber,hudCaption;
    void Hud(string name,int value){
        if(fullScreen||shaken||banner.IsHitTestVisible||data.NoBrightness&&name=="Brightness"||data.NoVolume&&name!="Brightness")return;SetConcealed(false);
        if(expanded){if(tab==0&&!InSubpanel())status.Text=name+"   "+Math.Max(0,value)+"%";return;}
        double width=Math.Max(0,Math.Min(100,value))*1.16;
        if(hud&&peeking&&hudFill!=null&&hudCaption.Parent==banner){
            double current=hudFill.Width;hudFill.BeginAnimation(WidthProperty,null);hudFill.Width=width;
            if(!data.Reduce)hudFill.BeginAnimation(WidthProperty,new DoubleAnimation(current,width,TimeSpan.FromMilliseconds(105)){FillBehavior=FillBehavior.Stop,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            SetHudIcon(name,value);hudCaption.Text=name;hudNumber.Text=Math.Max(0,value)+"%";Banner(true,1300);return;
        }
        banner.IsHitTestVisible=false;banner.Children.Clear();
        hudIcon=Glyph("",14,white,24);banner.Children.Add(hudIcon);SetHudIcon(name,value);
        banner.Children.Add(hudCaption=Label(name,12,white,69));
        var track=Box(null,tile,3,0);track.Width=116;track.Height=5;
        var fill=Box(null,mint,3,0);fill.HorizontalAlignment=HorizontalAlignment.Left;
        hudFill=fill;fill.Width=width;track.Child=fill;banner.Children.Add(track);
        var percent=hudNumber=Label(Math.Max(0,value)+"%",12,white,50);percent.TextAlignment=TextAlignment.Right;
        banner.Children.Add(percent);Banner(true,1300);
    }
    // Closed-form spring preserves position and velocity across direction changes.
    static bool Spring(ref double p,ref double velocity,double target,double dt,double rate,double damping){
        double a=p-target,decay=rate*damping,w=rate*Math.Sqrt(1-damping*damping);
        double b=(velocity+decay*a)/w,cs=Math.Cos(w*dt),sn=Math.Sin(w*dt),factor=Math.Exp(-decay*dt);
        double offset=factor*(a*cs+b*sn);
        velocity=factor*w*(b*cs-a*sn)-decay*offset;p=target+offset;
        if(Math.Abs(offset)>.0008||Math.Abs(velocity)>.025)return false;
        p=target;velocity=0;return true;
    }
    int animationId;
    readonly ParallelTimeline[] motionTemplates=new ParallelTimeline[12];
    ClockGroup islandClock;
    void WarmMotion(){
        if(data.Reduce||animating||expanded||peeking)return;
        expanded=true;Animate(true);expanded=false;x=1;Animate(true);x=0;
    }
    void Animate(){Animate(false);}
    double startX,startY,startV,startVy;
    bool lastOpen,lastPeek,lastHud;
    void Advance(ref double a,ref double speed,ref double b,ref double speedB,double dt){
        Spring(ref a,ref speed,lastOpen?1:0,dt,lastOpen?18.2:19.8,lastOpen?.89:.918);
        Spring(ref b,ref speedB,lastPeek?1:0,dt,18,.92);
    }
    void Animate(bool warm){
        if(!warm&&expanded==lastOpen&&peeking==lastPeek&&(!peeking||hud==lastHud))return;
        if(!warm){
            compactSurface.Stop();
            if((expanded||peeking)&&Height!=314)Height=314;
        }
        bool resizeBanner=!warm&&!data.Reduce&&peeking&&lastPeek&&lastHud!=hud;
        double oldWidth=mask.Rect.Width,oldHeight=mask.Rect.Bottom;
        lastHud=hud;
        if(animating){
            x=startX;v=startV;y=startY;vy=startVy;
            Advance(ref x,ref v,ref y,ref vy,islandClock==null?0:(islandClock.CurrentTime??TimeSpan.Zero).TotalSeconds);
            // Use the last painted geometry when reversing before the next composition tick.
            if(startY==0&&!lastPeek)x=Math.Min(1,Math.Max(0,(mask.Rect.Width-RestWidth)/(500-RestWidth)));
        }
        int generation=++animationId;
        startX=x;startV=v;startY=y;startVy=vy;lastOpen=expanded;lastPeek=peeking;
        bool floating=data.Style==2;
        bool cache=!animating&&!peeking&&y==0&&!data.Reduce;
        int slot=4*data.IslandSize+(floating?2:0)+(expanded?1:0);
        var template=cache?motionTemplates[slot]:null;
        if(template==null){
        var samples=new MotionSamples();
        double a=x,b=y,u=v,z=vy;
        for(int i=0;i<=128;i++){
            if(i>0)Advance(ref a,ref u,ref b,ref z,1.0/240);
            bool ended=data.Reduce||i==128||((!resizeBanner||i>=48)&&a==(expanded?1:0)&&b==(peeking?1:0)&&u==0&&z==0);
            double k=ended?(expanded?1:0):Math.Max(0,Math.Min(1,a));
            double p=ended?(peeking?1:0):Math.Max(0,Math.Min(1,b));
            double width=RestWidth+((hud?290:350)-RestWidth)*p,height=36+(hud?6:34)*p;
            double w=width+(500-width)*k,h=height+(222-height)*k*(.85+.15*k),r=18+10*k;
            if(resizeBanner){
                double q=Ease(i/48.0);
                w=oldWidth+(w-oldWidth)*q;h=oldHeight+(h-oldHeight)*q;height=h;
            }
            samples.bounds[i]=new Rect((500-w)/2,floating||Mini?0:-r,w,floating||Mini?h:h+r);
            var values=samples.values;
            values[i,0]=r;values[i,1]=-93+12*k;
            values[i,2]=(1-Ease(k/.32))*(1-Ease(p/.44));
            values[i,3]=Ease((p-.22)/.74)*(1-Ease(k/.32));
            values[i,4]=-111+height/2;values[i,5]=Ease((k-.31)/.63);
            values[i,6]=.955+.045*k;values[i,7]=-15*(1-k);
            if(ended){samples.last=i;break;}
        }
        template=new ParallelTimeline{FillBehavior=FillBehavior.Stop};
        template.Children.Add(new MotionBounds(samples));
        for(int channel=0;channel<8;channel++)template.Children.Add(new MotionValue(samples,channel));
        template.Freeze();
        if(cache)motionTemplates[slot]=template;
        }
        if(warm)return;
        x=expanded?1:0;y=peeking?1:0;v=vy=0;Draw();
        animating=true;
        var group=(ClockGroup)template.CreateClock(true);var children=group.Children;
        var old=islandClock;islandClock=group;
        group.Completed+=delegate{if(generation==animationId){animating=false;if(!expanded&&!peeking)compactSurface.Start();if(!expanded){TitleScroll(false);if(!peeking&&!testMode)Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(PrepareNextHover));}}};
        mask.ApplyAnimationClock(RectangleGeometry.RectProperty,(AnimationClock)children[0]);
        mask.ApplyAnimationClock(RectangleGeometry.RadiusXProperty,(AnimationClock)children[1]);
        mask.ApplyAnimationClock(RectangleGeometry.RadiusYProperty,(AnimationClock)children[1]);
        compactOffset.ApplyAnimationClock(TranslateTransform.YProperty,(AnimationClock)children[2]);
        compact.ApplyAnimationClock(OpacityProperty,(AnimationClock)children[3]);
        banner.ApplyAnimationClock(OpacityProperty,(AnimationClock)children[4]);
        lift.ApplyAnimationClock(TranslateTransform.YProperty,(AnimationClock)children[5]);
        page.ApplyAnimationClock(OpacityProperty,(AnimationClock)children[6]);
        reveal.ApplyAnimationClock(ScaleTransform.ScaleXProperty,(AnimationClock)children[7]);
        reveal.ApplyAnimationClock(ScaleTransform.ScaleYProperty,(AnimationClock)children[7]);
        pageOffset.ApplyAnimationClock(TranslateTransform.YProperty,(AnimationClock)children[8]);
        if(old!=null)old.Controller.Remove();
        group.Controller.Begin();
        group.Controller.SeekAlignedToLastTick(TimeSpan.Zero,TimeSeekOrigin.BeginTime);
    }
    void Draw(){
        double k=Math.Min(1,Math.Max(0,x)),p=Math.Min(1,Math.Max(0,y));
        bool floating=data.Style==2;
        double width=RestWidth+((hud?290:350)-RestWidth)*p,height=36+(hud?6:34)*p;
        double w=width+(500-width)*k,h=height+(222-height)*k*(.85+.15*k),r=18+10*k;
        double top=floating?9:0;
        if(shell.Margin.Top!=top)shell.Margin=new Thickness(0,top,0,0);
        if(shell.Background!=Brushes.Black)shell.Background=Brushes.Black;
        mask.Rect=new Rect((500-w)*.5,floating||Mini?0:-r,w,floating||Mini?h:h+r);
        mask.RadiusX=mask.RadiusY=r;
        compactOffset.Y=-93+12*k;
        compact.Opacity=(1-Ease(k/.32))*(1-Ease(p/.44));
        banner.Opacity=Ease((p-.22)/.74)*(1-Ease(k/.32));
        lift.Y=-111+height/2;
        page.Opacity=Ease((k-.31)/.63);
        reveal.ScaleX=reveal.ScaleY=.955+.045*k;
        pageOffset.Y=-15*(1-k);
        page.IsHitTestVisible=expanded&&k>.74;compact.IsHitTestVisible=false;
    }
    static Border IconButton(Panel panel,string icon,string hint,Action action,double width=32,bool active=false){
        var b=Btn(panel,icon,action,false,width,hint);
        b.ToolTip=hint;ToolTipService.SetInitialShowDelay(b,950);
        ToolTipService.SetBetweenShowDelay(b,0);ToolTipService.SetShowDuration(b,2200);
        b.Padding=new Thickness(0);b.Margin=new Thickness(0);b.Height=30;b.CornerRadius=new CornerRadius(15);
        b.Background=active?Paint("#39393D"):Brushes.Transparent;
        var t=(TextBlock)b.Child;t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");t.FontSize=14;t.Foreground=active?white:muted;
        return b;
    }
    void HeaderBar(){
        var top=Row();var nav=Row();
        top.Margin=new Thickness(0,0,0,8);
        string[] icons={"\uE8D6","\uE787","\uE916","\uE8B7","\uE77F","\uE70F","\uE713"};
        int slot=0;var order=privacy?new[]{2}:VisibleTabs();
        foreach(int i in order){
            int j=i;
            if(i==tab&&!data.IconsOnly){
                var b=Btn(nav,tabs[i],()=>SelectTab(j),false,72,tabs[i]);b.Padding=new Thickness(3,5,3,5);
                var selected=Row();selected.HorizontalAlignment=HorizontalAlignment.Center;
                selected.Children.Add(Glyph(icons[i],13,mint,21));var caption=Label(tabs[i],12,white);selected.Children.Add(caption);
                if(slideDirection!=0&&!data.Reduce){
                    var crop=new RectangleGeometry();caption.Clip=crop;
                    crop.BeginAnimation(RectangleGeometry.RectProperty,new RectAnimation(new Rect(0,0,0,28),new Rect(0,0,55,28),TimeSpan.FromMilliseconds(165)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                    FadePane(caption);}
                b.Child=selected;b.Background=Brushes.Transparent;b.Margin=new Thickness(0);b.CornerRadius=new CornerRadius(15);
            }else {
                var icon=IconButton(nav,icons[i],tabs[i],()=>SelectTab(j),31);icon.ToolTip=null;
                if(i==tab)((TextBlock)icon.Child).Foreground=white;else WatchTab(icon,j);
            }
        }
        var host=new Grid{HorizontalAlignment=HorizontalAlignment.Center};slot=Array.IndexOf(order,tab);
        if(slot>=0){
            var pill=Box(null,Paint("#303636"),15,0);pill.Width=data.IconsOnly?31:72;pill.Height=30;pill.HorizontalAlignment=HorizontalAlignment.Left;
            pill.Margin=new Thickness(slot*31,0,0,0);PositionPill(pill,slot);host.Children.Add(pill);
        }
        host.Children.Add(nav);var trayBox=Box(host,Paint("#14FFFFFF"),16,1);trayBox.Width=order.Length*31+(data.IconsOnly?2:43);
        var dock=new Grid{Width=229};trayBox.HorizontalAlignment=HorizontalAlignment.Left;dock.Children.Add(trayBox);top.Children.Add(dock);
        headerTime=Label(ClockText(DateTime.Now),12,muted,76);headerTime.TextAlignment=TextAlignment.Center;
        if(!data.HideHeaderClock)top.Children.Add(headerTime);
        if(data.HideHeaderClock||data.HideHeaderBattery)top.Children.Add(new Border{Width=(data.HideHeaderClock?76:0)+(data.HideHeaderBattery?55:0)});
        if(!data.HideHeaderBattery){
        var battery=Btn(top,BatteryText(),Devices,false,55,"Devices and batteries");battery.Background=Paint("#14FFFFFF");battery.Padding=new Thickness(0);battery.Height=27;battery.Margin=new Thickness(0);}
        IconButton(top,"\uE718","Pin island",()=>{pinned=!pinShown;pinShown=pinned;Render();if(!pinned&&!shell.IsMouseOver)LeaveIsland();},30,pinShown);
        QuietButton(IconButton(top,icons[6],"Settings   Ctrl + ,",()=>Preferences(),32));
        QuietButton(IconButton(top,"\uE711","Close   Esc",CloseByButton,30));
        page.Children.Add(top);
    }
    readonly Border compactArt=new Border{Width=21,Height=21,CornerRadius=new CornerRadius(5),Margin=new Thickness(0,0,5,0),Visibility=Visibility.Collapsed};
    void UpdateArt(){
        bool on=!privacy&&playing&&!Browser()&&cover!=null&&data.Pet==0&&remaining<=0&&!data.TaskPinned;
        pet.Visibility=on?Visibility.Collapsed:Visibility.Visible;
        compactArt.Visibility=on?Visibility.Visible:Visibility.Collapsed;
        if(on&&(!(compactArt.Background is ImageBrush)||((ImageBrush)compactArt.Background).ImageSource!=cover))
        {
            compactArt.Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill};
            if(!data.Reduce&&!testMode)FadePane(compactArt);
        }
    }
    void SlideContent(){
        var fade=new System.Windows.Media.Animation.DoubleAnimation(.2,1,TimeSpan.FromMilliseconds(145));
        var rise=new System.Windows.Media.Animation.DoubleAnimation(slideDirection==0?6:slideDirection*14,0,TimeSpan.FromMilliseconds(175));
        rise.EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
        var move=new TranslateTransform();body.RenderTransform=move;
        move.BeginAnimation(slideDirection==0?TranslateTransform.YProperty:TranslateTransform.XProperty,rise);body.BeginAnimation(OpacityProperty,fade);
    }
    bool pinShown;
}
