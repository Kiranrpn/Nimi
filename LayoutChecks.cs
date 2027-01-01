using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Island {
    string LayoutCheck(FrameworkElement root,string path){
        var saved=data;var oldCover=cover;var oldTitle=title;int oldCount=systemAlerts;
        var testCover=Picture(File.ReadAllBytes(path+"rest1.png"),40);int checks=0;var sheet=new DrawingVisual();
        using(var dc=sheet.RenderOpen()){
            dc.DrawRectangle(Paint("#383942"),null,new Rect(0,0,480,424));
            for(int size=0;size<3;size++)for(int state=0;state<8;state++)for(int flags=0;flags<64;flags++){
                data=new Saved{IslandSize=size,Pet=(flags&1)==1?2:0,HideName=(flags&2)!=0,NoClock=(flags&4)!=0,
                    NoSpark=(flags&8)!=0,Twelve=(flags&16)!=0,HideMeter=(flags&32)!=0,RestIndicator=state%4};
                systemAlerts=(flags&16)!=0?1001:123;audibleUntil=state==7?clock.Elapsed.TotalSeconds+10:0;playing=state==4||state==5;
                title=playing?(state==4?"A very long track name for layout checks":"Blue"):"";
                cover=state==5?testCover:null;
                remaining=state==6?225:0;
                UpdatePet();UpdateSummary();Draw();
                root.Measure(new Size(540,314));root.Arrange(new Rect(0,0,540,314));root.UpdateLayout();
                double start=-1,end=-1;
                foreach(FrameworkElement el in compact.Children){
                    if(el.Visibility!=Visibility.Visible)continue;
                    var bounds=el.TransformToAncestor(shell).TransformBounds(new Rect(el.RenderSize));
                    bounds.Offset(-mask.Rect.Left,0);
                    if(start<0)start=bounds.Left;
                    if(bounds.Left<end-.75||Math.Abs(bounds.Top+bounds.Height/2-18)>1)throw new Exception("Overlap or vertical offset "+size+"/"+state+"/"+flags+" "+el.GetType().Name+" "+bounds);
                    end=bounds.Right;
                }
                if(start>=0&&(start<1||Math.Abs(start+end-RestWidth)>1.1))throw new Exception("Uneven edges "+size+"/"+state+"/"+flags+" "+start+" "+end);
                checks++;
                int example=new[]{1,19,2,10,1,0,1,3}[state];
                if(flags!=example)continue;
                var bmp=new RenderTargetBitmap(1080,628,192,192,PixelFormats.Pbgra32);bmp.Render(root);
                int width=(int)RestWidth+8;
                var crop=new CroppedBitmap(bmp,new Int32Rect(540-width,0,width*2,72));
                dc.DrawImage(crop,new Rect(new[]{12,264,412}[size],8+state*52,width,36));
            }
        }
        var image=new RenderTargetBitmap(960,848,192,192,PixelFormats.Pbgra32);image.Render(sheet);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
        using(var file=File.Create(path+"alignment.png"))encoder.Save(file);
        data=saved;title=oldTitle;cover=oldCover;systemAlerts=oldCount;audibleUntil=0;remaining=0;playing=false;UpdatePet();UpdateSummary();Draw();
        return checks+" compact layout combinations passed\n";
    }
}
