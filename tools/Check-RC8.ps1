#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Rc6Fixture,
    [Parameter(Mandatory)][string]$Rc7Fixture,
    [string]$Python='python',
    [switch]$WithoutResearch
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=Join-Path $root ('artifacts/rc8-'+[Guid]::NewGuid().ToString('N'))
$files=@((Get-Item -LiteralPath $Rc6Fixture).FullName,(Get-Item -LiteralPath $Rc7Fixture).FullName)
$before=@(Get-FileHash -LiteralPath $files)
[void][IO.Directory]::CreateDirectory($work)
Write-Output $work
$old=$env:HOCKEY_HOME
$env:HOCKEY_HOME=$work
Push-Location $root
try {
    Copy-Item -LiteralPath $files[0] -Destination "$work/rc6.hcoop"
    Copy-Item -LiteralPath $files[1] -Destination "$work/rc7-copy.hcoop"
    .\build.ps1 -Study HockeyOffice.Rc8Pretest
    & .\artifacts\tests\Study.exe
    if($LASTEXITCODE){throw "RC8 game checks failed ($LASTEXITCODE)"}
    if(!$WithoutResearch){
        & $Python -B tools/Audit-RC8.py $work
        if($LASTEXITCODE){throw "RC8 comparison failed ($LASTEXITCODE)"}
    }
} finally {
    $env:HOCKEY_HOME=$old
    Pop-Location
    foreach($item in $before){
        if((Get-FileHash -LiteralPath $item.Path).Hash -ne $item.Hash){throw 'Input fixture changed'}
    }
}