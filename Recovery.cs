using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Island {
    class DeletedItem{public string name,origin,key;public DateTime deleted;}
    static List<DeletedItem> Recycled(string restoreKey){
        var found=new List<DeletedItem>();
        var shellType=Type.GetTypeFromProgID("Shell.Application");
        dynamic shell=Activator.CreateInstance(shellType);
        dynamic bin=shell.NameSpace(10);
        dynamic items=bin.Items();
        int count=Math.Min(500,(int)items.Count);
        for(int i=0;i<count;i++){
            dynamic item=items.Item(i);if(item==null)continue;
            string key=item.Path;
            if(restoreKey!=null){
                if(restoreKey!=key)continue;
                item.InvokeVerb("undelete");return found;
            }
            var r=new DeletedItem{name=item.Name,key=key,origin=bin.GetDetailsOf(item,1)};
            DateTime parsed;
            if(DateTime.TryParse(bin.GetDetailsOf(item,2),out parsed))r.deleted=parsed;
            found.Add(r);
        }
        if(restoreKey!=null)throw new FileNotFoundException();
        return found.OrderByDescending(x=>x.deleted).Take(40).ToList();
    }
    async void Recovery(){
        if(privacy)return;
        ClearDetail();var bar=Row();body.Children.Add(bar);
        Btn(bar,"‹ Undo",UndoPage);Btn(bar,"Open Recycle Bin",()=>Launch("shell:RecycleBinFolder"));
        Btn(bar,"Refresh",Recovery);
        var list=new StackPanel();body.Children.Add(Scroll(list));status.Text="Reading Recycle Bin…";
        try{
            var items=await Task.Run(()=>Recycled(null));
            if(!expanded||privacy||!bar.IsVisible)return;
            foreach(var item in items){
                var file=item;
                var line=Row();line.Margin=new Thickness(0,3,0,0);list.Children.Add(line);
                var title=Label(file.name,13,white,316);HintName(title,file.origin);line.Children.Add(title);
                Btn(line,"Restore",()=>RestoreDeleted(file),false,85);
            }
            status.Text=items.Count==0?"The Recycle Bin is empty.":"Hover a name for its original folder. Windows handles conflicts.";
        }catch{status.Text="Open Recycle Bin to restore items with Windows.";}
    }
    async void RestoreDeleted(DeletedItem file){
        if(privacy||dialog)return;
        dialog=true;
        try{
            if(MessageBox.Show(this,"Restore "+file.name+" to "+file.origin+"?","Nimi",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            Recycled(file.key);status.Text="Restore requested from Windows.";
            await Task.Delay(700);if(expanded&&!privacy&&tab==6)Recovery();
        }catch{status.Text="Open Recycle Bin to restore this item with Windows.";}
        finally{dialog=false;}
    }
}
