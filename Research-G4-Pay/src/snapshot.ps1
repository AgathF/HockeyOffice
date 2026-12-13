$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
New-Item -ItemType Directory -Path .\work -Force | Out-Null
New-Item -ItemType Directory -Path .\inputs -Force | Out-Null
$framework='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$engine='..\HockeyOffice-Rolling\artifacts\windows\HockeyOffice.exe'
if ((Get-Item -LiteralPath $engine).VersionInfo.FileVersion -ne '0.41.3.0') {throw 'Expected 0.41.3'}
Copy-Item -LiteralPath $engine -Destination .\work\HockeyOffice.exe
& "$framework\csc.exe" /nologo /codepage:65001 /r:work\HockeyOffice.exe /out:work\DayZero.exe src\DayZero.cs
if ($LASTEXITCODE) {throw 'Compiler error'}
& .\work\DayZero.exe
if ($LASTEXITCODE) {throw 'Snapshot error'}
