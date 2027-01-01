param([switch]$Live)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
# Compile just the metadata reader and its tests, without launching the desktop app.
$source=Get-Content Updates.cs -Raw
$source=$source.Substring(0,$source.IndexOf('partial class Island')).Replace('using System.Windows;','').Replace('using System.Windows.Controls;','')
$checks=Get-Content ReleaseChecks.cs -Raw
$source+=$checks.Substring($checks.IndexOf('partial class Island'))
$source+=@'
public partial class Island {
    public static void RunTests(){CheckReleasePolicy();}
    public static string LiveTag(){return NimiReleases.Latest();}
}
'@
Add-Type -TypeDefinition $source -ReferencedAssemblies 'System.dll','System.Core.dll','System.Web.Extensions.dll'
[Island]::RunTests()
Write-Output 'Release metadata, tag validation, stable versions, links and scheduling passed.'
if($Live){
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::SystemDefault
    $tag=[Island]::LiveTag()
    if($tag){Write-Output "Latest stable release $tag"}else{Write-Output 'Public repository accessible, no stable release published.'}
}
