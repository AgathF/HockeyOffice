#requires -Version 7.2
param([Parameter(Mandatory)][string]$Root,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
if(Test-Path $Out){throw 'Use a new private path'}
$Out=(New-Item $Out -ItemType Directory).FullName
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
$read="$PSScriptRoot/../Acceptance17/Read17.cs"
$src="$Root/cases16/K1-30-flow"
$hash=(Get-Content "$src/done.json" -Raw | ConvertFrom-Json).input
if((Get-FileHash "$src/input.xml").Hash -ne $hash){throw 'Input'}
foreach($i in 16,17){
    $bin="$Root/cases$i/bin"
    $pin=Get-Content "$Root/$(if($i -eq 16){'base16'}else{'candidate17'})/bound.json" -Raw | ConvertFrom-Json
    if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Game'}
    & $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/Next.exe" $read "$PSScriptRoot/Next.cs"
    if($LASTEXITCODE){throw 'Compile'}
    if($i -eq 16){
        [void](New-Item "$Out/make" -ItemType Directory)
        & "$bin/Next.exe" "$src/input.xml" "$Out/make" prepare
        if($LASTEXITCODE){throw 'Prepare'}
        $before=(Get-FileHash "$Out/make/before.xml").Hash
    }
    [void](New-Item "$Out/$i" -ItemType Directory)
    Copy-Item "$Out/make/before.xml" "$Out/$i/input.xml"
    if((Get-FileHash "$Out/$i/input.xml").Hash -ne $before){throw 'Wrong copy'}
    & "$bin/Next.exe" "$Out/$i/input.xml" "$Out/$i" observe
    if($LASTEXITCODE){throw "Replay $i"}
    [ordered]@{opening=$hash;before=$before;exe=$pin.exe;study=(Get-FileHash "$bin/Next.exe").Hash;
        result=(Get-FileHash "$Out/$i/ledger.csv").Hash} | ConvertTo-Json | Out-File "$Out/$i/proof.json" -Encoding utf8 -NoClobber
    Write-Output "PASS $i $before"
}
