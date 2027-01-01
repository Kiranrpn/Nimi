using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;

partial class Island {
    bool shelfReordered;
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flag);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder value,int length);
    static string WindowClass(IntPtr h){
        var value=new StringBuilder(128);GetClassName(h,value,value.Capacity);return value.ToString();
    }
    [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ShellProvider {
        [PreserveSig]int QueryService(ref Guid service,ref Guid iid,out BrowserWindow browser);
    }
    [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface BrowserWindow {
        [PreserveSig]int GetWindow(out IntPtr hwnd);
    }
    static string ExplorerPath(IntPtr root){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        var active=new List<string>();var all=new List<string>();
        foreach(dynamic window in shell.Windows()){
            try{
                if((int)window.HWND!=root.ToInt32())continue;
                string path=window.Document.Folder.Self.Path;
                all.Add(path);
                Guid sid=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),iid=typeof(BrowserWindow).GUID;
                BrowserWindow browser;IntPtr tabWindow;
                if(((ShellProvider)window).QueryService(ref sid,ref iid,out browser)==0&&browser.GetWindow(out tabWindow)==0&&IsWindowVisible(tabWindow))active.Add(path);
            }catch{}
        }
        return all.Count==1?all[0]:active.Count==1?active[0]:null;
    }
    static bool ExplorerSurface(IntPtr root){
        string cls=WindowClass(root);
        return cls=="CabinetWClass"||cls=="ExploreWClass"||cls=="Progman"||cls=="WorkerW";
    }
    // Only handle an identifiable Explorer item view. Never infer a folder from a window title.
    static string FolderAt(System.Drawing.Point point,IntPtr root){
        try{
            if(!ExplorerSurface(root)||GetAncestor(WindowFromPoint(point),2)!=root)return null;
            int pid;GetWindowThreadProcessId(root,out pid);
            using(var p=System.Diagnostics.Process.GetProcessById((int)pid))
                if(!string.Equals(p.ProcessName,"explorer",StringComparison.OrdinalIgnoreCase))return null;
            var node=AutomationElement.FromPoint(new Point(point.X,point.Y));
            string item=null;bool found=false;
            for(int i=0;node!=null&&i<12;i++,node=TreeWalker.RawViewWalker.GetParent(node)){
                var info=node.Current;
                if(info.ProcessId!=pid)return null;
                if(info.ControlType==ControlType.ListItem||info.ControlType==ControlType.DataItem)item=info.Name;
                if(info.ClassName=="UIItemsView"||info.AutomationId=="ItemsView"||info.ClassName=="SysListView32"){found=true;break;}
                if(info.ControlType==ControlType.Header||info.ControlType==ControlType.HeaderItem||info.ControlType==ControlType.ScrollBar)return null;
            }
            if(!found)return null;
            string cls=WindowClass(root);
            string path=cls=="Progman"||cls=="WorkerW"?Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory):ExplorerPath(root);
            if(string.IsNullOrEmpty(path)||!Path.IsPathRooted(path)||!Directory.Exists(path))return null;
            if(item==null)return path;
            if(string.IsNullOrWhiteSpace(item)||item=="."||item==".."||item.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
            string child=Path.Combine(path,item);
            return Directory.Exists(child)?child:null;
        }catch{return null;}
    }
    class ShelfResult {
        public string source,path;
        public bool moved;
    }
    static ShelfResult PlaceFile(string source,string destination,bool copy){
        if(!File.Exists(source)||!Directory.Exists(destination))return null;
        var folder=Path.GetFullPath(destination).TrimEnd('\\');
        var original=Path.GetDirectoryName(Path.GetFullPath(source)).TrimEnd('\\');
        bool same=string.Equals(original,folder,StringComparison.OrdinalIgnoreCase);
        var name=Path.GetFileName(source);
        string target=Path.Combine(destination,name);
        if(same||File.Exists(target)||Directory.Exists(target)){
            var stem=Path.GetFileNameWithoutExtension(name);var suffix=Path.GetExtension(name);
            for(int n=1;n<=10000;n++){
                string tag=same?(n==1?" - Copy":" - Copy ("+n+")"):" ("+(n+1)+")";
                target=Path.Combine(destination,stem+tag+suffix);
                if(!File.Exists(target)&&!Directory.Exists(target))break;
            }
        }
        // Both operations fail on a racing name collision. File.Move delegates cross-volume transfers to Windows.
        if(copy||same)File.Copy(source,target,false);
        else File.Move(source,target);
        if(!File.Exists(target)||(!copy&&!same&&File.Exists(source)))return null;
        return new ShelfResult{source=source,path=target,moved=!copy&&!same};
    }
    void ApplyDrop(IEnumerable<ShelfResult> done){
        foreach(var result in done){
            int i=data.Files.FindIndex(f=>string.Equals(f,result.source,StringComparison.OrdinalIgnoreCase));
            if(i<0)continue;
            chosen.Remove(data.Files[i]);
            if(!data.KeepDropped)data.Files.RemoveAt(i);
            else if(result.moved)data.Files[i]=result.path;
        }
        Changed();canResume=false;
    }
    async void StartShelfDrag(UIElement source,string[] items){
        if(shelfDrag||privacy||items.Length==0)return;
        bool copy=data.CopyDrops;
        var point=new System.Drawing.Point();IntPtr root=IntPtr.Zero;
        bool folderDrop=false,released=false;
        QueryContinueDragEventHandler release=(sender,e)=>{
            if(e.EscapePressed||privacy||(e.KeyStates&(DragDropKeyStates.RightMouseButton|DragDropKeyStates.MiddleMouseButton))!=0){e.Action=DragAction.Cancel;e.Handled=true;return;}
            if((e.KeyStates&DragDropKeyStates.LeftMouseButton)!=0)return;
            released=true;point=System.Windows.Forms.Cursor.Position;root=GetAncestor(WindowFromPoint(point),2);
            if(!ExplorerSurface(root))return;
            // Cancel the native copy before performing the verified folder operation, so a drop cannot run twice.
            folderDrop=true;e.Action=DragAction.Cancel;e.Handled=true;
        };
        shelfDrag=true;shelfReordered=false;CancelTab();
        try{
            DragDropEffects effect;
            GiveFeedbackEventHandler cursor=(sender,e)=>{
                if(!copy&&ExplorerSurface(GetAncestor(WindowFromPoint(System.Windows.Forms.Cursor.Position),2))){
                    e.UseDefaultCursors=false;Mouse.SetCursor(Cursors.Arrow);e.Handled=true;
                }
            };
            source.GiveFeedback+=cursor;source.QueryContinueDrag+=release;
            try{effect=DragDrop.DoDragDrop(source,new DataObject(DataFormats.FileDrop,items),DragDropEffects.Copy);}
            finally{source.GiveFeedback-=cursor;source.QueryContinueDrag-=release;}
            if(shelfReordered||privacy||!released)return;
            var done=new List<ShelfResult>();
            if(folderDrop){
                var destination=await Task.Run(()=>FolderAt(point,root));
                if(privacy)return;
                if(destination==null){DropMessage("Drop on an open folder’s background. Files kept on Shelf.");return;}
                foreach(var file in items){
                    if(privacy)break;
                    try{
                        var result=await Task.Run(()=>PlaceFile(file,destination,copy));
                        if(result!=null){done.Add(result);ApplyDrop(new[]{result});}
                    }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(NotSupportedException){}
                }
            }else if((effect&DragDropEffects.Copy)!=0){
                foreach(var file in items)done.Add(new ShelfResult{source=file,path=file});
                ApplyDrop(done);
            }else return;
            if(tab==3&&expanded&&!privacy&&link==null)Render();
            if(done.Count<items.Length)DropMessage((items.Length-done.Count)+" not transferred. Kept on Shelf.");
        }catch(Exception){DropMessage("Drop failed. Check the destination.");}
        finally{shelfDrag=false;}
    }
    void DropMessage(string message){
        if(privacy)return;
        if(expanded)status.Text=message;
        else if(!testMode)Glance("Shelf",message);
    }
}
