#requires -Version 7.2
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$version=(Get-Content "$root/VERSION" -Raw).Trim()
$archive="$root/artifacts/HockeyOffice-Windows-$version.zip"
$run=(New-Item -ItemType Directory -Path "$root/artifacts/cold9-$([guid]::NewGuid().ToString('N'))").FullName
$dir=Join-Path $run 'windows'
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$dir)
if((Get-FileHash "$dir/HockeyOffice.exe").Hash -ne (Get-FileHash "$root/artifacts/windows/HockeyOffice.exe").Hash){throw 'EXE'}
if((Get-Content "$dir/VERSION" -Raw).Trim() -ne $version){throw 'VERSION'}
if(Get-ChildItem -LiteralPath $dir -Recurse -File -Include '*.xml','*.hcoop','*.bak','*.log','*.tsv','Guest.txt'){throw 'Unexpected file'}
$old=$env:LOCALAPPDATA
try{
    $env:LOCALAPPDATA=$run
    Write-Output $run
    $p=Start-Process -FilePath "$dir/Start-HockeyOffice.cmd" -ArgumentList '--check-rc20' -WorkingDirectory $dir -WindowStyle Hidden -PassThru -Wait
    if($p.ExitCode){throw "exit $($p.ExitCode)"}
    $profileDir=Join-Path $run 'HockeyOffice-042-RC20-Performance-Check'
    if(Test-Path "$profileDir/loaded.tsv"){throw 'Raw export'}
    Get-Content "$profileDir/Windows9.txt","$profileDir/PASS.txt"
    Get-FileHash -LiteralPath $archive | Format-List Hash
}finally{
    $env:LOCALAPPDATA=$old
}
