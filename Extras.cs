using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;

partial class Island {
    async void WinShortcut(byte k,bool ctrl){
        Collapse();await Task.Delay(320);
        keybd_event(0x5B,0,0,UIntPtr.Zero);
        if(ctrl)keybd_event(17,0,0,UIntPtr.Zero);
        KeyTap(k);
        if(ctrl)keybd_event(17,0,2,UIntPtr.Zero);
        keybd_event(0x5B,0,2,UIntPtr.Zero);
    }
    void TaskView(){WinShortcut(9,false);}
    void Extras(){
        ClearDetail();
        var r=Row();body.Children.Add(r);
        Btn(r,"‹ Back",Render);Btn(r,"Audio output",()=>WinShortcut(86,true));
        Btn(r,"Nearby sharing",()=>Launch("ms-settings:crossdevice"));
        Btn(r,"Quick settings",()=>WinShortcut(65,false));
        body.Children.Add(Label("Island pet",14,muted));
        var p=Row();body.Children.Add(p);
        for(int i=0;i<petNames.Length;i++){
            int j=i;Btn(p,petNames[i],()=>{data.Pet=j;Changed();UpdatePet();Extras();},data.Pet==i);
        }
        var q=Row();q.Margin=new Thickness(0,5,0,0);body.Children.Add(q);
        Btn(q,"Hide browser titles",()=>{data.HideBrowser=!data.HideBrowser;Changed();UpdateSummary();Extras();},data.HideBrowser);
        Btn(q,"Visualizer",()=>{data.HideMeter=!data.HideMeter;Changed();Extras();},!data.HideMeter);
        Btn(q,"Auto private",()=>{data.AutoPrivacy=!data.AutoPrivacy;Changed();Extras();},data.AutoPrivacy);status.Text="Auto private uses presentation mode.";
    }
    static string[] petNames={"Off","Cat","Dog","Wolf","Parrot","Bunny","Penguin"};
    readonly Pet pet=new Pet{Width=26,Height=28};
    readonly DispatcherTimer petTick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};
    void InitPet(){
        compact.Children.Add(pet);
        petTick.Tick+=delegate{
            if(!waveRunning&&!expanded&&!peeking&&pet.IsVisible&&!suppressed)pet.Step(clock.Elapsed.TotalSeconds);
        };
        UpdatePet();
    }
    void UpdatePet(){
        pet.SetKind(data.Pet,data.Reduce?0:clock.Elapsed.TotalSeconds);
        petTick.IsEnabled=data.Pet!=0&&!data.Reduce&&!suppressed;
    }
    bool Browser(){return data.HideBrowser&&WebPlayer();}
    bool WebPlayer(){
        if(session==null)return false;
        try{return System.Text.RegularExpressions.Regex.IsMatch(session.SourceAppUserModelId,"chrome|edge|firefox|opera|brave|vivaldi",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
        catch{return false;}
    }
}
class Pet:FrameworkElement {
    int kind=-1;
    readonly TranslateTransform drift=new TranslateTransform();
    readonly RotateTransform tilt=new RotateTransform(0,12,19);
    readonly TranslateTransform[] foot={new TranslateTransform(),new TranslateTransform()};
    readonly TranslateTransform wing=new TranslateTransform();
    readonly ScaleTransform blink=new ScaleTransform(1,1,12,11);
    readonly LineGeometry tail=new LineGeometry(new Point(7,21),new Point(2,16));
    public void SetKind(int value,double time){
        if(kind!=value){kind=value;InvalidateVisual();}
        Step(time);
    }
    public void Step(double t){
        if(kind<=0)return;
        double phase=t*(kind==2?10:kind==6?5:7);
        double walking=t%10;
        // Feather the step at both ends of the walking cycle instead of snapping the limbs.
        double amount=Math.Max(0,Math.Min(1,Math.Min(walking,7-walking)/.23));
        double step=Math.Sin(phase)*amount*amount*(3-2*amount);
        drift.X=2*Math.Sin(t);
        drift.Y=-Math.Abs(step)*(kind==5?5:kind==4?3:1.4);
        tilt.Angle=step*(kind==6?11:4);
        if(kind==4||kind==6)wing.Y=step*2;
        else tail.EndPoint=new Point(2,16+step*3);
        foot[0].Y=step;foot[1].Y=-step;
        double eye=1-(1-.22/1.5)*Math.Max(0,Math.Min(1,(.10-Math.Abs(t%4-3.9))/.072));
        if(blink.ScaleY!=eye)blink.ScaleY=eye;
    }
    static Brush[] palette={Brushes.Aquamarine,Brushes.Orange,Brushes.SandyBrown,Brushes.LightSlateGray,Brushes.MediumSeaGreen,Brushes.MistyRose,Brushes.SlateGray};
    protected override void OnRender(DrawingContext d){
        if(kind==0){
            var star=new FormattedText("✦",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),18,palette[0],VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var ink=star.BuildGeometry(new Point()).Bounds;
            d.DrawText(star,new Point((ActualWidth-ink.Width)/2-ink.X,(ActualHeight-ink.Height)/2-ink.Y));return;
        }
        var fur=palette[kind];bool bird=kind==4||kind==6;
        d.PushTransform(drift);d.PushTransform(tilt);
        if(!bird){
            if(kind==5){
                for(int i=0;i<2;i++)d.DrawEllipse(fur,null,new Point(9+6*i,7),2,6);
            }else if(kind==2){
                for(int i=0;i<2;i++)d.DrawEllipse(Brushes.Peru,null,new Point(5+14*i,12),3,6);
            }else d.DrawGeometry(fur,null,Geometry.Parse("M4,13 L5,4 12,9 19,4 20,13Z"));
            d.DrawGeometry(null,new Pen(fur,3),tail);
        }
        d.DrawEllipse(fur,null,new Point(12,18),7,6);
        d.DrawEllipse(Brushes.Ivory,null,new Point(12,19),4.5,4.5);
        d.DrawEllipse(fur,null,new Point(12,12),8,6.5);
        for(int i=0;i<2;i++){
            d.PushTransform(blink);d.DrawEllipse(Brushes.Black,null,new Point(8+8*i,11),1.25,1.5);d.Pop();
            d.PushTransform(foot[i]);d.DrawEllipse(bird?Brushes.Orange:fur,null,new Point(8+8*i,24),2.6,1.5);d.Pop();
            if(bird){d.PushTransform(wing);d.DrawEllipse(fur,null,new Point(4+16*i,18),2,3);d.Pop();}
        }
        d.DrawEllipse(bird?Brushes.Gold:Brushes.Black,null,new Point(12,14),bird?2.5:1.3,1);
        d.Pop();d.Pop();
    }
}
