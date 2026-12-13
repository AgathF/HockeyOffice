[CmdletBinding()]
param([string]$Opening = 'artifacts\opening')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$modeHashes=@{
    strict='F3793C8BD573C5B5004CD2B46FC3F064257CD1C4D1C5D53BB118882D7237677A'
    archive='08D991AE70D79C978F15C042C45886E47B905C03289017959D5B4A801D12F70E'
}
Push-Location $root
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $v=(Get-Content VERSION -Raw).Trim()
    if($v -ne '0.41.5'){throw 'Verify the data contract for this version'}
    $client=Join-Path $root "artifacts\HockeyOffice-Windows-$v.zip"
    $hostPath=Join-Path $root "artifacts\HockeyOffice-Host-$v.zip"
    $target=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\host-stage-'+[guid]::NewGuid().ToString('N')))).FullName
    [IO.Compression.ZipFile]::ExtractToDirectory($client,$target)
    if((Get-Item "$target\HockeyOffice.exe").VersionInfo.FileVersion -ne "$v.0"){throw 'Build mismatch'}
    if(Get-ChildItem -LiteralPath $target -Recurse -File | Where-Object { $_.Extension -in @('.ho31','.hcoop','.pfx','.bak') -or $_.Name -in @('position-fit.csv','sources.csv','skills-start.csv') }){throw 'Wrong client files'}
    foreach($mode in 'archive','strict'){
        $src=Join-Path $Opening "$mode\opening.ho31"
        if((Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash -cne $modeHashes[$mode]){throw "Unknown $mode file"}
        $dest=[IO.Directory]::CreateDirectory("$target\Host\$mode").FullName
        Copy-Item -LiteralPath $src -Destination $dest
        foreach($type in 'Start','Start-Coop'){
            $suffix=if($type -eq 'Start'){''}else{' --coop'}
            $lines=@('@echo off','setlocal','cd /d "%~dp0"',('set "HOCKEY_OPENING31=%~dp0Host\'+$mode+'\opening.ho31"'),('start "" "%~dp0HockeyOffice.exe"'+$suffix))
            $label=if($mode -eq 'strict'){'Strict'}else{'Archive'}
            [IO.File]::WriteAllLines("$target\$type-$label.cmd",[string[]]$lines,[Text.Encoding]::ASCII)
        }
    }
    $temp="$hostPath.$([guid]::NewGuid().ToString('N')).tmp"
    [IO.Compression.ZipFile]::CreateFromDirectory($target,$temp)
    Move-Item -LiteralPath $temp -Destination $hostPath -Force
    Get-FileHash -LiteralPath $hostPath
}finally{Pop-Location}
