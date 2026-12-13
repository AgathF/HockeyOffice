[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Reference,
    [Parameter(Mandatory=$true)][string]$Candidate,
    [string]$Legacy
)
# Offline only. Compare two unpacked Windows games in fresh processes and run
# the UI/coordinate probe built from this checkout, using disposable slots.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
$ref=(Get-Item -LiteralPath $Reference).FullName
$new=(Get-Item -LiteralPath $Candidate).FullName
if($Legacy){$old=(Get-Item -LiteralPath $Legacy).FullName}
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $out=[IO.Directory]::CreateDirectory((Join-Path $PWD ('artifacts\motion-'+[guid]::NewGuid().ToString('N')))).FullName
    Write-Host "Results $out"
    $env:HOCKEY_OPENING31=$null
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    foreach($mode in 'base','on','off'){
        $dir=Join-Path $out $mode
        $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir\scratch").FullName
        $zip=if($mode -eq 'base'){$ref}else{$new}
        [IO.Compression.ZipFile]::ExtractToDirectory($zip,"$dir\game")
        $game="$dir\game\HockeyOffice.exe"
        $expected=if($mode -eq 'base'){'0.41.6'}else{'0.41.7'}
        if((Get-Item $game).VersionInfo.ProductVersion -cne $expected -or (Get-Content "$dir\game\VERSION" -Raw).Trim() -cne $expected){throw "Unexpected version $mode"}
        if(Get-ChildItem "$dir\game" -Recurse -File -Include PublicPositions32.csv,OpeningSides32.dat,*.ho31,Play-Opening-v2.cmd,Opening-v2.txt){throw 'Unexpected local inputs or experimental wrapper'}
        $hash=(Get-FileHash $game).Hash
        if($mode -eq 'base' -and $hash -ne '4C67DD20D77AC9BDA2979FC57BE4F8754CFAF6397DCDCF6EB01251649C7175C9'){throw 'Not 77569e10'}
        if($mode -ne 'base' -and $hash -ne (Get-FileHash 'artifacts\windows\HockeyOffice.exe').Hash){throw 'Wrong build'}
        Write-Host "$mode EXE $hash"
        & $csc /nologo /codepage:65001 /optimize+ "/r:$game" "/out:$dir\game\Compare.exe" tools\MotionBinary.cs tests\MotionClip.cs
        if($LASTEXITCODE){throw 'Build comparison'}
        $params=@($mode)
        if($mode -eq 'on'){$params+="$out\Motion-0.41.7.gif"}
        & "$dir\game\Compare.exe" @params 2> "$out\$mode-moves.txt" | Set-Content -Encoding UTF8 "$out\$mode.txt"
        if($LASTEXITCODE){throw "Compare $mode"}
        Get-Content "$out\$mode-moves.txt"
        if($Legacy){
            Copy-Item -LiteralPath $old -Destination "$dir\scratch\old.xml"
            & $csc /nologo /codepage:65001 /optimize+ "/out:$dir\Frames.exe" tools\Frames321.cs
            if($LASTEXITCODE){throw 'Build legacy probe'}
            & "$dir\Frames.exe" $game "$dir\scratch\old.xml" | Add-Content -Encoding UTF8 "$out\$mode.txt"
            if($LASTEXITCODE){throw "Legacy $mode"}
        }
        if((Get-FileHash "$out\base.txt").Hash -ne (Get-FileHash "$out\$mode.txt").Hash){throw "Game drift $mode"}
    }
    $expected=Get-Content 'docs\Motion\results.txt' | Where-Object {$_ -match '^(score|frames|events|squad|shots|match)='}
    if(((Get-Content "$out\base.txt" -TotalCount 6) -join '|') -cne ($expected -join '|')){throw 'Reference match changed'}
    Get-Content "$out\base.txt"
    $slot=if($Legacy){"$dir\scratch\old.xml"}else{'-'}
    & .\build.ps1 -Study HockeyOffice.MotionChecks
    & .\artifacts\tests\Study.exe "$out\proof" $slot --gif --office | Tee-Object "$out\checks.txt"
    if($LASTEXITCODE){throw 'MotionChecks'}
    if((Get-FileHash "$out\Motion-0.41.7.gif").Hash -ne (Get-FileHash "$out\proof\Motion-0.41.7.gif").Hash){throw 'Game and study render differently'}
    Copy-Item -LiteralPath 'artifacts\tests\Study.exe' -Destination "$out\MotionChecks.exe"
    Write-Host "PASS motion $out"
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$before
    Pop-Location
}