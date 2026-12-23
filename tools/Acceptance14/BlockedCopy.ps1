#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Id,[int]$Club,[int]$Day)
$ErrorActionPreference='Stop'
$Series=(Resolve-Path $Series).Path
$q=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
$ready=Get-Content $q.ready -Raw | ConvertFrom-Json
if ((Get-FileHash $q.ready).Hash -ne $q.readyHash -or (Get-FileHash $ready.windowsZip).Hash -ne $q.zip) {throw 'Input identity'}
$slot=Get-ChildItem "$Series/careers/$Id/segment-*/day-$($Day.ToString('00000'))/slot.xml"
if($slot.Count -ne 1){throw 'Expected one source point'}
$seal=(Get-Content (Join-Path $slot.DirectoryName 'seal') -Raw).Split(';')
if($seal[5] -ne 'blocked' -or [int]$seal[4] -ne $Day -or (Get-FileHash $slot.FullName).Hash -ne $seal[6]){throw 'Blocked point'}
$folder=Join-Path $Series "diagnostic-$Id-$Day-$(Get-Date -Format yyyyMMddHHmmssfff)"
if(Test-Path $folder){throw 'Use only once per series'}
[IO.Compression.ZipFile]::ExtractToDirectory($ready.windowsZip,$folder)
$exe=Join-Path $folder 'HockeyOffice.exe'
if((Get-FileHash $exe).Hash -ne $q.exe){throw 'Wrong executable'}
Copy-Item -LiteralPath $slot.FullName -Destination "$folder/copy.xml"
if((Get-FileHash "$folder/copy.xml").Hash -ne $seal[6]){throw 'Copy differs'}
$src=Join-Path $PSScriptRoot 'BlockedCopy.cs'
$probe=Join-Path $folder 'Diagnostic.exe'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 "/reference:$exe" "/out:$probe" $src
if($LASTEXITCODE){throw 'Compile'}
$old=$env:HOCKEY_HOME
Push-Location $folder
try {
    $env:HOCKEY_HOME=Join-Path $folder 'isolated'
    if($env:HOCKEY_FINANCE_RC10){throw 'Legacy override'}
    & "$folder/Diagnostic.exe" "$folder/copy.xml" $Day $Club | Tee-Object "$folder/result.txt"
    if($LASTEXITCODE){throw "Advisor diagnostic $LASTEXITCODE"}
} finally{
    Pop-Location
    $env:HOCKEY_HOME=$old
    if((Get-FileHash $slot.FullName).Hash -ne $seal[6] -or (Get-FileHash "$folder/copy.xml").Hash -ne $seal[6]){throw 'Source state changed'}
}
