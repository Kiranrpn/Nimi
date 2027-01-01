param([string]$OutputDir="bin")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if((Get-FileHash -LiteralPath 'dependencies\zxing.dll').Hash -ne '52F00A43F9574A411009899A6236F3EFB5B597FBAE0F3163DFEC9CBB0C1F4D38'){throw "Unexpected ZXing dependency"}
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @("System.Runtime.dll","System.Runtime.InteropServices.WindowsRuntime.dll","WPF\UIAutomationClient.dll","WPF\UIAutomationTypes.dll","WPF\PresentationCore.dll","WPF\PresentationFramework.dll","WPF\WindowsBase.dll","System.Xaml.dll","System.Windows.Forms.dll","System.Drawing.dll","System.Runtime.WindowsRuntime.dll","System.Management.dll","System.Security.dll","System.Web.Extensions.dll") | ForEach-Object { "/r:$fx\$_" }
$refs += "Security","ApplicationModel","Media","Foundation","Storage","System","Devices","UI" | ForEach-Object { "/r:$env:WINDIR\System32\WinMetadata\Windows.$_.winmd" }
New-Item $OutputDir -ItemType Directory -Force | Out-Null
& "$fx\csc.exe" /nologo /r:dependencies\zxing.dll /resource:dependencies\zxing.dll,zxing.dll /codepage:65001 /win32icon:Nimi.ico /optimize+ /target:winexe "/out:$OutputDir\Nimi.exe" @refs *.cs
if ($LASTEXITCODE) { throw "Build failed" }
$artifact=Join-Path $OutputDir 'Nimi.exe'
for($i=0;$i -le 20;$i++){
    if(!(Test-Path -LiteralPath $artifact -PathType Leaf)){throw "Build output disappeared after compilation. Check endpoint security events before packaging."}
    if($i -lt 20){Start-Sleep -Seconds 1}
}
Get-FileHash -LiteralPath $artifact

