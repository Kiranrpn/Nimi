using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Threading;

// Explorer command published in Google's installed NearbyShare MSIX manifest.
[ComImport,Guid("A08CE4D0-FA25-44AB-B57C-C7B1C323E0B9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IExplorerShare {
    [PreserveSig]int GetTitle(IntPtr items,out IntPtr title);
    [PreserveSig]int GetIcon(IntPtr items,out IntPtr icon);
    [PreserveSig]int GetToolTip(IntPtr items,out IntPtr tip);
    [PreserveSig]int GetCanonicalName(out Guid name);
    [PreserveSig]int GetState(IntPtr items,int slow,out uint state);
    [PreserveSig]int Invoke(IntPtr items,IntPtr context);
}
partial class Island{
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHParseDisplayName(string name,IntPtr context,out IntPtr pidl,uint mask,out uint attributes);
    [DllImport("shell32.dll")] static extern int SHCreateShellItemArrayFromIDLists(uint count,IntPtr[] ids,out IntPtr items);
    static string QuickShare(string[] paths,bool launch){
        var ids=new IntPtr[paths.Length];IntPtr items=IntPtr.Zero,title=IntPtr.Zero;
        IExplorerShare command=null;
        try{
            var type=Type.GetTypeFromCLSID(new Guid("AD54D7CA-052D-4730-B0F2-2BA34D3438DC"));
            command=(IExplorerShare)Activator.CreateInstance(type);
            for(int i=0;i<paths.Length;i++){
                uint flags;Marshal.ThrowExceptionForHR(SHParseDisplayName(paths[i],IntPtr.Zero,out ids[i],0,out flags));
            }
            Marshal.ThrowExceptionForHR(SHCreateShellItemArrayFromIDLists((uint)ids.Length,ids,out items));
            string label="Quick Share";
            if(command.GetTitle(items,out title)==0&&title!=IntPtr.Zero)label=Marshal.PtrToStringUni(title);
            if(launch){int hr=command.Invoke(items,IntPtr.Zero);if(hr!=0)throw new COMException("No share command",hr);}
            return label;
        }finally{
            if(title!=IntPtr.Zero)Marshal.FreeCoTaskMem(title);
            if(items!=IntPtr.Zero)Marshal.Release(items);
            foreach(var id in ids)if(id!=IntPtr.Zero)Marshal.FreeCoTaskMem(id);
            if(command!=null)Marshal.ReleaseComObject(command);
        }
    }
    bool? dragSide;
    void DragChoices(bool send){
        if(privacy||dragSide==send)return;StopMovie();
        StopLink();ClearDetail();dragSide=send;
        var r=Row();body.Children.Add(r);
        for(int i=0;i<2;i++){
            bool active=(i==1)==send;
            var t=Label(i==0?"Keep on shelf":"Send to device",17,active?System.Windows.Media.Brushes.Black:white);
            t.TextAlignment=TextAlignment.Center;
            var zone=Box(t,active?mint:tile,19);zone.Width=219;zone.Height=120;zone.Margin=new Thickness(3);
            r.Children.Add(zone);
        }
        status.Text="Release on the left to stage files or on the right to choose a recipient.";
    }
    void SendMenu(string[] paths){
        if(privacy)return;
        StopLink();StopMovie();
        var files=paths.Where(File.Exists).ToArray();
        if(files.Length==0){status.Text="Choose an available file first.";return;}
        DestinationPanel(files);
    }
    void SlideIfEnabled(){if(!data.Reduce&&expanded)SlideContent();}
    LocalLink link;
    DispatcherTimer linkTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
    void StopLink(){
        linkTimer.Stop();if(link!=null){link.Dispose();link=null;}
    }
    static byte[] Qr(string value){
        var writer=new ZXing.BarcodeWriter{Format=ZXing.BarcodeFormat.QR_CODE,Options=new ZXing.Common.EncodingOptions{Width=336,Height=336,Margin=4}};
        using(var bmp=writer.Write(value))using(var ms=new MemoryStream()){bmp.Save(ms,System.Drawing.Imaging.ImageFormat.Png);return ms.ToArray();}
    }
    void StartLink(string path){
        if(privacy||!expanded)return;
        StopLink();
        try{
            var ip=testMode?IPAddress.Loopback:LocalLink.Address();
            if(ip==null){
                ClearDetail();body.Children.Add(Heading("No local network available",17));
                body.Children.Add(Paragraph("Connect both devices to the same trusted Wi-Fi or Ethernet network, then try again.",438));
                var retry=Row();retry.Margin=new Thickness(0,9,0,0);body.Children.Add(retry);
                Btn(retry,"Retry",()=>StartLink(path),true);Btn(retry,"Wi-Fi settings",()=>Launch("ms-settings:network-wifi"));Btn(retry,"Back",()=>SendMenu(new[]{path}));
                status.Text="Your file stays selected.";return;
            }
            link=new LocalLink(path,ip);
            var image=Picture(Qr(link.Url),0);
            pinned=true;ClearDetail();
            var panel=Row();body.Children.Add(panel);
            body.Height=194;Depth(282.0/222);
            var code=new Image{Width=180,Height=180,Source=image,Margin=new Thickness(0,0,16,0),SnapsToDevicePixels=true};
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(code,System.Windows.Media.BitmapScalingMode.NearestNeighbor);
            panel.Children.Add(code);
            var column=new StackPanel{VerticalAlignment=VerticalAlignment.Center};panel.Children.Add(column);
            column.Children.Add(Label("Scan on the same network",16,white));
            column.Children.Add(Label(Path.GetFileName(path),13,muted,252));
            var meter=Row();meter.Margin=new Thickness(0,13,0,13);column.Children.Add(meter);
            var ring=new Dial(30);ring.Set(1);meter.Children.Add(ring);
            var progress=Label(link.Progress(),13,white,216);progress.Margin=new Thickness(10,0,0,0);meter.Children.Add(progress);
            var actions=Row();column.Children.Add(actions);
            Btn(actions,"Copy link",()=>{
                if(link==null||link.Finished||privacy)return;
                try{Clipboard.SetText(link.Url);own=GetClipboardSequenceNumber();status.Text="Copied   ·   One download on this network   ·   Unencrypted HTTP";}
                catch{status.Text="Clipboard busy. Try again.";}
            },true);Btn(actions,"Stop",Render);
            column.Children.Add(Label("One download   ·   Same network",12,muted));
            status.Text="Trusted networks only   ·   Unencrypted HTTP   ·   Keep this panel open";
            linkTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
            linkTimer.Tick+=delegate{
                if(link==null)return;
                progress.Text=link.Progress();ring.Set(link.Fraction);
                if(link.Finished){
                    linkTimer.Stop();bool complete=progress.Text=="File sent";
                    status.Text=complete?"Transfer complete. Link closed.":"Link closed. Generate another code to try again.";
                    panel.Children.Remove(code);
                    var mark=Glyph(complete?"\uE73E":"\uE72C",56,white,196);panel.Children.Insert(0,mark);
                    Pop(mark,.44);ring.Set(complete?1:0);
                    actions.Children.Clear();Btn(actions,"New code",()=>StartLink(path),true);Btn(actions,"Done",Render);
                }
            };
            linkTimer.Start();
        }catch(Exception){StopLink();status.Text="Could not open the file or the network link.";}
    }
}

sealed class LocalLink:IDisposable{
    readonly TcpListener listener;
    readonly string token,name;
    readonly FileStream file;
    readonly Stopwatch life=Stopwatch.StartNew(),transfer=new Stopwatch();
    readonly long length;
    long sent;
    volatile TcpClient current;
    string result;
    public string Url{get;private set;}
    public bool Finished{get{return Volatile.Read(ref result)!=null;}}
    readonly Timer expiry;
    public static IPAddress Address(){
        foreach(var nic in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&(n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211||n.NetworkInterfaceType==NetworkInterfaceType.Ethernet)).OrderByDescending(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)){
            var props=nic.GetIPProperties();
            if(props.GatewayAddresses.Count==0)continue;
            foreach(var a in props.UnicastAddresses){
                var b=a.Address.GetAddressBytes();
                if(b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31))return a.Address;
            }
        }
        return null;
    }
    public LocalLink(string path,IPAddress ip){
        var bytes=new byte[24];using(var rand=RandomNumberGenerator.Create())rand.GetBytes(bytes);
        token=Convert.ToBase64String(bytes).Replace('+','-').Replace('/','_');
        name=Uri.EscapeDataString(Path.GetFileName(path));
        file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);length=file.Length;
        listener=new TcpListener(ip,0);
        try{
            listener.Start(3);
            Url="http://"+listener.LocalEndpoint+"/"+token;
            expiry=new Timer(delegate{End("Link expired");},null,120000,Timeout.Infinite);
            Task.Run((Action)Serve);
        }catch{file.Dispose();listener.Stop();throw;}
    }
    public double Fraction {get{return transfer.IsRunning?Interlocked.Read(ref sent)/(double)Math.Max(1,length):Math.Max(0,1-life.Elapsed.TotalSeconds/120);}}
    public string Progress(){
        if(result!=null)return result;
        if(!transfer.IsRunning)return "Ready   ·   "+Math.Max(0,120-(int)life.Elapsed.TotalSeconds)+" s remaining";
        long count=Interlocked.Read(ref sent);
        return Math.Round(100.0*count/Math.Max(1,length))+"%   ·   "+(count/1048576.0/Math.Max(.01,transfer.Elapsed.TotalSeconds)).ToString("F1")+" MB/s";
    }
    void Serve(){
        try{
            while(!Finished){
                using(var client=listener.AcceptTcpClient()){
                    current=client;if(Finished)return;
                    client.ReceiveTimeout=3000;client.SendTimeout=12000;
                    var network=client.GetStream();
                    var header=new byte[8192];int size=0;string query="";
                    try{
                        var elapsed=Stopwatch.StartNew();
                        while(size<header.Length&&!query.Contains("\r\n\r\n")){
                            int remaining=3000-(int)elapsed.ElapsedMilliseconds;
                            if(remaining<=0)break;
                            client.ReceiveTimeout=remaining;
                            int n=network.Read(header,size,header.Length-size);if(n==0)break;size+=n;
                            query=Encoding.ASCII.GetString(header,0,size);
                        }
                        if(elapsed.ElapsedMilliseconds>=3000||!ValidRequest(query,token)){
                            Write(network,"HTTP/1.1 404 Not Found\r\nConnection: close\r\nContent-Length: 0\r\n\r\n");continue;
                        }
                    }catch(IOException){continue;}
                    expiry.Change(1800000,Timeout.Infinite);listener.Stop();transfer.Start();
                    Write(network,"HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nContent-Disposition: attachment; filename*=UTF-8''"+name+"\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\nContent-Length: "+length+"\r\n\r\n");
                    byte[] buffer=new byte[65536];int read;
                    while((read=file.Read(buffer,0,buffer.Length))>0){network.Write(buffer,0,read);Interlocked.Add(ref sent,read);}
                    End("File sent");return;
                }
            }
        }catch(Exception){End("Transfer stopped");}
    }
    internal static bool ValidRequest(string query,string token){
        string prefix="GET /"+token+" HTTP/1.";
        return query.Contains("\r\n\r\n")&&(query.StartsWith(prefix+"0\r\n",StringComparison.Ordinal)||
            query.StartsWith(prefix+"1\r\n",StringComparison.Ordinal));
    }
    static void Write(Stream stream,string text){var bytes=Encoding.ASCII.GetBytes(text);stream.Write(bytes,0,bytes.Length);}
    void End(string message){
        if(Interlocked.CompareExchange(ref result,message,null)!=null)return;
        expiry.Dispose();listener.Stop();var c=current;if(c!=null)c.Close();file.Dispose();
    }
    public void Dispose(){End("Link closed");}
}
