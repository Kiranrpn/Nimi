using System;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using Windows.Devices.Radios;

partial class Island {
    void OpenBluetoothWizard(){
        Launch(Path.Combine(Environment.SystemDirectory,"fsquirt.exe"));
    }
    string[] retryPaths;
    DateTime retryUntil;
    bool launching;
    bool HasRetry(){return !privacy&&retryPaths!=null&&DateTime.Now<retryUntil;}
    void PickTransfer(){
        if(privacy||dialog)return;
        dialog=true;
        try{
            var picker=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Title="Choose files to send"};
            if(picker.ShowDialog(this)==true){Open(3,true);SendMenu(picker.FileNames);}
        }finally{dialog=false;}
    }
    void RetryMenu(){
        if(!HasRetry()){retryPaths=null;Render();return;}
        var items=retryPaths;retryPaths=null;SendMenu(items);
    }
    static async Task<string> RadioStatus(){
        bool wifi=NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211&&n.OperationalStatus==OperationalStatus.Up);
        string bt="unknown";
        try{
            var radios=await Result(Radio.GetRadiosAsync());
            var bluetooth=radios.Where(r=>r.Kind==RadioKind.Bluetooth).ToArray();
            if(bluetooth.Any(r=>r.State==RadioState.On))bt="on";
            else if(bluetooth.Length>0)bt="off";
        }catch(Exception){}
        return "Bluetooth "+bt+"   ·   Wi-Fi "+(wifi?"connected":"disconnected");
    }
    static IntPtr GooglePicker(){
        foreach(var process in Process.GetProcessesByName("nearby_share")){
            using(process)try{
                IntPtr h=process.MainWindowHandle;
                if(h!=IntPtr.Zero&&IsWindowVisible(h))return h;
            }catch(InvalidOperationException){}
        }
        return IntPtr.Zero;
    }
    async Task<bool> StartPicker(string[] files){
        if(files.Any(f=>!File.Exists(f)))throw new FileNotFoundException();
        QuickShare(files,true);
        for(int i=0;i<32;i++){
            await Task.Delay(225);
            if(privacy)return false;
            var handle=GooglePicker();
            if(handle==IntPtr.Zero)continue;
            if(IsIconic(handle)){ShowWindowAsync(handle,9);continue;}
            if(i<2)continue;
            if(GetForegroundWindow()==hwnd)SetForegroundWindow(handle);
            return true;
        }
        return false;
    }
    async void Android(string[] files){
        if(launching||privacy)return;
        launching=true;
        status.Text="Opening Quick Share   ·   Unlock your phone and select Receive.";
        try{
            bool active=await StartPicker(files);
            if(privacy)return;
            if(active){
                Handoff("Quick Share");
            }else if(!privacy){
                if(!expanded)Open(3,false);
                if(tab==3){SendMenu(files);status.Text="Picker not visible. Retry or use a QR link on trusted Wi-Fi.";}
            }
        }catch(Exception){
            if(!privacy&&expanded&&tab==3)status.Text="Quick Share unavailable. Use Windows Share or a QR link.";
        }finally{launching=false;}
    }
    async void DestinationPanel(string[] files){
        lastShare=null;retryPaths=files;retryUntil=DateTime.Now.AddMinutes(10);
        ClearDetail();
        var top=Row();body.Children.Add(top);
        IconButton(top,"\uE72B","Return to shelf",Render);
        if(files.Length>1){var fan=new Canvas{Width=82,Height=31};FillFan(fan,files);top.Children.Add(fan);}
        top.Children.Add(Label(files.Length==1?Path.GetFileName(files[0]):files.Length+" files",14,white,files.Length==1?279:197));
        Btn(top,"Troubleshoot",()=>DiscoveryHelp(files));
        var row=Row();row.Margin=new Thickness(0,8,0,0);body.Children.Add(row);
        Destination(row,"\uE8EA","Android","Quick Share",()=>{RememberDestination(0);Android(files);},data.Destination==0||files.Length>1&&data.Destination==2);
        Destination(row,"\uE7F8","Windows PC","Nearby sharing",()=>{RememberDestination(1);ShareFiles(files);},data.Destination==1);
        if(files.Length==1)Destination(row,"\uE8C8","QR link","Web browser",()=>{RememberDestination(2);StartLink(files[0]);},data.Destination==2);
        else Destination(row,"\uE702","Bluetooth","File wizard",OpenBluetoothWizard,false);
        status.Text="Checking local wireless connections…";SlideIfEnabled();
        try{
            var info=await RadioStatus();
            if(top.IsVisible&&link==null&&expanded&&!launching&&tab==3&&!privacy)ShowConnection(info);
        }catch{}
    }
    void Destination(Panel row,string glyph,string label,string hint,Action callback,bool featured){
        var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var color=featured?Brushes.Black:white;
        stack.Children.Add(Glyph(glyph,18,color,144));
        var title=Label(label,14,color,144);title.TextAlignment=TextAlignment.Center;title.FontWeight=FontWeights.SemiBold;stack.Children.Add(title);
        var note=Label(hint,11,featured?Paint("#174C41"):muted,144);note.TextAlignment=TextAlignment.Center;stack.Children.Add(note);
        var b=Btn(row,"",callback,false,145,hint);
        b.Padding=new Thickness(0);b.Child=stack;b.Height=82;b.Background=featured?mint:tile;b.CornerRadius=new CornerRadius(15);
    }
    void DiscoveryHelp(string[] files){
        ClearDetail();var line=Row();body.Children.Add(line);
        Btn(line,"‹ Back",()=>SendMenu(files));Btn(line,"Bluetooth",()=>Launch("ms-settings:bluetooth"));
        Btn(line,"PC sharing",()=>Launch("ms-settings:crossdevice"));Btn(line,"File wizard",OpenBluetoothWizard);
        var detail=Label("Android   Open Quick Share → Receive on your unlocked phone.\nKeep Wi-Fi and Bluetooth on and the devices close together.\n\nPC   Turn on Nearby sharing on both PCs. Check visibility under\nSettings → System → Nearby sharing.",13,white,455);
        detail.Margin=new Thickness(0,6,0,0);body.Children.Add(detail);
        status.Text="Use the same Wi-Fi. Device discovery can take a moment.";SlideIfEnabled();
    }
}
