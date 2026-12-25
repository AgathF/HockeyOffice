#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Out,
      [Parameter(Mandatory)][int]$Day,[Parameter(Mandatory)][int]$End)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$pin=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
if($pin.version -cne '0.42.0-rc17-ai' -or (Get-FileHash $pin.ready).Hash -ne $pin.readyHash){throw 'Game'}
if($End -le $Day -or $End-$Day -gt 40){throw 'Only short payment windows'}
$Out=(New-Item $Out -ItemType Directory).FullName
# Validate the complete prefix before using the named slot. Never touch the controller.
node "$root/tools/Acceptance14/collect.mjs" $Series K1 "$Out/point.json" $Day
if($LASTEXITCODE){throw 'Prefix'}
$p=Get-Content "$Out/point.json" -Raw | ConvertFrom-Json
$d=Get-Item "$Series/careers/K1/segment-*/day-$('{0:d5}' -f $Day)" | Where-Object {(Get-FileHash "$($_.FullName)/seal").Hash -eq $p.source.last}
if(@($d).Count -ne 1){throw 'Seal'}
$sha=(Get-Content "$($d.FullName)/seal" -Raw).Split(';')[6]
Copy-Item "$($d.FullName)/slot.xml" "$Out/input.xml"
$bin="$Out/bin"
$r=Get-Content $pin.ready -Raw | ConvertFrom-Json
if((Get-FileHash $r.windowsZip).Hash -ne $pin.zip){throw 'Archive'}
[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Binary'}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/Savings.exe" "$root/tools/Acceptance17/Read17.cs" "$PSScriptRoot/Savings.cs"
if($LASTEXITCODE){throw 'Compile'}
foreach($mode in 'actual','cuts'){
    if((Get-FileHash "$Out/input.xml").Hash -ne $sha){throw 'Input'}
    & "$bin/Savings.exe" $Day $End $Out $mode
    if($LASTEXITCODE){throw "Replay $mode"}
}
[ordered]@{study=(Get-FileHash "$bin/Savings.exe").Hash;exe=$pin.exe;opening=$sha;day=$Day;end=$End;
    actual=(Get-FileHash "$Out/actual.csv").Hash;cuts=(Get-FileHash "$Out/cuts.csv").Hash} |
    ConvertTo-Json | Out-File "$Out/receipt.json" -Encoding utf8 -NoClobber
Write-Output "PASS $Day to $End both branches"
