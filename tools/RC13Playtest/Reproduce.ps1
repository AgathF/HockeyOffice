#requires -Version 7.2
# Compile the window driver and reproduce the two visible salary defects without previous slots.
param([Parameter(Mandatory)][string]$WindowsZip,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$zip=(Resolve-Path -LiteralPath $WindowsZip).Path
if((Get-FileHash -LiteralPath $zip).Hash -ne '24afa517e42118118fcbddc914618dd4044f86c2d321004e3abab1c2e65318ea'){
    throw 'Expected original 0.42.0-rc12-integration Windows ZIP'
}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
if(!$csc){throw 'Roslyn not found'}
if(Test-Path -LiteralPath $Out){throw 'Use a new empty target name'}
$root=(New-Item $Out -ItemType Directory).FullName
$dir=Join-Path $root 'Probe'
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$dir)
New-Item "$root\RC13-TEST-ONLY" -ItemType File | Out-Null
& $csc /nologo /target:winexe /codepage:65001 "/win32manifest:$PSScriptRoot\..\..\app.manifest" "/out:$dir\WindowProbe.exe" "$PSScriptRoot\WindowProbe.cs"
if($LASTEXITCODE){throw 'Driver compilation failed'}
# Visible controls in the pinned ZIP only. A change of form order calls for manual inspection.
@'
last
click 8
find 10 Лос-Анджелес
click 15
wait 1000
forms
use 0
tab 17 0
find 21 Панарин
horizontal 21 650
shot Salary
click 27
last
find 7 Панарин
shot SalaryBook
close
use 0
tab 17 1
input 20 Голдобин
row 40 1
rows 44 Голдобин
horizontal 44 780
dump
shot SalaryMarket
close
'@ | Set-Content -LiteralPath "$root\actions.txt" -Encoding utf8
$p=Start-Process -FilePath "$dir\WindowProbe.exe" -WorkingDirectory $dir -WindowStyle Hidden -ArgumentList ('"'+$root+'"') -PassThru
if(!$p.WaitForExit(90000)){throw "Check the test window (PID $($p.Id)) and $root\ui.log"}
$log=Get-Content -LiteralPath "$root\ui.log" -Raw
if($p.ExitCode -or $log -match 'Exception' -or $log -notmatch 'Closed'){throw 'Inspect ui.log'}
foreach($shot in 'Salary','SalaryBook','SalaryMarket'){
    if(!(Test-Path -LiteralPath "$root\shots\$shot.png")){throw "Missing $shot"}
}
"Captured three views. Compare the headings and values in $root\shots. Capture alone is not a pass."
