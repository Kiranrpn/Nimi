using System;
using System.IO;

partial class Island {
    static void CheckReleasePolicy(){
        const string stable="{\"tag_name\":\"v1.10.0\",\"prerelease\":false,\"draft\":false}";
        if(NimiReleases.ReadTag(stable)!="v1.10.0"||
            NimiReleases.ParseTag("v1.10.0")<=NimiReleases.ParseTag("1.9.9")||
            NimiReleases.ReleasePage("v1.10.0")!="https://github.com/Kiranrpn/Nimi/releases/tag/v1.10.0")
            throw new Exception("Release version or URL");
        foreach(string tag in new[]{"v1.2.3-beta","v1.2","https://example.org","v1.2.3/other","v1.2.3\n","v01.0.0","v2147483648.1.1"})
            if(NimiReleases.ParseTag(tag)!=null||NimiReleases.ReleasePage(tag)!=NimiReleases.Web)
                throw new Exception("Invalid release tag accepted");
        foreach(string bad in new[]{"{}",stable.Replace("false","true"),stable.Replace("v1.10.0","v1.10.0-rc1"),
            stable.Replace("\"draft\":false","\"draft\":true"),stable.Replace("\"prerelease\":false","\"prerelease\":true")}){
            try{NimiReleases.ReadTag(bad);throw new Exception("Non-stable release accepted");}
            catch(InvalidDataException){}
        }
        var now=DateTime.UtcNow;
        var installed=new Version(0,9,6,0);
        if(NimiReleases.Newer("v0.9.6",installed)||NimiReleases.Newer("v0.9.3",installed)||
            !NimiReleases.Newer("v0.10.0",installed)||NimiReleases.Newer(null,installed))
            throw new Exception("Installed version comparison");
        if(!NimiReleases.Due(now,now.AddDays(-1),DateTime.MinValue)||
            NimiReleases.Due(now,now.AddHours(-23),DateTime.MinValue)||
            NimiReleases.Due(now,DateTime.MinValue,now.AddMinutes(30))||
            !NimiReleases.Due(now,now.AddDays(1),DateTime.MinValue))throw new Exception("Release scheduling");
    }
}
