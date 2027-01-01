using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Island {
    void AppearanceSample(){
        var row=Row();row.HorizontalAlignment=HorizontalAlignment.Center;
        bool badge=data.RestIndicator==1||data.RestIndicator==2&&(!data.HideZeroAlerts||AlertCount!=0);
        if((data.IslandSize==0||!badge)&&(!data.NoSpark||data.Pet!=0)){
            var icon=new Pet{Width=data.Pet==0?18:26,Height=28};
            icon.SetKind(data.Pet,0);row.Children.Add(icon);
        }
        var text=Label(IdleText(ClockText(DateTime.Now)),13,white);
        if(!Mini&&text.Text.Length>0)row.Children.Add(text);
        if(badge){var indicator=Row();BadgeContents(indicator,data.RestIndicator);row.Children.Add(indicator);}
        if(data.RestIndicator==0&&!data.HideMeter&&data.IslandSize==0)row.Children.Add(MeterView(new ScaleTransform[7]));
        BalanceRow(row,text);
        var island=Box(row,Brushes.Black,18,0);island.Width=RestWidth;island.Height=36;
        if(!Mini&&data.Style!=2)island.CornerRadius=new CornerRadius(0,0,18,18);
        island.VerticalAlignment=data.Style==2?VerticalAlignment.Center:VerticalAlignment.Top;
        var sample=Box(island,new LinearGradientBrush(Color.FromRgb(52,87,90),Color.FromRgb(54,49,77),14),13,0);
        sample.Height=69;sample.Margin=new Thickness(0,0,0,9);contentPane.Children.Add(sample);
    }
    void NotificationOptions(){
        Toggle("Song changes","Preview a new track.",!data.NoSongs,()=>data.NoSongs=!data.NoSongs);
        Toggle("Volume","Volume and mute adjustments.",!data.NoVolume,()=>data.NoVolume=!data.NoVolume);
        Toggle("Brightness","When reported by your display.",!data.NoBrightness,()=>data.NoBrightness=!data.NoBrightness);
        Toggle("Power","Charging and low battery.",!data.NoPower,()=>data.NoPower=!data.NoPower);
        Toggle("Bluetooth","Connected device and battery.",!data.NoDevices,()=>data.NoDevices=!data.NoDevices);
        Toggle("Meetings","Upcoming meeting reminders.",!data.NoMeetings,()=>data.NoMeetings=!data.NoMeetings);
        Toggle("Focus","Session completion sound and break offer.",!data.NoFocus,()=>data.NoFocus=!data.NoFocus);
        Toggle("Alarms","Play sound and show snooze controls.",!data.NoAlarms,()=>data.NoAlarms=!data.NoAlarms);
        Toggle("Sharing","Show sharing app handoffs.",!data.NoFiles,()=>data.NoFiles=!data.NoFiles);
        if(data.QuietPeeks)prefMessage.Text="Activity previews are off in Appearance.";
    }
    void AboutPage(){
        var brand=Row();brand.Margin=new Thickness(4,0,0,12);
        brand.Children.Add(Label("✦",30,mint,44));
        var identity=new StackPanel();
        identity.Children.Add(Heading("Nimi for Windows   ·   "+CurrentRelease.ToString(3),18));
        var credit=Row();credit.Children.Add(Label("Built with ",13,subInk));
        credit.Children.Add(Label("❤",15,Paint("#FF8195")));credit.Children.Add(Label(" by Kiran",13,subInk));
        identity.Children.Add(credit);brand.Children.Add(identity);contentPane.Children.Add(brand);
        UpdateSettings();
        ActionRow("User guide","Read the guide included with this copy.","Open guide",()=>{
            string path=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"README.md");
            if(!System.IO.File.Exists(path))path=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","README.md"));
            if(System.IO.File.Exists(path))Launch(path);else prefMessage.Text="Guide not found alongside this copy.";
        });
        if(!failed)prefMessage.Text="Updates open on GitHub. Quit Nimi before running a new installer.";
    }
    void SearchSettings(StackPanel list,string query){
        string[] words={"login startup hover last tab smart monitor display fullscreen shake idle","appearance expanded battery header clock icon sparkle clock time name size mini small style pet motion light preview","music audio visualizer browser waveform titles player speaker","sharing settings shelf drag drop move copy remove nearby devices batteries calendar outlook undo windows recovery folder","privacy camera history clipboard clear","keyboard shortcuts ctrl keys","tabs hover switch click clicked reorder show hide open island to default last used smart fixed startup","apps rules click","notifications volume brightness power bluetooth meetings alarms focus songs sharing","about version updates guide"};
        list.Children.Clear();var q=query.Trim();
        foreach(UIElement child in contentPane.Children.Cast<UIElement>().Skip(2))child.Visibility=q==""?Visibility.Visible:Visibility.Collapsed;
        if(q=="")return;
        for(int i=0;i<words.Length;i++){
            int n=i;if((sectionTitles[i]+" "+words[i]).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
            var b=Choice(list,sectionTitles[i],()=>ShowCategory(n));b.Margin=new Thickness(0,0,0,6);
        }
        if(list.Children.Count==0)list.Children.Add(Label("No matching settings",14,muted));
    }
    void ResetPage(int n){
        if(MessageBox.Show(preferences,"Restore "+sectionTitles[n]+" defaults? Saved notes, files and copies will be kept.","Nimi",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        ChangePref(()=>{
            switch(n){
                case 0:data.OpenMode=0;data.IdleHide=data.DisableShake=data.AllowFullscreen=data.Follow=false;data.Display=null;break;
                case 1:data.HideZeroAlerts=data.HideHeaderClock=data.HideHeaderBattery=false;data.RestIndicator=data.Style=data.Pet=0;data.NoSpark=data.NoClock=data.HideName=data.Twelve=data.Reduce=data.NoLight=data.HoverPeek=data.QuietPeeks=data.IconsOnly=false;data.Hover=true;CompactChange(0);break;
                case 2:data.PreferApps=true;data.Player=null;data.HideMeter=data.CalmBrowser=data.HideBrowser=data.NoScroll=false;metadataDirty=true;break;
                case 3:data.CopyDrops=data.KeepDropped=data.Outlook=false;outlook.Clear();break;
                case 4:data.Rich=true;data.Capture=data.Sources=false;break;
                case 5:for(int i=0;i<5;i++){if(bound[i])UnregisterHotKey(hwnd,i+1);bound[i]=false;}data.Keys=" VNPZ";BindKeys();break;
                case 6:data.ClickTabs=false;data.OpenMode=0;data.HiddenTabs=0;data.TabOrder="012345";break;
                case 7:data.Apps.Clear();ruleWindow=IntPtr.Zero;break;
                case 8:data.NoSongs=data.NoPower=data.NoDevices=data.NoVolume=data.NoBrightness=data.NoMeetings=data.NoFiles=data.NoFocus=data.NoAlarms=false;break;
            }
        });
    }
}
