param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Installer smoke tests require a disposable GitHub-hosted Windows runner.'
}
$msi=(Resolve-Path "bin\Nimi-$Version.msi").Path
$source=(Resolve-Path 'bin\v82\Nimi.exe').Path
$target=Join-Path $env:LOCALAPPDATA 'Programs\Nimi\Nimi.exe'
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) 'Nimi.lnk'
if ((Test-Path $target) -or (Test-Path $shortcut)) { throw 'Expected a clean runner' }
function Invoke-NimiInstaller([string]$operation) {
    $log=Join-Path $env:RUNNER_TEMP "Nimi-$operation.log"
    $arguments="/$operation ""$msi"" /qn /norestart /L*v ""$log"""
    $process=Start-Process -FilePath "$env:SystemRoot\System32\msiexec.exe" -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) {
        Select-String -LiteralPath $log -Pattern 'Return value 3' -Context 6,0
        throw "Windows Installer /$operation failed with code $($process.ExitCode)"
    }
}
function Invoke-NimiTest([string]$mode,[string]$report,[string]$expected) {
    $path=Join-Path (Split-Path $target) $report
    $process=Start-Process -FilePath $target -ArgumentList $mode -PassThru -Wait -WindowStyle Hidden
    if (Test-Path $path) { Get-Content $path }
    if ($process.ExitCode -ne 0 -or !(Test-Path $path) -or !(Select-String -Path $path -SimpleMatch $expected -Quiet)) {
        $first=if(Test-Path $path){Get-Content $path -First 1}else{'Missing report'}
        throw "Installed app $mode failed ($($process.ExitCode)) $first"
    }
}
Invoke-NimiInstaller 'i'
try {
    if ((Get-FileHash $target).Hash -ne (Get-FileHash $source).Hash) { throw 'Installed file mismatch' }
    if ((Get-Item $target).VersionInfo.FileVersion -ne "$Version.0") { throw 'Wrong installed version' }
    $shell=New-Object -ComObject WScript.Shell
    if (!(Test-Path $shortcut) -or $shell.CreateShortcut($shortcut).TargetPath -ne $target) { throw 'Invalid Start menu shortcut' }
    if (!(Test-Path (Join-Path (Split-Path $target) 'README.md'))) { throw 'Missing guide' }
    Write-Host 'Per-user installation, executable, Start menu shortcut and guide verified.'
    Invoke-NimiTest '--test' 'test.txt' 'Timer and privacy passed'
    Invoke-NimiTest '--window-test' 'window-test.txt' 'About controls and release banner passed.'
} finally {
    Invoke-NimiInstaller 'x'
}
if ((Test-Path $target) -or (Test-Path $shortcut)) { throw 'Uninstall left app or shortcut behind' }
Write-Host 'Uninstall verified.'
