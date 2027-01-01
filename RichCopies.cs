using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Island {
    const int ImageLimit=32*1024*1024;
    const long HistoryLimit=256L*1024*1024;
    int savingImages,copyRequest;
    bool sweepNeeded=true;
    Action undoClip;
    string retainedImage;
    string ImageFolder {get{return Path.Combine(testMode?AppDomain.CurrentDomain.BaseDirectory:dir,testMode?"TestImages":"ClipImages");}}
    static long ImageBytes(Clip c){return c.Blob!=null?c.Bytes:c.Png==null?0:c.Png.Length*3L/4;}
    static string BlobPath(string folder,string id){
        Guid g;if(!Guid.TryParseExact(id,"N",out g))throw new InvalidDataException();
        return Path.Combine(folder,g.ToString("N")+".bin");
    }
    // Clean only after the state referencing the old files has been replaced.
    void SweepImages(){
        if(!sweepNeeded||savingImages!=0||failed)return;
        try{
            var keep=new HashSet<string>(data.Clips.Select(c=>c.Blob));
            if(undo!=null&&undo==undoClip)keep.Add(retainedImage);
            else{undoClip=null;retainedImage=null;}
            if(Directory.Exists(ImageFolder))foreach(var f in Directory.EnumerateFiles(ImageFolder,"*.bin")){
                string id=Path.GetFileNameWithoutExtension(f);Guid g;
                if(Guid.TryParseExact(id,"N",out g)&&!keep.Contains(id))File.Delete(f);
            }
            sweepNeeded=false;
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void RemoveClip(Clip c){
        data.Clips.Remove(c);
        retainedImage=c.Blob;
        undoClip=undo=()=>{if(!data.Clips.Any(z=>Same(z,c)))data.Clips.Insert(0,c);};
    }
    static Clip SaveImage(BitmapSource img,string folder){
        var bytes=Encode(img);
        if(bytes.Length>ImageLimit)return null;
        string hash;using(var sha=SHA256.Create())hash=Convert.ToBase64String(sha.ComputeHash(bytes));
        double scale=Math.Min(1,Math.Min(88.0/img.PixelWidth,64.0/img.PixelHeight));
        BitmapSource small=img;
        if(scale<1)small=new TransformedBitmap(img,new ScaleTransform(scale,scale));
        var c=new Clip{Blob=Guid.NewGuid().ToString("N"),Digest=hash,Bytes=bytes.Length,
            Png=Convert.ToBase64String(Encode(small)),Text="Image   "+img.PixelWidth+" × "+img.PixelHeight};
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(BlobPath(folder,c.Blob),ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
        return c;
    }
    static BitmapSource FullImage(Clip c,string folder,int max){
        var bytes=c.Blob==null?Convert.FromBase64String(c.Png):
            ProtectedData.Unprotect(File.ReadAllBytes(BlobPath(folder,c.Blob)),null,DataProtectionScope.CurrentUser);
        if(max==0)return Picture(bytes,0);
        using(var s=new MemoryStream(bytes)){
            var frame=BitmapFrame.Create(s,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            int width=Math.Max(1,(int)(frame.PixelWidth*Math.Min(1,max/(double)Math.Max(frame.PixelWidth,frame.PixelHeight))));
            return Picture(bytes,width);
        }
    }
    async void ClipPreview(Clip c,Image image){
        try{
            var folder=ImageFolder;
            var src=await Task.Run(()=>FullImage(c,folder,640));
            if(!privacy&&image.IsLoaded)image.Source=src;
        }catch{if(image.IsLoaded)status.Text="Image unavailable.";}
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct ShellInfo{
        public IntPtr icon;public int index;public uint attributes;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string display;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path,uint attrs,out ShellInfo info,uint size,uint flags);
    static readonly Dictionary<string,Task<BitmapSource>> fileIcons=new Dictionary<string,Task<BitmapSource>>();
    static async void FileBadge(Border holder,string path){
        try{
            string ext=Path.GetExtension(path).ToLowerInvariant();
            if(ext.Length>20||ext.Any(ch=>ch!='.'&&!char.IsLetterOrDigit(ch)))return;
            Task<BitmapSource> task;
            if(!fileIcons.TryGetValue(ext,out task)){
                if(fileIcons.Count>=96)fileIcons.Clear();
                // Ask only for the association, never open the copied file.
                fileIcons[ext]=task=Task.Run<BitmapSource>(()=>{
                    ShellInfo info;
                    if(SHGetFileInfo("item"+ext,ext==""?16u:128u,out info,(uint)Marshal.SizeOf(typeof(ShellInfo)),0x110)==IntPtr.Zero||info.icon==IntPtr.Zero)return null;
                    try{var src=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());src.Freeze();return src;}
                    finally{DestroyIcon(info.icon);}
                });
            }
            var icon=await task;
            if(icon!=null)holder.Child=new Image{Source=icon,Width=23,Height=23};
        }catch{}
    }
    void MarkPinned(Border b,Clip c){
        if(!c.Pin)return;
        var line=new DockPanel();var prior=b.Child;b.Child=null;
        line.Children.Add(Glyph("\uE718",12,mint,20));line.Children.Add(prior);b.Child=line;
    }
    void RichRow(Border b,Clip c,double width){
        bool image=c.Png!=null;
        if(!image&&(c.Paths==null||c.Paths.Length==0))return;
        var line=new DockPanel();var badge=Box(null,Brushes.Transparent,4,0);
        badge.Width=35;badge.Height=26;badge.Margin=new Thickness(0,0,8,0);line.Children.Add(badge);
        string title=c.Text;
        if(image){
            try{badge.Background=new ImageBrush(Picture(Convert.FromBase64String(c.Png),80)){Stretch=Stretch.UniformToFill};}catch{}
        }else{
            string path=c.Paths[0];title=Path.GetFileName(path);if(string.IsNullOrEmpty(title))title=path;
            badge.Child=Glyph(FileGlyph(path),17,mint,24);FileBadge(badge,path);
        }
        bool multiple=!image&&c.Paths.Length>1;
        if(multiple){var count=Label(" +"+(c.Paths.Length-1),12,mint,35);DockPanel.SetDock(count,Dock.Right);line.Children.Add(count);}
        var origin=ClipOrigin(c);
        if(data.Sources&&origin!=""&&(image||c.App!=null||c.Source!=null)){
            var info=new StackPanel();info.Children.Add(Label(title,12,white));info.Children.Add(Label(origin,10,muted));line.Children.Add(info);
        }else line.Children.Add(Label(title,13,white));
        b.Padding=new Thickness(8,4,8,4);b.Child=line;
        
    }
}
