[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameRepo,
    [Parameter(Mandatory)][string]$DataZip,
    [Parameter(Mandatory)][string]$Legacy,
    [string]$Python='python'
)
# Single-player checks only. The control repository and external inputs are read-only.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$repo=(Resolve-Path $GameRepo).Path
$zip=(Resolve-Path $DataZip).Path
$old=(Resolve-Path $Legacy).Path
$sha='77569e10bccb84b8d36b5b18235e568f838f150c'
$dir=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts/ov2-'+[guid]::NewGuid().ToString('N')))).FullName
$saved=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
function Set-OpeningHome([string]$Name) {
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir/tmp-$Name").FullName
    $env:HOCKEY_OPENING31=$null
}
function Invoke-OpeningStudy([string]$Name,[string]$Log,[string[]]$Params) {
    Set-OpeningHome $Log
    if($Name){ & .\build.ps1 -Study $Name }
    & .\artifacts\tests\Study.exe @Params 2>&1 | Tee-Object "$dir/$Log.log"
    if($LASTEXITCODE){throw "Study failed $Log"}
}
function Test-OpeningFile([string]$Path,[string]$Digest) {
    if((Get-FileHash -LiteralPath $Path).Hash -ne $Digest){throw "Digest $Path"}
}
Push-Location $root
try {
    Write-Host "Opening v2 output $dir"
    Set-OpeningHome 'base'
    Test-OpeningFile $zip '4c6ae7a834c0610d423439b7dc9d2c4f5405ba0832869e8b52d4b8c81a7e41b1'
    $p1='27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA'
    if(!(Test-Path 'PublicPositions32.csv')){
        Test-OpeningFile "$repo/PublicPositions32.csv" $p1
        Copy-Item "$repo/PublicPositions32.csv" .
    }
    Test-OpeningFile 'PublicPositions32.csv' $p1
    Test-OpeningFile "$old/strict/opening.ho31" 'F3793C8BD573C5B5004CD2B46FC3F064257CD1C4D1C5D53BB118882D7237677A'
    Test-OpeningFile "$old/archive/opening.ho31" '08D991AE70D79C978F15C042C45886E47B905C03289017959D5B4A801D12F70E'
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,"$dir/pkg")
    & $Python -B "$dir/pkg/review2/tests.py" "$dir/pkg" 2>&1 | Tee-Object "$dir/package.log"
    if($LASTEXITCODE){throw 'package'}
    git -C $repo archive --format=zip -o "$dir/control.zip" $sha
    if($LASTEXITCODE){throw 'base archive'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$dir/control.zip","$dir/control")
    Copy-Item PublicPositions32.csv "$dir/control"
    Push-Location "$dir/control"
    try {
        & .\build.ps1
        Test-OpeningFile 'artifacts/windows/HockeyOffice.exe' '4C67DD20D77AC9BDA2979FC57BE4F8754CFAF6397DCDCF6EB01251649C7175C9'
        & .\tools\VerifyG321.ps1 *> "$dir/baseline.log"
        Copy-Item "$root/tests/OpeningControl.cs" tests
        Invoke-OpeningStudy OpeningControl 'base' @("$dir/base",$old)
        & .\build.ps1 -Study Import31
        foreach($mode in 'strict','archive'){
            New-Item -ItemType Directory "$dir/input-$mode" | Out-Null
            Copy-Item "$dir/pkg/$mode" "$dir/input-$mode/$mode" -Recurse
            Invoke-OpeningStudy '' "import-$mode" @('package',"$dir/input-$mode","$dir/import-base")
        }
    } finally { Pop-Location }
    & $Python -B tools/OpeningV2.py "$dir/pkg" "$dir/base" "$dir/import-base" "$dir/prep" 2>&1 | Tee-Object "$dir/preflight.log"
    if($LASTEXITCODE){throw 'preflight'}
    $grant='artifacts/OpeningSides32.dat'
    if(Test-Path $grant){Test-OpeningFile $grant (Get-FileHash "$dir/prep/OpeningSides32.dat").Hash}
    else {Copy-Item "$dir/prep/OpeningSides32.dat" $grant}
    Test-OpeningFile $grant 'D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443'
    Invoke-OpeningStudy OpeningControl 'after' @("$dir/after",$old)
    & .\build.ps1 -Study OpeningTrial
    foreach($mode in 'strict','archive'){
        Invoke-OpeningStudy '' $mode @('G31-start-v2',$mode,"$dir/pkg","$dir/prep","$dir/$mode")
    }
    Invoke-OpeningStudy Run 'offline' @('ContractCheck31','ProfilesCheck31')
    Invoke-OpeningStudy HockeyOffice.OpeningCards 'cards' @($grant,"$dir/base","$dir/cards")
    Invoke-OpeningStudy HockeyOffice.PositionChecks 'positions' @("$dir/positions")
    Invoke-OpeningStudy HockeyOffice.Clubs31 'clubs' @($old,"$dir/clubs")
    Set-OpeningHome 'final'
    & .\tools\VerifyG321.ps1 *> "$dir/final.log"
    foreach($run in 'baseline','final'){
        foreach($proof in 'PASS 240 matched games, rosters and paired skills','PASS rules checks=3144'){
            if(!(Select-String -Quiet -Path "$dir/$run.log" -Pattern $proof)){throw "G321 $run $proof"}
        }
    }
    & $Python -B tools/OpeningReport.py $dir
    if($LASTEXITCODE){throw 'report'}
    & .\build.ps1 -Package
    $bundle=(Resolve-Path 'artifacts/HockeyOffice-Windows-0.41.7.zip').Path
    [IO.Compression.ZipFile]::ExtractToDirectory($bundle,"$dir/windows")
    $exe="$dir/windows/HockeyOffice.exe"
    Test-OpeningFile $exe (Get-FileHash 'artifacts/windows/HockeyOffice.exe').Hash
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$dir\Smoke.exe" "$root\tools\SmokeG31.cs"
    if($LASTEXITCODE){throw 'smoke build'}
    Push-Location "$dir/windows"
    try {
        foreach($mode in 'none','strict','archive'){
            Set-OpeningHome "smoke-$mode"
            & "$dir/Smoke.exe" $exe $mode "$dir/release" $old 2>&1 | Tee-Object "$dir/smoke-$mode.log"
            if($LASTEXITCODE){throw "smoke $mode"}
        }
    } finally { Pop-Location }
    Write-Host "PASS Opening v2 offline $dir"
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$saved
    Pop-Location
}
