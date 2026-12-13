[CmdletBinding()]
param([switch]$Full,[switch]$Tcp)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$session=Join-Path $root ('artifacts\g321-'+[guid]::NewGuid().ToString('N'))
$scratch=[IO.Directory]::CreateDirectory((Join-Path $session 'scratch')).FullName
$envBefore=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME)
function Invoke-Study321([string]$Name,[string[]]$Params) {
    & .\build.ps1 -Study $Name
    & .\artifacts\tests\Study.exe @Params 2>&1 | Tee-Object -FilePath "$session\$Name.log"
    if($LASTEXITCODE){throw "Study $Name failed ($LASTEXITCODE)"}
}
Push-Location $root
try {
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=$scratch
    Write-Host "G321 output $session"
    Invoke-Study321 'Series321' @("$session\after.csv",'240',"$session\rosters.csv")
    Copy-Item -LiteralPath 'docs\G321\before.csv' -Destination $session
    & .\tools\MeasureG321.ps1 -Data $session
    if((Get-FileHash "$session\rosters.csv").Hash -ne (Get-FileHash 'docs\G321\rosters.csv').Hash){throw 'Roster drift'}
    $reference=Import-Csv -Encoding UTF8 -Delimiter ';' 'docs\G321\after.csv'
    $sample=Import-Csv -Encoding UTF8 -Delimiter ';' "$session\after.csv"
    foreach($key in $reference[0].PSObject.Properties.Name) {
        if($key -eq 'ms'){continue}
        if(($sample.$key -join '|') -cne ($reference.$key -join '|')){throw "Drift $key"}
    }
    Invoke-Study321 'ReplayDemo321' @("$session\demo")
    Copy-Item -LiteralPath 'artifacts\tests\Study.exe' -Destination "$session\demo\ReplayDemo321.exe"
    if((Get-FileHash "$session\demo\pairs.csv").Hash -ne (Get-FileHash 'docs\G321\pairs.csv').Hash){throw 'Skill drift'}
    Write-Host 'PASS 240 matched games, rosters and paired skills'
    if($Full) {
        & .\tools\VerifyG2.ps1 -Release -Season -Screen -Tcp:$Tcp
    } else {
        Invoke-Study321 'RulesCheck321' @()
        if($Tcp){ & .\tools\VerifyG2.ps1 -Tcp }
    }
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME=$envBefore
    Pop-Location
}
