using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
partial class Island {
    Border restoreNoteButton;
    Action deletedNote;
    void UpdateNoteUndo(){
        if(deletedNote!=undo)deletedNote=null;
        if(restoreNoteButton!=null)restoreNoteButton.Visibility=deletedNote!=null&&undo==deletedNote?Visibility.Visible:Visibility.Collapsed;
    }
    UIElement FloatingEditor(){
        var panel=new DockPanel();
        var tools=Row();tools.Margin=new Thickness(6,4,4,4);
        DockPanel.SetDock(tools,Dock.Bottom);panel.Children.Add(tools);
        Btn(tools,"Delete note",DeleteNote);
        restoreNoteButton=Btn(tools,"Undo",()=>{if(deletedNote==undo)Undo();},true);
        UpdateNoteUndo();
        panel.Children.Add(Editor(floatingText,double.NaN));return panel;
    }
    void DeleteNote(){
        if(privacy||data.Note.Length==0&&data.NoteImage==null)return;
        string text=data.Note,image=data.NoteImage;
        int cursor=data.NoteCaret;double offset=data.NoteOffset;bool pin=data.TaskPinned;
        data.Note="";data.NoteImage=null;data.NoteCaret=0;data.NoteOffset=0;data.TaskPinned=false;
        deletedNote=undo=()=>{
            SaveCurrentNote();
            data.Note=text;data.NoteImage=image;data.NoteCaret=cursor;data.NoteOffset=offset;data.TaskPinned=pin;
            deletedNote=null;SyncNote(null);UpdateSummary();UpdateNoteUndo();
        };
        SyncNote(null);Refresh();UpdateNoteUndo();
        if(expanded&&tab==5)ShowUndo("Note deleted.");
    }
    readonly Canvas fileFan=new Canvas{Width=78,Height=31,IsHitTestVisible=false};
    void ShelfFan(){
        var files=chosen.Count>0?SelectedFiles():data.Files.ToArray();
        FillFan(fileFan,files);
    }
    void FillFan(Canvas canvas,string[] files){
        canvas.Children.Clear();canvas.Visibility=files.Length<2?Visibility.Collapsed:Visibility.Visible;
        if(files.Length<2)return;
        int count=Math.Min(files.Length,3);
        for(int i=count-1;i>=0;i--){
            string path=files[i];
            var card=Box(Glyph(FileGlyph(path),14,white,24),Paint("#383B43"),6,0);
            card.BorderThickness=new Thickness(1);card.BorderBrush=Brushes.Black;
            card.Width=card.Height=27;card.RenderTransformOrigin=new Point(.5,.8);
            var tilt=new RotateTransform((i-(count-1)*.5)*8);card.RenderTransform=tilt;
            Canvas.SetLeft(card,5+13*i);Canvas.SetTop(card,2);canvas.Children.Add(card);
            if(!path.StartsWith(@"\\")&&new[]{".jpg",".jpeg",".png",".bmp"}.Contains(Path.GetExtension(path).ToLowerInvariant()))
                card.Loaded+=delegate{if(!testMode)Thumbnail(path,card);};
            if(!testMode&&!data.Reduce)tilt.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,tilt.Angle,TimeSpan.FromMilliseconds(225)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        }
        if(files.Length>3){
            var countText=Label("+"+(files.Length-3),11,muted,30);
            Canvas.SetLeft(countText,56);Canvas.SetTop(countText,8);canvas.Children.Add(countText);
        }
    }
    void Pop(FrameworkElement view,double initial=.72){
        if(data.Reduce)return;
        var scale=new ScaleTransform();view.RenderTransformOrigin=new Point(.5,.5);view.RenderTransform=scale;
        var motion=new DoubleAnimation(initial,1,TimeSpan.FromMilliseconds(305)){EasingFunction=new BackEase{Amplitude=.34,EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,motion);scale.BeginAnimation(ScaleTransform.ScaleYProperty,motion);
    }
    FrameworkElement ChargeBar(int percent){
        var fill=Box(null,Brushes.White,3,0);fill.Width=Math.Max(0,Math.Min(percent,100))*.32;fill.HorizontalAlignment=HorizontalAlignment.Left;
        var track=Box(fill,Paint("#44444A"),5,2);track.Width=36;track.Height=15;track.VerticalAlignment=VerticalAlignment.Center;
        if(!data.Reduce)fill.BeginAnimation(WidthProperty,new DoubleAnimation(0,fill.Width,TimeSpan.FromMilliseconds(460)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        return track;
    }
    TextBlock hudIcon;
    void SetHudIcon(string name,int amount){
        bool sun=name=="Brightness";
        string symbol=sun?"\uE706":name=="Muted"||amount==0?"\uE74F":amount<34?"\uE993":amount<67?"\uE994":"\uE995";
        if(hudIcon.Text!=symbol){hudIcon.Text=symbol;Pop(hudIcon);}
        hudIcon.Opacity=sun?.45+.0055*Math.Min(100,Math.Max(0,amount)):1;
    }
}
