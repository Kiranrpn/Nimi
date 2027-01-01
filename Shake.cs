using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

partial class Island {
    // Measure in device-independent pixels. Ignore small reversals within a stroke.
    sealed class ShakeDetector {
        double anchor,extreme,started,travel;
        int direction,turns;
        bool tracking;
        public void Reset(){tracking=false;}
        public bool Move(double x,double ms){
            if(!tracking||ms-started>540){
                tracking=true;anchor=extreme=x;started=ms;travel=0;direction=turns=0;return false;
            }
            if(direction==0){
                if(Math.Abs(x-anchor)<23)return false;
                direction=Math.Sign(x-anchor);extreme=x;
            }else if((x-extreme)*direction>0)extreme=x;
            else if((extreme-x)*direction>=23){
                travel+=Math.Abs(extreme-anchor);anchor=extreme;extreme=x;direction=-direction;turns++;
            }
            return turns>=2&&travel+Math.Abs(extreme-anchor)>=94;
        }
    }
    readonly ShakeDetector shake=new ShakeDetector();
    readonly DispatcherTimer zoneWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
    Rect hiddenZone;
    bool hoverOpened,shaken,addedTransparent;
    void SetupShake(){
        shell.MouseMove+=(s,e)=>{
            if(!hoverOpened||!expanded||pinned||dialog||data.DisableShake||shaken||e.LeftButton!=MouseButtonState.Released||
                e.RightButton!=MouseButtonState.Released||Mouse.Captured!=null){shake.Reset();return;}
            if(shake.Move(e.GetPosition(shell).X,clock.Elapsed.TotalMilliseconds))HideForPointer();
        };
        zoneWatch.Tick+=delegate{
            var p=Forms.Cursor.Position;
            CheckZone(new Point(p.X,p.Y));
        };
    }
    void HideForPointer(){
        hiddenZone=new Rect(shell.PointToScreen(new Point(0,0)),shell.PointToScreen(new Point(500,222*shellDepth.ScaleY)));
        shaken=true;hoverFilter.Stop();shake.Reset();
        int style=GetStyle(hwnd,-20);addedTransparent=(style&0x20)==0;
        if(addedTransparent)SetStyle(hwnd,-20,style|0x20);
        SetConcealed(true);Collapse();
        if(!testMode)zoneWatch.Start();
    }
    void CheckZone(Point cursor){
        if(!shaken||hiddenZone.Contains(cursor))return;
        EndShake();
        if(!fullScreen)SetConcealed(false);
    }
    void EndShake(){
        if(!shaken)return;
        zoneWatch.Stop();shaken=false;
        if(addedTransparent)SetStyle(hwnd,-20,GetStyle(hwnd,-20)&~0x20);
    }
}
