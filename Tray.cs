using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

partial class Island {
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    Icon baseIcon,progressIcon;
    int lastProgress=-1;
    void TrayProgress(){
        if(tray==null)return;
        if(baseIcon==null)baseIcon=tray.Icon;
        if(remaining<=0||total<=0){
            if(progressIcon!=null){tray.Icon=baseIcon;progressIcon.Dispose();progressIcon=null;lastProgress=-1;tray.Text="Nimi 0.9.6";}
            return;
        }
        tray.Text="Nimi  ·  "+(running?"Focus  ":"Paused  ")+Duration(remaining);
        int percent=(int)Math.Min(100,Math.Ceiling(100*remaining/total));
        int key=running?percent:percent+101;if(key==lastProgress)return;lastProgress=key;
        using(var bmp=new Bitmap(32,32)){
            using(var g=Graphics.FromImage(bmp))
            using(var track=new Pen(Color.FromArgb(145,145,155),4))
            using(var ink=new Pen(running?Color.Aquamarine:Color.Khaki,4)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.Black,1,1,30,30);
                g.DrawEllipse(track,3,3,26,26);g.DrawArc(ink,3,3,26,26,-90,3.6f*percent);
                if(!running){g.DrawLine(ink,13,12,13,20);g.DrawLine(ink,19,12,19,20);}
            }
            IntPtr handle=bmp.GetHicon();
            try{var old=progressIcon;progressIcon=(Icon)System.Drawing.Icon.FromHandle(handle).Clone();tray.Icon=progressIcon;if(old!=null)old.Dispose();}
            finally{DestroyIcon(handle);}
        }
    }
}
