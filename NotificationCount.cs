using System;
using System.Threading.Tasks;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

partial class Island {
    int systemAlerts=-1;
    double nextCount;
    bool counting;
    int AlertCount {get{return Math.Max(0,systemAlerts)+unreadAlerts;}}
    async Task<int> ReadSystemCount(bool request){
        try{
            var listener=UserNotificationListener.Current;
            var permission=listener.GetAccessStatus();
            if(request&&permission==UserNotificationListenerAccessStatus.Unspecified)
                permission=await Result(listener.RequestAccessAsync());
            if(permission!=UserNotificationListenerAccessStatus.Allowed)return -1;
            var items=await Result(listener.GetNotificationsAsync(NotificationKinds.Toast));
            return listener.GetAccessStatus()==UserNotificationListenerAccessStatus.Allowed?items.Count:-1;
        }catch{return -1;}
    }
    async void RefreshCount(bool request){
        if(counting||testMode||data.RestIndicator!=2||(!request&&(privacy||clock.Elapsed.TotalSeconds<nextCount)))return;
        counting=true;
        int value=await ReadSystemCount(request);
        counting=false;
        nextCount=clock.Elapsed.TotalSeconds+(value<0?30:4);
        if(systemAlerts!=value){systemAlerts=value;UpdateSummary();}
        if(request&&preferences!=null&&prefMessage!=null)
            prefMessage.Text=value<0?"Nimi alerts only. Check Windows notification access.":"Windows Notification Center plus unread Nimi alerts.";
    }
}
