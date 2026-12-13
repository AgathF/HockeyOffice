# Windows, from project root. Temporary profiles stay inside this working copy.
[CmdletBinding()]
param([switch]$Tcp, [switch]$Season, [switch]$Screen, [switch]$Release)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$session=Join-Path $root ('artifacts\g2-check-'+[guid]::NewGuid().ToString('N'))
$scratch=[IO.Directory]::CreateDirectory((Join-Path $session 'scratch')).FullName
$previousTemp=$env:TEMP
$previousTmp=$env:TMP
$previousHome=$env:HOCKEY_HOME
$env:HOCKEY_HOME=$env:TEMP=$env:TMP=$scratch
function Invoke-HockeyStudy([string]$Name,[string]$Log,[string[]]$Params) {
    & .\build.ps1 -Study $Name
    & .\artifacts\tests\Study.exe @Params 2>&1 | Tee-Object -FilePath "$session\$Log.log"
    if($LASTEXITCODE){throw "Study $Name failed ($LASTEXITCODE)"}
}
Push-Location $root
try {
    Write-Host "Results in $session"
    if($Release){
        & .\build.ps1 -Test -Package *>&1 | Tee-Object -FilePath "$session\build.log"
        $version=(Get-Content VERSION -Raw).Trim()
        $dir=Join-Path $session 'release'
        if((Get-Item artifacts\windows\HockeyOffice.exe).VersionInfo.ProductVersion -cne $version){throw "Wrong build"}
        Expand-Archive -LiteralPath "artifacts\HockeyOffice-Windows-$version.zip" -DestinationPath $dir
        $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
        & $csc /nologo /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$session\SmokeG2.exe" "$PSScriptRoot\SmokeG2.cs"
        if($LASTEXITCODE){throw 'SmokeG2 compilation failed'}
        Push-Location $dir
        try{
            & "$session\SmokeG2.exe" "$dir\HockeyOffice.exe" "$session\screens" 2>&1 | Tee-Object "$session\smoke.log"
            if($LASTEXITCODE){throw 'Clean release G2 failed'}
        }finally{Pop-Location}
    }
    else {Invoke-HockeyStudy 'CoopChecks' 'local' @(); Invoke-HockeyStudy 'LinkChecks' 'link' @()}
    Invoke-HockeyStudy 'LanSeries' 'pipe' @('pipe',"$session\pipe.csv")
    & "$PSScriptRoot\CheckG2Log.ps1" "$session\pipe.csv" -Transport pipe
    if($Season){Invoke-HockeyStudy 'CoopSeason' 'season' @()}
    if($Screen){Invoke-HockeyStudy 'CoopScreens' 'screens' @("$session\screens")}
    if($Tcp){
        Invoke-HockeyStudy 'LanSeries' 'tcp' @('tcp',"$session\tcp.csv")
        & "$PSScriptRoot\CheckG2Log.ps1" "$session\tcp.csv" -Transport tcp
        Invoke-HockeyStudy 'LinkChecks' 'tcp-auth' @('tcp')
    }
    Write-Host "PASS selected G2 scenarios in $session. Keep scratch private."
}finally{
    Pop-Location
    $env:TEMP=$previousTemp
    $env:TMP=$previousTmp
    $env:HOCKEY_HOME=$previousHome
}
