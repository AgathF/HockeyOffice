[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$zip=Join-Path $root 'artifacts\HockeyOffice-Windows-0.41.6.zip'
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($mode in 'LAN','IP'){
    $temp=Join-Path $root ('artifacts\friends-'+[guid]::NewGuid().ToString('N'))
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$temp)
    if((Get-Item "$temp\HockeyOffice.exe").VersionInfo.ProductVersion -cne '0.41.6'){throw 'Wrong version'}
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /optimize+ /codepage:65001 "/out:$temp\Collect416.exe" "$PSScriptRoot\Collect416.cs"
    if($LASTEXITCODE){throw 'Collector compilation failed'}
    Copy-Item "$root\Two-PC.md" "$temp\READ-FIRST.md"
    Set-Content "$temp\Scenario.txt" $mode -Encoding ASCII
    Copy-Item "$temp\Start-IP-Check.cmd" "$temp\Start-$mode-416.cmd"
    foreach($role in 'host','guest'){
        [IO.File]::WriteAllLines("$temp\Collect-$role.cmd",[string[]]@(
            '@echo off','setlocal','cd /d "%~dp0"',
            ('"%~dp0Collect416.exe" '+$role),
            'set "rc=%ERRORLEVEL%"','pause','exit /b %rc%'),[Text.Encoding]::ASCII)
    }
    $out=Join-Path $root "artifacts\HockeyOffice-$mode-0.41.6.zip"
    $new=$temp+'.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($temp,$new)
    Move-Item -LiteralPath $new -Destination $out -Force
    Get-FileHash $out
}
