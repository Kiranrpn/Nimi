using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;

partial class Island {
    [DllImport("user32.dll")]static extern IntPtr GetClipboardOwner();
    static bool ContainsFeedAddress(string text){
        return text!=null&&text.IndexOf("calendar.google.com/calendar/ical/",StringComparison.OrdinalIgnoreCase)>=0;
    }
    static string SourceUrl(string html){
        if(string.IsNullOrEmpty(html))return null;
        var match=Regex.Match(html.Substring(0,Math.Min(html.Length,4096)),@"(?im)^SourceURL:\s*(https?://[^\s<>]+)");
        Uri uri;
        if(!match.Success||!Uri.TryCreate(match.Groups[1].Value,UriKind.Absolute,out uri)||uri.UserInfo.Length!=0)return null;
        string path=uri.GetLeftPart(UriPartial.Path);
        return ContainsFeedAddress(path)?null:path;
    }
    static bool IsSnipper(string app){return !string.IsNullOrEmpty(app)&&Regex.IsMatch(app,"^(SnippingTool|ScreenClippingHost|ScreenSketch|SnipAndSketch)$",RegexOptions.IgnoreCase);}
    static string ClipOrigin(Clip c){
        var owner=IsSnipper(c.App)?"Snipping Tool":c.App;
        string source=c.Source??(c.Paths!=null&&c.Paths.Length>0?Path.GetDirectoryName(c.Paths[0]):null);
        return string.Join("  ·  ",new[]{owner,source,c.ContextApp==null?null:"Active app: "+c.ContextApp}.Where(z=>!string.IsNullOrEmpty(z)));
    }
    static bool MatchesClip(Clip c,string query){
        return c.Text.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||ClipOrigin(c).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
    }
    static string CopyOwner(){return OwnerName(GetClipboardOwner());}
    static string OwnerName(IntPtr window){
        try{
            int id;GetWindowThreadProcessId(window,out id);
            using(var p=Process.GetProcessById(id))return p.ProcessName;
        }catch{return null;}
    }
    static string Attributed(Clip c,bool reference){
        string origin=c.Source??c.App;
        if(string.IsNullOrEmpty(origin))return c.Text;
        return c.Text+Environment.NewLine+(reference?"— "+(c.App??"Web")+", "+c.Time.ToLocalTime().ToString("d MMM yyyy")+" · "+origin:origin);
    }
    void ClipDetail(Clip c){
        if(privacy)return;
        if(c.Paths!=null&&c.Paths.Length>0){PreviewFile(c.Paths[0]);if(data.Sources)status.Text=ClipOrigin(c);return;}
        ClearDetail();var r=Row();body.Children.Add(r);
        Btn(r,"‹ Copies",Render);Btn(r,"Copy",()=>CopyClip(c,false));
        if(c.Source!=null)Btn(r,"Open source",()=>Launch(c.Source),false,104,c.Source);
        if(c.Png!=null){body.Height=192;Depth(1+58.0/222);var view=new Image{Height=151};body.Children.Add(view);ClipPreview(c,view);}
        else{
            var t=Label(c.Text,14,white,410);t.TextWrapping=TextWrapping.Wrap;
            var box=Box(t,tile,9,6);
            if(Regex.IsMatch(c.Text,@"^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$")){
                var fill=(SolidColorBrush)Paint(c.Text);box.Background=fill;
                var col=fill.Color;t.Foreground=(col.R*3+col.G*6+col.B)>1450?Brushes.Black:white;box.Height=92;
            }
            var view=new ScrollViewer{Content=box,Height=96,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};body.Children.Add(view);
        }
        status.Text=c.Time.ToLocalTime().ToString("g")+"   "+ClipOrigin(c);
    }
    MediaElement movie;
    void StopMovie(){if(movie!=null){movie.Close();movie=null;}}
    void VideoPreview(string path){
        StopMovie();
        var player=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Height=98,Width=256,IsMuted=true};
        movie=player;
        var line=Row();body.Children.Add(line);line.Children.Add(player);
        bool started=true;
        Border toggle=null;toggle=Btn(line,"Pause",()=>{
            if(started)player.Pause();else player.Play();started=!started;
            ((TextBlock)toggle.Child).Text=started?"Pause":"Play";
        });
        Border mute=null;mute=Btn(line,"Unmute",()=>{player.IsMuted=!player.IsMuted;((TextBlock)mute.Child).Text=player.IsMuted?"Unmute":"Mute";});
        player.MediaEnded+=delegate{player.Position=TimeSpan.Zero;player.Pause();started=false;((TextBlock)toggle.Child).Text="Play";};
        player.MediaFailed+=delegate{if(player==movie)status.Text="Windows could not play this file. Try Open.";};
        player.Source=new Uri(path,UriKind.Absolute);player.Play();
    }
    void AttachImage(TextBox editor,Image preview){
        Action refresh=()=>{
            preview.Visibility=data.NoteImage==null?Visibility.Collapsed:Visibility.Visible;
            preview.Source=data.NoteImage==null?null:Picture(Convert.FromBase64String(data.NoteImage),260);
        };
        if(editor==floatingText)refreshFloat=refresh;else refreshInline=refresh;
        refresh();HintName(preview,"Click to copy • Right-click to remove");preview.Cursor=Cursors.Hand;
        preview.MouseLeftButtonUp+=delegate{try{Clipboard.SetImage(Picture(Convert.FromBase64String(data.NoteImage),0));own=GetClipboardSequenceNumber();}catch{}};
        preview.MouseRightButtonUp+=delegate{var old=data.NoteImage;data.NoteImage=null;undo=()=>data.NoteImage=old;Changed();RefreshPictures();};
        if(editor.Resources.Contains("imageHandler"))return;editor.Resources["imageHandler"]=true;
        editor.PreviewKeyDown+=async (s,e)=>{
            if(e.Key!=Key.V||Keyboard.Modifiers!=ModifierKeys.Control)return;
            try{
                if(!Clipboard.ContainsImage())return;e.Handled=true;
                var bitmap=Clipboard.GetImage();
                if(bitmap==null||bitmap.PixelWidth*(long)bitmap.PixelHeight>18000000){status.Text="Image is too large.";return;}
                bitmap.Freeze();
                var bytes=await Task.Run(()=>Encode(bitmap));
                if(privacy||!editor.IsVisible)return;
                if(bytes.Length>2000000||data.NoteImages.Sum(a=>a==null?0:a.Length)>9000000){status.Text="Image or notebook storage limit reached.";return;}
                data.NoteImage=Convert.ToBase64String(bytes);Changed();RefreshPictures();
            }catch(Exception){status.Text="Couldn't paste that image.";}
        };
    }
    Action refreshFloat,refreshInline;
    void RefreshPictures(){if(floatingText!=null&&refreshFloat!=null)refreshFloat();if(refreshInline!=null)refreshInline();}
    Grid Editor(TextBox editor,double height){
        var grid=new Grid{Height=height};
        grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var preview=new Image{Width=96,MaxHeight=100,Margin=new Thickness(4)};
        grid.Children.Add(editor);grid.Children.Add(preview);Grid.SetColumn(preview,1);AttachImage(editor,preview);
        return grid;
    }
    void SaveCurrentNote(){
        if(data.Note.Length==0&&data.NoteImage==null)return;
        PadCarets();data.Carets.Insert(0,data.NoteCaret);data.Scrolls.Insert(0,data.NoteOffset);data.Notebook.Insert(0,data.Note);data.NoteImages.Insert(0,data.NoteImage);
    }
}
