using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Windows.Foundation;
using Windows.Security.Credentials.UI;

[ComImport,Guid("39E050C3-4E74-441A-8DC0-B81104DF949C"),InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
interface IHelloWindow {
    [PreserveSig]int RequestVerificationForWindowAsync(IntPtr owner,IntPtr message,ref Guid iid,out IntPtr result);
}
partial class Island {
    [DllImport("combase.dll",EntryPoint="RoGetActivationFactory")]
    static extern int HelloFactory(IntPtr name,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IHelloWindow factory);
    static IHelloWindow Hello(){
        string type="Windows.Security.Credentials.UI.UserConsentVerifier";
        IntPtr name;Marshal.ThrowExceptionForHR(WindowsCreateString(type,type.Length,out name));
        try{
            Guid iid=typeof(IHelloWindow).GUID;IHelloWindow api;
            Marshal.ThrowExceptionForHR(HelloFactory(name,ref iid,out api));
            return api;
        }finally{WindowsDeleteString(name);}
    }
    bool verified,verifying;
    static bool Excluded(string process){
        if(string.IsNullOrWhiteSpace(process))return false;
        return new[]{"1password","onepassword","bitwarden","keepass","dashlane","lastpass","keeperpassword","nordpass","protonpass","enpass","roboform","sticky password"}.Any(a=>process.StartsWith(a,StringComparison.OrdinalIgnoreCase));
    }
    async void VerifyCopies(bool change){
        if(verifying||privacy||testMode)return;
        verifying=true;dialog=true;pinned=true;Activate();
        try{
            var available=await Result(UserConsentVerifier.CheckAvailabilityAsync());
            if(available!=UserConsentVerifierAvailability.Available){status.Text="Windows Hello unavailable • "+available;return;}
            var api=Hello();
            string reason=change?"Turn off Nimi clipboard lock":"View Nimi clipboard history";
            Guid inspectable=new Guid("AF86E2E0-B12D-4C6A-9C5A-D7AA65101E90");
            IntPtr msg,raw=IntPtr.Zero;
            Marshal.ThrowExceptionForHR(WindowsCreateString(reason,reason.Length,out msg));
            IAsyncOperation<UserConsentVerificationResult> op;
            try{
                Marshal.ThrowExceptionForHR(api.RequestVerificationForWindowAsync(hwnd,msg,ref inspectable,out raw));
                op=(IAsyncOperation<UserConsentVerificationResult>)Marshal.GetObjectForIUnknown(raw);
            }finally{WindowsDeleteString(msg);if(raw!=IntPtr.Zero)Marshal.Release(raw);}
            for(int i=0;op.Status==AsyncStatus.Started;i++){
                if(i>1200||privacy||!expanded){op.Cancel();return;}
                await Task.Delay(100);
            }
            if(op.GetResults()!=UserConsentVerificationResult.Verified||privacy||!expanded){status.Text="Verification canceled.";return;}
            if(change&&tab==6){data.LockCopies=false;verified=false;Changed();Open(4,true);}
            else if(!change&&tab==4){verified=true;Render();}
        }catch(Exception){status.Text="Verification unavailable. Check Windows Hello in sign-in settings.";}
        finally{dialog=false;verifying=false;}
    }
    static bool CameraBusy(){
        try{
            using(var camera=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam")){
                if(camera==null)return false;
                foreach(string name in camera.GetSubKeyNames()){
                    using(var key=camera.OpenSubKey(name)){
                        if(key==null)continue;
                        if(CameraInUse(key))return true;
                        if(name=="NonPackaged")foreach(string child in key.GetSubKeyNames())
                            using(var entry=key.OpenSubKey(child))if(entry!=null&&CameraInUse(entry))return true;
                    }
                }
            }
        }catch(Exception){}
        return false;
    }
    static bool CameraInUse(Microsoft.Win32.RegistryKey key){
        return Convert.ToInt64(key.GetValue("LastUsedTimeStart",0L))>Convert.ToInt64(key.GetValue("LastUsedTimeStop",0L));
    }
    bool cameraReported,checkingCamera;
    double nextCamera;
    async void PollCamera(){
        if(!data.Camera||testMode){cameraReported=false;return;}
        if(checkingCamera||clock.Elapsed.TotalSeconds<nextCamera)return;
        checkingCamera=true;nextCamera=clock.Elapsed.TotalSeconds+3;
        cameraReported=await Task.Run(()=>CameraBusy());
        checkingCamera=false;
    }
}
