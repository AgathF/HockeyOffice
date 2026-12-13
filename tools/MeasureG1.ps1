# Compile the same instrumentation outside the engine for both archives.
# If -Profile is present the instrumented build is separate from all timed runs.
[CmdletBinding()]
param(
    [string]$Source = (Join-Path $PSScriptRoot '..'),
    [Parameter(Mandatory)][string]$Output,
    [ValidateRange(1,100)][int]$Seasons = 5, [int]$Seed = 42191,
    [ValidateRange(0,21)][int]$Club = 0, [bool]$DelegateDepth = $true,
    [switch]$Profile, [string]$CompilerPath
)
$ErrorActionPreference='Stop'
$sourcePath=(Get-Item -LiteralPath $Source).FullName
if(Test-Path -LiteralPath $Output){throw 'Use a new folder for each run.'}
$dir=(New-Item -ItemType Directory $Output).FullName
if(!$CompilerPath){
    $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $CompilerPath=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
}
if(!$CompilerPath){throw 'Set -CompilerPath to Roslyn csc.exe'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$studyPath=(Get-Item -LiteralPath "$PSScriptRoot/../tests/Season41.cs").FullName
if($Profile){
    if($dir.StartsWith($sourcePath+'\',[StringComparison]::OrdinalIgnoreCase) -and
       !$dir.StartsWith($sourcePath+'\artifacts\',[StringComparison]::OrdinalIgnoreCase)){
        throw 'Use an output directory outside Source or in artifacts.'
    }
    & "$PSScriptRoot/ProfileG1.ps1" $sourcePath "$dir/profile-build"
    $sourcePath="$dir/profile-build"
    $studyPath="$sourcePath/tests/Season41.cs"
}
function Build-CareerStudy([string]$Entry) {
    $flags=@('/nologo','/langversion:7.3','/codepage:65001','/nowarn:0219,0162,0649,0414,0618','/optimize+','/target:exe',"/out:$dir\$Entry.exe","/main:$Entry")
    foreach($reference in 'System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions',
        'System.Xml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore') {
        $flags+="/r:$framework\$reference.dll"
    }
    $flags+=Get-ChildItem "$sourcePath\*.csv" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    $flags+=(Get-ChildItem "$sourcePath\*.cs","$sourcePath\HockeyOffice\*.cs").FullName
    $flags+=$studyPath
    if($Entry -eq 'ReadG1'){ $flags+=(Get-Item -LiteralPath "$PSScriptRoot/../tests/ReadG1.cs").FullName }
    [IO.File]::WriteAllLines("$dir/$Entry.rsp",[string[]]($flags | ForEach-Object { '"'+$_+'"' }),[Text.Encoding]::UTF8)
    & $CompilerPath "@$dir\$Entry.rsp"
    if($LASTEXITCODE){throw "Compilation failed $Entry"}
}
Build-CareerStudy Season41
Build-CareerStudy ReadG1
& "$dir/Season41.exe" $Seasons $Seed $dir $Club $DelegateDepth.ToString() true
if($LASTEXITCODE){throw 'Simulation failed'}
& "$PSScriptRoot/ReadSlotsG1.ps1" "$dir/ReadG1.exe" $dir
