using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;

partial class Island{
    static readonly string[] modes={"Normal","Click only","Hide","Open Music"};
    string activeRule="";
    IntPtr ruleWindow;
    int appMode;
    void UpdateRule(IntPtr foreground){
        if(foreground==hwnd||foreground==ruleWindow)return;
        ruleWindow=foreground;appMode=0;activeRule="";
        if(data.Apps.Count==0)return;
        int pid;GetWindowThreadProcessId(foreground,out pid);
        try{using(var proc=Process.GetProcessById(pid)){
            activeRule=proc.ProcessName.ToLowerInvariant();
            data.Apps.TryGetValue(activeRule,out appMode);
        }}catch{}
    }
    void AppSettings(){
        var row=Row();var name=Input("",263);HintName(name,"Executable name, for example chrome.exe");
        row.Children.Add(name);
        Choice(row,"Choose app…",()=>{
            var picker=new Microsoft.Win32.OpenFileDialog{Filter="Applications|*.exe"};
            if(picker.ShowDialog(preferences)==true)name.Text=picker.SafeFileName;
        },false,130);
        Choice(row,"Add rule",()=>{
            string key=name.Text.Trim().ToLowerInvariant();
            if(key.EndsWith(".exe"))key=key.Substring(0,key.Length-4);
            if(key.Length==0||key.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())>=0||key=="nimi"){prefMessage.Text="Enter an app name such as chrome.exe.";return;}
            ChangePref(()=>{if(!data.Apps.ContainsKey(key))data.Apps.Add(key,1);ruleWindow=IntPtr.Zero;});
        },true,99);
        contentPane.Children.Add(Paragraph("Choose a program or enter its executable name. Rules apply while that app is in front. Full-screen hiding takes priority.",500));
        row.Margin=new Thickness(0,14,0,18);contentPane.Children.Add(row);
        foreach(string key in data.Apps.Keys.OrderBy(s=>s).ToArray()){
            string app=key;
            SelectRow(app+".exe","Choose Normal to remove this rule.",modes,data.Apps[key],i=>{
                if(i==0)data.Apps.Remove(app);else data.Apps[app]=i;ruleWindow=IntPtr.Zero;
            });
        }
        prefMessage.Text="App rules also apply to other programs with the same executable name.";
    }
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    string KeyName(int index){return data.Keys[index]==' '?"Space":data.Keys[index].ToString();}
    string Shortcut(int index){return "Ctrl + Alt + "+KeyName(index);}
    readonly bool[] bound=new bool[5];
    void BindKeys(){
        conflicts="";
        for(int i=0;i<5;i++){
            if(!bound[i])bound[i]=RegisterHotKey(hwnd,i+1,0x4003,data.Keys[i]);
            if(!bound[i])conflicts+=" "+KeyName(i);
        }
    }
    void ChangeKey(int index,char key){
        if(key==data.Keys[index])return;
        if(data.Keys.Contains(key)){prefMessage.Text="Already used by Nimi. Choose a different key.";return;}
        char[] original=data.Keys.ToCharArray();
        if(bound[index]){UnregisterHotKey(hwnd,index+1);bound[index]=false;}
        var next=(char[])original.Clone();next[index]=key;data.Keys=new string(next);BindKeys();
        if(!bound[index]){data.Keys=new string(original);BindKeys();prefMessage.Text="Windows could not register that shortcut. Your previous key was kept.";}
    }
    void ShortcutRows(){
        string[] actions={"Open or close","Clipboard history","Floating note","Privacy mode","Undo"};
        string[] help={"Toggle the island from any app.","Search your recent copies.","Write above other apps.","Hide personal content.","Restore or choose a recent item."};
        const string keys=" ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        for(int i=0;i<5;i++){
            int slot=i;SelectRow(actions[i],help[i],keys.Select(k=>"Ctrl + Alt + "+(k==' '?"Space":k.ToString())).ToArray(),keys.IndexOf(data.Keys[i]),n=>ChangeKey(slot,keys[n]));
        }
        prefMessage.Text=conflicts.Length==0?"Changes take effect immediately. Ctrl + Tab cycles visible tabs.":"Unavailable shortcuts   ·   Ctrl + Alt +"+conflicts;
    }
    static Style darkScroll;
    static void ThemeScroll(FrameworkElement root){
        if(darkScroll==null)darkScroll=(Style)XamlReader.Parse(
        @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
            <Setter Property='Width' Value='8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
            <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
            <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
            <Track.Thumb><Thumb><Thumb.Style><Style TargetType='Thumb'><Setter Property='Opacity' Value='0'/><Style.Triggers>
            <DataTrigger Binding='{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=ScrollViewer}}' Value='True'><Setter Property='Opacity' Value='1'/></DataTrigger>
            <Trigger Property='IsDragging' Value='True'><Setter Property='Opacity' Value='1'/></Trigger>
            </Style.Triggers></Style></Thumb.Style><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#585C64' CornerRadius='3' Margin='2,1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
            <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
            </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
        root.Resources[typeof(ScrollBar)]=darkScroll;
    }
}
