# Run the packaged application's real entry point in a new directory per run.
# The separate UI driver is test tooling. Never add it to either distribution.
param([string[]]$Modes=@('top','lower','--goalie322','--draft84-demo','north'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=Split-Path $PSScriptRoot
$ver=(Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
$archive=Join-Path $root "artifacts/HockeyOffice-Windows-$ver.zip"
$work=Join-Path $root ('artifacts/isolated-'+[Guid]::NewGuid().ToString('N'))
$game=Join-Path $work 'RC4 Windows'
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$game)
$framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$source=Join-Path $PSScriptRoot 'Smoke-RC4.cs'
Push-Location $game
$old=@{}
try {
    Write-Output $work
    & "$framework/csc.exe" /nologo /target:exe /r:HockeyOffice.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Probe.exe $source
    if($LASTEXITCODE){throw 'ZIP probe compile error'}
    foreach($key in 'Path','HOCKEY_OPENING31','HOCKEY_HOME','HOCKEY_G21_LOG','TEMP','TMP','LOCALAPPDATA') {
        $old[$key]=[Environment]::GetEnvironmentVariable($key)
    }
    $env:Path="$env:WINDIR\system32;$env:WINDIR"
    $env:HOCKEY_OPENING31=$null
    $env:HOCKEY_G21_LOG=$null
    $env:TEMP=[IO.Directory]::CreateDirectory((Join-Path $work 'temp')).FullName
    $env:TMP=$env:TEMP
    $env:LOCALAPPDATA=[IO.Directory]::CreateDirectory((Join-Path $work 'local')).FullName
    foreach($mode in $Modes) {
        if($mode -notin 'top','lower','north','--goalie322','--draft84-demo'){throw 'Only local modes'}
        $env:HOCKEY_HOME=[IO.Directory]::CreateDirectory((Join-Path $env:LOCALAPPDATA $mode)).FullName
        & .\Probe.exe $mode
        if($LASTEXITCODE){throw "Probe $mode failed"}
    }
} finally {
    foreach($key in $old.Keys) { [Environment]::SetEnvironmentVariable($key,$old[$key]) }
    Pop-Location
}
