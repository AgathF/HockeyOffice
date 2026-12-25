#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Out,[Parameter(Mandatory)][string]$Id,[int]$Day,[int]$Slot,[int]$Through)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$pin=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
if($pin.version -cne '0.42.0-rc17-ai' -or (Get-FileHash $pin.ready).Hash -ne $pin.readyHash){throw 'Game'}
$Out=(New-Item $Out -ItemType Directory).FullName
node "$root/tools/Acceptance14/collect.mjs" $Series $Id "$Out/point.json" $Through
if($LASTEXITCODE){throw 'Prefix'}
$p=Get-Content "$Out/point.json" -Raw | ConvertFrom-Json
$record=@($p.gates | Where-Object {$_.date -eq ([datetime]::new(2026,8,1)).AddDays($Day).ToString('yyyy-MM-dd') -and $_.slot -eq $Slot -and $_.simple})
if($record.Count -ne 1){throw 'Ambiguous VHL morning'}
$prior=$p.seals | Where-Object {$_.day -lt $Day} | Select-Object -Last 1
$last=[int]$prior.day
$end=$Day
if($Through -lt $Day -or $end -le $last -or $end-$last -gt 30){throw 'Expected checkpoint after VHL game'}
$d=Get-Item "$Series/careers/$Id/segment-*/day-$('{0:d5}' -f $last)" | Where-Object {(Get-FileHash "$($_.FullName)/seal").Hash -eq $prior.seal}
if(@($d).Count -ne 1){throw 'Seal'}
$sha=(Get-Content "$($d.FullName)/seal" -Raw).Split(';')[6]
foreach($file in 'slot.xml','seal','rows.csv'){Copy-Item "$($d.FullName)/$file" "$Out/$file"}
if((Get-FileHash "$Out/slot.xml").Hash -ne $sha){throw 'Input'}
$bin="$Out/bin"
$r=Get-Content $pin.ready -Raw | ConvertFrom-Json
if((Get-FileHash $r.windowsZip).Hash -ne $pin.zip){throw 'Archive'}
[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Binary'}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/GateCopy.exe" "$root/tools/Acceptance17/Read17.cs" "$PSScriptRoot/GateCopy.cs"
if($LASTEXITCODE){throw 'Compile'}
& "$bin/GateCopy.exe" $Out $last $end $p.career.seed $p.career.slot $Slot $record[0].opponent
if($LASTEXITCODE){throw 'Diagnostic'}
if((Get-FileHash "$Out/slot.xml").Hash -ne $sha){throw 'Input changed'}
[ordered]@{study=(Get-FileHash "$bin/GateCopy.exe").Hash;exe=$pin.exe;opening=$sha;id=$Id;from=$last;target=$end;seal=$prior.seal;
    result=(Get-FileHash "$Out/result.csv").Hash} | ConvertTo-Json | Out-File "$Out/receipt.json" -Encoding utf8 -NoClobber
$game=(Get-Content "$Out/result.csv" -TotalCount 1).Split(';')
$side=if([int]$game[2] -eq $Slot){0}else{1}
if([int]$game[2+$side] -ne $Slot -or [int]$game[3-$side] -ne $record[0].opponent -or [int]$game[4+$side] -ne $record[0].gf -or [int]$game[5-$side] -ne $record[0].ga){throw 'Different game'}
Get-Content "$Out/result.csv"
