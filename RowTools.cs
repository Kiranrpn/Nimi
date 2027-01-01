using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using System.Windows.Media.Animation;
using System.Windows.Input;

partial class Island {
    void TweenWidth(FrameworkElement target,double width,int ms=195){
        double from=target.Width;
        target.BeginAnimation(WidthProperty,null);target.Width=width;
        if(!data.Reduce&&from!=width)target.BeginAnimation(WidthProperty,new DoubleAnimation(from,width,TimeSpan.FromMilliseconds(ms)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
    }
    Border ToolbarAction(StackPanel bar,string glyph,string label,Action action){
        var b=IconButton(bar,glyph,label,action,32);
        b.Background=tile;b.Margin=new Thickness(0,0,5,0);b.ClipToBounds=true;b.ToolTip=null;
        var group=Row();group.HorizontalAlignment=HorizontalAlignment.Left;
        group.Children.Add(Glyph(glyph,14,mint,32));var caption=Label(label,12,white);
        group.Children.Add(caption);b.Child=group;b.Tag=caption;
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        b.MouseEnter+=delegate{caption.Measure(new Size(double.PositiveInfinity,30));TweenWidth(b,42+Math.Ceiling(caption.DesiredSize.Width),155);};
        b.MouseLeave+=delegate{TweenWidth(b,32,155);};
        return b;
    }
    void FlashCopy(Border button){
        var icon=button.Child as TextBlock;if(icon==null)return;
        icon.Text="\uE73E";icon.Foreground=mint;Pop(icon);
        var token=new object();button.Tag=token;
        RestoreCopy(button,icon,token);
    }
    async void RestoreCopy(Border button,TextBlock icon,object token){
        await System.Threading.Tasks.Task.Delay(950);
        if(button.Tag==token){icon.Text="\uE8C8";icon.Foreground=muted;}
    }
    Border RowIcon(Panel tools,string glyph,string hint,Action action,bool active=false){
        var button=IconButton(tools,glyph,hint,action,34,active);
        System.Windows.Automation.AutomationProperties.SetName(button,hint);
        if(active)((TextBlock)button.Child).Foreground=mint;
        return button;
    }
    void RevealTools(StackPanel row,StackPanel tools){
        row.Background=Brushes.Transparent;
        bool shelf=row.Children.Count==2;
        FrameworkElement target;double compact;Border surface=null;
        TextBlock name=null;
        if(shelf){
            var labels=(StackPanel)row.Children[1];name=(TextBlock)labels.Children[0];
            surface=Box(null,Paint("#1C1C20"),10,0);
            surface.HorizontalAlignment=HorizontalAlignment.Left;surface.Width=432;surface.Height=34;surface.Margin=new Thickness(-432,0,0,0);surface.IsHitTestVisible=false;
            Panel.SetZIndex(surface,-1);row.Children.Add(surface);
            var fileIcon=(Border)row.Children[0];fileIcon.Margin=new Thickness(5,0,7,0);
            labels.Width=395;target=name;compact=215;name.HorizontalAlignment=HorizontalAlignment.Left;
            ((TextBlock)labels.Children[1]).HorizontalAlignment=HorizontalAlignment.Left;
        }else{
            var button=(Border)row.Children[0];compact=button.Width;
            var host=new Grid{Width=compact+141};row.Children.Remove(button);row.Children.Add(host);
            button.HorizontalAlignment=HorizontalAlignment.Left;button.Margin=new Thickness(0);host.Children.Add(button);
            target=button;
        }
        double full=compact+(shelf?172:141);
        target.Width=full;
        var slide=new TranslateTransform();tools.RenderTransform=slide;
        tools.Margin=new Thickness(shelf?-170:-136,0,0,0);row.Children.Add(tools);
        tools.Opacity=0;tools.IsHitTestVisible=false;
        Action<bool> show=open=>{
            tools.IsHitTestVisible=open;TweenWidth(target,open?compact:full);
            if(surface!=null)TweenWidth(surface,open?255:432);
            Glow(tools,open?1:0);
            if(!data.Reduce)slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(open?7:0,open?0:7,TimeSpan.FromMilliseconds(165)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        };
        row.MouseEnter+=delegate{show(true);};
        row.MouseLeave+=delegate{show(false);};
    }
    async void RemoveRow(StackPanel row,Action remove){
        if(!row.IsEnabled)return;
        if(!testMode&&!data.Reduce&&row.IsLoaded&&row.ActualHeight>0){
            row.IsEnabled=false;row.ClipToBounds=true;
            row.BeginAnimation(OpacityProperty,new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(95)));
            row.BeginAnimation(HeightProperty,new DoubleAnimation(row.ActualHeight,0,TimeSpan.FromMilliseconds(155)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut}});
            await System.Threading.Tasks.Task.Delay(160);
        }
        remove();
    }
    void CopyTools(StackPanel row,Clip c,Action update,TextBlock floatingHint=null){
        var tools=Row();
        RowIcon(tools,"\uE890","View",()=>{
            if(floatingHint!=null){
                if(board!=null)board.Close();
                Open(4,true);
                if(privacy||data.LockCopies&&!verified)return;
            }
            ClipDetail(c);
        });
        var pin=RowIcon(tools,c.Pin?"\uE77A":"\uE718",c.Pin?"Unpin":"Pin",()=>{
            c.Pin=!c.Pin;Changed();update();
        },c.Pin);
        if(!data.Reduce){
            var tilt=new RotateTransform();pin.Child.RenderTransformOrigin=new Point(.5,.5);pin.Child.RenderTransform=tilt;
            pin.MouseEnter+=delegate{tilt.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-18,TimeSpan.FromMilliseconds(145)));};
            pin.MouseLeave+=delegate{tilt.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(145)));};
        }
        Border copy=null;copy=RowIcon(tools,"\uE8C8","Copy",()=>CopyClip(c,false,0,floatingHint,copy));
        RowIcon(tools,"\uE711","Remove from history",()=>RemoveRow(row,()=>{
            if(!data.Clips.Contains(c))return;
            RemoveClip(c);Changed();
            if(floatingHint!=null){if(board!=null)update();floatingHint.Text="Copy removed.   "+Shortcut(4)+" to undo";}
            else if(expanded&&tab==4&&!privacy){if(row.IsLoaded||testMode)update();else Render();ShowUndo("Copy removed.");}
        }));
        RevealTools(row,tools);
    }
    void QuietButton(Border button){
        var label=button.Child;
        label.Opacity=.66;
        button.MouseEnter+=delegate{Glow(label,1);};
        button.MouseLeave+=delegate{Glow(label,.66);};
    }
}
