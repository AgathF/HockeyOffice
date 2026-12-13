param(
    [string]$Reference = (Join-Path $PSScriptRoot '..\..\HockeyOffice-Windows-0.41.2.zip'),
    [string]$Preview = (Join-Path $PSScriptRoot '..\artifacts\HockeyOffice-Windows-0.41.2.zip')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Join-Path $PSScriptRoot ('..\artifacts\binary-check-' + [Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $root)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$tool = Join-Path $root 'Compare.exe'
& $csc /nologo /target:exe "/out:$tool" (Join-Path $PSScriptRoot 'CompareMotionV1.cs')
if ($LASTEXITCODE) { throw 'Comparison probe build failed.' }
function Read-HockeyMotionResult([string]$path,[string]$tag) {
    $out = Join-Path $root $tag
    [IO.Compression.ZipFile]::ExtractToDirectory((Get-Item -LiteralPath $path).FullName, $out)
    $probe = Join-Path $out 'Compare.exe'
    Copy-Item -LiteralPath $tool -Destination $probe
    $executable = Join-Path $out 'HockeyOffice.exe'
    $value = & $probe $executable
    if ($LASTEXITCODE -or !$value) { throw "Comparison failed at $tag" }
    Write-Host "$tag $((Get-Item -LiteralPath $executable).VersionInfo.ProductVersion) $value"
    return $value
}
$baseResult = Read-HockeyMotionResult $Reference 'reference'
$testResult = Read-HockeyMotionResult $Preview 'preview'
if ($baseResult -cne $testResult) { throw 'Result mismatch.' }
Write-Host 'PASS two Windows packages, score, position frames, event texts'
