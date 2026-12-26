#requires -Version 7.2
# Optional compatibility check. Use only a verified RC20 source checkout for this build.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Source,[string]$CompilerPath)
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath $Source).FullName
Push-Location (Split-Path $PSScriptRoot)
try {
    if((git -C $root rev-parse HEAD) -ne 'eba110d74254b3326bd93bce46ca73959ae2118c' -or
       (git -C $root status --porcelain -- '*.cs')){throw 'Expected clean RC20 sources'}
    if(!$CompilerPath){
        $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        $CompilerPath=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    .\build.ps1 -Study HockeyOffice.PerfStudy1 -CompilerPath $CompilerPath
    $args20=@(Get-Content 'artifacts/Study.exe.rsp' | Where-Object {$_ -notlike '*.cs"'} |
        ForEach-Object {$_.Replace('\Study.exe"','\Control1.exe"')})
    foreach($f in Get-ChildItem -File -Path "$root/*.cs","$root/HockeyOffice/*.cs","$root/tests/*.cs","tests/Perf*1.cs"){
        $args20+='"'+$f.FullName+'"'
    }
    $rsp=Join-Path $PWD 'artifacts/Control1.rsp'
    [IO.File]::WriteAllLines($rsp,[string[]]$args20,[Text.Encoding]::UTF8)
    & $CompilerPath /noconfig /define:PERF_CONTROL20 "@$rsp"
    if($LASTEXITCODE){throw 'Control check build failed'}
} finally { Pop-Location }
