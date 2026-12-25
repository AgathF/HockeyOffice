#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Copies,
    [Parameter(Mandatory)][string]$Out,[string[]]$Cases=@('cup','youth','rank','injury','severe','cash','human',
        'cup-early','cup-success','cup-modest','cup-emergency','cup-injury','cup-twice','cup-legacy','style','risk','season'))
$ErrorActionPreference='Stop'
$pin=Get-Content "$Series/bound.json" -Raw | ConvertFrom-Json
if($pin.version -cne '0.42.0-rc17-ai' -or (Get-FileHash $pin.ready).Hash -ne $pin.readyHash){throw 'Wrong game'}
$bin=Join-Path $Copies 'bin'
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Wrong binary'}
foreach($day in 120,150,360){
    $case=Join-Path $Copies "K1-$day-flow"
    $d=Get-Content "$case/done.json" -Raw | ConvertFrom-Json
    if($d.exe -ne $pin.exe -or (Get-FileHash "$case/input.xml").Hash -ne $d.input){throw "Wrong slot $day"}
}
if(Test-Path $Out){throw 'New path per test'}
$Out=(New-Item $Out -ItemType Directory).FullName
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/Branches.exe" "$PSScriptRoot/../Acceptance17/Read17.cs" "$PSScriptRoot/Branches.cs"
if($LASTEXITCODE){throw 'Compile'}
& "$bin/Branches.exe" $Copies $Out @Cases
if($LASTEXITCODE){throw 'Branch failed'}
[ordered]@{study=(Get-FileHash "$bin/Branches.exe").Hash;exe=$pin.exe;cases=$Cases;
    output=(Get-FileHash "$Out/private.csv").Hash} | ConvertTo-Json | Out-File "$Out/receipt.json" -Encoding utf8 -NoClobber
