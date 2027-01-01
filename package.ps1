param([string]$WixDir="bin\tools\wix")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
if (!(Test-Path "$WixDir\candle.exe")) { throw "Extract WiX v3.14.1 binaries in bin\tools\wix or use -WixDir." }
if (!(Test-Path bin\v82\Nimi.exe)) { throw "First build with .\build.ps1 -OutputDir bin\v82" }
if ((Get-Item bin\v82\Nimi.exe).VersionInfo.FileVersion -ne '0.9.6.0') { throw "Refusing to package a different Nimi version." }
$notices = (Get-Content VEYLIT-LICENSE.txt,dependencies\NOTICE.txt,dependencies\Apache-2.0.txt) -join "\par "
$notices=$notices.Replace('{','\{').Replace('}','\}')
'{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs19\b Nimi for Windows\par\b0 Installed for your Windows user. Exit any running copy before setup. Uninstall keeps your preferences and local history.\par\par Third-party licenses\par\par '+$notices+'}' | Set-Content -Encoding ASCII bin\v82\Terms.rtf
& "$WixDir\candle.exe" -nologo -out bin\v82\Nimi.wixobj Nimi.wxs
if ($LASTEXITCODE) {throw "WiX compile error"}
& "$WixDir\light.exe" -nologo -sval -ext WixUIExtension -ext WixUtilExtension -out bin\Nimi-0.9.6.msi bin\v82\Nimi.wixobj
if ($LASTEXITCODE) {throw "WiX linker error"}
