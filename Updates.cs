using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

// Release metadata only. Never run code or follow links supplied by an API response.
internal static class NimiReleases {
    internal const string Web="https://github.com/Kiranrpn/Nimi/releases";
    const string Api="https://api.github.com/repos/Kiranrpn/Nimi";
    const int Limit=524288;
    internal sealed class Release {
        public string tag_name {get;set;}
        public bool? prerelease {get;set;}
        public bool? draft {get;set;}
    }
    internal static Version ParseTag(string tag){
        Version version;
        if(string.IsNullOrEmpty(tag)||tag.Length>24||
            !Regex.IsMatch(tag,@"\A[vV]?(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z")||
            !Version.TryParse(tag.TrimStart('v','V'),out version))return null;
        return version;
    }
    internal static string ReadTag(string json){
        var item=new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=32}.Deserialize<Release>(json);
        if(item==null||item.draft!=false||item.prerelease!=false||ParseTag(item.tag_name)==null)
            throw new InvalidDataException("Invalid stable release");
        return item.tag_name;
    }
    internal static string ReleasePage(string tag){
        return ParseTag(tag)==null?Web:Web+"/tag/"+tag;
    }
    static string Get(string endpoint){
        var req=(HttpWebRequest)WebRequest.Create(Api+endpoint);
        req.UserAgent="Nimi-Windows";req.Accept="application/vnd.github+json";
        req.AllowAutoRedirect=false;req.Timeout=12000;req.ReadWriteTimeout=10000;
        using(var deadline=new System.Threading.Timer(delegate{req.Abort();},null,20000,System.Threading.Timeout.Infinite))
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>Limit)throw new InvalidDataException();
            using(var stream=response.GetResponseStream())
            using(var output=new MemoryStream()){
                byte[] buffer=new byte[8192];int n;
                while((n=stream.Read(buffer,0,buffer.Length))>0){
                    if(output.Length+n>Limit)throw new InvalidDataException();
                    output.Write(buffer,0,n);
                }
                return Encoding.UTF8.GetString(output.ToArray());
            }
        }
    }
    internal static string Latest(){
        try{return ReadTag(Get("/releases/latest"));}
        catch(WebException ex){
            using(var response=ex.Response as HttpWebResponse){
                if(response==null||response.StatusCode!=HttpStatusCode.NotFound)throw;
            }
            // GitHub also returns 404 for a deleted or inaccessible repository.
            Get("");return null;
        }
    }
    internal static bool Due(DateTime now,DateTime last,DateTime retry){
        if(retry>now&&retry<=now.AddHours(1))return false;
        return last>now||last<=now.AddDays(-1);
    }
    internal static bool Newer(string tag,Version installed){
        var version=ParseTag(tag);
        return version!=null&&version>new Version(installed.Major,installed.Minor,installed.Build);
    }
}

partial class Island {
    static readonly Version CurrentRelease=Version.Parse(typeof(Island).Assembly.GetName().Version.ToString(3));
    bool updateBusy;
    string updateProblem;
    TextBlock updateSummary,updateDetail;
    Border checkUpdateButton;
    StackPanel releaseBanner;
    bool ShowingUpdate {get{return peeking&&releaseBanner!=null&&releaseBanner.Parent==banner;}}
    string AvailableTag(){
        return NimiReleases.Newer(data.LatestReleaseTag,CurrentRelease)?data.LatestReleaseTag:null;
    }
    void OpenUpdates(){
        Launch(NimiReleases.ReleasePage(AvailableTag()));
    }
    void UpdateSettings(){
        var row=Setting("Stable releases","",out updateSummary,out updateDetail);
        checkUpdateButton=Choice(row,"Check now",()=>CheckUpdates(true),true,140);
        Toggle("Automatic checks","Contact GitHub once a day while Nimi runs.",!data.DisableUpdateChecks,()=>data.DisableUpdateChecks=!data.DisableUpdateChecks);
        Toggle("Island notifications","Show a banner once per new stable release.",!data.DisableUpdateAlerts,()=>data.DisableUpdateAlerts=!data.DisableUpdateAlerts);
        ActionRow("GitHub releases","Read changes and download updates.","Open GitHub",OpenUpdates);
        RefreshUpdateStatus();
    }
    void RefreshUpdateStatus(){
        if(contentPane==null||category!=9||updateSummary==null)return;
        string tag=AvailableTag();
        checkUpdateButton.IsEnabled=!updateBusy;
        checkUpdateButton.Opacity=updateBusy ? .55 : 1;
        updateSummary.Text=updateBusy?"Checking GitHub…":tag!=null?"Nimi "+tag+" available":
            updateProblem!=null?"Update check failed":data.UpdateCheckedUtc==default(DateTime)?"Stable releases":
            data.LatestReleaseTag==null?"No stable releases yet":"You're up to date";
        updateDetail.Text=updateProblem??(data.UpdateCheckedUtc==default(DateTime)?"No checks completed yet.":
            "Last checked "+data.UpdateCheckedUtc.ToLocalTime().ToString("g"));
    }
    async void CheckUpdates(bool manual){
        if(testMode||updateBusy||(!manual&&(privacy||data.DisableUpdateChecks)))return;
        updateBusy=true;updateProblem=null;RefreshUpdateStatus();
        try{
            var tag=await Task.Run(()=>NimiReleases.Latest());
            if(!manual&&data.DisableUpdateChecks)return;
            data.LatestReleaseTag=tag;data.UpdateCheckedUtc=DateTime.UtcNow;data.UpdateRetryUtc=default(DateTime);
        }catch(Exception){
            data.UpdateRetryUtc=DateTime.UtcNow.AddHours(1);
            updateProblem="GitHub unavailable. Try again later.";
        }finally{
            updateBusy=false;Changed();RefreshUpdateStatus();
        }
    }
    void UpdateTick(){
        if(testMode||privacy||updateBusy||clock.Elapsed.TotalSeconds<10)return;
        if(!data.DisableUpdateChecks&&NimiReleases.Due(DateTime.UtcNow,data.UpdateCheckedUtc,data.UpdateRetryUtc)){
            CheckUpdates(false);return;
        }
        if(data.DisableUpdateAlerts||data.QuietPeeks||fullScreen||shaken||expanded||peeking||dialog||
            animating||shelfDrag||preferences!=null||guide!=null||banner.IsHitTestVisible||updateProblem!=null)return;
        if(data.LatestReleaseTag==null||data.LatestReleaseTag==data.NotifiedRelease||
            data.UpdateCheckedUtc<DateTime.UtcNow.AddDays(-1)||shell.IsMouseOver)return;
        var tag=AvailableTag();
        if(tag==null||tag==data.NotifiedRelease)return;
        ShowUpdateAlert(tag);
    }
    void ShowUpdateAlert(string tag){
        data.NotifiedRelease=tag;Changed();
        RememberAlert("Nimi "+tag+" available");
        SetConcealed(false);banner.Children.Clear();
        var lines=releaseBanner=new StackPanel{Width=154,VerticalAlignment=VerticalAlignment.Center};
        lines.Children.Add(Heading("Update available",14));lines.Children.Add(Label("Nimi "+tag,12,mint,150));
        banner.Children.Add(lines);
        Btn(banner,"View",()=>{HidePreview();Preferences(9);},true,72);
        Btn(banner,"Close",()=>{waitForExit=shell.IsMouseOver;HidePreview();},false,64);
        banner.IsHitTestVisible=true;Banner(false,12000);
    }
}
