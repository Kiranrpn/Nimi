using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Island {
    [StructLayout(LayoutKind.Sequential)]
    struct ThumbnailSettings {
        public uint flags;
        public int left,top,right,bottom;
        public int sourceLeft,sourceTop,sourceRight,sourceBottom;
        public byte opacity;
        public int visible,clientOnly;
    }
    [StructLayout(LayoutKind.Sequential)]struct PixelSize{public int w,h;}
    [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr dest,IntPtr source,out IntPtr result);
    [DllImport("dwmapi.dll")]static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail,out PixelSize size);
    [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail,ref ThumbnailSettings settings);
    [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
    IntPtr thumbnail;
    Window previewWindow;
    readonly DispatcherTimer thumbDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
    AppWindow pendingWindow;
    Border pendingButton;
    void PreparePreviews(){
        thumbDelay.Tick+=delegate{
            thumbDelay.Stop();
            if(!expanded||privacy||pendingButton==null||!pendingButton.IsVisible||!pendingButton.IsMouseOver||pendingWindow==null)return;
            int id;GetWindowThreadProcessId(pendingWindow.handle,out id);
            if(id==pendingWindow.pid&&!ShowPreview(pendingWindow.handle))status.Text="Live preview unavailable for this window.";
        };
    }
    void ClosePreview(){
        thumbDelay.Stop();pendingButton=null;pendingWindow=null;
        if(thumbnail!=IntPtr.Zero){DwmUnregisterThumbnail(thumbnail);thumbnail=IntPtr.Zero;}
        var w=previewWindow;previewWindow=null;if(w!=null)w.Close();
    }
    void AttachPreview(Border button,AppWindow window){
        button.MouseEnter+=delegate{ClosePreview();pendingWindow=window;pendingButton=button;thumbDelay.Start();};
        button.MouseLeave+=delegate{if(pendingButton==button)ClosePreview();};
        button.Unloaded+=delegate{if(pendingButton==button)ClosePreview();};
    }
    bool ShowPreview(IntPtr target){
        if(privacy||target==IntPtr.Zero||target==hwnd)return false;
        try{
            var w=new Window{Width=302,Height=176,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
                Background=Paint("#111214"),Topmost=true,ShowActivated=false,Focusable=false,IsHitTestVisible=false,
                Left=Left+(Width-302)/2,Top=Top+shell.Margin.Top+228};
            previewWindow=w;
            w.SourceInitialized+=delegate{
                BackgroundWindow(w);var h=new WindowInteropHelper(w).Handle;SetStyle(h,-20,GetStyle(h,-20)|0x08000020);
            };
            var dest=new WindowInteropHelper(w).EnsureHandle();
            Marshal.ThrowExceptionForHR(DwmRegisterThumbnail(dest,target,out thumbnail));
            PixelSize s;
            Marshal.ThrowExceptionForHR(DwmQueryThumbnailSourceSize(thumbnail,out s));
            if(s.w<=0||s.h<=0){ClosePreview();return false;}
            var dpi=VisualTreeHelper.GetDpi(w);
            double width=w.Width*dpi.DpiScaleX,height=w.Height*dpi.DpiScaleY;
            double ratio=Math.Min((width-12)/s.w,(height-12)/s.h);
            var config=new ThumbnailSettings{flags=13,opacity=255,visible=1,
                left=(int)((width-s.w*ratio)/2),top=(int)((height-s.h*ratio)/2),
                right=(int)((width+s.w*ratio)/2),bottom=(int)((height+s.h*ratio)/2)};
            Marshal.ThrowExceptionForHR(DwmUpdateThumbnailProperties(thumbnail,ref config));w.Show();return true;
        }catch(Exception){ClosePreview();return false;}
    }
}
