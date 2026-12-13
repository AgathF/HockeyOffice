# Rebuild the three fixtures with 0.41.4; never read live save locations.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Source0414)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$original=(Resolve-Path -LiteralPath $Source0414).Path
if((Get-FileHash $original -Algorithm SHA256).Hash -cne '6DB67498C8C925D6754E924C9E816F8A1861CCBD667A41821CC90C8C0A66B250'){throw 'Expected the original 0.41.4 source zip'}
$root=Split-Path -Parent $PSScriptRoot
$session=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\migration-'+[guid]::NewGuid().ToString('N')))).FullName
$slots=Join-Path $session 'slots'
$old=Join-Path $session 'old'
$backup=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
Push-Location $root
try {
    $env:HOCKEY_HOME=$env:TEMP=$env:TMP=$session
    $env:HOCKEY_OPENING31=$null
    [IO.Compression.ZipFile]::ExtractToDirectory($original,$old)
    Copy-Item -LiteralPath tests\SeedG31.cs -Destination "$old\tests\SeedG31.cs"
    Push-Location $old
    try {
        .\build.ps1 -Study SeedG31
        & .\artifacts\tests\Study.exe $slots
        if($LASTEXITCODE){throw 'Unable to create disposable 0.41.4 fixtures'}
    }finally{Pop-Location}
    .\build.ps1 -Study SeedG31
    & .\artifacts\tests\Study.exe $slots new
    if($LASTEXITCODE){throw 'New reader failed'}
    & "$PSScriptRoot\CompareG31.ps1" -Root $slots
    .\build.ps1 -Study ProfilesCheck31
    & .\artifacts\tests\Study.exe $slots
    if($LASTEXITCODE){throw 'Reread or backup verification failed'}
    Write-Output "PASS disposable saves in $session"
}finally{
    Pop-Location
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$backup
}
