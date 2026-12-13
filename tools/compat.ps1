# Compile three engines in an isolated work directory and compare independently
# generated samples. Nothing here opens the application's own save folders.
[CmdletBinding()]
param(
    [string]$Source040 = (Join-Path $PSScriptRoot '..\..\Prototype'),
    [string]$Source041 = (Join-Path $PSScriptRoot '..\..\G1-041'),
    [string]$Archive,
    [string]$CompilerPath,
    [string]$Output = (Join-Path ([IO.Path]::GetTempPath()) ('G1-compat-' + [Guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$Source040 = (Get-Item -LiteralPath $Source040).FullName
$Source041 = (Get-Item -LiteralPath $Source041).FullName
if ($Archive) { $Archive = (Get-Item -LiteralPath $Archive).FullName }
if ((Get-Content -Raw -LiteralPath "$Source040\VERSION").Trim() -ne '0.40' -or
    !(Select-String -Quiet -SimpleMatch 'AssemblyVersion("0.41.0.0")' -LiteralPath "$Source041\Build41.cs")) {
    throw 'Expected original 0.40 and 0.41 sources.'
}
if (!$CompilerPath) {
    $locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $CompilerPath = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
}
if (!$CompilerPath) { throw 'Set -CompilerPath to Roslyn csc.exe' }
$CompilerPath = (Get-Item -LiteralPath $CompilerPath).FullName
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (Test-Path -LiteralPath $Output) { throw 'Choose a new folder for output' }
$Output = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)).FullName
Write-Host "Control samples and result logs: $Output"

function New-CompatEngine([string]$Folder, [string]$Name, [string]$Entry, [string]$Extra) {
    $flags = @('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/optimize+','/deterministic+',
        '/nowarn:0219,0162,0649,0414,0618','/target:exe',"/main:$Entry","/out:$Output\$Name.exe")
    foreach ($assembly in 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions',
        'System.Xml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore') {
        $flags += "/reference:$framework\$assembly.dll"
    }
    foreach ($csv in Get-ChildItem -File -LiteralPath $Folder -Filter '*.csv') {
        $flags += "/resource:$($csv.FullName),$($csv.Name)"
    }
    $flags += (Get-ChildItem -File -LiteralPath $Folder -Filter '*.cs').FullName
    if (Test-Path -LiteralPath "$Folder\HockeyOffice") {
        $flags += (Get-ChildItem -File -LiteralPath "$Folder\HockeyOffice" -Filter '*.cs').FullName
    }
    $flags += "$root\$Extra"
    [IO.File]::WriteAllLines("$Output\$Name.rsp", [string[]]($flags | ForEach-Object { '"' + $_ + '"' }), [Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$Output\$Name.rsp"
    if ($LASTEXITCODE) { throw "Compilation failed: $Name" }
}

function Invoke-CompatTest([string]$Name, [string[]]$Arguments) {
    & "$Output\$Name.exe" @Arguments | Tee-Object -FilePath "$Output\$Name.log" -Append
    if ($LASTEXITCODE) { throw "Check failed: $Name" }
}

$old = "$Output\sample040.xml"
$new = "$Output\sample041.xml"
New-CompatEngine $Source040 'sample040' 'CompatSource' 'tools\compat-source.cs'
New-CompatEngine $Source041 'sample041' 'CompatSource' 'tools\compat-source.cs'
Invoke-CompatTest 'sample040' @($old)
Invoke-CompatTest 'sample041' @($new)
New-CompatEngine $Source041 'reference' 'CompatibilityG1' 'tests\CompatibilityG1.cs'
New-CompatEngine $root 'check' 'CompatibilityG1' 'tests\CompatibilityG1.cs'
Invoke-CompatTest 'reference' @($old, $new, "$Output\before")
Invoke-CompatTest 'check' @($old, $new, "$Output\after")
foreach ($version in '040', '041') {
    $a = (Get-FileHash -LiteralPath "$Output\before\$version.txt" -Algorithm SHA256).Hash
    $b = (Get-FileHash -LiteralPath "$Output\after\$version.txt" -Algorithm SHA256).Hash
    if ($a -ne $b) { throw "Mismatch after $version import. Compare before and after reports." }
    Write-Host "OK $version SHA256 $a"
}
Invoke-CompatTest 'reference' @('--rollback', "$Output\after")
New-CompatEngine $root 'saves' 'TestSaves' 'tests\SavesCheck.cs'
Invoke-CompatTest 'saves' @($old)
New-CompatEngine $root 'vhl' 'VhlCheck41' 'tests\VhlCheck41.cs'
Invoke-CompatTest 'vhl' @($old)
if ($Archive) {
    $sourceHash = (Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash
    Write-Host "Original five-season slot SHA256 $sourceHash"
    Invoke-CompatTest 'reference' @('--origin', $Archive, "$Output\archive-before")
    Invoke-CompatTest 'check' @('--migrate', $Archive, "$Output\archive-after")
    foreach ($report in 'replays.csv', 'state.txt') {
        $a = (Get-FileHash -LiteralPath "$Output\archive-before\$report" -Algorithm SHA256).Hash
        $b = (Get-FileHash -LiteralPath "$Output\archive-after\$report" -Algorithm SHA256).Hash
        if ($a -ne $b) { throw "Five-year archive mismatch in $report" }
        Write-Host "OK $report SHA256 $a"
    }
    Invoke-CompatTest 'reference' @('--restore', "$Output\archive-after")
    if ($sourceHash -ne (Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash) { throw 'Input slot changed' }
}
Write-Host 'PASS compatibility'
