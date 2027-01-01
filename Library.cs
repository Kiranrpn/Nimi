using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
partial class Island {
    [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
    bool autoPrivate;
    void PresentationCheck(){
        int state;
        PollCamera();bool show=cameraReported||(data.AutoPrivacy&&SHQueryUserNotificationState(out state)==0&&state==4);
        if(show&&!privacy){TogglePrivacy();autoPrivate=true;}
        if(!show&&autoPrivate){autoPrivate=false;if(privacy)TogglePrivacy();}
    }
    void Library(){
        ClearDetail();
        var actions=Row();body.Children.Add(actions);
        Btn(actions,"‹ Current note",Render);
        Btn(actions,"＋ New note",()=>{
            NewNote();
        },true);
        PadCarets();var find=Input("",158);HintName(find,"Search notes");actions.Children.Add(find);
        var list=new StackPanel();body.Children.Add(ActiveList(list));
        find.TextChanged+=delegate{foreach(FrameworkElement item in list.Children)item.Visibility=((string)item.Tag).IndexOf(find.Text,StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;};
        for(int n=0;n<data.Notebook.Count;n++){
            int j=n,caret=data.Carets[n];double offset=data.Scrolls[n];string text=data.Notebook[j],photo=data.NoteImages[j];
            var row=Row();row.Tag=text;row.Margin=new Thickness(0,4,0,0);list.Children.Add(row);
            Btn(row,text.Length==0?"Picture note":text.Replace('\n',' ').Replace('\r',' '),()=>{
                data.Scrolls.RemoveAt(j);data.Carets.RemoveAt(j);data.Notebook.RemoveAt(j);data.NoteImages.RemoveAt(j);SaveCurrentNote();
                data.Note=text;data.NoteImage=photo;data.NoteOffset=offset;data.NoteCaret=caret;SyncNote(null);Refresh();
            },false,286);Btn(row,"Rename",()=>RenameNote(j));
            Btn(row,"Delete",()=>{data.Scrolls.RemoveAt(j);data.Carets.RemoveAt(j);data.Notebook.RemoveAt(j);data.NoteImages.RemoveAt(j);undo=()=>{data.Scrolls.Insert(0,offset);data.Carets.Insert(0,caret);data.Notebook.Insert(0,text);data.NoteImages.Insert(0,photo);};Changed();Library();ShowUndo("Note deleted.");});
        }
        status.Text="Ctrl + N   New note     ·     Ctrl + L   Notebook     ·     Rename edits the first line.";
    }
    static BitmapImage Picture(byte[] bytes,int width){
        var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
        if(width>0)image.DecodePixelWidth=width;
        image.StreamSource=new MemoryStream(bytes);image.EndInit();image.Freeze();return image;
    }
    static byte[] Encode(BitmapSource image){
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
        using(var stream=new MemoryStream()){enc.Save(stream);return stream.ToArray();}
    }
    async Task<Clip> ReadClip(){
        if(Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing"))return null;
        if(Clipboard.ContainsData("CanIncludeInClipboardHistory")){
            var allowed=Clipboard.GetData("CanIncludeInClipboardHistory") as MemoryStream;
            if(allowed==null||allowed.Length<4||BitConverter.ToInt32(allowed.ToArray(),0)==0)return null;
        }
        if(data.Rich&&Clipboard.ContainsFileDropList()){
            var files=Clipboard.GetFileDropList().Cast<string>().Take(100).ToArray();
            if(files.Length==0)return null;
            return new Clip{Paths=files,Text=string.Join("\n",files)};
        }
        if(data.Rich&&Clipboard.ContainsImage()){
            var img=Clipboard.GetImage();
            if(img==null||img.PixelWidth*(long)img.PixelHeight>32000000)return null;
            img.Freeze();var folder=ImageFolder;savingImages++;
            try{return await Task.Run(()=>SaveImage(img,folder));}
            finally{savingImages--;sweepNeeded=true;Changed();}
        }
        if(!Clipboard.ContainsText())return null;
        string t=Clipboard.GetText();
        if(string.IsNullOrWhiteSpace(t)||t.Length>16000)return null;
        return new Clip{Text=t};
    }
    static bool Same(Clip a,Clip b){return a.Text==b.Text&&(a.Digest!=null||b.Digest!=null?a.Digest==b.Digest:a.Png==b.Png)&&(a.Paths==null)==(b.Paths==null);}
    void Record(Clip item){
        var c=data.Clips.Find(z=>Same(item,z))??item;
        if(item.Blob!=null){c.Blob=item.Blob;c.Bytes=item.Bytes;c.Png=item.Png;}
        c.Source=item.Source;c.App=item.App;c.ContextApp=item.ContextApp;data.Clips.Remove(c);c.Time=DateTime.UtcNow;data.Clips.Insert(0,c);Prune();
        while(data.Clips.Count>100||data.Clips.Sum(z=>ImageBytes(z))>HistoryLimit){
            var old=data.Clips.LastOrDefault(z=>!z.Pin&&(data.Clips.Count>100||z.Png!=null));if(old==null)break;data.Clips.Remove(old);sweepNeeded=true;
        }
        Changed();if(refreshBoard!=null)refreshBoard();if(expanded&&tab==4&&!InSubpanel()&&refreshCopies!=null)refreshCopies();
    }
    void PreviewFile(string f){
        if(privacy)return;
        ClearDetail();
        var r=Row();body.Children.Add(r);Btn(r,tab==4?"‹ Copies":"‹ Files",Render);Btn(r,"Open",()=>Launch(f));r.Children.Add(Label(Path.GetFileName(f),13,white,282));
        try{
            var fileInfo=new FileInfo(f);
            if(!fileInfo.Exists||f.StartsWith(@"\\"))throw new IOException();
            string ext=fileInfo.Extension.ToLowerInvariant();
            if(new[]{".mp4",".mov",".wmv",".avi",".m4v"}.Contains(ext)){VideoPreview(f);status.Text="Video preview • Muted initially";return;}
            if(fileInfo.Length>12000000)throw new IOException();
            if(new[]{".png",".jpg",".jpeg",".gif",".bmp"}.Contains(ext)){
                body.Children.Add(new Image{Source=Picture(File.ReadAllBytes(f),320),Height=96});
            }else if(new[]{".txt",".md",".csv",".log",".json",".cs"}.Contains(ext)){
                char[] text=new char[4096];using(var reader=File.OpenText(f)){
                    var t=Label(new string(text,0,reader.ReadBlock(text,0,text.Length)),13);t.TextWrapping=TextWrapping.Wrap;
                    body.Children.Add(new ScrollViewer{Content=t,Height=96});
                }
            }else body.Children.Add(Label("Use Open to view this file in its default app.",14,muted));
            status.Text=fileInfo.Length.ToString("N0")+" bytes    ·    "+fileInfo.LastWriteTime.ToShortDateString();
        }catch{status.Text="Preview unavailable. Use Open for larger or external files.";}
    }
}
