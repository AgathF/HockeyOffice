#requires -Version 7.2
# Read only sealed checkpoints. Resolve and copy inputs before running the new test host.
param(
    [Parameter(Mandatory)][string]$Artifacts13,
    [ValidateSet('N1','N2','N3','VGK','SJS','CGY','Y1091','Y1456')][string[]]$Case=@('N1','N2','N3'),
    [switch]$Baseline
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$archive=(Get-Item -LiteralPath $Artifacts13).FullName
$diag=Join-Path $archive 'Watch13\Diagnostics-20261223-054225'
$matrix=Join-Path $archive 'Matrix13'
$inputs=@{
    N1="$diag\N1\segment-00001\day-00117"
    N2="$diag\N2\segment-00001\day-00848"
    N3="$diag\N3\segment-00001\day-00087"
    VGK="$matrix\K1\segment-00001\day-00180"
    SJS="$matrix\K1\segment-00001\day-00425"
    CGY="$matrix\K2\segment-00001\day-01126"
    Y1091="$matrix\K1\segment-00002\day-01091"
    Y1456="$matrix\K1\segment-00002\day-01456"
}
$previous=$env:HOCKEY_HOME
Push-Location $root
try {
    $out=(New-Item -ItemType Directory -Path ('artifacts\Nhl14-'+(Get-Date -Format 'yyyyMMdd-HHmmssfff'))).FullName
    Write-Output $out
    $env:HOCKEY_HOME=Join-Path $out 'home'
    $mode=@()
    if($Baseline){$mode+='baseline'}
    foreach($id in $Case){
        $point=$inputs[$id]
        $seal=(Get-Content -LiteralPath "$point\seal" -Raw).Trim().Split(';')
        if($seal[0] -cne 'rc12.1' -or $seal[5] -cne 'verified' -or
           (Split-Path $point -Leaf) -ne ('day-{0:D5}' -f [int]$seal[4]) -or
           (Get-FileHash -LiteralPath "$point\rows.csv").Hash -ne $seal[7]){
            throw "Unexpected checkpoint $id"
        }
        Copy-Item -LiteralPath "$point\slot.xml" -Destination "$out\$id.xml"
        if((Get-FileHash -LiteralPath "$out\$id.xml").Hash -ne $seal[6] -or
            (Get-Item -LiteralPath "$out\$id.xml").Length -ne [long]$seal[8]){throw "Unverified copy $id"}
    }
    & .\build.ps1 -Study HockeyOffice.Nhl14
    foreach($id in $Case){
        & .\artifacts\tests\Study.exe $id "$out\$id.xml" "$out\$id" @mode > "$out\$id.log"
        if($LASTEXITCODE){throw "Check $out\$id.log"}
        Get-Content -LiteralPath "$out\$id.log" | Where-Object {$_ -match '^(NOTICE |GAME |CONTROL |PASS |QUALIFY )'}
    }
} finally {
    $env:HOCKEY_HOME=$previous
    Pop-Location
}
