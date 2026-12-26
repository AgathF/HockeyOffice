#requires -Version 7.2
[CmdletBinding()]
param([string]$Cases,[switch]$Pairs,[switch]$Cash)
$ErrorActionPreference='Stop'
if(($Pairs -or $Cash) -and !$Cases){throw 'Use -Cases with verified copies from InputsRosters18.ps1'}
if($Cases){$Cases=(Get-Item -LiteralPath $Cases).FullName}
Push-Location (Split-Path $PSScriptRoot)
try {
    if(!$Pairs){
        & .\build.ps1 -Study HockeyOffice.Rosters18
        if($LASTEXITCODE){throw 'Build failed'}
        if(!$Cash){
            & .\artifacts\tests\Study.exe
            if($LASTEXITCODE){throw 'Domestic regression'}
        }
        if($Cases){
            $check=if($Cash){@('cash','refusal','thin')}else{@('all')}
            & .\artifacts\tests\Study.exe $Cases @check
            if($LASTEXITCODE){throw 'Rosters18'}
        }
        return
    }

    & .\build.ps1 -Study HockeyOffice.ReplayRosters18
    if($LASTEXITCODE){throw 'Build failed'}
    $output=New-Item -ItemType Directory -Path "artifacts/paired18-$([guid]::NewGuid().ToString('N'))"
    foreach($row in 'V3-150 11 217',
        'N2-147 12 181',
        'N1-1058 1 1137',
        'K3-515 15 562',
        'N1-1095 1 1137',
        'K3-240 83 246',
        'K3-60 52 88',
        'K2-485 62 515',
        'K3-545 15 562',
        'K3-1216 74 1231',
        'K1-60 0 84',
        'N2-0 12 5',
        'K3-210 83 246',
        'N1-1126 1 1137',
        'N1-1153 1 1159',
        'V3-210 11 217',
        'N2-177 12 181'){
        $key,$team,$day=$row -split ' '
        $log="$output/$key-$team.log"
        & .\artifacts\tests\Study.exe "$Cases/$key.xml" $team $day *> $log
        if($LASTEXITCODE -or !(Select-String '^PASS continuation' -Path $log -Quiet)){throw "Replay failed $key $log"}
        "$key "+(Select-String '^RESULT ' -Path $log).Line
    }
    "Local logs $output"
} finally { Pop-Location }
