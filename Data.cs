using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Windows.Threading;

public class Clip {
    public string ContextApp;public string Blob,Digest;public int Bytes;public string Source,App;public string Png;public string[] Paths;public string Text; public DateTime Time; public bool Pin;
}
public class Saved {
    public bool DisableUpdateChecks,DisableUpdateAlerts;
    public DateTime UpdateCheckedUtc,UpdateRetryUtc;
    public string LatestReleaseTag,NotifiedRelease;
    public Dictionary<string,int> Apps=new Dictionary<string,int>();
    public string Keys=" VNPZ";
    public bool NoSpark,NoClock,IconsOnly,NoSongs,NoPower,NoDevices,NoVolume,NoBrightness,NoMeetings,NoFiles,NoFocus,NoAlarms;
    public bool CopyDrops,KeepDropped;public bool HideZeroAlerts,HideHeaderClock,HideHeaderBattery,ClickTabs;public int RestIndicator;
    public int LastSection,LastFocus=25;
    public double NoteOffset;
    public List<int> Carets=new List<int>();
    public List<double> Scrolls=new List<double>();
    public int IslandSize,OpenMode,HiddenTabs,LastClickedTab=1,LastTab=1,NoteCaret,FocusMinutes=30,Destination;
    public string TabOrder="012345",Player;
    public bool Break,HideName,QuietPeeks,PreferApps=true;
    public double NoteWidth=338,NoteHeight=260,NoteLeft,NoteTop;
    public bool HasNotePosition;
    public bool IdleHide,AllowFullscreen,Follow,ManualOrder,NoScroll,DisableShake;
    public bool Hover=true,Reduce,Capture,Awake;
    public List<string> Notebook=new List<string>(); public bool Outlook;public string WatchFolder;
    public bool Reopen,TaskPinned,Rich=true,AutoPrivacy;
    public bool HideBrowser,HideMeter,Twelve; public string Display; public int Pet;
    public int Style=0,Days=1;
    public List<Clip> Clips=new List<Clip>();
    public List<string> Files=new List<string>();
    public string Feed;public bool HoverPeek,LockCopies,Camera,NoLight;
    public bool Sources,CalmBrowser;
    public string NoteImage;public List<string> NoteImages=new List<string>();public string Note="";
    public double FocusLeft,FocusTotal;public DateTime FocusEnd;
    public List<string> CalendarFiles=new List<string>();public DateTime CalendarRead;
    public List<AlarmItem> Alarms=new List<AlarmItem>();public DateTime Alarm; public List<Meeting> Events=new List<Meeting>();
}
partial class Island {
    Saved data=new Saved();
    static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nimi");
    static string file=Path.Combine(dir,"state.bin");
    JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=36000000};
    bool failed;
    DispatcherTimer write=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
    void LoadData(){
        write.Tick+=delegate{if(!animating)Save();};
        try{
            if(File.Exists(file))data=json.Deserialize<Saved>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser)));
            MigrateAlarm();while(data.NoteImages.Count<data.Notebook.Count)data.NoteImages.Add(null);
            Prune();
        }catch{failed=true;}
    }
    void Changed(){if(undoClip!=null&&undoClip!=undo)sweepNeeded=true;UpdateNoteUndo();canResume=false;write.Stop();write.Start();}
    void Save(){
        write.Stop();if(failed||testMode)return; StoreFocus();
        try{
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(file+".tmp",ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(data)),null,DataProtectionScope.CurrentUser));
            if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
            SweepImages();if(expanded&&tab==5&&status.Text=="Saving…")SavedFeedback();
        }catch{status.Text="Unable to save to LocalAppData."; }
    }
    void Prune(){if(data.Clips.RemoveAll(c=>!c.Pin&&c.Time<DateTime.UtcNow.AddDays(-data.Days))>0){sweepNeeded=true;Changed();}}
    void Settings(){
        var prefs=Row();prefs.Margin=new Thickness(0,10,0,14);body.Children.Add(prefs);
        prefs.Children.Add(Glyph(privacy?"\uE72E":"\uE713",19,mint,34));
        prefs.Children.Add(Heading(privacy?"Privacy is on":"Quick controls",17));
        var tools=Row();body.Children.Add(tools);
        Btn(tools,"Settings",()=>Preferences(),true);
        Btn(tools,privacy?"Turn privacy off":"Privacy",TogglePrivacy);
        if(!privacy){
            Btn(tools,"Devices",Devices);Btn(tools,"Desktops",DesktopList);Btn(tools,"Undo",UndoPage);
        }else Btn(tools,"Focus",()=>Open(2,true));
        status.Text=failed?"Save file unreadable. Changes won't persist.":conflicts!=""?"Unavailable shortcuts • Ctrl + Alt +"+conflicts:Shortcut(3)+"   Privacy     ·     "+Shortcut(1)+"   Copies";
    }
    void Refresh(){UpdatePet();Changed();Draw();Render();UpdateSummary();}
    Action undo;
    void Undo(){
        if(privacy)return;
        if(undo==null){Open(6,true);UndoPage();return;}
        var a=undo;undo=null;a();Changed();if(expanded)Render();else Peek("Item restored");
    }
    void AddFiles(IEnumerable<string> files){
        chosen.Clear();addedCount=0;offsets[3]=0;foreach(var f in files){addedCount++;data.Files.RemoveAll(a=>string.Equals(f,a,StringComparison.OrdinalIgnoreCase));data.Files.Insert(0,f);}Changed();
    }
    static ScrollViewer Scroll(StackPanel list){return new ScrollViewer{Content=list,Height=91,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};}
    void Shelf(){dragSide=null;
        var a=Row();body.Children.Add(a);
        ToolbarAction(a,"\uE710","Add files",()=>{
            dialog=true;var pick=new Microsoft.Win32.OpenFileDialog{Multiselect=true};
            try{if(pick.ShowDialog(this)==true)AddFiles(pick.FileNames);}finally{dialog=false;Open(3,true);}
        });
        chosen.RemoveWhere(f=>!data.Files.Contains(f));var send=ToolbarAction(a,"\uE724",chosen.Count==0?"Send all":"Send ("+chosen.Count+")",()=>SendMenu(chosen.Count==0?data.Files.ToArray():SelectedFiles()));
        if(HasRetry()&&lastShare!=null)Btn(a,"Last send",HandoffDetails,true);else if(HasRetry())Btn(a,"Retry send",RetryMenu,true);
        if(data.Files.Count>0){
            a.Background=System.Windows.Media.Brushes.Transparent;
            var clear=ToolbarAction(a,"\uE74D","Clear shelf",ClearShelf);
            clear.Opacity=0;clear.IsHitTestVisible=false;
            a.MouseEnter+=delegate{clear.IsHitTestVisible=true;Glow(clear,1);};
            a.MouseLeave+=delegate{clear.IsHitTestVisible=false;Glow(clear,0);};
        }
        if(fileFan.Parent is Panel)((Panel)fileFan.Parent).Children.Remove(fileFan);
        ShelfFan();a.Children.Add(fileFan);
        var list=shelfList=new StackPanel{ClipToBounds=true};body.Children.Add(ActiveList(list));
        if(data.Files.Count==0)list.Children.Add(Label("Drop files onto the island to keep them here.",15,muted));
        foreach(string item in data.Files){
            string f=item;
            var r=Row();r.Margin=new Thickness(0,5,0,0);list.Children.Add(r);
            var icon=Box(Glyph(FileGlyph(f),14,subInk,25),tile,6,0);icon.Width=icon.Height=25;icon.Margin=new Thickness(0,0,7,0);r.Children.Add(icon);
            var labels=new StackPanel{Width=228};r.Children.Add(labels);
            var name=Label(Path.GetFileName(f),13,white,222);HintName(name,f+"\nCtrl / Shift to select   ·   Space to preview");name.Cursor=Cursors.Hand;labels.Children.Add(name);
            var meta=Label(Path.GetExtension(f).TrimStart('.').ToUpperInvariant(),10,muted,220);labels.Children.Add(meta);
            meta.Loaded+=delegate{DescribeFile(f,meta);};
            ShelfItem(f,name,list,send);
            var extras=Row();RevealTools(r,extras);
            RowIcon(extras,"\uE890","View",()=>PreviewFile(f));RowIcon(extras,"\uE724","Send",()=>SendMenu(new[]{f}));RowIcon(extras,"\uE8A7","Open",()=>{if(File.Exists(f)||Directory.Exists(f))Launch(f);else status.Text="File moved or missing.";});
            Border copier=null;copier=RowIcon(extras,"\uE8C8","Copy",()=>{try{var paths=new System.Collections.Specialized.StringCollection();paths.Add(f);Clipboard.SetFileDropList(paths);own=GetClipboardSequenceNumber();FlashCopy(copier);status.Text="✓ File copied";}catch{status.Text="Clipboard busy";}});
            RowIcon(extras,"\uE711","Remove from Shelf only",()=>RemoveRow(r,()=>{
                if(!data.Files.Remove(f))return;
                undo=()=>{if(!data.Files.Contains(f))AddFiles(new[]{f});};Changed();
                if(tab==3&&expanded&&!privacy&&link==null){Render();ShowUndo("Removed from Shelf. Original kept.");}
            }));
        }
        SettleFiles(list);FileSummary(list);
    }
    uint own;
    async void Capture(){
        int generation=captureGeneration;
        uint seq=GetClipboardSequenceNumber();if(seq==own)return;
        var foreground=data.Sources?GetForegroundWindow():IntPtr.Zero;
        for(int i=0;i<4;i++){
            await Task.Delay(50);
            if(generation!=captureGeneration||!CaptureEnabled||seq!=GetClipboardSequenceNumber()||seq==own)return;
            try{
                string owner=CopyOwner();if(Excluded(owner))return;
                var c=await ReadClip();
                if(generation!=captureGeneration||!CaptureEnabled||seq!=GetClipboardSequenceNumber())return;
                if(c!=null&&(ContainsFeedAddress(c.Text)||ValidFeed(c.Text)))return;
                if(c!=null&&data.Sources){
                    c.App=owner;
                    if(c.Png!=null&&foreground!=IntPtr.Zero&&foreground!=hwnd){
                        var active=OwnerName(foreground);
                        if(!Excluded(active)&&active!=owner&&!IsSnipper(active))c.ContextApp=active;
                    }
                    try{
                        if(Clipboard.ContainsData(DataFormats.Html))c.Source=SourceUrl(Clipboard.GetData(DataFormats.Html) as string);
                        if(c.Source==null&&c.Png!=null&&Clipboard.ContainsData("UniformResourceLocatorW")){
                            var raw=Clipboard.GetData("UniformResourceLocatorW");
                            var stream=raw as MemoryStream;
                            var url=stream==null?raw as string:Encoding.Unicode.GetString(stream.ToArray());
                            if(url!=null)c.Source=SourceUrl("SourceURL:"+url.TrimEnd('\0'));
                        }
                    }catch(ExternalException){}
                }
                if(c!=null&&!privacy&&data.Capture&&(data.Rich||c.Png==null&&c.Paths==null)&&seq==GetClipboardSequenceNumber())Record(c);
                return;
            }catch(ExternalException){}catch(Exception){return;}
        }
    }
    async void CopyClip(Clip c,bool paste,int cite=0,TextBlock feedback=null,Border copyButton=null){
        try{
            int request=++copyRequest;
            if(privacy)return;
            var target=previous;
            if(c.Png!=null){
                string folder=ImageFolder;uint before=GetClipboardSequenceNumber();
                var bitmap=await Task.Run(()=>FullImage(c,folder,0));
                if(request!=copyRequest||privacy||before!=GetClipboardSequenceNumber()||!data.Clips.Contains(c))return;
                Clipboard.SetImage(bitmap);
            }
            else if(c.Paths!=null){var files=new System.Collections.Specialized.StringCollection();files.AddRange(c.Paths);Clipboard.SetFileDropList(files);}
            else Clipboard.SetText(cite>0?Attributed(c,cite==2):c.Text);
            own=GetClipboardSequenceNumber();if(copyButton!=null)FlashCopy(copyButton);(feedback??status).Text="✓ Copied";
            uint copiedSequence=own;
            if(paste&&copiedSequence!=0&&target!=IntPtr.Zero&&target!=hwnd&&target==previous){
                Collapse();SetForegroundWindow(target);
                await Task.Delay(160);
                if(request==copyRequest&&!privacy&&GetForegroundWindow()==target&&GetClipboardSequenceNumber()==copiedSequence)
                    System.Windows.Forms.SendKeys.SendWait("^v");
            }
        }catch{(feedback??status).Text="Couldn't copy. Try again.";}
    }
    Action refreshCopies;
    void Copies(){
        if(data.LockCopies&&!verified){
            body.Children.Add(Label("Clipboard locked",20));var actions=Row();actions.Margin=new Thickness(0,14,0,0);body.Children.Add(actions);
            Btn(actions,"Unlock with Windows Hello",()=>VerifyCopies(false),true);status.Text="Leaving Copies locks it again.";return;
        }
        var a=Row();body.Children.Add(a);if(DateTime.UtcNow>clipUntil)clipQuery="";var q=Input(clipQuery,364);HintName(q,"Search copies   ·   Enter to paste   ·   Ctrl + P to pin"+(data.Sources?"\nAlt + Enter to paste source   ·   Ctrl + O to open source":""));q.Margin=new Thickness(0);var searchLine=Row();searchLine.Children.Add(Glyph("\uE721",13,muted,29));
        var searchField=new Grid();searchLine.Children.Add(searchField);searchField.Children.Add(q);
        var placeholder=Label("  Search copies",13,muted);placeholder.IsHitTestVisible=false;
        searchField.Children.Add(placeholder);placeholder.Visibility=q.Text==""?Visibility.Visible:Visibility.Collapsed;
        q.TextChanged+=delegate{placeholder.Visibility=q.Text==""?Visibility.Visible:Visibility.Collapsed;};
        var searchBox=Box(searchLine,tile,10,1);searchBox.Margin=new Thickness(0,0,7,0);a.Children.Add(searchBox);
        
        IconButton(a,"\uE8A7","Open movable clipboard",OpenBoard);
        var list=new StackPanel();var resultsScroll=ActiveList(list);body.Children.Add(resultsScroll);Clip first=null;
        int cursor=0;var rows=new List<Border>();var matches=new List<Clip>();
        Action update=null;update=()=>{
            list.Children.Clear();rows.Clear();matches.Clear();first=null;Prune();
            foreach(var item in data.Clips.OrderByDescending(z=>z.Pin).Where(z=>MatchesClip(z,q.Text))){
                Clip c=item;if(first==null)first=c;

                var r=Row();list.Children.Add(r);r.Margin=new Thickness(0,5,0,0);
                var b=Btn(r,c.Text.Replace('\n',' ').Replace('\r',' '),()=>CopyClip(c,false),false,295);
                matches.Add(c);rows.Add(b);ClipActions(b,c,q.Text,update);

                RichRow(b,c,274);MarkPinned(b,c);
                CopyTools(r,c,update);
            }
            SizeResults(resultsScroll,rows.Count);
            if(rows.Count>0){cursor=Math.Min(cursor,rows.Count-1);first=matches[cursor];rows[cursor].Background=Paint("#254339");}
            if(first==null)list.Children.Add(Label(data.Capture?"\nNo matching copies.":"\nEnable clipboard history in Settings → Privacy.",14,muted));
        };
        refreshCopies=update;q.TextChanged+=delegate{cursor=0;clipQuery=q.Text;clipUntil=DateTime.UtcNow.AddMinutes(2);update();};update();
        q.PreviewKeyDown+=(s,e)=>{
            if((e.Key!=Key.Up&&e.Key!=Key.Down)||rows.Count==0)return;
            e.Handled=true;rows[cursor].Background=tile;cursor=Math.Max(0,Math.Min(rows.Count-1,cursor+(e.Key==Key.Up?-1:1)));
            first=matches[cursor];rows[cursor].Background=Paint("#254339");rows[cursor].BringIntoView();
        };
        q.KeyDown+=(s,e)=>{var key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Enter&&first!=null){e.Handled=true;CopyClip(first,true,Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)?(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?2:1):0);}
            if(key==Key.O&&Keyboard.Modifiers==ModifierKeys.Control&&first!=null&&first.Source!=null)Launch(first.Source);if(e.Key==Key.P&&Keyboard.Modifiers==ModifierKeys.Control&&first!=null){first.Pin=!first.Pin;Changed();update();}};
        Dispatcher.BeginInvoke(new Action(()=>{if(q.IsVisible&&pinned)q.Focus();}));
        status.Text="";
    }
    void Notes(){
        var editor=noteEditor??(noteEditor=Input(data.Note,double.NaN));SyncNote(null);
        if(editor.Parent is Grid)((Grid)editor.Parent).Children.Remove(editor);
        editor.Height=86+ExtraHeight;editor.Margin=new Thickness(0);editor.AcceptsReturn=true;editor.TextWrapping=TextWrapping.Wrap;editor.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        if(editor.Tag==null){BindNote(editor);editor.Tag=true;}
        body.Children.Add(Box(Editor(editor,86+ExtraHeight),tile,13,4));var buttons=Row();buttons.Margin=new Thickness(0,5,0,0);body.Children.Add(buttons);Btn(buttons,"Float note",FloatNote);Btn(buttons,"Notebook",Library);Btn(buttons,"＋ New",NewNote);Btn(buttons,"Pin first line",()=>{data.TaskPinned=!data.TaskPinned;Refresh();},data.TaskPinned);Btn(buttons,"Delete",DeleteNote,false,66,"Delete current note");Dispatcher.BeginInvoke(new Action(()=>{if(editor.IsVisible&&pinned){editor.Focus();if(editor.SelectionLength==0)editor.CaretIndex=Math.Min(data.NoteCaret,editor.Text.Length);}}));
        status.Text=failed?"Storage unavailable. Changes won't persist.":"Ctrl + V   Paste image    ·    "+Shortcut(2)+"   Float";
    }
}

