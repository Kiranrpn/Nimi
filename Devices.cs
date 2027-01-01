using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Devices.Enumeration;
using Forms=System.Windows.Forms;

partial class Island{
    [StructLayout(LayoutKind.Sequential)]
    struct PropertyKey {public Guid id;public uint index;}
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Locate_DevNodeW(out uint node,string id,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Get_DevNode_PropertyW(uint node,ref PropertyKey key,out uint type,byte[] buffer,ref uint size,uint flags);
    static int DeviceCharge(string id){
        uint node,type,size=8;
        if(CM_Locate_DevNodeW(out node,id,0)!=0)return -1;
        var key=new PropertyKey{id=new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"),index=2};
        var bytes=new byte[8];
        if(CM_Get_DevNode_PropertyW(node,ref key,out type,bytes,ref size,0)!=0||size!=1||bytes[0]>100)return -1;
        return bytes[0];
    }
    class Accessory{public string name; public int charge;public bool connected;}
    List<Accessory> devices=new List<Accessory>();
    string deviceStatus="Reading Bluetooth devices…";
    bool scanning,firstScan=true;
    DispatcherTimer deviceTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(32)};
    string BatteryText(){
        var p=Forms.SystemInformation.PowerStatus;
        if(p.BatteryLifePercent<0||p.BatteryLifePercent>1)return "Power";
        return (p.PowerLineStatus==Forms.PowerLineStatus.Online?"+":"")+Math.Round(p.BatteryLifePercent*100)+"%";
    }
    void StartDevices(){
        deviceTimer.Tick+=delegate{Scan();};deviceTimer.Start();Scan();
    }
    async void Scan(){
        if(scanning)return;scanning=true;
        try{
            var found=await Task.Run(async ()=>{
                var items=await Result(DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"",new[]{"System.Devices.Connected","System.Devices.ContainerId"},DeviceInformationKind.Device));
                var list=new List<Accessory>();
                foreach(var d in items){
                    if(string.IsNullOrWhiteSpace(d.Name))continue;
                    int charge=DeviceCharge(d.Id);
                    object connected;bool live=d.Properties.TryGetValue("System.Devices.Connected",out connected)&&true.Equals(connected);
                    if(charge<0&&!live)continue;
                    if(charge<0&&(d.Name.Contains("Service")||d.Name.Contains("Enumerator")||d.Name.Contains("Protocol")))continue;
                    list.Add(new Accessory{name=d.Name,connected=live,charge=charge});
                }
                return list.GroupBy(z=>z.name).Select(g=>g.OrderByDescending(z=>z.charge).First()).OrderByDescending(z=>z.charge).ToList();
            });
            var added=found.FirstOrDefault(z=>z.connected&&!devices.Any(old=>old.name==z.name&&old.connected));
            if(!data.NoDevices&&!firstScan&&added!=null){Light(2);Glance(added.name,added.charge>=0?"Battery  "+added.charge+"%":"Connected",null,"\uE702",added.charge);}
            firstScan=false;devices=found;deviceStatus=devices.Count==0?"No Bluetooth readings available.":"Windows reports "+devices.Count+" device entries.";
        }catch(Exception e){deviceStatus="Device information unavailable • "+e.GetType().Name;}
        finally{scanning=false;}
        if(expanded&&showDevices&&!privacy)Devices();
    }
    bool showDevices;
    void Devices(){StopMovie();StopLink();pickingAudio=false;
        if(privacy){status.Text="Privacy is on";return;}
        showDevices=true;ClearDetail();var r=Row();body.Children.Add(r);
        Btn(r,"‹ Back",Render);Btn(r,"Bluetooth settings",()=>Launch("ms-settings:bluetooth"));
        Btn(r,"Refresh",Scan);r.Children.Add(Label("  PC   "+BatteryText(),13,mint));
        var list=new StackPanel();body.Children.Add(Scroll(list));
        foreach(var device in devices){
            var line=Row();line.Margin=new Thickness(0,6,0,0);list.Children.Add(line);
            line.Children.Add(Label(device.name,14,white,285));
            line.Children.Add(Label(device.charge>=0?device.charge+"%":device.connected?"Connected":"Paired",13,mint,86));
            if(device.charge>=0)line.Children.Add(new ChargeRing(device.charge));
        }
        if(devices.Count==0)list.Children.Add(Label("\n"+deviceStatus,14,muted));
        status.Text="Battery availability depends on the device and Windows driver.";
    }
}
sealed class ChargeRing:FrameworkElement{
    int value;
    public ChargeRing(int percent){value=percent;Width=Height=26;}
    protected override void OnRender(DrawingContext dc){
        dc.DrawEllipse(null,new Pen(Brushes.DimGray,3),new Point(13,13),10,10);
        if(value==0)return;
        double a=Math.Min(99.99,value)*Math.PI/50;
        var g=new StreamGeometry();
        using(var ctx=g.Open()){
            ctx.BeginFigure(new Point(13,3),false,false);
            ctx.ArcTo(new Point(13+10*Math.Sin(a),13-10*Math.Cos(a)),new Size(10,10),0,value>50,SweepDirection.Clockwise,true,false);
        }
        dc.DrawGeometry(null,new Pen(value<20?Brushes.Orange:Brushes.Aquamarine,3),g);
    }
}
