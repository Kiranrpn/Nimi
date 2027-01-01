using StackPanel=System.Windows.Controls.StackPanel;
using Border=System.Windows.Controls.Border;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
partial class Island {

    static void CheckHoverHints(DependencyObject node){
        var element=node as FrameworkElement;
        if(element!=null&&element.ToolTip!=null){
            var b=element as Border;
            if(b==null||!(b.Child is System.Windows.Controls.TextBlock)||System.Windows.Controls.ToolTipService.GetInitialShowDelay(b)<900)
                throw new Exception("Unexpected hover preview on "+element.GetType().Name);
        }
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)CheckHoverHints(VisualTreeHelper.GetChild(node,i));
    }
    void CheckTools(FrameworkElement root,string path,StackPanel row,string expected){
        CheckHoverHints(page);
        var actions=(StackPanel)row.Children[row.Children.Count-1];
        if(actions.IsHitTestVisible||actions.Opacity!=0)throw new Exception("Actions visible at rest");
        bool reduce=data.Reduce;data.Reduce=true;
        FrameworkElement content=row.Children[0] is System.Windows.Controls.Grid?(FrameworkElement)((System.Windows.Controls.Grid)row.Children[0]).Children[0]:(FrameworkElement)((StackPanel)row.Children[1]).Children[0];
        double width=content.Width;
        row.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=MouseEnterEvent});
        string names="";
        foreach(Border button in actions.Children)names+=(names==""?"":"|")+button.ToolTip;
        if(content.Width>=width||names!=expected||!actions.IsHitTestVisible||actions.Opacity!=1)throw new Exception("Hover controls: "+names);
        RenderPreview(root,path);
        if(row.Children.Count==4&&Math.Abs(((Border)row.Children[2]).TranslatePoint(new Point(),row).X)>1)throw new Exception("Shelf row shifted on hover");
        row.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=MouseLeaveEvent});
        if(content.Width!=width||actions.IsHitTestVisible||actions.Opacity!=0)throw new Exception("Actions stayed visible");
        data.Reduce=reduce;
    }
    void ShelfDropTest(string path){
        var original=data.Files;data.Files=new System.Collections.Generic.List<string>();
        string folder=Path.Combine(path,"ShelfTest-"+Guid.NewGuid().ToString("N"));
        string dest=Path.Combine(folder,"dest");
        Directory.CreateDirectory(dest);
        string source=Path.Combine(folder,"demo.txt"),existing=Path.Combine(dest,"demo.txt");
        string moved=null,copied=null,sibling=null;
        try{
            File.WriteAllText(source,"shelf demo");File.WriteAllText(existing,"existing");
            data.Files.Add(source);
            if(data.KeepDropped||data.CopyDrops||PlaceFile(source,Path.Combine(folder,"missing"),false)!=null)throw new Exception("Shelf defaults or invalid destination");
            var same=PlaceFile(source,folder,false);sibling=same.path;
            if(same.moved||sibling==source||!File.Exists(source)||File.ReadAllText(sibling)!="shelf demo")throw new Exception("Same directory");
            ApplyDrop(new[]{same});if(data.Files.Count!=0)throw new Exception("Remove copy");
            data.Files.Add(source);var copy=PlaceFile(source,dest,true);copied=copy.path;
            if(copy.moved||!File.Exists(source)||File.ReadAllText(copied)!="shelf demo")throw new Exception("Always copy");
            data.KeepDropped=true;ApplyDrop(new[]{copy});if(data.Files[0]!=source)throw new Exception("Keep copy");
            var move=PlaceFile(source,dest,false);moved=move.path;
            if(!move.moved||File.Exists(source)||File.ReadAllText(moved)!="shelf demo"||File.ReadAllText(existing)!="existing")throw new Exception("Move with collision");
            ApplyDrop(new[]{move});if(data.Files[0]!=moved)throw new Exception("Follow moved file");
            data.KeepDropped=false;ApplyDrop(new[]{new ShelfResult{source=moved,path=moved}});
            if(data.Files.Count!=0||!File.Exists(moved))throw new Exception("App drop");
        }finally{
            data.Files=original;data.KeepDropped=false;
            foreach(var f in new[]{source,existing,moved,copied,sibling})if(f!=null&&File.Exists(f))File.Delete(f);
            Directory.Delete(dest);Directory.Delete(folder);
        }
    }
    void PickerTest(){
        data=new Saved{Hover=false};
        Loaded+=async delegate{
            string path=AppDomain.CurrentDomain.BaseDirectory;
            try{
                var sample=Path.Combine(path,"Nimi share check.txt");
                File.WriteAllText(sample,"Local Nimi picker test. No recipient selected.");
                Open(3,true);SendMenu(new[]{sample});
                await System.Threading.Tasks.Task.Delay(900);
                bool shown=await StartPicker(new[]{sample});
                File.WriteAllText(path+"picker-test.txt","Picker visible: "+shown+"; retry available: "+HasRetry());
            }catch(Exception ex){File.WriteAllText(path+"picker-test.txt",ex.Message);}
            finally{Close();}
        };
    }
    void WindowTest(){
        data=new Saved{Hover=false};testMode=true;running=false;remaining=0;
        Loaded+=async delegate{
            string log=AppDomain.CurrentDomain.BaseDirectory+"window-test.txt";
            try{
                int opening=0,closing=0;double first=0,last=0,gap=0;
                EventHandler sample=delegate{
                    if(mask.Rect.Width<=222.278||mask.Rect.Width>=499.722)return;
                    if(expanded)opening++;else closing++;
                    double ms=clock.Elapsed.TotalMilliseconds;
                    if(first==0)first=ms;
                    if(last>0)gap=Math.Max(gap,ms-last);
                    last=ms;
                };
                await System.Threading.Tasks.Task.Delay(1200);
                var timing=new System.Text.StringBuilder();
                if(Height!=48||shell.ActualHeight<299)throw new Exception("Resting surface layout");
                for(int cycle=0;cycle<3;cycle++){
                opening=closing=0;first=last=gap=0;
                CompositionTarget.Rendering+=sample;
                Open(0,false);
                if(mask.Rect.Width>224)throw new Exception("First frame opening jump "+mask.Rect.Width);
                await System.Threading.Tasks.Task.Delay(690);
                if(mask.Rect.Width!=500||ActualHeight<313)throw new Exception("Did not expand "+mask.Rect.Width);
                if(cycle==0)timing.AppendLine("Compact window and full expansion verified.");
                double duration=last-first;first=last=0;Collapse();
                if(mask.Rect.Width<498)throw new Exception("First frame closing jump "+mask.Rect.Width);
                await System.Threading.Tasks.Task.Delay(690);
                if(mask.Rect.Width!=222)throw new Exception("Did not collapse "+mask.Rect.Width);
                CompositionTarget.Rendering-=sample;
                if(opening<4||closing<4)throw new Exception("Insufficient frames");
                timing.AppendLine(string.Format("Open {0} samples over {1:F0}ms, close {2} over {4:F0}ms, max gap {3:F1}ms",opening,duration,closing,gap,last-first));
                }
                if((GetStyle(hwnd,-20)&0x40080)!=0x80)throw new Exception("Alt+Tab styles");
                Open(0,false);await System.Threading.Tasks.Task.Delay(94);
                double opacity=page.Opacity,width=mask.Rect.Width;
                Collapse();
                if(Math.Abs(page.Opacity-opacity)>.02||Math.Abs(mask.Rect.Width-width)>1)throw new Exception("Reversal jump");
                await System.Threading.Tasks.Task.Delay(650);
                timing.AppendLine("Mid-open reversal preserved opacity and width.");
                Hud("Volume",25);Hud("Muted",-1);if(hudIcon.Text!="\uE74F")throw new Exception("Mute icon");
                Hud("Brightness",48);if(hudIcon.Text!="\uE706")throw new Exception("Sun icon");
                await System.Threading.Tasks.Task.Delay(550);
                double hudWidth=mask.Rect.Width;
                Glance("Device","Connected",null,"\uE702",65);
                if(Math.Abs(mask.Rect.Width-hudWidth)>1)throw new Exception("Notification resize jump");
                await System.Threading.Tasks.Task.Delay(330);
                if(mask.Rect.Width<345)throw new Exception("Notification expansion");
                Glance("Second","Queued");
                if(queue.Count!=1)throw new Exception("Notification queue");
                timing.AppendLine("HUD icon updates, queued alerts and continuous alert resize passed.");
                HidePreview();await System.Threading.Tasks.Task.Delay(590);
                Glance("Preview","Testing",null,"\uE702",75);await System.Threading.Tasks.Task.Delay(550);
                if(mask.Rect.Width<340)throw new Exception("Preview width");
                Open(2,false);await System.Threading.Tasks.Task.Delay(100);Collapse();
                await System.Threading.Tasks.Task.Delay(820);
                if(mask.Rect.Width!=222||animating)throw new Exception("Interrupted transition");
                GuardEntry();
                if(TabWait(tabAnchor,entryTime+900)!=-1||TabWait(tabAnchor+new Vector(13,0),entryTime+100)!=280||TabWait(tabAnchor,entryTime+1000)!=155)throw new Exception("Tab entry guard");
                timing.AppendLine("Stationary pointer, initial grace and tab dwell passed.");
                data.Hover=true;QueueHover();LeaveIsland();
                await System.Threading.Tasks.Task.Delay(75);
                if(expanded||hoverFilter.IsEnabled)throw new Exception("Pass-through opened");
                waitForExit=true;QueueHover();
                if(hoverFilter.IsEnabled)throw new Exception("Dismissal ignored");
                LeaveIsland();
                for(int attempt=0;attempt<2;attempt++){
                    appMode=attempt+1;QueueHover();CheckHover();
                    if(expanded||hoverFilter.IsEnabled)throw new Exception("App rule ignored");
                    appMode=0;
                    double start=clock.Elapsed.TotalMilliseconds;
                    QueueHover();QueueHover();
                    while(!expanded&&clock.Elapsed.TotalMilliseconds-start<500)await System.Threading.Tasks.Task.Delay(5);
                    if(!expanded)throw new Exception("No hover response");
                    timing.AppendLine("Hover filter fired at "+(filterFired-start).ToString("F0")+" ms, open prepared at "+(openPrepared-start).ToString("F0")+" ms");
                    await System.Threading.Tasks.Task.Delay(70);LeaveIsland();
                    if(expanded)throw new Exception("Delayed exit");
                }
                await System.Threading.Tasks.Task.Delay(650);
                timing.AppendLine("Dismissal, blocked hover retry, fast crossing, immediate exit and quick re-entry passed.");
                data.Hover=true;data.HoverPeek=true;HoverIn();await System.Threading.Tasks.Task.Delay(580);
                QueueHover();
                if(expanded||hoverFilter.IsEnabled||mask.Rect.Width<340)throw new Exception("Hover peek");
                data.Hover=false;HidePreview();await System.Threading.Tasks.Task.Delay(620);
                data.Reduce=true;Open(2,false);await System.Threading.Tasks.Task.Delay(90);
                if(mask.Rect.Width!=500)throw new Exception("Reduced motion");
                Collapse();await System.Threading.Tasks.Task.Delay(90);
                if(mask.Rect.Width!=222)throw new Exception("Reduced collapse");
                data.Hover=true;data.HoverPeek=false;
                Peek("Upcoming meeting");CheckHover();
                if(!expanded||peeking||dismiss.IsEnabled)throw new Exception("Meeting hover");
                SwitchHoveredTab(3);if(tab!=3||pinned||!hoverOpened)throw new Exception("Shelf hover");
                SwitchHoveredTab(4);if(tab!=4||data.LastTab!=4||pinned)throw new Exception("Clipboard hover");
                data.ClickTabs=true;SwitchHoveredTab(5);if(tab!=4)throw new Exception("Click-only tabs");
                data.ClickTabs=false;data.OpenMode=LastClickedMode;
                SelectTab(3);SwitchHoveredTab(4);
                if(tab!=4||DefaultTab()!=3||data.LastTab!=4)throw new Exception("Hover overwrote intentional selection");
                SelectTab(4);SwitchHoveredTab(5);
                if(DefaultTab()!=4)throw new Exception("Click on preview not remembered");
                for(int i=0;i<6;i++){data.OpenMode=i+2;if(DefaultTab()!=i)throw new Exception("Fixed tab");}
                data.OpenMode=0;if(DefaultTab()!=5)throw new Exception("Last used tab");
                timing.AppendLine("Last clicked, preview click, all fixed tabs and last used passed.");
                Collapse();AlarmActions("Example");CheckHover();
                if(!expanded||peeking||banner.IsHitTestVisible)throw new Exception("Alarm hover");
                Collapse();data.LastTab=1;
                timing.AppendLine("Meeting and alarm hover, Shelf, Clipboard and click-only tabs passed.");
                data.Reduce=false;timing.AppendLine("First-frame bounds, hover peek and reduced motion passed.");
                var detector=new ShakeDetector();
                if(detector.Move(10,0)||detector.Move(80,90)||detector.Move(30,200)||!detector.Move(75,320))throw new Exception("Shake detection");
                detector.Reset();
                if(detector.Move(12,0)||detector.Move(100,230)||detector.Move(30,470)||detector.Move(100,740))throw new Exception("Slow shake false positive");
                detector.Reset();
                for(int j=0;j<40;j++)if(detector.Move(j%2*12,j*10))throw new Exception("Jitter false positive");
                data.Hover=true;data.HoverPeek=false;HoverIn();await System.Threading.Tasks.Task.Delay(580);
                if(!hoverOpened)throw new Exception("Hover activation");
                HideForPointer();await System.Threading.Tasks.Task.Delay(605);
                CheckZone(new Point(hiddenZone.Right-8,hiddenZone.Bottom-8));HoverIn();Hud("Volume",55);
                if(!shaken||!suppressed||expanded||peeking||Opacity>.01||IsHitTestVisible||(GetStyle(hwnd,-20)&0x20)==0)throw new Exception("Click-through zone");
                CheckZone(new Point(hiddenZone.Right+1,hiddenZone.Bottom));
                if(shaken||suppressed||!IsHitTestVisible||(GetStyle(hwnd,-20)&0x20)!=0)throw new Exception("Zone exit");
                data.Hover=false;timing.AppendLine("Shake, jitter, slow motion, click-through style, suppression and exit passed.");
                foreach(int size in new[]{1,2,0}){
                    data.IslandSize=size;UpdateSummary();Draw();
                    if(mask.Rect.Width!=RestWidth)throw new Exception("Compact geometry");
                    data.LastTab=5;data.Hover=true;HoverIn();await System.Threading.Tasks.Task.Delay(615);
                    if(tab!=5||mask.Rect.Width!=500||shellDepth.ScaleY<1.3)throw new Exception("Expanded Notes geometry");
                    Collapse();await System.Threading.Tasks.Task.Delay(605);
                    if(mask.Rect.Width!=RestWidth)throw new Exception("Close size "+size+" actual "+mask.Rect.Width+" peeking "+peeking+" animating "+animating+" expanded "+expanded);
                }
                Open(4,true);if(data.LastTab!=5)throw new Exception("Temporary shortcut replaced tab");
                OpenBoard();await System.Threading.Tasks.Task.Delay(200);
                if(board==null||!board.IsVisible)throw new Exception("Floating copies");
                TogglePrivacy();if(board!=null)throw new Exception("Clipboard privacy");TogglePrivacy();
                data.LockCopies=true;OpenBoard();if(board!=null)throw new Exception("Clipboard lock");
                data.LockCopies=false;
                Open(1,false);if(body.Height>=134)throw new Exception("Idle agenda size");
                AlarmEditor();if(body.Height<134)throw new Exception("Detail view layout");Collapse();
                data.Hover=false;timing.AppendLine("All compact sizes, last-tab hover and taller Notes passed.");
                await System.Threading.Tasks.Task.Delay(610);
                Open(0,false);await System.Threading.Tasks.Task.Delay(620);
                Open(1,false);if(departingPanel.Children.Count!=1)throw new Exception("Outgoing panel");
                await System.Threading.Tasks.Task.Delay(290);
                if(departingPanel.Children.Count!=0)throw new Exception("Transition cleanup");
                Open(3,false);await System.Threading.Tasks.Task.Delay(280);
                Collapse();await System.Threading.Tasks.Task.Delay(610);
                timing.AppendLine("Two-way tab transition and cleanup passed.");
                Preferences(1);
                await System.Threading.Tasks.Task.Delay(200);
                if(preferences==null||!preferences.IsVisible||prefScroll.ScrollableHeight<=0)throw new Exception("Appearance layout");
                prefScroll.ScrollToEnd();await System.Threading.Tasks.Task.Delay(100);var combo=toggles["Edge light"];
                if(!combo.IsVisible)throw new Exception("Last appearance control clipped");
                ShowCategory(9);
                if(!toggles.ContainsKey("Automatic checks")||!toggles.ContainsKey("Island notifications"))throw new Exception("Update controls missing");
                ShowCategory(4);preferences.Close();
                ShowUpdateAlert("v1.0.0");
                QueueHover();
                if(!ShowingUpdate||hoverFilter.IsEnabled||!banner.IsHitTestVisible||data.NotifiedRelease!="v1.0.0")throw new Exception("Release banner");
                HidePreview();timing.AppendLine("About controls and release banner passed.");
                Welcome();await System.Threading.Tasks.Task.Delay(220);
                if(guide==null||!guide.IsVisible)throw new Exception("Welcome window");
                guide.Close();timing.AppendLine("Settings and Welcome opened and closed.");
                FloatNote();
                await System.Threading.Tasks.Task.Delay(200);
                if(noteWindow==null||(GetStyle(new System.Windows.Interop.WindowInteropHelper(noteWindow).Handle,-20)&0x40080)!=0x80)throw new Exception("Note Alt+Tab");
                floatingText.Text="sample";Open(5,false);
                if(noteWindow==null||noteEditor.Text!="sample")throw new Exception("Floating note lost");
                noteEditor.Text="new";if(floatingText.Text!="new")throw new Exception("Note sync");
                data.TaskPinned=true;DeleteNote();
                if(data.TaskPinned||floatingText.Text!=""||noteEditor.Text!=""||restoreNoteButton.Visibility!=Visibility.Visible)throw new Exception("Delete note");
                floatingText.Text="replacement";Undo();
                if(floatingText.Text!="new"||noteEditor.Text!="new"||!data.TaskPinned||data.Notebook[0]!="replacement")throw new Exception("Restore note");
                timing.AppendLine("Delete, unpin, floating editor and Undo preserving replacement passed.");
                Collapse();timing.AppendLine("Clipboard privacy, temporary shortcuts and two-way notes passed.");
                bool previewed=ShowPreview(new System.Windows.Interop.WindowInteropHelper(noteWindow).Handle);
                await System.Threading.Tasks.Task.Delay(200);
                ClosePreview();noteWindow.Close();
                timing.AppendLine("Live thumbnail registration: "+previewed);
                var groups=await System.Threading.Tasks.Task.Run(()=>WindowsList());
                total=1500;remaining=750;TrayProgress();remaining=total=0;TrayProgress();
                string soundTest;
                try{soundTest=Outputs().Count+" available";}catch(Exception ex){soundTest=ex.Message;}
                timing.AppendLine("Windows notification count: "+await ReadSystemCount(false));
                string hello;
                try{var factory=Hello();hello=(await Result(Windows.Security.Credentials.UI.UserConsentVerifier.CheckAvailabilityAsync())).ToString();GC.KeepAlive(factory);}catch(Exception ex){hello=ex.Message;}
                string radio=await RadioStatus();
                string quick;
                try{quick=QuickShare(new[]{System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"view0.png")},false);}
                catch(Exception error){quick=error.Message;}
                string transferResult="Ready";
                try{ConnectShare();}catch(Exception ex){transferResult=ex.ToString();}
                if(cover!=null&&!privacy){
                    Open(0,false);await System.Threading.Tasks.Task.Delay(620);
                    if(cover!=null&&(currentArtwork==null||!currentArtwork.IsVisible||!(currentArtwork.Background is ImageBrush)||((ImageBrush)currentArtwork.Background).ImageSource!=cover))throw new Exception("Decoded cover missing from player");
                    if(cover!=null)timing.AppendLine("Live artwork bound in expanded player.");
                    Collapse();
                }
                string windowsMedia=manager==null?"Unavailable":manager.GetSessions().Count.ToString()+" sessions, cover: "+artworkStatus+", Vivaldi: "+((lastPlayer??"").IndexOf("vivaldi",StringComparison.OrdinalIgnoreCase)>=0);
                if(opening<4||closing<4)throw new Exception("Insufficient animation frames "+opening+"/"+closing);
                File.WriteAllText(log,timing.ToString()+"Shortcut conflicts ["+conflicts+"]"+"\nIsland and note tool windows, preview and reversal passed. Windows found: "+groups.Count+". "+deviceStatus+"\nWindows Hello: "+hello+"\n"+radio+"\nOutputs: "+soundTest+"\nAndroid picker: "+quick+"\nShare: "+transferResult+"\nMedia: "+windowsMedia+"\nMeter: "+(meter!=null));
            }catch(Exception e){File.WriteAllText(log,e.ToString());Environment.ExitCode=1;}
            finally{Close();}
        };
    }
    static void LinkTest(string sample,byte[] bytes){
        using(var server=new LocalLink(sample,System.Net.IPAddress.Loopback))
        using(var web=new System.Net.WebClient{Proxy=null}){
            using(var stream=new MemoryStream(Qr(server.Url)))
            using(var bitmap=new System.Drawing.Bitmap(stream)){
                var result=new ZXing.BarcodeReader().Decode(bitmap);
                if(result==null||result.Text!=server.Url)throw new Exception("Decode failed");
            }
            try{web.DownloadData(server.Url+"bad");throw new Exception("Invalid token accepted");}
            catch(System.Net.WebException e){if(e.Status!=System.Net.WebExceptionStatus.ProtocolError)throw;}
            var file=web.DownloadData(server.Url);
            if(!System.Linq.Enumerable.SequenceEqual(file,bytes))throw new Exception("Download mismatch");
            try{web.DownloadData(server.Url);throw new Exception("Reused link");}catch(System.Net.WebException){}
        }
    }
    static void RenderPreview(FrameworkElement view,string file){
        view.Measure(new Size(view.Width,view.Height));view.Arrange(new Rect(0,0,view.Width,view.Height));view.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)view.Width,(int)view.Height,96,96,PixelFormats.Pbgra32);bmp.Render(view);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(file))encoder.Save(f);
    }
    int Test(){
        string path=AppDomain.CurrentDomain.BaseDirectory;
        try{
            testMode=true;data=new Saved();
            data.Note="Write a note here";
            data.Clips.Add(new Clip{Text="A clipboard item",Time=DateTime.UtcNow});
            data.Files.Add("Example.pdf");
            var root=(FrameworkElement)Content;
            CheckVolume(); var report="Testing Nimi\nAudio endpoint connected: "+(volume!=null)+"\n";
            CheckReleasePolicy();report+="Stable GitHub release policy and retry scheduling passed\n";
            if(data.Capture||clipboardListening)throw new Exception("Clipboard should start disabled");
            int generationBefore=captureGeneration;
            SyncClipboardListener();
            if(captureGeneration==generationBefore||clipboardListening)throw new Exception("Clipboard cancellation");
            report+="Clipboard history defaults and cancellation passed\n";
            var frame=new DispatcherFrame();
            Dispatcher.BeginInvoke(new Action(async delegate{
                try{manager=await Result(Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync());report+="Media API connected\n";}
                catch(Exception err){report+=err.ToString()+"\n";}
                finally{frame.Continue=false;}
            }));
            Dispatcher.PushFrame(frame);
            var epoch=DateTime.Today.AddHours(8);
            DateTime when;if(!AlarmTime("7:30 tomorrow",epoch,out when)||when!=epoch.Date.AddDays(1).AddHours(7.5)||AlarmTime("27:90",epoch,out when))throw new Exception("Alarm text");
            report+="Relative alarm time passed\n";
            data.Alarm=epoch;MigrateAlarm();MigrateAlarm();
            data.Alarms.Add(new AlarmItem{Name="Breakfast",Due=epoch,Daily=true});
            if(TakeDue(epoch).Count!=2||data.Alarms.Count!=1||data.Alarm!=epoch.AddDays(1))throw new Exception("Alarm migration or recurrence");
            report+="Alarm migration, simultaneous alerts and daily rollover passed\n";
            foreach(int hz in new[]{60,90,120,144,165,240}){
                double p=0,speed=0;
                for(int k=0;k<hz;k++){Spring(ref p,ref speed,1,1.0/hz,18.2,.89);if(p<0||p>1.005)throw new Exception("Unbounded spring");}
                if(p!=1)throw new Exception("Spring settling");
                for(int k=0;k<hz;k++)Spring(ref p,ref speed,0,1.0/hz,19.8,.918);
                if(p!=0)throw new Exception("Spring close");
            }
            report+="Simulated spring steps at 60, 90, 120, 144, 165 and 240 Hz passed\n";
            foreach(int style in new[]{0,1,2})foreach(bool active in new[]{false,true})foreach(double fraction in new[]{0.0,.5,1.0}){
                data.Style=style;playing=active;x=fraction;Draw();
                if(shell.Background!=Brushes.Black)throw new Exception("Island background");
            }
            data.Style=0;playing=false;x=0;Draw();
            report+="Opaque black background for all styles and playback states passed\n";
            root.Width=540;root.Height=314;data.Twelve=true;playing=true;title="Sample track with a longer name";UpdateSummary();Draw();
            if(trackClock.Visibility!=Visibility.Visible||summary.Text!=title)throw new Exception("Playback clock");
            RenderPreview(root,path+"song-clock.png");
            playing=false;title="";data.Twelve=false;audibleUntil=0;
            RememberAlert("Example");
            for(int kind=1;kind<=3;kind++){
                data.RestIndicator=kind;audibleUntil=0;UpdateSummary();Draw();
                if(compactMeter.Visibility==Visibility.Visible||(restBadge.Visibility==Visibility.Visible)!=(kind!=3))throw new Exception("Rest indicator");
                RenderPreview(root,path+"rest"+kind+".png");
            }
            report+=LayoutCheck(root,path);
            audibleUntil=0;systemAlerts=109;data.RestIndicator=2;UpdateSummary();
            if(AlertCount!=109+unreadAlerts||restBadge.Visibility!=Visibility.Visible)throw new Exception("Combined badge");
            RecentAlerts();if(AlertCount!=109)throw new Exception("Clearing local alerts removed Windows count");
            systemAlerts=-1;data.RestIndicator=0;UpdateSummary();report+="Playback clock and resting indicator choices passed\n";
            data.LastTab=3;
            if(DefaultTab()!=3||json.Deserialize<Saved>(json.Serialize(data)).LastTab!=3||json.Deserialize<Saved>("{}").LastTab!=1)throw new Exception("Default tab persistence");
            data.HiddenTabs=8;if(DefaultTab()==3)throw new Exception("Hidden tab");
            data.HiddenTabs=0;data.HideName=true;
            if(SummaryLine().Contains("Nimi"))throw new Exception("Hidden name");
            data.HideName=false;
            foreach(int size in new[]{1,2,0}){
                data.IslandSize=size;UpdateSummary();Draw();
                root.Width=540;root.Height=314;
                RenderPreview(root,path+"compact"+size+".png");
            }
            expanded=true;tab=3;x=1;data.Files.Add("photo.jpg");data.Files.Add("Notes.txt");data.Files.Add("Music.mp3");
            Render();Draw();RenderPreview(root,path+"fan.png");
            var addButton=(Border)((StackPanel)body.Children[0]).Children[0];
            data.Reduce=true;
            addButton.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=MouseEnterEvent});
            if(addButton.Width<75)throw new Exception("Toolbar label missing");
            RenderPreview(root,path+"toolbar.png");
            addButton.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){RoutedEvent=MouseLeaveEvent});
            data.Reduce=false;
            if(addButton.Width!=32)throw new Exception("Toolbar not compact");
            if(ListExtra(1)>=ListExtra(3)||ListExtra(100)!=72)throw new Exception("Adaptive height");
            if(!new Saved().Rich||json.Deserialize<Saved>("{\"Rich\":false}").Rich)throw new Exception("Rich defaults");
            byte[] raw=new byte[1920*1080*3];new Random(81).NextBytes(raw);
            var big=BitmapSource.Create(1920,1080,96,96,PixelFormats.Bgr24,null,raw,1920*3);big.Freeze();
            var check=SaveImage(big,ImageFolder);if(check==null||check.Bytes<2000000||check.Png.Length>40000)throw new Exception("Large clip");
            var full=FullImage(json.Deserialize<Clip>(json.Serialize(check)),ImageFolder,0);
            byte[] restoredPixels=new byte[raw.Length];
            new FormatConvertedBitmap(full,PixelFormats.Bgr24,null,0).CopyPixels(restoredPixels,1920*3,0);
            if(!System.Linq.Enumerable.SequenceEqual(raw,restoredPixels))throw new Exception("Image pixels");
            report+="Rich image round trip "+check.Bytes+" bytes, pixels match\n";
            var sampleClip=SaveImage(Picture(File.ReadAllBytes(path+"fan.png"),0),ImageFolder);
            sampleClip.Time=DateTime.UtcNow;data.Sources=true;sampleClip.App="SnippingTool";sampleClip.ContextApp="Example";
            if(!MatchesClip(sampleClip,"Example")||!ClipOrigin(sampleClip).Contains("Snipping Tool"))throw new Exception("Image attribution");
            var sampleFiles=new Clip{Text="Plan.pdf\nNotes.txt",Paths=new[]{"Plan.pdf","Notes.txt"},Time=DateTime.UtcNow};
            data.Clips.Insert(0,sampleFiles);data.Clips.Insert(0,sampleClip);
            tab=4;Render();Draw();RenderPreview(root,path+"rich.png");
            var results=(StackPanel)((System.Windows.Controls.ScrollViewer)body.Children[1]).Content;
            CheckTools(root,path+"copies-hover.png",(StackPanel)results.Children[0],"View|Pin|Copy|Remove from history");
            data.HideHeaderBattery=data.HideHeaderClock=true;Render();Draw();RenderPreview(root,path+"clean-header.png");
            data.HideHeaderBattery=data.HideHeaderClock=false;
            RemoveClip(sampleClip);sweepNeeded=true;SweepImages();
            if(!File.Exists(BlobPath(ImageFolder,sampleClip.Blob))||File.Exists(BlobPath(ImageFolder,check.Blob)))throw new Exception("Image cleanup");
            undo=null;sweepNeeded=true;SweepImages();data.Clips.Remove(sampleFiles);
            if(File.Exists(BlobPath(ImageFolder,sampleClip.Blob)))throw new Exception("Stale image");
            tab=3;Render();Draw();
            CheckTools(root,path+"shelf-hover.png",(StackPanel)shelfList.Children[0],"View|Send|Open|Copy|Remove from Shelf only");
            report+="Clipboard and Shelf hover hints and actions passed\n";
            if(fileFan.Children.Count!=4)throw new Exception("File stack count");
            data.Files.RemoveRange(1,3);expanded=false;x=0;Draw();
            data.Files.Add("other.txt");data.Files.Add("third.txt");SelectFile("Example.pdf",System.Windows.Input.ModifierKeys.None);
            SelectFile("third.txt",System.Windows.Input.ModifierKeys.Shift);if(chosen.Count!=3)throw new Exception("Shelf range");
            SelectFile("other.txt",System.Windows.Input.ModifierKeys.Control);if(chosen.Count!=2)throw new Exception("Shelf toggle");
            MoveFiles(3);
            if(data.Files[0]!="other.txt")throw new Exception("Selection order");
            chosen.Clear();data.Files.Clear();data.Files.Add("Example.pdf");
            expanded=true;tab=3;ClearShelf();if(data.Files.Count!=0)throw new Exception("Clear shelf");
            Undo();expanded=false;x=0;Draw();if(data.Files.Count!=1)throw new Exception("Restore shelf");
            if(hoverFilter.Interval.TotalMilliseconds!=32)throw new Exception("Hover delay changed");
            ShelfDropTest(path);report+="Shelf move, copy, collision, app acceptance and keep checks passed\n";
            report+="Reorder, clear and restore passed\n";
            report+="Compact sizes, hidden name and last tab persistence passed\n";
            for(int i=-1;i<19;i++){
                if(i>=0){expanded=true;x=1;tab=Math.Min(i,6);Render();if(i==7)Extras();if(i==8)Options();if(i==9)UndoPage();
                    if(i==17){tab=1;Render();AlarmEditor();}if(i==18){tab=1;Render();RememberAlert("Focus complete");RecentAlerts();}if(i==11)SendMenu(new[]{path+"view0.png"});if(i==12)DragChoices(true);if(i==13)Help();if(i==14){tab=4;Render();}if(i==16)CalendarSetup();if(i==15){tab=4;data.LockCopies=true;Render();}
                    if(i==10){
                        data.Events.Add(new Meeting{Name="Example meeting",Start=DateTime.Now.AddMinutes(10),End=DateTime.Now.AddMinutes(30),Url="https://meet.google.com/"});
                        live=new LiveItem{Title="Delivery arriving",End=DateTime.UtcNow.AddMinutes(4)};tab=1;Render();activityTime.Text="04:00";
                    }Draw();}
                root.Measure(new Size(540,314));root.Arrange(new Rect(0,0,540,314));root.UpdateLayout();
                var bmp=new RenderTargetBitmap(540,314,96,96,PixelFormats.Pbgra32);bmp.Render(root);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
                using(var f=File.Create(path+"view"+i+".png"))encoder.Save(f);
                report+="Rendered "+i+"\n";
            }
            TrackName("Nimi test — a deliberately long track name that should move across the entire player");
            if(titleOverflow<30)throw new Exception("Title measurement");
            expanded=true;tab=0;reusableMusic=true;TitleScroll(true);
            if(!titleMotion.HasAnimatedProperties)throw new Exception("Title scroll");
            TitleScroll(false);data.Reduce=true;TitleScroll(true);
            if(titleMotion.HasAnimatedProperties)throw new Exception("Reduced title motion");
            data.Reduce=false;reusableMusic=false;report+="Long title animation and reduced motion passed\n";
            var prefs=PreferenceView();
            for(int i=0;i<10;i++){ShowCategory(i,false);RenderPreview(prefs,path+"settings"+i+".png");}
            var welcome=GuideView();stage.BeginAnimation(OpacityProperty,null);stage.RenderTransform=Transform.Identity;
            for(int i=0;i<3;i++){GuidePage(i,false);RenderPreview(welcome,path+"guide"+i+".png");}
            if(Priority(true,true,true,false,true,true,false)!=1||Priority(false,true,false,false,true,true,false)!=2||Priority(false,false,false,false,false,true,false)!=5)throw new Exception("Smart order");
            report+="Smart order and thirteen settings/guide pages passed\n";
            data.Twelve=true;
            if(ClockText(DateTime.Today)!="12:00 AM"||ClockText(DateTime.Today.AddHours(12))!="12:00 PM")throw new Exception("AM/PM");
            data.Twelve=false;if(ClockText(DateTime.Today)!="00:00")throw new Exception("24h");
            playing=false;Sample(.75,10);if(bars[6].ScaleY<.3||largeBars[6].ScaleY<.3)throw new Exception("Meter");
            Sample(0,11);if(bars[6].ScaleY>.15)throw new Exception("Silence");report+="Clock and meter passed\n";
            var png=File.ReadAllBytes(path+"view0.png");
            expanded=true;tab=3;Render();SendMenu(new[]{path+"view0.png"});
            var choices=(System.Windows.Controls.Panel)body.Children[1];
            choices.Children[2].RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
            if(link==null||link.Finished||!(((System.Windows.Controls.Panel)body.Children[0]).Children[0] is System.Windows.Controls.Image))throw new Exception("QR needs another click");
            expanded=true;x=1;Draw();if(CanHoverTab(0)||CanHoverTab(4))throw new Exception("QR hover guard");RenderPreview(root,path+"qr.png");
            Render();if(link!=null||linkTimer.IsEnabled)throw new Exception("Stop left a QR listener");
            report+="One-click QR panel and Stop passed\n";
            LinkTest(path+"view0.png",png);report+="QR decoded, invalid token rejected, byte comparison and closed listener passed\n";
            if(!Excluded("Bitwarden")||!Excluded("1Password")||Excluded("notepad"))throw new Exception("Exclusions");
            const string privateFeed="https://calendar.google.com/calendar/ical/example/private-test/basic.ics";
            if(!ContainsFeedAddress("Calendar: "+privateFeed+"\n")||SourceUrl("SourceURL:"+privateFeed)!=null)throw new Exception("Feed privacy");
            if(SourceUrl("Version:1.0\r\nSourceURL:https://example.org/page?tag=4#bookmark\r\n")!="https://example.org/page")throw new Exception("Source URL");
            if(!LocalLink.ValidRequest("GET /abc HTTP/1.1\r\n\r\n","abc")||
                LocalLink.ValidRequest("GET /abc HTTP/1.1extra\r\n\r\n","abc")||
                LocalLink.ValidRequest("GET /xyz HTTP/1.1\r\n\r\n","abc"))throw new Exception("Transfer request validation");
            bool rejected=false;
            try{Meeting.Read("BEGIN:VEVENT\r\nDTSTART:20300101");}catch(InvalidDataException){rejected=true;}
            if(!rejected)throw new Exception("Incomplete calendar accepted");
            report+="Calendar bounds, feed privacy and transfer request checks passed\n";
            data.NoteCaret=4;data.NoteOffset=19;data.NoteImage=Convert.ToBase64String(png);SaveCurrentNote();
            var saved=json.Deserialize<Saved>(json.Serialize(data));
            if(saved.Carets[0]!=4||saved.Scrolls[0]!=19||saved.NoteImages.Count!=1||saved.NoteImages[0]!=data.NoteImage||saved.Notebook[0]!=data.Note)throw new Exception("Image persistence");
            string savedImage=data.NoteImage;DeleteNote();if(data.NoteImage!=null)throw new Exception("Delete image");
            Undo();if(data.NoteImage!=savedImage||data.NoteCaret!=4)throw new Exception("Restore image");
            report+="Thumbnail stack, image note delete and restore passed\n";
            if(Picture(Encode(Picture(png,0)),0).PixelWidth!=540)throw new Exception("Image clipboard");
            data.Pet=2;data.Twelve=true;data.Rich=true;
            var restored=json.Deserialize<Saved>(json.Serialize(data));if(!restored.Twelve||!restored.Rich||restored.Pet!=2)throw new Exception("Preferences");
            report+="Image conversion and preferences passed\n";
            if(!ValidFeed("https://calendar.google.com/calendar/ical/example/basic.ics")||ValidFeed("https://example.org/basic.ics"))throw new Exception("Calendar URL filter");
            var series=Meeting.Read("BEGIN:VEVENT\r\nDTSTART;TZID=Asia/Kolkata:"+DateTime.Now.AddDays(1).ToString("yyyyMMdd") +"T090000\r\nRRULE:FREQ=WEEKLY;COUNT=3\r\nEND:VEVENT");
            if(series.Count!=3)throw new Exception("Weekly calendar recurrence "+series.Count);
            report+="Google URL, IANA timezone and recurrence tests passed\n";
            var events=Meeting.Read("BEGIN:VEVENT\r\nSUMMARY:Daily sync\r\nDTSTART:20300101T123000Z\r\nLOCATION:https://meet.google.com/abc-def\r\nEND:VEVENT");if(events.Count!=1||events[0].Url==null)throw new Exception("Calendar");report+="Calendar parsing passed\n";Begin(25);if(remaining!=1500||!running)throw new Exception("Timer");StoreFocus();remaining=0;RestoreFocus();if(remaining<1499||!running)throw new Exception("Restore");
            tab=2;data.IconsOnly=true;remaining=990;Render();Draw();RenderPreview(root,path+"focus.png");
            PauseTimer();if(running)throw new Exception("Pause");PauseTimer();if(!running)throw new Exception("Resume");
            data.IslandSize=2;expanded=false;x=0;UpdateSummary();Draw();RenderPreview(root,path+"ring.png");
            if(miniDial.Visibility!=Visibility.Visible||shell.Background!=Brushes.Black||hoverFilter.Interval.TotalMilliseconds!=32)throw new Exception("Focus dial or hover");
            data.IslandSize=0;data.IconsOnly=false;
            privacy=true;Render();UpdateSummary();if(!summary.Text.Contains("Private"))throw new Exception("Privacy");
            File.WriteAllText(path+"test.txt",report+"Timer and privacy passed");return 0;
        }catch(Exception err){File.WriteAllText(path+"test.txt",err.ToString());return 1;}
    }
}



