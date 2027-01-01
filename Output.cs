using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.IO;

[ComImport,Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]class PolicyClient{}
[ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface DefaultPolicy{
    void GetMixFormat();void GetDeviceFormat();void ResetDeviceFormat();void SetDeviceFormat();
    void GetProcessingPeriod();void SetProcessingPeriod();void GetShareMode();void SetShareMode();
    void GetPropertyValue();void SetPropertyValue();
    [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoints{
    void GetCount(out uint count);
    void Item(uint index,out Endpoint endpoint);
}
[ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface SoundProperties{
    void Count(out uint count);void Key(uint index,IntPtr ptr);
    void GetValue(ref SoundKey key,out SoundValue value);
}
[StructLayout(LayoutKind.Sequential)]struct SoundKey{public Guid fmt;public uint pid;}
[StructLayout(LayoutKind.Explicit,Size=24)]struct SoundValue{[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr text;}
partial class Island{
    [DllImport("ole32.dll")]static extern int PropVariantClear(ref SoundValue value);
    class Output{public string name,id;public bool selected;}
    static List<Output> Outputs(){
        var devices=new List<Output>();
        var factory=(Enumerator)new AudioDevices();Endpoint current;Endpoints endpoints;
        factory.GetDefaultAudioEndpoint(0,1,out current);string selected;current.GetId(out selected);
        factory.EnumAudioEndpoints(0,1,out endpoints);uint count;endpoints.GetCount(out count);
        var key=new SoundKey{fmt=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),pid=14};
        for(uint i=0;i<count;i++){
            Endpoint ep;endpoints.Item(i,out ep);string id;ep.GetId(out id);
            SoundProperties properties;ep.OpenPropertyStore(0,out properties);
            SoundValue value;properties.GetValue(ref key,out value);
            try{if(value.type==31)devices.Add(new Output{name=Marshal.PtrToStringUni(value.text),id=id,selected=id==selected});}
            finally{PropVariantClear(ref value);}
        }
        return devices;
    }
    bool pickingAudio;
    async void OutputPanel(){
        if(privacy)return;
        pickingAudio=true;reusableMusic=false;ClearDetail();
        var a=Row();body.Children.Add(a);
        Btn(a,"‹ Music",Render);Btn(a,"Windows mixer",()=>WinShortcut(86,true));
        Btn(a,"Sound settings",()=>Launch("ms-settings:sound"));
        var list=new StackPanel();body.Children.Add(Scroll(list));status.Text="Finding playback devices…";
        try{
            var endpoints=await Task.Run(()=>Outputs());
            if(!expanded||!pickingAudio||!a.IsVisible)return;
            foreach(var output in endpoints){
                var ep=output;var row=Row();row.Margin=new Thickness(0,5,0,0);list.Children.Add(row);
                Btn(row,(ep.selected?"✓   ":"")+ep.name,()=>SwitchOutput(ep),ep.selected,407,ep.name);
            }
            status.Text="Change Windows playback output   ·   Calls keep their own device.";
        }catch(Exception){status.Text="Use Windows mixer to select the output.";}
        SlideIfEnabled();
    }
    void SwitchOutput(Output item){
        if(item.selected)return;
        try{
            var policy=(DefaultPolicy)new PolicyClient();
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(item.id,1));
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(item.id,0));
            refreshAt=0;CheckVolume();OutputPanel();
        }catch(Exception){status.Text="Use Windows mixer to finish switching.";}
    }
    static ImageSource Badge(string source){
        if(string.IsNullOrWhiteSpace(source))return null;
        if(!Path.IsPathRooted(source)||source.StartsWith(@"\\")||!source.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(source))return null;
        try{using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(source)){
            var bitmap=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(20,20));
            bitmap.Freeze();return bitmap;
        }}catch{return null;}
    }
    ImageSource appIcon;
    Grid Artwork(Border art){
        var stack=new Grid{Width=79,Height=68};
        art.HorizontalAlignment=HorizontalAlignment.Left;art.VerticalAlignment=VerticalAlignment.Top;
        stack.Children.Add(art);
        if(appIcon!=null){
            var icon=Box(new Image{Source=appIcon,Width=18,Height=18},tile,7,2);
            icon.HorizontalAlignment=HorizontalAlignment.Right;icon.VerticalAlignment=VerticalAlignment.Bottom;icon.Margin=new Thickness(0,0,8,0);icon.IsHitTestVisible=false;
            stack.Children.Add(icon);
        }
        return stack;
    }
}
