#requires -Version 7.2
param([ValidateSet('coach','privacy','rights','move','limits','position')][string[]]$Case=@('coach','privacy','rights','move','limits','position'))
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
$old=@{}
try {
    $work=Join-Path $PWD ('artifacts/review-'+[guid]::NewGuid().ToString('N'))
    foreach($key in 'HOCKEY_HOME','LOCALAPPDATA','APPDATA','TEMP','TMP','HOCKEY_OPENING31','HOCKEY_G21_LOG'){
        $old[$key]=[Environment]::GetEnvironmentVariable($key)
        $value=if($key -notin 'HOCKEY_OPENING31','HOCKEY_G21_LOG'){[IO.Directory]::CreateDirectory((Join-Path $work $key)).FullName}
        [Environment]::SetEnvironmentVariable($key,$value)
    }
    Write-Output $work
    .\build.ps1 -Study HockeyOffice.ReviewRc4
    if($LASTEXITCODE){throw 'Study build failed'}
    & .\artifacts\tests\Study.exe @Case | Tee-Object -FilePath (Join-Path $work 'evidence.txt')
    if($LASTEXITCODE){throw 'Review failed'}
} finally {
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
    Pop-Location
}
