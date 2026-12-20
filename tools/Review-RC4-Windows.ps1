#requires -Version 7.2
param([Parameter(Mandatory=$true)][string]$Zip)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=Join-Path $root ('artifacts/ui-'+[guid]::NewGuid().ToString('N'))
$game=Join-Path $work 'Windows'
$zipPath=(Get-Item -LiteralPath $Zip).FullName
$hash=(Get-FileHash -LiteralPath $zipPath).Hash
Write-Output "$work $hash"
[IO.Compression.ZipFile]::ExtractToDirectory($zipPath,$game)
$old=@{}
Push-Location $game
try {
    foreach($key in 'HOCKEY_HOME','LOCALAPPDATA','APPDATA','TEMP','TMP','HOCKEY_OPENING31','HOCKEY_G21_LOG'){
        $old[$key]=[Environment]::GetEnvironmentVariable($key)
        $value=if($key -notin 'HOCKEY_OPENING31','HOCKEY_G21_LOG'){[IO.Directory]::CreateDirectory((Join-Path $work $key)).FullName}
        [Environment]::SetEnvironmentVariable($key,$value)
    }
    & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /codepage:65001 /target:exe /r:HockeyOffice.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Review.exe (Join-Path $PSScriptRoot 'Review-RC4-Windows.cs')
    if($LASTEXITCODE){throw 'Windows review compile failure'}
    & .\Review.exe | Tee-Object -FilePath (Join-Path $work 'events.txt')
    if($LASTEXITCODE){throw 'WinForms review failed'}
} finally {
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
    Pop-Location
}
