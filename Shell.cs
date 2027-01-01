using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

partial class Island : Window {
    static class PaletteCache { internal static readonly System.Collections.Generic.Dictionary<string,Brush> colors=new System.Collections.Generic.Dictionary<string,Brush>(); }
    static readonly Brush mint=Paint("#83F0CD"), muted=Paint("#ACADB9"), white=Paint("#FAFAFC"), tile=Paint("#28282E");
    static Brush Paint(string s){
        var colors=PaletteCache.colors;Brush b;if(colors.TryGetValue(s,out b))return b;
        b=(Brush)new BrushConverter().ConvertFromString(s);b.Freeze();
        if(colors.Count<128)colors.Add(s,b);
        return b;
    }
    static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
    static TextBlock Label(string s,double size=14,Brush color=null,double width=double.NaN){
        return new TextBlock{Text=s,Foreground=color??white,FontSize=size,Width=width,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static Border Box(UIElement child,Brush bg,double radius=12,double pad=8){
        return new Border{Child=child,Background=bg,CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};
    }
    static void HintName(DependencyObject element,string name){
        if(!string.IsNullOrWhiteSpace(name))System.Windows.Automation.AutomationProperties.SetName(element,name);
    }
    static void HintTheme(Application app){
        app.Resources[typeof(ToolTip)]=System.Windows.Markup.XamlReader.Parse(
            @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ToolTip'>
                <Setter Property='HasDropShadow' Value='False'/>
                <Setter Property='Foreground' Value='#F5F5F7'/>
                <Setter Property='FontSize' Value='12'/>
                <Setter Property='MaxWidth' Value='300'/>
                <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'>
                    <Border Background='#202024' BorderBrush='#39393D' BorderThickness='1' CornerRadius='8' Padding='9,5'>
                        <ContentPresenter/>
                    </Border>
                </ControlTemplate></Setter.Value></Setter>
            </Style>");
    }
    static Border Btn(Panel p,string text,Action act,bool active=false,double w=double.NaN,string hint=null){
        var t=Label(text,13,active?Brushes.Black:white); t.TextAlignment=TextAlignment.Center;
        var b=Box(t,active?mint:tile,10,0); b.Padding=new Thickness(10,6,10,6); b.Width=w;
        b.Cursor=Cursors.Hand; b.Margin=new Thickness(0,0,5,0);HintName(b,hint??text);
        Feedback(b);
        bool pressed=false;
        b.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;pressed=b.CaptureMouse();};
        b.LostMouseCapture+=delegate{pressed=false;};
        b.MouseLeftButtonUp+=(s,e)=>{
            e.Handled=true;bool fire=pressed&&b.IsMouseOver;pressed=false;
            if(b.IsMouseCaptured)b.ReleaseMouseCapture();
            if(fire||testMode)act();
        };
        p.Children.Add(b); return b;
    }
    static TextBox Input(string value,double width){
        return new TextBox{Text=value,Width=width,Foreground=white,Background=tile,CaretBrush=mint,BorderThickness=new Thickness(0),FontSize=14,Padding=new Thickness(8,6,8,6),Margin=new Thickness(0,0,6,0)};
    }
    readonly Border shell=new Border{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Width=500,Height=300,UseLayoutRounding=false};
    readonly StackPanel page=new StackPanel{Width=456,Height=286,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,12,0,0)};
    readonly StackPanel body=new StackPanel();
    readonly StackPanel compact=Row();
    readonly TextBlock status=Label("",12,muted,450), summary=Label("",13,white);
    readonly string[] tabs={"Music","Today","Focus","Shelf","Copies","Notes","Settings"};
    int tab;
    bool expanded,pinned,animating,privacy;
    double x,v;
    readonly Stopwatch clock=Stopwatch.StartNew();


    readonly DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
    Forms.NotifyIcon tray;
    IntPtr hwnd;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h);
    bool clipboardListening;
    int captureGeneration;
    bool CaptureEnabled {get{return !testMode&&data.Capture&&!privacy;}}
    void SyncClipboardListener(){
        if(!CaptureEnabled)captureGeneration++;
        if(hwnd==IntPtr.Zero||clipboardListening==CaptureEnabled)return;
        clipboardListening=CaptureEnabled?AddClipboardFormatListener(hwnd):!RemoveClipboardFormatListener(hwnd);
        if(clipboardListening!=CaptureEnabled){
            string message="Clipboard listener unavailable. Restart Nimi to retry.";
            if(prefMessage!=null)prefMessage.Text=message;
            status.Text=message;
        }
    }
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h,uint a);
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    static bool testMode;
    [STAThread] static int Main(string[] args){
        // Defer TLS negotiation to Windows on .NET Framework 4.8.
        System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.SystemDefault;
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
            if(!e.Name.StartsWith("zxing,",StringComparison.OrdinalIgnoreCase))return null;
            using(var resource=typeof(Island).Assembly.GetManifestResourceStream("zxing.dll"))
            using(var ms=new MemoryStream()){resource.CopyTo(ms);return System.Reflection.Assembly.Load(ms.ToArray());}
        };
        if(args.Length>0&&args[0]=="--activity")return SendActivity(args);
        testMode=args.Contains("--test")||args.Contains("--window-test")||args.Contains("--picker-test");
        bool first;
        using(var gate=new System.Threading.Mutex(true,testMode?"Local\\Nimi.Test":"Local\\Nimi.Desktop",out first)){
            if(!first)return 0;
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            HintTheme(app);
            var n=new Island();
            if(!testMode&&args.Contains("--enable-rich-clips")&&!n.failed){n.data.Rich=true;n.Save();}
            if(args.Contains("--test"))return n.Test();
            if(args.Contains("--picker-test"))n.PickerTest();else if(args.Contains("--window-test"))n.WindowTest(); return app.Run(n);
        }
    }
    Island(){
        newUser=!testMode&&!File.Exists(file);if(!testMode)LoadData();
        Title="Nimi"; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true; Background=Brushes.Transparent; Topmost=true; ShowInTaskbar=false; ShowActivated=false;
        Width=540; Height=48; Position();
        FontFamily=new FontFamily("Segoe UI"); UseLayoutRounding=true;
        var root=new Grid{Height=314,VerticalAlignment=VerticalAlignment.Top}; ThemeScroll(root);Content=root;root.Children.Add(shell);
        mask.Transform=shellDepth;shell.Clip=mask;compact.RenderTransform=compactOffset;page.RenderTransform=pageOffset;var layers=new Grid{Height=222,VerticalAlignment=VerticalAlignment.Top};
        compact.HorizontalAlignment=HorizontalAlignment.Center;compact.Height=36;
        InitPet();compact.Children.Add(compactArt);compact.Children.Add(miniDial);compact.Children.Add(trackClock);compact.Children.Add(summary);MakeMeter();compact.Children.Add(restBadge);
        layers.Children.Add(compact);var outer=new Grid();outer.Children.Add(layers);outer.Children.Add(departingPanel);outer.Children.Add(page);shell.Child=outer;SetupMotion(layers);SetupShake();
        tabDelay.Tick+=delegate{
            var icon=pendingIcon;CancelTab();
            if(icon!=null&&icon.IsVisible&&icon.IsMouseOver)SwitchHoveredTab(pendingTab);
        };
        progressTick.Tick+=delegate{FollowTrack();};hoverFilter.Tick+=delegate{CheckHover();};shell.MouseEnter+=delegate{TrackHover();};
        shell.MouseMove+=delegate{TrackHover();};
        shell.MouseUp+=delegate{TrackHover();};
        shell.MouseLeave+=delegate{if(!testMode)LeaveIsland();};

        shell.PreviewMouseRightButtonDown+=(s,e)=>{if(!expanded&&!peeking&&remaining>0&&!privacy){hoverFilter.Stop();PauseTimer();e.Handled=true;}};
        shell.PreviewMouseLeftButtonDown+=delegate{if(!ShowingUpdate)pinned=true;};
        shell.MouseWheel+=(s,e)=>{if(expanded)e.Handled=true;};
        shell.MouseLeftButtonDown+=delegate{
            if(ShowingUpdate){HidePreview();Preferences(9);}
            else if(!expanded)Open(DefaultTab(),true);
        };
        Deactivated+=delegate{if(!dialog)Collapse();};
        PreviewKeyDown+=(s,e)=>{if(e.Key==Key.OemComma&&Keyboard.Modifiers==ModifierKeys.Control){Preferences();e.Handled=true;}if(e.Key==Key.F1){Open(6,true);Help();e.Handled=true;}PanelKeys(s,e);};
        AllowDrop=true;
        PreviewDragOver+=(s,e)=>{if(shelfDrag){e.Effects=DragDropEffects.Copy;e.Handled=true;return;}if(e.Data.GetDataPresent(DataFormats.FileDrop)){
            if(!expanded||tab!=3)Open(3,false); DragChoices(e.GetPosition(shell).X>=250);e.Effects=DragDropEffects.Copy;e.Handled=true;}};
        DragLeave+=delegate{if(dragSide.HasValue&&!shell.IsMouseOver)Render();};
        Drop+=(s,e)=>{if(shelfDrag&&!privacy){ReorderDrop(e);return;}var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null&&!privacy){bool send=e.GetPosition(shell).X>=250;if(!send)AddFiles(paths);Open(3,true);if(send)SendMenu(paths);}};
        Loaded+=delegate{Start();};
        Closed+=delegate{compactSurface.Stop();petTick.Stop();levels.Stop();hoverFilter.Stop();zoneWatch.Stop();attentionTimer.Stop();ClosePreview();ClearLights();StopMovie();StopLink();StoreFocus();if(folder!=null)folder.Dispose();tick.Stop();if(brightness!=null)brightness.Dispose();if(tray!=null)tray.Dispose();if(progressIcon!=null)progressIcon.Dispose();if(baseIcon!=null)baseIcon.Dispose();SetThreadExecutionState(0x80000000);Save();};
        RestoreFocus();UpdateSummary(); Draw();
    }
    void Position(){Place();}
    void NextDisplay(){
        data.Follow=false;
        var screens=Forms.Screen.AllScreens;
        int idx=Array.FindIndex(screens,s=>s.DeviceName==data.Display||(data.Display==null&&s.Primary));
        data.Display=screens[(idx+1)%screens.Length].DeviceName;Position();Refresh();
    }
    string conflicts="";
    void Start(){
        Position();PreparePreviews();tab=DefaultTab();Render();canResume=true;WarmMotion();
        hwnd=new WindowInteropHelper(this).Handle; HwndSource.FromHwnd(hwnd).AddHook(Hook);HwndSource.FromHwnd(hwnd).CompositionTarget.RenderMode=RenderMode.SoftwareOnly;
        BindKeys();
        SyncClipboardListener();
        tray=new Forms.NotifyIcon{Text="Nimi 0.9.6",Icon=System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName),Visible=true};
        tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)Open(DefaultTab(),true);};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("Open Nimi 0.9.6",null,delegate{Open(DefaultTab(),true);});
        
        menu.Items.Add("Send files…",null,delegate{Open(3,true);PickTransfer();});
        menu.Items.Add("Settings",null,delegate{Preferences();});
        menu.Items.Add("Welcome guide",null,delegate{Welcome();});
        menu.Items.Add("Quit Nimi",null,delegate{Close();});tray.ContextMenuStrip=menu;
        SystemParameters.StaticPropertyChanged+=delegate{Position();};
        if(!testMode){attentionTimer.Tick+=delegate{ObserveDisplay();};attentionTimer.Start();if(newUser)Dispatcher.BeginInvoke(new Action(Welcome));}
        tick.Tick+=delegate{Tick();};tick.Start();CheckVolume();InitMedia();InitHud();StartDevices();BeginWatching();
    }
    IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==0x219){refreshAt=0;metadataDirty=true;}
        if(msg==0x20E&&shell.IsMouseOver)Swipe((short)(w.ToInt64()>>16));if(msg==0x7E||msg==0x2E0)Dispatcher.BeginInvoke(new Action(Position));
        if(msg==0x31D&&clipboardListening&&CaptureEnabled)Capture();
        if(!testMode&&msg==0x312){
            handled=true;
            switch(w.ToInt32()){
            case 1:if(expanded)CloseByButton();else Open(DefaultTab(),true);break;
                case 2:Open(4,true);break;
                case 3:FloatNote();break;
                case 4:TogglePrivacy();break;
                case 5:Undo();break;
            }
        }return IntPtr.Zero;
    }
    void TogglePrivacy(){
        autoPrivate=false;copyRequest++;HidePreview();
        departingPanel.Children.Clear();if(board!=null)board.Close();clipQuery="";offsets[4]=0;privacy=!privacy;verified=false;retryPaths=null;BeginWatching();if(privacy&&noteWindow!=null)noteWindow.Close();
        SyncClipboardListener();
        SetWindowDisplayAffinity(hwnd,privacy?0x11u:0u);
        if(privacy&&tab!=2)tab=6;Render(); UpdateSummary();
    }
    int DefaultTab(){return PreferredTab();}
    IntPtr previous;
    bool reusableMusic;
    void Open(int t,bool pin){
        if(!expanded||tab!=t)GuardEntry();EndShake();hoverOpened=false;SetConcealed(false);if(data.Follow&&!expanded)Place();hoverFilter.Stop();if(!expanded&&GetForegroundWindow()!=hwnd)previous=GetForegroundWindow();
        bool reuse=!expanded&&!pin&&ReadyPanel(t);
        bool switchTab=expanded&&tab!=t;slideDirection=switchTab?Math.Sign(Array.IndexOf(VisibleTabs(),t)-Array.IndexOf(VisibleTabs(),tab)):0;if(switchTab)Depart();expanded=true;pinShown=pinned=pin;tab=privacy&&t!=2?6:t;if(!reuse)Render();else {ResizePanel();if(t==0){Timeline();TitleScroll(true);}if(t==2&&timerLabel!=null)timerLabel.Text=Duration(remaining);}HidePreview();if(switchTab&&!data.Reduce)SlideContent();slideDirection=0;if(pin)Activate();
    }
    void Collapse(){CancelTab();departingPanel.Children.Clear();hoverFilter.Stop();hoverOpened=false;progressTick.Stop();if(data.LockCopies)clipQuery="";ClosePreview();if(!expanded)return;verified=false;StopMovie();StopLink();canResume=!pinShown&&!pinned&&!InSubpanel()&&!privacy&&dragSide==null;if(pinShown||InSubpanel())reusableMusic=false;expanded=pinShown=pinned=false;Keyboard.ClearFocus();Depth(1);Animate();}
    readonly RectangleGeometry mask=new RectangleGeometry();
    readonly TranslateTransform compactOffset=new TranslateTransform(),pageOffset=new TranslateTransform();
    static double Ease(double k){k=Math.Max(0,Math.Min(1,k));return k*k*(3-2*k);}

    TextBlock headerTime;
    void Render(){refreshCopies=null;CancelTab();canResume=false;TitleScroll(false);ClosePreview();if(tab!=4)verified=false;StopMovie();StopLink();pickingAudio=false;reusableMusic=false;showDevices=false;agendaOpen=false;
        if(privacy&&tab!=2)tab=6;page.Children.Clear();body.Children.Clear();
        HeaderBar();ResizePanel();page.Children.Add(body);page.Children.Add(status);
        status.Text="";

        switch(tab){case 0:Music();break;case 1:DayCards();break;case 2:FocusPage();break;case 3:Shelf();break;case 4:Copies();break;case 5:Notes();break;case 6:Settings();break;}
        mainControl=body.Children.Count==0?null:body.Children[0];
    }
    bool dialog;
    void Launch(string path){
        try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
        catch{status.Text="Windows couldn't open this item.";}
    }
}



