# From the 0.41.2 root:
# .\tools\VerifyCompact.ps1 -Slot ..\G1-lab\release5\season.xml -Output ..\CompactTests\comparison
# Add -NewSlot to compare an already compacted career at the same in-game date.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Slot,
    [string]$NewSlot,
    [Parameter(Mandatory)][string]$Output,
    [string]$SourceG1 = (Join-Path $PSScriptRoot '..\..\HockeyOffice-G1'),
    [string]$SourceCompact = (Join-Path $PSScriptRoot '..'),
    [string]$CompilerPath,
    [switch]$ReferenceOnly
)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Output) { throw 'Choose a new verification directory.' }
$Slot = (Get-Item -LiteralPath $Slot).FullName
if (!$NewSlot) { $NewSlot = $Slot }
$NewSlot = (Get-Item -LiteralPath $NewSlot).FullName
$ref = (Get-Item -LiteralPath $SourceG1).FullName
$new = (Get-Item -LiteralPath $SourceCompact).FullName
if ((Get-Content -Raw -LiteralPath "$ref\VERSION").Trim() -ne '0.41.1') { throw 'Expected G1 version 0.41.1' }
if (!$ReferenceOnly -and (Get-Content -Raw -LiteralPath "$new\VERSION").Trim() -ne '0.41.2') {
    throw 'Expected compact version 0.41.2'
}
if (!$CompilerPath) {
    $locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $CompilerPath = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
}
if (!$CompilerPath) { throw 'Specify -CompilerPath for Roslyn csc.exe' }
$CompilerPath = (Get-Item -LiteralPath $CompilerPath).FullName
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$root = (New-Item -ItemType Directory -Path $Output).FullName
$log = Join-Path $root 'run.log'

function Invoke-CompactVerifier([string]$Source, [string]$Version, [string]$Sample) {
    $dir = (New-Item -ItemType Directory -Path "$root\$Version").FullName
    $flags = @('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/optimize+','/deterministic+',
        '/nowarn:0219,0162,0649,0414,0618','/target:exe','/main:VerifyCompact',"/out:$dir\Verify.exe")
    if ($Version -eq '0.41.2') { $flags += '/define:VERIFY_COMPACT' }
    foreach ($assembly in 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions',
        'System.Xml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore') {
        $flags += "/reference:$framework\$assembly.dll"
    }
    foreach ($csv in Get-ChildItem -File -LiteralPath $Source -Filter '*.csv') {
        $flags += "/resource:$($csv.FullName),$($csv.Name)"
    }
    $flags += (Get-ChildItem -File -LiteralPath $Source -Filter '*.cs').FullName
    $flags += (Get-ChildItem -File -LiteralPath "$Source\HockeyOffice" -Filter '*.cs').FullName
    $flags += "$PSScriptRoot\VerifyCompact.cs"
    [IO.File]::WriteAllLines("$dir\Verify.rsp", [string[]]($flags | ForEach-Object { '"' + $_ + '"' }), [Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$dir\Verify.rsp"
    if ($LASTEXITCODE) { throw "Compilation failed $Version" }
    $before = (Get-FileHash -LiteralPath $Sample -Algorithm SHA256).Hash
    "Version $Version. Original SHA256 $before" | Tee-Object -FilePath $log -Append
    [IO.File]::Copy($Sample, "$dir\source.xml", $false)
    & "$dir\Verify.exe" $dir | Tee-Object -FilePath $log -Append
    if ($LASTEXITCODE) { throw "Verification failed $Version" }
    if ($before -ne (Get-FileHash -LiteralPath $Sample -Algorithm SHA256).Hash) { throw 'Original changed' }
    $rows = @(Import-Csv -LiteralPath "$dir\hashes.csv" -Delimiter ';' -Encoding UTF8)
    foreach ($pair in @(@('open','reload'), @('day42','reload42'))) {
        $a = @($rows | Where-Object Stage -eq $pair[0])
        $b = @($rows | Where-Object Stage -eq $pair[1])
        if (!$a.Count -or $a.Count -ne $b.Count) { throw "Missing stages $pair" }
        $delta = Compare-Object $a $b -Property Day,Year,Category,SHA256
        if ($delta) {
            $delta | Export-Csv -LiteralPath "$dir\roundtrip-diff.csv" -NoTypeInformation -Encoding UTF8 -Delimiter ';'
            throw "Reload changed $Version ($pair), see roundtrip-diff.csv"
        }
    }
    "Verified $Version. $($rows.Count) hashes. SHA256 $((Get-FileHash -LiteralPath "$dir\hashes.csv").Hash)" |
        Tee-Object -FilePath $log -Append
}

Invoke-CompactVerifier $ref '0.41.1' $Slot
if (!$ReferenceOnly) {
    Invoke-CompactVerifier $new '0.41.2' $NewSlot
    $oldRows = @(Import-Csv -LiteralPath "$root\0.41.1\hashes.csv" -Delimiter ';' -Encoding UTF8)
    $newRows = @(Import-Csv -LiteralPath "$root\0.41.2\hashes.csv" -Delimiter ';' -Encoding UTF8)
    $diff = @(Compare-Object $oldRows $newRows -Property Stage,Day,Year,Category,SHA256)
    if ($diff.Count) {
        $diff | Export-Csv -LiteralPath "$root\diff.csv" -NoTypeInformation -Encoding UTF8 -Delimiter ';'
        throw "Differences between engines. See $root\diff.csv"
    }
    "PASS 0.41.1 vs 0.41.2. $($oldRows.Count) matched hashes, including 42 daily selection checks." |
        Tee-Object -FilePath $log -Append
}
