using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Island{
    string lastShare;
    DateTime lastHandoff;
    void Handoff(string platform){
        lastShare=platform;lastHandoff=DateTime.Now;
        RememberAlert(platform+" picker opened");
        Collapse();
        if(!data.NoFiles)Glance(platform+" opened",platform=="Quick Share"?"Choose your phone there":"Choose the receiving PC",null,"\uE72D");
    }
    void HandoffDetails(){
        if(!HasRetry()){Render();return;}
        ClearDetail();
        var a=Row();body.Children.Add(a);
        IconButton(a,"\uE72B","Shelf",Render);
        a.Children.Add(Label(lastShare+"   ·   "+ClockText(lastHandoff),15,white,295));
        Btn(a,"Retry",RetryLast,true);
        var note=Paragraph(lastShare=="Quick Share"?
            "Check progress in Quick Share. If your phone is missing, open Quick Share → Receive on the unlocked phone and keep both devices nearby.":
            "Check progress in Windows Share. Turn on Nearby sharing on both PCs and make sure the receiving PC is visible.",445);
        note.Margin=new Thickness(0,8,0,7);body.Children.Add(note);
        var r=Row();body.Children.Add(r);
        if(lastShare=="Quick Share")Btn(r,"Show picker",()=>{
            var h=GooglePicker();if(h==IntPtr.Zero){status.Text="Picker closed. Select Retry to choose the files again.";return;}
            if(IsIconic(h))ShowWindowAsync(h,9);SetForegroundWindow(h);
        });
        Btn(r,"Troubleshoot",()=>{if(HasRetry())DiscoveryHelp(retryPaths);else Render();});
        if(retryPaths.Length==1)Btn(r,"QR instead",()=>{if(HasRetry())StartLink(retryPaths[0]);else Render();});
        status.Text="The recipient app handles delivery. Nimi can only verify handoff.";
        SlideIfEnabled();
    }
    void ShowConnection(string info){
        if(info.Contains("Bluetooth off"))status.Text="Bluetooth is off. Open Troubleshoot to turn it on.";
        else if(info.Contains("Wi-Fi disconnected"))status.Text="Wi-Fi is disconnected. Connect both devices to the same Wi-Fi.";
        else status.Text=info+"   ·   Retry in Shelf for 10 min";
    }
    void ExpireTransfer(){
        if(retryPaths==null||DateTime.Now<=retryUntil)return;
        retryPaths=null;lastShare=null;
        if(expanded&&tab==3&&link==null&&!launching)Render();
    }
}
