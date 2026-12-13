[CmdletBinding()]
param([Parameter(Mandatory)][string]$Output,[string]$Reference=(Join-Path $PSScriptRoot '..\..\HockeyOffice-Compact'), [string]$CompilerPath, [switch]$ReferenceOnly, [string]$Slot)
$ErrorActionPreference='Stop'
if (!$CompilerPath) {
    $locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $CompilerPath = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
}
if (!$CompilerPath) { throw 'Specify -CompilerPath for Roslyn csc.exe' }
$CompilerPath = (Get-Item -LiteralPath $CompilerPath).FullName
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$root = (New-Item -ItemType Directory -Path $Output -Force).FullName
$log = Join-Path $root 'run.log'

function Invoke-RollingVerifier([string]$Source, [string]$Version, [string]$Sample) {
    $dir = (New-Item -ItemType Directory -Path "$root\$Version").FullName
    $flags = @('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/optimize+','/deterministic+',
        '/nowarn:0219,0162,0649,0414,0618','/target:exe','/main:VerifyCompact',"/out:$dir\Verify.exe")
    $flags += '/define:ROLLING_STUDY'
    if ($Version -eq '0.41.3') { $flags += '/define:VERIFY_COMPACT' }
    foreach ($assembly in 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions',
        'System.Xml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\WindowsBase','WPF\PresentationCore') {
        $flags += "/reference:$framework\$assembly.dll"
    }
    foreach ($csv in Get-ChildItem -File -LiteralPath $Source -Filter '*.csv') {
        $flags += "/resource:$($csv.FullName),$($csv.Name)"
    }
    $flags += (Get-ChildItem -File -LiteralPath $Source -Filter '*.cs').FullName
    $flags += (Get-ChildItem -File -LiteralPath "$Source\HockeyOffice" -Filter '*.cs').FullName
    $flags += "$PSScriptRoot\VerifyCompact.cs", "$PSScriptRoot\VerifyRolling.cs"
    [IO.File]::WriteAllLines("$dir\Verify.rsp", [string[]]($flags | ForEach-Object { '"' + $_ + '"' }), [Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$dir\Verify.rsp"
    if ($LASTEXITCODE) { throw "Compilation failed $Version" }
    if ($Sample) { & "$dir\Verify.exe" $dir $Sample | Tee-Object -FilePath $log -Append }
    else { & "$dir\Verify.exe" $dir | Tee-Object -FilePath $log -Append }
    if ($LASTEXITCODE) { throw "Verification failed $Version" }
}
if(!(Test-Path "$root\0.41.2\hashes.csv")){
    if((Get-Content "$Reference\VERSION" -Raw).Trim() -ne '0.41.2'){throw 'Expected 0.41.2'}
    Invoke-RollingVerifier (Resolve-Path $Reference).Path '0.41.2' $Slot
}
if ($ReferenceOnly) { return }
Invoke-RollingVerifier (Resolve-Path "$PSScriptRoot\..").Path '0.41.3' $Slot
$a=@(Import-Csv "$root\0.41.2\hashes.csv" -Delimiter ';')
$b=@(Import-Csv "$root\0.41.3\hashes.csv" -Delimiter ';')
$diff=@(Compare-Object $a $b -Property Stage,Day,Year,Category,SHA256)
if($diff.Count -or !$a.Count -or $a.Count -ne $b.Count){
    $diff | Export-Csv "$root\diff.csv" -Delimiter ';' -NoTypeInformation
    throw "Differences, see $root\diff.csv"
}
$before=@($b | Where-Object Stage -eq 'before')
$after=@($b | Where-Object Stage -eq 'after')
$reload=@(Compare-Object $before $after -Property Day,Year,Category,SHA256)
$baseBefore=@($a | Where-Object Stage -eq 'before')
$baseAfter=@($a | Where-Object Stage -eq 'after')
$baseReload=@(Compare-Object $baseBefore $baseAfter -Property Day,Year,Category,SHA256)
$unexpected=@($reload | Where-Object Category -ne 'lastFive')
if($unexpected.Count -or $baseReload.Count -ne $reload.Count -or ($reload.Count -and (Compare-Object $baseReload $reload -Property Day,Year,Category,SHA256,SideIndicator))){
    $reload | Export-Csv "$root\reload-diff.csv" -Delimiter ';' -NoTypeInformation
    throw "Reload differences, see $root\reload-diff.csv"
}
"PASS 0.41.2 vs 0.41.3 $($a.Count) hashes. Reload: $($before.Count - $reload.Count/2) exact XML/statistical hashes, $($reload.Count/2) identical baseline floating-point roundtrip differences. Full retained file bytes, frames and events matched." | Tee-Object -FilePath $log -Append
