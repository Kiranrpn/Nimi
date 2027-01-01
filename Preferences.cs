using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;

partial class Island {
    Window preferences;
    ScrollViewer prefScroll;
    readonly System.Collections.Generic.Dictionary<string,Border> toggles=new System.Collections.Generic.Dictionary<string,Border>();
    StackPanel side,contentPane;
    TextBlock prefMessage;
    int category;
    readonly string[] sectionTitles={"General","Appearance","Music","Productivity","Privacy","Shortcuts","Tabs","Apps","Notifications","About"};
    readonly string[] sectionGlyphs={"\uE713","\uE790","\uE8D6","\uE787","\uE72E","\uE765","\uE8A9","\uE71D","\uEA8F","\uE946"};
    static readonly Brush panelInk=Paint("#16171C"),cardInk=Paint("#212329"),subInk=Paint("#B1B6BF");
    static TextBlock Heading(string text,double size=22){
        var t=Label(text,size);t.FontWeight=FontWeights.SemiBold;return t;
    }
    static TextBlock Paragraph(string text,double width,double size=13){
        var t=Label(text,size,subInk,width);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;t.LineHeight=size*1.42;return t;
    }
    static void KeyboardClick(Border b,Action action){
        b.Focusable=true;
        b.KeyDown+=(s,e)=>{if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;action();}};
        b.GotKeyboardFocus+=delegate{b.BorderBrush=mint;b.BorderThickness=new Thickness(1);};
        b.LostKeyboardFocus+=delegate{b.BorderThickness=new Thickness(0);};
    }
    static Border Choice(Panel panel,string text,Action action,bool active=false,double width=double.NaN){
        var button=Btn(panel,text,action,active,width);
        button.Height=32;button.CornerRadius=new CornerRadius(9);
        button.Padding=new Thickness(10,4,10,4);
        KeyboardClick(button,action);return button;
    }
    static void FadePane(FrameworkElement pane){
        pane.BeginAnimation(OpacityProperty,new DoubleAnimation(.5,1,TimeSpan.FromMilliseconds(150)));
        var transform=new TranslateTransform();pane.RenderTransform=transform;
        transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(5,0,TimeSpan.FromMilliseconds(175)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    FrameworkElement PreferenceView(){
        var grid=new Grid{Width=780,Height=532,Background=panelInk};
        ThemeScroll(grid);grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(194)});
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        side=new StackPanel{Margin=new Thickness(14,24,14,12)};
        var left=Box(side,Paint("#101115"),0,0);grid.Children.Add(left);
        var right=new StackPanel{Margin=new Thickness(26,24,26,14)};
        Grid.SetColumn(right,1);grid.Children.Add(right);
        contentPane=new StackPanel{Width=512,HorizontalAlignment=HorizontalAlignment.Left};
        var scroll=prefScroll=new ScrollViewer{Content=contentPane,Height=462,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        right.Children.Add(scroll);prefMessage=Label("",12,muted,528);prefMessage.Margin=new Thickness(2,9,0,0);right.Children.Add(prefMessage);
        ShowCategory(category);return grid;
    }
    void Preferences(int section=-1){
        if(section<0)section=Math.Max(0,Math.Min(data.LastSection,sectionTitles.Length-1));
        Collapse();
        if(preferences!=null){
            preferences.WindowState=WindowState.Normal;preferences.Activate();ShowCategory(section);return;
        }
        category=section;
        preferences=new Window{Title="Nimi Settings",SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            ResizeMode=ResizeMode.NoResize,Background=panelInk,Foreground=white,FontFamily=new FontFamily("Segoe UI"),
            Content=Fit(PreferenceView()),ShowInTaskbar=true,UseLayoutRounding=true};
        preferences.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)preferences.Close();};
        preferences.Closed+=delegate{preferences=null;prefScroll=null;toggles.Clear();contentPane=null;side=null;prefMessage=null;};
        preferences.Show();preferences.Activate();
    }
    static FrameworkElement Fit(FrameworkElement root){
        double factor=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-32)/root.Width,(SystemParameters.WorkArea.Height-58)/root.Height));
        return new Viewbox{Width=root.Width*factor,Height=root.Height*factor,Child=root};
    }
    void ChangePref(Action change){
        if(prefMessage!=null)prefMessage.Text="";change();SyncClipboardListener();Changed();UpdatePet();Position();UpdateSummary();Draw();reusableMusic=false;if(expanded)Render();
        if(contentPane!=null){var message=prefMessage.Text;ShowCategory(category,false);if(message!="")prefMessage.Text=message;}
    }
    void IslandTool(int tabIndex,Action action){
        if(preferences!=null)preferences.Close();
        Open(tabIndex,true);if(!privacy)action();else status.Text="Turn privacy off to open this tool.";
    }
    StackPanel Setting(string title,string detail){
        TextBlock heading,description;
        return Setting(title,detail,out heading,out description);
    }
    StackPanel Setting(string title,string detail,out TextBlock heading,out TextBlock description){
        var row=Row();var words=new StackPanel{Width=316,VerticalAlignment=VerticalAlignment.Center};
        heading=Heading(title,14);words.Children.Add(heading);
        description=Paragraph(detail,308,12);description.Margin=new Thickness(0,3,0,0);words.Children.Add(description);
        row.Children.Add(words);var controls=Row();controls.Width=164;controls.HorizontalAlignment=HorizontalAlignment.Right;
        var dock=new Grid{Width=164};row.Children.Add(dock);dock.Children.Add(controls);
        var box=Box(row,cardInk,13,10);box.MinHeight=63;box.Margin=new Thickness(0,0,0,5);contentPane.Children.Add(box);
        return controls;
    }
    void Toggle(string title,string detail,bool on,Action act){
        var row=Setting(title,detail);row.Children.Add(Label("",12,white,116));
        var knob=Box(null,on?Paint("#10372D"):white,10,0);knob.Width=knob.Height=18;knob.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
        var track=Box(knob,on?mint:Paint("#595B66"),13,3);track.Height=24;track.Width=43;track.Cursor=Cursors.Hand;
        HintName(track,title+(on?" on":" off"));
        toggles[title]=track;
        Action toggle=()=>{bool focus=track.IsKeyboardFocused;ChangePref(act);Border next;if(toggles.TryGetValue(title,out next)){if(focus)next.Focus();if(!data.Reduce){
            var move=new TranslateTransform();next.Child.RenderTransform=move;
            move.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(on?18:-18,0,TimeSpan.FromMilliseconds(155)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        }}};
        track.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;toggle();};
        KeyboardClick(track,toggle);row.Children.Add(track);
    }
    void ActionRow(string title,string detail,string button,Action act){
        var row=Setting(title,detail);row.Children.Add(Label("",12,white,20));Choice(row,button,act,false,140);
    }
    void SelectRow(string title,string detail,string[] names,int selected,Action<int> apply){
        var row=Setting(title,detail);
        var choices=new StackPanel();
        var popup=new Popup{Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,
            PopupAnimation=data.Reduce?PopupAnimation.None:PopupAnimation.Fade,Child=Box(new ScrollViewer{Content=choices,MaxHeight=240,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},panelInk,10,5)};
        selected=Math.Max(0,Math.Min(names.Length-1,selected));
        ThemeScroll((FrameworkElement)popup.Child);Action show=()=>{popup.IsOpen=true;choices.Children[selected].Focus();((FrameworkElement)choices.Children[selected]).BringIntoView();};
        var button=Choice(row,names[selected],show,false,159);popup.PlacementTarget=button;
        var caption=Row();caption.Children.Add(Label(names[selected],13,white,120));caption.Children.Add(Glyph("\uE70D",11,subInk,17));button.Child=caption;
        button.Unloaded+=delegate{popup.IsOpen=false;};
        for(int k=0;k<names.Length;k++){
            int i=k;var option=Choice(choices,names[i],()=>{popup.IsOpen=false;ChangePref(()=>apply(i));},selected==i,169);
            option.Margin=new Thickness(0,1,0,1);
            option.KeyDown+=(s,e)=>{
                if(e.Key==Key.Escape){popup.IsOpen=false;button.Focus();e.Handled=true;}
                if(e.Key==Key.Down||e.Key==Key.Up){choices.Children[(i+names.Length+(e.Key==Key.Down?1:-1))%names.Length].Focus();e.Handled=true;}
            };
        }
    }
    void ShowCategory(int index,bool motion=true){
        category=index;if(side==null)return;if(!testMode&&data.LastSection!=index){data.LastSection=index;Changed();}toggles.Clear();side.Children.Clear();contentPane.Children.Clear();prefMessage.Text=failed?"Settings storage unavailable. Changes will not persist.":"Changes are saved on this PC.";
        var logo=Row();logo.Margin=new Thickness(9,0,0,14);logo.Children.Add(Label("✦",26,mint,37));logo.Children.Add(Heading("Nimi",24));side.Children.Add(logo);
        for(int i=0;i<sectionTitles.Length;i++){
            int section=i;bool active=section==category;
            var nav=Row();nav.Children.Add(Glyph(sectionGlyphs[i],16,active?mint:subInk,38));nav.Children.Add(Label(sectionTitles[i],14,active?white:subInk));
            var b=Box(nav,active?Paint("#253632"):Brushes.Transparent,11,4);b.Height=35;b.Margin=new Thickness(0,0,0,2);b.Cursor=Cursors.Hand;
            Action go=()=>ShowCategory(section);
            b.MouseLeftButtonUp+=delegate{go();};KeyboardClick(b,go);side.Children.Add(b);
        }
        var footer=new StackPanel{Margin=new Thickness(4,6,0,0)};side.Children.Add(footer);
        Choice(footer,"Welcome guide",()=>{if(preferences!=null)preferences.Close();Welcome();},false,152);
        
        var titleBar=Row();titleBar.Margin=new Thickness(0,0,0,15);contentPane.Children.Add(titleBar);
        var heading=Heading(sectionTitles[index],23);heading.Width=213;titleBar.Children.Add(heading);
        var search=Input("",198);HintName(search,"Search settings");search.Margin=new Thickness(0,0,7,0);
        var hint=Label("  Search settings",13,muted);hint.IsHitTestVisible=false;
        var field=new Grid();field.Children.Add(search);field.Children.Add(hint);titleBar.Children.Add(field);
        if(index!=9)Choice(titleBar,"Reset",()=>ResetPage(index),false,86);
        var results=new StackPanel();contentPane.Children.Add(results);
        search.TextChanged+=delegate{hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;SearchSettings(results,search.Text);};
        if(index==0){
            Toggle("Start at login","Open Nimi when you sign in to Windows.",!testMode&&StartsAtLogin(),LoginToggle);
            OpeningChoice();
            Toggle("Hide in full screen","Yield to full-screen apps on the island’s display.",!data.AllowFullscreen,()=>data.AllowFullscreen=!data.AllowFullscreen);
            Toggle("Hide when idle","Return to the top center or use "+Shortcut(0)+".",data.IdleHide,()=>data.IdleHide=!data.IdleHide);
            Toggle("Shake to hide","Shake sideways after hovering. Leave to restore.",!data.DisableShake,()=>data.DisableShake=!data.DisableShake);
            var screens=Forms.Screen.AllScreens;
            var names=new[]{"Primary monitor","Follow pointer"}.Concat(screens.Select((s,i)=>"Display "+(i+1)+" · "+s.Bounds.Width+"×"+s.Bounds.Height)).ToArray();
            SelectRow("Display","Stay on one monitor or follow your pointer.",names,data.Follow?1:data.Display==null?0:Math.Max(0,Array.FindIndex(screens,s=>s.DeviceName==data.Display)+2),i=>{data.Follow=i==1;data.Display=i<2?null:screens[i-2].DeviceName;});
        }else if(index==1){
            AppearanceSample();
            var sizes=Setting("Island size","Expanded controls stay the same size.");
            foreach(var size in new[]{0,1,2}){int id=size;var pick=Choice(sizes,new[]{"Full","Half","Mini"}[size],()=>ChangePref(()=>CompactChange(id)),data.IslandSize==id,49);pick.Padding=new Thickness(3);}
            SelectRow("Resting indicator",data.RestIndicator==2?"Windows notifications + unread Nimi alerts.":"Right side when idle. Music keeps its waveform.",new[]{"Audio visualizer","Battery %","Notifications","None"},data.RestIndicator,i=>{data.RestIndicator=i;if(i==2)RefreshCount(true);});
            if(data.RestIndicator==2)Toggle("Hide empty bell","Hide the bell when there are no alerts.",data.HideZeroAlerts,()=>data.HideZeroAlerts=!data.HideZeroAlerts);
            Toggle("Show sparkle","Show the idle symbol when no pet is selected.",!data.NoSpark,()=>data.NoSpark=!data.NoSpark);
            Toggle("Show clock","Show the time at rest and beside the song title.",!data.NoClock,()=>data.NoClock=!data.NoClock);
            Toggle("Expanded clock","Show the time above the open panel.",!data.HideHeaderClock,()=>data.HideHeaderClock=!data.HideHeaderClock);
            Toggle("Expanded battery","Show the battery and device shortcut.",!data.HideHeaderBattery,()=>data.HideHeaderBattery=!data.HideHeaderBattery);
            Toggle("Icons only","Keep the tab icons in fixed positions.",data.IconsOnly,()=>data.IconsOnly=!data.IconsOnly);
            Toggle("Show Nimi name","Show the name beside the clock when idle.",!data.HideName,()=>data.HideName=!data.HideName);
            SelectRow("Island style","Choose the shape and position.",new[]{"Notch","Floating"},data.Style==2?1:0,i=>data.Style=i==1?2:0);
            SelectRow("Pointer behavior","Choose what happens when you hover.",new[]{"Open","Peek","Click only"},!data.Hover?2:data.HoverPeek?1:0,i=>{data.Hover=i<2;data.HoverPeek=i==1;});
            SelectRow("Clock","Applies to meetings and alarms too.",new[]{"24 hour","AM / PM"},data.Twelve?1:0,i=>data.Twelve=i==1);
            SelectRow("Island pet","Choose a companion for the compact island.",petNames,data.Pet,i=>data.Pet=i);
            Toggle("Reduce motion","Disable spring motion and moving titles.",data.Reduce,()=>data.Reduce=!data.Reduce);
            Toggle("Activity previews","Briefly expand for songs and activity updates.",!data.QuietPeeks,()=>data.QuietPeeks=!data.QuietPeeks);
            Toggle("Edge light","Light the edges for power and device events.",!data.NoLight,()=>{data.NoLight=!data.NoLight;if(data.NoLight)ClearLights();});
        }else if(index==2){
            Toggle("Prefer music apps","Favor playing music apps over browser media.",data.PreferApps,()=>{data.PreferApps=!data.PreferApps;metadataDirty=true;});
            Toggle("Audio visualizer","Respond to the default audio output.",!data.HideMeter,()=>data.HideMeter=!data.HideMeter);
            Toggle("Scroll long titles","Reveal the full track name while Music is open.",!data.NoScroll,()=>data.NoScroll=!data.NoScroll);
            Toggle("Hide browser titles","Keep browser media out of the compact island.",data.HideBrowser,()=>data.HideBrowser=!data.HideBrowser);
            Toggle("Still browser bars","Pause the meter during browser playback.",data.CalmBrowser,()=>data.CalmBrowser=!data.CalmBrowser);
            ActionRow("Playback output","Choose the Windows playback device.","Choose output",()=>IslandTool(0,OutputPanel));
        }else if(index==3){
            ActionRow("Calendar","Google iCal subscriptions and local calendars.","Calendar",()=>IslandTool(1,CalendarSetup));
            Toggle("Classic Outlook","Read the next seven days from open Outlook.",data.Outlook,()=>{data.Outlook=!data.Outlook;outlookAt=0;outlook.Clear();UpdateOutlook();});
            SelectRow("Shelf folder drops","Dropping back in the same folder makes a copy.",new[]{"Always move","Always copy"},data.CopyDrops?1:0,i=>data.CopyDrops=i==1);
            Toggle("Remove after successful drop","Clear accepted app and folder drops from Shelf.",!data.KeepDropped,()=>data.KeepDropped=!data.KeepDropped);
            ActionRow("Sharing settings","Manage Windows nearby sharing.","Open settings",()=>Launch("ms-settings:crossdevice"));
            ActionRow("Devices and batteries","View battery levels and connected devices.","Devices",()=>IslandTool(6,Devices));
            ActionRow("Desktops","Preview windows grouped by desktop.","View windows",()=>IslandTool(6,DesktopList));
            ActionRow("Undo and recovery","Restore removed items and reopen apps.","Open Undo",()=>IslandTool(6,UndoPage));
            ActionRow("Watch file changes","Optional rename and move recovery.","Folder options",()=>IslandTool(6,Options));
        }else if(index==4){
            Toggle("Privacy mode","Hide personal panels and pause clip capture.",privacy,TogglePrivacy);
            Toggle("Presentation privacy","Use Windows presentation status.",data.AutoPrivacy,()=>data.AutoPrivacy=!data.AutoPrivacy);
            Toggle("Camera privacy","React to camera use reported by Windows.",data.Camera,()=>data.Camera=!data.Camera);
            Toggle("Clipboard history","Keep a local history of copied items.",data.Capture,()=>data.Capture=!data.Capture);
            SelectRow("Keep unpinned copies","Pinned copies remain until you remove them.",new[]{"1 day","7 days","30 days"},data.Days==30?2:data.Days==7?1:0,i=>{data.Days=new[]{1,7,30}[i];Prune();});
            Toggle("Rich clips","Images up to 32 MiB and copied files.",data.Rich,()=>data.Rich=!data.Rich);
            Toggle("Save clip sources","Save app, web path and active app for images.",data.Sources,()=>data.Sources=!data.Sources);
            if(data.LockCopies)ActionRow("Existing clipboard lock","Verify once to remove your old lock.","Remove lock",()=>IslandTool(6,()=>VerifyCopies(true)));
            ActionRow("Clear clipboard history","Remove saved copies, including pins.","Clear all",()=>{if(MessageBox.Show(preferences,"Remove all saved copies, including pins?","Nimi",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){data.Clips.Clear();sweepNeeded=true;undo=null;Changed();prefMessage.Text="Clipboard history cleared.";}}); 
        }else if(index==6)TabPreferences();else if(index==7)AppSettings();else if(index==8)NotificationOptions();else if(index==9)AboutPage();else ShortcutRows();
        if(motion&&!data.Reduce)FadePane(contentPane);
        if(motion)prefScroll.ScrollToHome();
    }
}
