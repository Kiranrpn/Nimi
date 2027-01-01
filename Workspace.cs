using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Windows.Media.Animation;

partial class Island {
    readonly HashSet<string> chosen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    string anchorFile;
    StackPanel shelfList;
    int shiftRow=-1,addedCount;
    void SettleFiles(StackPanel list){
        if(!data.Reduce&&!testMode){
            for(int i=0;i<list.Children.Count&&i<12;i++){
                var row=(FrameworkElement)list.Children[i];
                if(i<addedCount){
                    FadePane(row);var enter=new TranslateTransform();row.RenderTransform=enter;
                    enter.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-9,0,TimeSpan.FromMilliseconds(175)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                }
                else if(shiftRow>=0&&i>=shiftRow||addedCount>0){
                    var move=new TranslateTransform();row.RenderTransform=move;
                    move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(shiftRow>=0?34:-26,0,TimeSpan.FromMilliseconds(210)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                }
            }
        }
        shiftRow=-1;addedCount=0;
    }
    async void Thumbnail(string file,Border holder){
        try{
            var pic=await Task.Run(()=>new FileInfo(file).Length<=8000000?Picture(File.ReadAllBytes(file),48):null);
            if(pic==null||!holder.IsVisible)return;
            holder.Child=null;holder.Background=new ImageBrush(pic){Stretch=Stretch.UniformToFill};
            if(!data.Reduce)holder.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(150)));
        }catch{}
    }
    string[] SelectedFiles(){return data.Files.Where(chosen.Contains).ToArray();}
    void SelectFile(string f,ModifierKeys keys){
        int from=data.Files.IndexOf(anchorFile),to=data.Files.IndexOf(f);
        if(keys.HasFlag(ModifierKeys.Shift)&&from>=0){
            if(!keys.HasFlag(ModifierKeys.Control))chosen.Clear();
            for(int k=Math.Min(from,to);k<=Math.Max(from,to);k++)chosen.Add(data.Files[k]);
        }else{
            if(!keys.HasFlag(ModifierKeys.Control))chosen.Clear();
            if(!chosen.Add(f))chosen.Remove(f);anchorFile=f;
        }
    }
    async void FileSummary(StackPanel list){
        string[] files=chosen.Count==0?data.Files.ToArray():SelectedFiles();
        if(files.Length==0){status.Text="Drop files here to keep the originals in place.";return;}
        string title=files.Length+(chosen.Count>0?" selected":files.Length==1?" file":" files");
        status.Text=title;int id=++summaryId;
        var size=await Task.Run(()=>{
            long bytes=0;foreach(var path in files){
                if(path.StartsWith(@"\\")||id!=summaryId)return "";
                try{bytes+=new FileInfo(path).Length;}catch{return "";}
            }
            return "   ·   "+(bytes<1048576?Math.Ceiling(bytes/1024d)+" KB":(bytes/1048576d).ToString("0.#")+" MB");
        });
        if(id==summaryId&&expanded&&list.IsVisible&&tab==3&&status.Text==title)status.Text=title+size;
    }
    volatile int summaryId;
    void ShelfItem(string f,TextBlock name,StackPanel list,Border send){
        var dragArea=(StackPanel)((FrameworkElement)name.Parent).Parent;
        Point down=new Point();bool drag=false,defer=false;
        dragArea.MouseLeftButtonDown+=(s,e)=>{
            down=e.GetPosition(dragArea);defer=chosen.Contains(f)&&Keyboard.Modifiers==ModifierKeys.None;drag=true;
            if(!defer){SelectFile(f,Keyboard.Modifiers);PaintFiles(list,send);}
            Activate();e.Handled=true;
        };
        dragArea.MouseLeftButtonUp+=(s,e)=>{if(drag&&defer){SelectFile(f,ModifierKeys.None);PaintFiles(list,send);}drag=false;};
        dragArea.MouseMove+=(s,e)=>{
            if(!drag||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(dragArea)-down).Length<6)return;
            drag=false;var items=SelectedFiles().Where(File.Exists).ToArray();
            StartShelfDrag(dragArea,items);
        };
        name.Tag=f;
        if(chosen.Contains(f))name.Foreground=mint;
        if(new[]{".png",".jpg",".jpeg",".bmp"}.Contains(Path.GetExtension(f).ToLowerInvariant())&&!f.StartsWith(@"\\")){
            var holder=(Border)((Panel)((FrameworkElement)name.Parent).Parent).Children[0];
            holder.Loaded+=delegate{Thumbnail(f,holder);};
            
        }
    }
    void PaintFiles(StackPanel list,Border send){
        foreach(var row in list.Children.OfType<StackPanel>()){
            var name=row.Children.OfType<StackPanel>().SelectMany(a=>a.Children.OfType<TextBlock>()).FirstOrDefault();if(name!=null)name.Foreground=chosen.Contains((string)name.Tag)?mint:white;
        }
        ShelfFan();((TextBlock)send.Tag).Text=chosen.Count==0?"Send all":"Send ("+chosen.Count+")";FileSummary(list);
    }
    void ShowUndo(string message){
        status.Inlines.Clear();status.Inlines.Add(message+"     ");
        var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Undo")){Foreground=mint};
        link.Click+=delegate{Undo();};status.Inlines.Add(link);
    }
    string clipQuery="";
    DateTime clipUntil;
    TextBox noteEditor;
    bool syncingNotes;
    void BindNote(TextBox box){
        box.Loaded+=delegate{box.ScrollToVerticalOffset(data.NoteOffset);};
        box.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((s,e)=>{if(box.IsKeyboardFocusWithin&&!syncingNotes&&e.VerticalChange!=0){data.NoteOffset=e.VerticalOffset;Changed();}}));
        box.PreviewKeyDown+=(s,e)=>{if(Keyboard.Modifiers!=ModifierKeys.Control)return;
            if(e.Key==Key.N){NewNote();e.Handled=true;}
            if(e.Key==Key.L){Open(5,true);Library();e.Handled=true;}
        };
        box.CaretIndex=Math.Min(box.Text.Length,Math.Max(0,data.NoteCaret));
        box.SelectionChanged+=delegate{if(box.IsKeyboardFocusWithin&&!syncingNotes){data.NoteCaret=box.CaretIndex;Changed();}};
        box.TextChanged+=delegate{
            if(syncingNotes||box.Text==data.Note)return;
            data.Note=box.Text;Changed();SyncNote(box);
            if(expanded&&tab==5&&box==noteEditor)status.Text="Saving…";
        };
    }
    void SyncNote(TextBox source){
        if(source==null)RefreshPictures();syncingNotes=true;
        try{
            foreach(var box in new[]{noteEditor,floatingText}){
                if(box==null||box==source||box.Text==data.Note)continue;
                int caret=source==null?data.NoteCaret:box.CaretIndex;box.Text=data.Note;box.CaretIndex=Math.Min(caret,box.Text.Length);if(source==null)box.ScrollToVerticalOffset(data.NoteOffset);
            }
        }finally{syncingNotes=false;}
    }
    void NewNote(){
        SaveCurrentNote();data.NoteImage=null;data.Note="";data.NoteCaret=0;data.NoteOffset=0;SyncNote(null);Refresh();
    }
    void RememberWindow(){
        if(noteWindow==null||noteWindow.WindowState!=WindowState.Normal||!noteWindow.IsLoaded)return;
        data.NoteLeft=noteWindow.Left;data.NoteTop=noteWindow.Top;data.HasNotePosition=true;
        data.NoteWidth=noteWindow.ActualWidth;data.NoteHeight=noteWindow.ActualHeight;Changed();
    }
    void BreakOffer(){
        if(privacy||expanded||fullScreen||shaken||data.QuietPeeks)return;
        banner.Children.Clear();var mark=Glyph("\uE73E",19,mint,31);banner.Children.Add(mark);
        Pop(mark);banner.Children.Add(Label("Focus complete",15,white,143));
        Btn(banner,"5 min break",()=>{HidePreview();Begin(5,true);},true);
        banner.IsHitTestVisible=true;Banner(false,6500);
    }
}
