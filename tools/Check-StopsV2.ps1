#requires -Version 7.2
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Slots)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$slotsRoot=(Get-Item -LiteralPath $Slots).FullName
$run=(New-Item -ItemType Directory -Path "$root/artifacts/standalone-$([guid]::NewGuid().ToString('N'))").FullName
$version=(Get-Content "$root/VERSION" -Raw).Trim()
Write-Output $run
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/HockeyOffice-Windows-$version.zip","$run/windows")
if((Get-FileHash "$run/windows/HockeyOffice.exe").Hash -ne (Get-FileHash "$root/artifacts/windows/HockeyOffice.exe").Hash){throw 'Executable mismatch'}
# Use the .NET Framework compiler and the exact binary extracted above.
$source=(Get-Item -LiteralPath "$PSScriptRoot/CheckStopsV2.cs").FullName
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$hashes=@{
    V1='b5a19b8df05cba2978c98787c845a2ec472089f131971b37e4de9969f485811d'
    K2='b19248a5d3adb599b117394299359e73b4c1b534ea9dd2db739b0bcf44b3897f'
    V3='e9652685c798459cec399b6b061d931946841ad5c7a08550a14733a07c4d5bb8'
}
$end=@{V1=735;K2=737;V3=739}
Push-Location "$run/windows"
try {
    & $compiler /nologo /codepage:65001 /target:exe /platform:x64 /reference:HockeyOffice.exe /out:CheckStopsV2.exe $source
    if($LASTEXITCODE){throw 'Compilation'}
    foreach($name in 'V1','K2','V3'){
        $copy=New-Item -ItemType Directory -Path "$run/$name"
        $file=Join-Path $copy.FullName 'slot.xml'
        Copy-Item -LiteralPath "$slotsRoot/$name/slot.xml" -Destination $file
        if((Get-FileHash $file).Hash -ne $hashes[$name]){throw "Unexpected slot $name"}
        & .\CheckStopsV2.exe $file $end[$name]
        if($LASTEXITCODE){throw "Replay failed $name"}
    }
} finally { Pop-Location }
