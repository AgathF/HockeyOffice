[CmdletBinding()]
param([Parameter(Mandatory)][string]$GameRepo,
      [Parameter(Mandatory)][string]$Data,
      [Parameter(Mandatory)][string]$Package,
      [Parameter(Mandatory)][string]$Run)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$repo=(Resolve-Path -LiteralPath $GameRepo).Path
$dataPath=(Resolve-Path -LiteralPath $Data).Path
$pack=(Resolve-Path -LiteralPath $Package).Path
if (Test-Path -LiteralPath $Run) { throw 'Choose an empty destination' }
$dir=(New-Item -ItemType Directory -Path $Run).FullName
$tmp=(New-Item -ItemType Directory -Path "$dir\temp").FullName
$saved=@($env:TMP,$env:TEMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
try {
    $env:TMP=$env:TEMP=$env:HOCKEY_HOME=$tmp
    $env:HOCKEY_OPENING31=$null
    $builds=[ordered]@{ game='527a3e11ab5c6cac89521134e228dcde43b79f09'
                        p1='d8cad478f9bbdae72a86abb18d12224f955247ab' }
    foreach($game in $builds.Keys) {
        $base=Join-Path $dir $game
        & git -C $repo archive --format=zip -o "$base.zip" $builds[$game]
        if ($LASTEXITCODE) {throw 'archive'}
        [IO.Compression.ZipFile]::ExtractToDirectory("$base.zip",$base)
        if ($game -eq 'p1') {
            $file=Join-Path $dataPath PublicPositions32.csv
            if ((Get-FileHash $file).Hash -ne '27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA') { throw 'P1 digest' }
            Copy-Item -LiteralPath $file -Destination $base
        }
        & "$base\build.ps1" -Study Import31
        if ($LASTEXITCODE) {throw 'build Import31'}
        & "$base\artifacts\tests\Study.exe" package $pack "$dir\import-$game"
        if ($LASTEXITCODE) {throw 'Import31'}
        if ($game -eq 'p1') {
            & "$base\build.ps1" -Study ViewerCheck31
            if ($LASTEXITCODE) {throw 'build viewer'}
            & "$base\artifacts\tests\Study.exe"
            if ($LASTEXITCODE) {throw 'P1 viewer'}
            Copy-Item -LiteralPath "$PSScriptRoot\ProbeV2.cs" -Destination "$base\tests"
            & "$base\build.ps1" -Study ProbeV2
            if ($LASTEXITCODE) {throw 'build agent probe'}
            & "$base\artifacts\tests\Study.exe" $dir "$pack\deferred.csv" "$pack\ordinary.csv"
            if ($LASTEXITCODE) {throw 'probe'}
            if ((Get-FileHash "$dir\observed.psv").Hash -ne (Get-FileHash "$dataPath\observed.psv").Hash) {throw 'roster mismatch'}
        }
    }
} finally {
    $env:TMP,$env:TEMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$saved
}
