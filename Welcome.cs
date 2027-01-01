using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.IO;

partial class Island {
    bool newUser;
    Window guide;
    StackPanel stage;
    int guideStep;
    void Welcome(){
        Collapse();
        if(guide!=null){guide.Activate();return;}
        guide=new Window{Title="Welcome to Nimi",Background=panelInk,Foreground=white,FontFamily=new FontFamily("Segoe UI"),
            SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=Fit(GuideView())};
        guide.Closed+=delegate{guide=null;stage=null;};guide.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)guide.Close();};
        guide.Show();guide.Activate();
    }
    FrameworkElement GuideView(){
        stage=new StackPanel{Width=578,Height=444,Background=panelInk};GuidePage(0);return stage;
    }
    void GuidePage(int step,bool fade=true){
        guideStep=step;stage.Children.Clear();
        var header=Row();header.Margin=new Thickness(34,23,0,16);
        header.Children.Add(Label("✦",22,mint,32));var logo=Heading("Nimi",19);logo.Width=408;header.Children.Add(logo);
        header.Children.Add(Label("0"+(step+1)+"   /   03",12,muted));stage.Children.Add(header);
        var hero=new Grid{Width=512,Height=132,ClipToBounds=true};
        var bg=new LinearGradientBrush(Color.FromRgb(27,71,73),Color.FromRgb(42,41,75),18);
        var scene=Box(hero,bg,20,0);scene.Width=512;stage.Children.Add(scene);
        var mini=Row();
        if(step==0){
            mini.Children.Add(Label("✦",21,mint,37));mini.Children.Add(Label("Nimi    "+ClockText(DateTime.Now),15,white,145));
            for(int i=0;i<7;i++){var bar=Box(null,Brushes.White,2,0);bar.Height=new double[]{6,13,18,10,22,14,8}[i];bar.Width=3;bar.Margin=new Thickness(0,0,3,0);mini.Children.Add(bar);}
        }else if(step==1){
            mini.Children.Add(Glyph("\uE916",21,mint,44));mini.Children.Add(Label("Focus     24:59",16,white,162));mini.Children.Add(Glyph("\uE769",17,mint,35));
        }else{
            mini.Children.Add(Glyph("\uE8B7",19,mint,42));mini.Children.Add(Label("Keep on shelf",14,white,130));mini.Children.Add(Label("│",18,muted,31));mini.Children.Add(Glyph("\uE724",19,mint,36));mini.Children.Add(Label("Send to device",14,white,119));
        }
        var island=Box(mini,Brushes.Black,30,14);island.HorizontalAlignment=HorizontalAlignment.Center;island.VerticalAlignment=VerticalAlignment.Center;
        if(step==1&&data.Style!=2){island.VerticalAlignment=VerticalAlignment.Top;island.CornerRadius=new CornerRadius(0,0,24,24);island.Height=78;}
        hero.Children.Add(island);
        var content=new StackPanel{Margin=new Thickness(34,19,34,0),Height=153};stage.Children.Add(content);
        content.Children.Add(Heading(new[]{"Meet your island","Make it yours","Keep files close"}[step],25));
        var description=Paragraph(new[]{"Hover at the top of your screen to open Nimi. Click to keep it open, then press Escape to close it.","Choose a style and click the clock button to change the time format. You can adjust both later in Settings.","Drop files on the left to keep them on the shelf, or on the right to share. Clipboard recording stays off unless you enable it."}[step],500,14);
        description.Margin=new Thickness(0,6,0,12);content.Children.Add(description);
        var choices=Row();content.Children.Add(choices);
        if(step==0)choices.Children.Add(Label(Shortcut(0)+"     Open from any app",14,mint));
        else if(step==1){
            var names=new[]{"Notch","Floating"};
            for(int i=0;i<names.Length;i++){int j=i*2;Choice(choices,names[i],()=>{ChangePref(()=>data.Style=j);GuidePage(1,false);},(data.Style==2)==(j==2),97);}
            Choice(choices,data.Twelve?"AM / PM":"24 hour",()=>{ChangePref(()=>data.Twelve=!data.Twelve);GuidePage(1,false);},false,106);
        }else choices.Children.Add(Label(Shortcut(2)+"     Notes          "+Shortcut(1)+"     Copies",14,mint));
        var nav=Row();nav.Margin=new Thickness(34,15,0,0);stage.Children.Add(nav);
        Choice(nav,step==0?"Skip":"Back",()=>{if(step==0)guide.Close();else GuidePage(step-1);},false,82);
        nav.Children.Add(Label("",13,muted,287));
        Choice(nav,step==2?"Open Nimi":"Continue   →",()=>{if(step==2){guide.Close();Open(DefaultTab(),true);}else GuidePage(step+1);},true,132);
        if(!data.Reduce&&fade)FadePane(stage);
    }
}
