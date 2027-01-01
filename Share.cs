using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

[ComImport,Guid("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ShareInterop {
    IntPtr GetForWindow(IntPtr hwnd,ref Guid iid);
    void ShowShareUIForWindow(IntPtr hwnd);
}
partial class Island {
    [DllImport("combase.dll",CharSet=CharSet.Unicode)]
    static extern int WindowsCreateString(string value,int length,out IntPtr h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out ShareInterop factory);
    DataTransferManager transfer;
    ShareInterop share;
    StorageFile[] outgoing;
    void ConnectShare(){
        if(transfer!=null)return;
        string full="Windows.ApplicationModel.DataTransfer.DataTransferManager";
        IntPtr h;Marshal.ThrowExceptionForHR(WindowsCreateString(full,full.Length,out h));
        try{
            Guid iid=typeof(ShareInterop).GUID;
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(h,ref iid,out share));
            Guid managerId=new Guid("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C");
            IntPtr ptr=share.GetForWindow(hwnd,ref managerId);
            try{transfer=(DataTransferManager)Marshal.GetObjectForIUnknown(ptr);}finally{Marshal.Release(ptr);}
            transfer.DataRequested+=(sender,args)=>{
                if(privacy||outgoing==null){args.Request.FailWithDisplayText("Sharing cancelled");return;}
                args.Request.Data.Properties.Title=outgoing.Length==1?outgoing[0].Name:"Nimi files";
                args.Request.Data.SetStorageItems(outgoing.Cast<IStorageItem>().ToArray(),true);
            };
        }finally{WindowsDeleteString(h);}
    }
    async void ShareFiles(string[] paths){
        if(privacy||paths.Length==0){status.Text="Choose an available file.";return;}
        try{
            ConnectShare();
            var selected=await System.Threading.Tasks.Task.WhenAll(paths.Select(f=>Result(StorageFile.GetFileFromPathAsync(f))));
            if(privacy||!expanded||tab!=3)return;
            outgoing=selected;share.ShowShareUIForWindow(hwnd);Handoff("Windows Share");
        }catch(Exception ex){status.Text="Sharing unavailable • "+ex.GetType().Name;}
    }
}
