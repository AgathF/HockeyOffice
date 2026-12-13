[CmdletBinding()]
param([string]$OpeningRepo, [string]$Legacy)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$start=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
$dir=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts/lines-'+[guid]::NewGuid().ToString('N')))).FullName
if ($OpeningRepo) {$OpeningRepo=(Resolve-Path $OpeningRepo).Path}
if ($Legacy) {$Legacy=(Resolve-Path $Legacy).Path}
function Invoke-LinesCheck([string]$Exe,[string[]]$Params,[string]$Log) {
    & $Exe @Params 2>&1 | Tee-Object -FilePath "$dir/$Log.log"
    if($LASTEXITCODE){throw "Failed $Log ($LASTEXITCODE)"}
}
function Test-LinesResources([string]$Mode) {
    $copy=[IO.Directory]::CreateDirectory("$dir/missing-$Mode").FullName
    foreach($part in @('*.cs','*.csv','*.json','*.cmd','*.md','*.txt','HockeyOffice.csproj','build.ps1','app.manifest',
        'HockeyOffice','AwardArt','Sound','Portraits','changes','VERSION')) {
        if(Test-Path $part){Copy-Item $part $copy -Recurse -Exclude PublicPositions32.csv}
    }
    foreach($part in @('docs','artifacts')){[void][IO.Directory]::CreateDirectory("$copy/$part")}
    Copy-Item docs/*.md,docs/*.csv,docs/*.html "$copy/docs"
    if ($Mode.Contains('P')) {Copy-Item PublicPositions32.csv $copy}
    if ($Mode.Contains('S')) {Copy-Item artifacts/OpeningSides32.dat "$copy/artifacts"}
    Push-Location $copy
    try {
        $blocked=$false
        try { .\build.ps1 -Package } catch {
            if($_.Exception.Message -notmatch 'Release requires PublicPositions32|Opening v2 requires locally prepared') {throw}
            $blocked=$true
        }
        if(!$blocked){throw "Unprotected release $Mode"}
        .\build.ps1
        Invoke-LinesCheck "$dir\Resources.exe" @("$copy/artifacts/windows/HockeyOffice.exe",$Mode) "missing-$Mode"
    } finally {Pop-Location}
}
Push-Location $root
try {
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir/temp").FullName
    $env:HOCKEY_OPENING31=$null
    Write-Host "Output $dir"
    .\build.ps1 -Package
    $windows="$root/artifacts/HockeyOffice-Windows-0.41.6-Lines.zip"
    [IO.Compression.ZipFile]::ExtractToDirectory($windows,"$dir/clean")
    $exe="$dir/clean/HockeyOffice.exe"
    if((Get-FileHash $exe).Hash -ne (Get-FileHash artifacts/windows/HockeyOffice.exe).Hash){throw 'EXE mismatch'}
    if((Get-ChildItem "$dir/clean" -Recurse -File -Include '*.dat','*.xml','*.ho31','PublicPositions32.csv','*.hcoop','*.key','*.pfx').Count){throw 'Unexpected file'}
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /codepage:65001 /optimize+ "/out:$dir\Resources.exe" "$root\tools\LineResources32.cs"
    if($LASTEXITCODE){throw 'Resource harness'}
    Invoke-LinesCheck "$dir\Resources.exe" @($exe,'PS') 'resources'
    & $csc /nologo /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$dir\Smoke.exe" "$root\tools\SmokeG31.cs"
    if($LASTEXITCODE){throw 'Smoke harness'}
    Push-Location "$dir/clean"
    try {
        Invoke-LinesCheck "$dir\Smoke.exe" @($exe,'none',"$dir/profile") 'smoke-none'
        if($Legacy){
            foreach($mode in @('strict','archive')){
                [void][IO.Directory]::CreateDirectory("$dir/clean/Host/$mode")
                Copy-Item "$Legacy/$mode/opening.ho31" "$dir/clean/Host/$mode"
                Invoke-LinesCheck "$dir\Smoke.exe" @($exe,$mode,"$dir/profile") "smoke-$mode"
            }
        }
    } finally {Pop-Location}
    foreach($mode in @('P','S','none')){Test-LinesResources $mode}
    $parameters=@("$dir/checks","$root/docs/Lines32/control.csv","$root/docs/OpeningV2/match.csv")
    if($OpeningRepo){
        $base='71c437480faeb21edea4bda0ef4df4c53524fd0f'
        git -C $OpeningRepo archive --format=zip -o "$dir/base.zip" $base
        if($LASTEXITCODE){throw 'Opening v2 snapshot'}
        [IO.Compression.ZipFile]::ExtractToDirectory("$dir/base.zip","$dir/base")
        [void][IO.Directory]::CreateDirectory("$dir/base/artifacts")
        Copy-Item PublicPositions32.csv "$dir/base"
        Copy-Item artifacts/OpeningSides32.dat "$dir/base/artifacts"
        Copy-Item tests/LineControl32.cs "$dir/base/tests"
        Push-Location "$dir/base"
        try {
            .\build.ps1 -Study LineControl32
            Invoke-LinesCheck '.\artifacts\tests\Study.exe' @("$dir/control.csv") 'reference'
            if((Compare-Object (Get-Content "$dir/control.csv") (Get-Content "$root/docs/Lines32/control.csv"))){throw 'Opening v2 sample'}
            if($Legacy){
                .\build.ps1 -Study OpeningControl
                Invoke-LinesCheck '.\artifacts\tests\Study.exe' @("$dir/old",$Legacy) 'opening'
                $parameters+="$dir/old"
            }
        } finally {Pop-Location}
    }
    .\build.ps1 -Study LineChecks32
    Invoke-LinesCheck '.\artifacts\tests\Study.exe' $parameters 'lines'
    .\build.ps1 -Study HockeyOffice.LineScreens32
    Invoke-LinesCheck '.\artifacts\tests\Study.exe' @("$dir/screens") 'ui'
    .\build.ps1 -Study Run
    Push-Location artifacts/tests
    try {
        Invoke-LinesCheck '.\Study.exe' @('Tests41','TestCoaches','TestLines','TestTables','TestPlayoff','TestYouth','GuiVhl','ContractCheck31') 'regression'
    } finally {Pop-Location}
    .\tools\VerifyG321.ps1 *> "$dir/rules.log"
    Get-Content "$dir/rules.log" -Tail 6
    .\build.ps1 -Study LineKit32
    $kit=[IO.Directory]::CreateDirectory("$dir/kit").FullName
    Copy-Item artifacts/tests/Study.exe "$kit/LineKit32.exe"
    Copy-Item docs/Lines32/control.csv,docs/OpeningV2/match.csv,tools/Test-Lines.cmd,Lines-Guide.txt,THIRD_PARTY_NOTICES.md $kit
    $tests="$dir/HockeyOffice-Tests-0.41.6-Lines.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($kit,$tests)
    [IO.Compression.ZipFile]::ExtractToDirectory($tests,"$dir/kit-clean")
    Invoke-LinesCheck "$dir/kit-clean/Test-Lines.cmd" @('--quiet') 'kit'
    Copy-Item $tests artifacts
    Write-Host "PASS all offline checks $dir"
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$start
    Pop-Location
}
