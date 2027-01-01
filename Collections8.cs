using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Windows.Documents;

partial class Island {
    bool shelfDrag;
    void Glow(UIElement item,double value){
        if(data.Reduce){item.BeginAnimation(OpacityProperty,null);item.Opacity=value;return;}
        item.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(value,TimeSpan.FromMilliseconds(110)));
    }
    async void SavedFeedback(){
        status.Text="✓ Saved on this PC";
        await Task.Delay(1250);
        if(tab==5&&status.Text=="✓ Saved on this PC"){
            status.Text="Ctrl + N   New note     ·     Ctrl + L   Notebook";
            if(!data.Reduce)FadePane(status);
        }
    }
    void ClearShelf(){
        var prior=data.Files.ToArray();if(prior.Length==0)return;
        data.Files.Clear();chosen.Clear();
        undo=()=>{foreach(var f in prior)if(!data.Files.Contains(f))data.Files.Add(f);};
        Refresh();ShowUndo("Shelf cleared. Originals kept.");
    }
    void MoveFiles(int index){
        var items=SelectedFiles();
        int before=data.Files.Take(index).Count(chosen.Contains);
        data.Files.RemoveAll(chosen.Contains);
        data.Files.InsertRange(Math.Min(data.Files.Count,Math.Max(0,index-before)),items);
        Changed();
    }
    void ReorderDrop(DragEventArgs e){
        shelfReordered=true;int index=0;
        foreach(FrameworkElement row in shelfList.Children){
            if(e.GetPosition(row).Y<row.ActualHeight/2)break;index++;
        }
        MoveFiles(index);Render();e.Effects=DragDropEffects.Copy;e.Handled=true;
    }
    static string FileGlyph(string path){
        string ext=Path.GetExtension(path).ToLowerInvariant();
        switch(ext){
            case ".pdf":return "\uEA90";
            case ".zip":case ".rar":case ".7z":return "\uF012";
            case ".mp4":case ".mov":case ".mkv":return "\uE714";
            case ".png":case ".jpeg":case ".jpg":return "\uEB9F";
            case ".mp3":case ".wav":return "\uE8D6";
            case "":return "\uE8B7";
            default:return "\uE8A5";
        }
    }
    async void DescribeFile(string f,TextBlock hint){
        if(f.StartsWith(@"\\")||testMode)return;
        var description=await Task.Run(()=>{
            try{
                if(Directory.Exists(f))return "Folder";
                var entry=new FileInfo(f);if(!entry.Exists)return "Moved or missing";
                long size=entry.Length;
                return size>=1048576?(size/1048576d).ToString("0.#")+" MB":Math.Ceiling(size/1024d)+" KB";
            }catch{return "Unavailable";}
        });
        if(hint.IsLoaded)hint.Text=description;
    }
    void ClipActions(Border button,Clip c,string query,Action update){
        var text=(TextBlock)button.Child;string value=text.Text;
        int index=query.Length==0?-1:value.IndexOf(query,StringComparison.OrdinalIgnoreCase);
        if(index>=0){
            int start=Math.Max(0,index-10);
            text.Inlines.Clear();text.Inlines.Add((start>0?"…":"")+value.Substring(start,index-start));
            text.Inlines.Add(new Run(value.Substring(index,query.Length)){Foreground=mint,FontWeight=FontWeights.Bold});
            text.Inlines.Add(value.Substring(index+query.Length));
        }
        var line=new DockPanel();button.Child=null;text.TextAlignment=TextAlignment.Left;
        var stamp=Label(c.Time.ToLocalTime().ToString(data.Twelve?"h:mm tt":"HH:mm"),10,subInk,57);
        stamp.TextAlignment=TextAlignment.Right;DockPanel.SetDock(stamp,Dock.Right);line.Children.Add(stamp);line.Children.Add(text);button.Child=line;
        if(c.Text.Length==7&&c.Text.StartsWith("#")){
            try{button.BorderBrush=Paint(c.Text);button.BorderThickness=new Thickness(4,0,0,0);}catch{}
        }
        var menu=new ContextMenu{Background=cardInk,Foreground=white};
        Action<string,Action> add=(label,act)=>{var option=new MenuItem{Header=label};option.Click+=delegate{if(!privacy&&expanded&&tab==4&&(!data.LockCopies||verified))act();};menu.Items.Add(option);};
        add("Copy",()=>CopyClip(c,false));
        if(c.Png==null&&c.Paths==null)add("Paste as plain text",()=>CopyClip(c,true));
        add(c.Pin?"Unpin":"Pin",()=>{c.Pin=!c.Pin;Changed();update();});
        add("Remove",()=>{RemoveClip(c);Changed();update();ShowUndo("Copy removed.");});
        button.ContextMenu=menu;
        button.ContextMenuOpening+=delegate{pinned=true;};
    }
    void PadCarets(){
        while(data.Carets.Count<data.Notebook.Count)data.Carets.Add(0);
        while(data.Scrolls.Count<data.Notebook.Count)data.Scrolls.Add(0);
    }
    void RenameNote(int index){
        ClearDetail();var content=data.Notebook[index];int br=content.IndexOf('\n');
        var title=Input((br<0?content:content.Substring(0,br)).TrimEnd('\r'),420);
        body.Children.Add(Label("Edit first line",14,muted));body.Children.Add(title);
        var row=Row();body.Children.Add(row);
        Action save=()=>{data.Notebook[index]=title.Text+(br<0?"":content.Substring(br));Changed();Library();};
        Btn(row,"Save",save,true);Btn(row,"Cancel",Library);title.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)save();};title.Focus();title.SelectAll();
    }
}
