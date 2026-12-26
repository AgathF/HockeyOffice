#requires -Version 7.2
param([Parameter(Mandatory)][string]$Windows,[Parameter(Mandatory)][string]$Cases,[switch]$Save)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$target=(New-Item -ItemType Directory -Path "$root/artifacts/probe-$([guid]::NewGuid().ToString('N'))").FullName
Copy-Item -LiteralPath $Windows -Destination "$target/windows" -Recurse
$locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$csc=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
$casesPath=(Resolve-Path $Cases).Path
Push-Location "$target/windows"
try {
    & $csc /nologo /langversion:7.3 /codepage:65001 /target:exe /platform:x64 /reference:HockeyOffice.exe /out:ProbeStaff18.exe "$PSScriptRoot/ProbeStaff18.cs"
    if($LASTEXITCODE){throw 'Compilation'}
    Write-Output $target
    $extra=if($Save){@('save')}else{@()}
    & .\ProbeStaff18.exe $casesPath $target @extra
    if($LASTEXITCODE){throw 'Replay'}
} finally {Pop-Location}
