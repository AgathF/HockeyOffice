[CmdletBinding()]
param([switch]$Package,[switch]$Seeds,[switch]$Rules)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$session=Join-Path $root ('artifacts\episodes-'+[guid]::NewGuid().ToString('N'))
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
Push-Location $root
try {
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory((Join-Path $session 'home')).FullName
    $env:HOCKEY_OPENING31=$null
    Write-Host "Output $session"
    $complete=(Test-Path -LiteralPath 'PublicPositions32.csv') -and (Test-Path -LiteralPath 'artifacts\OpeningSides32.dat')
    & .\build.ps1 -Package:$Package
    if($Package) {
        $zip=Join-Path $root 'artifacts\HockeyOffice-Windows-0.41.7-Episodes32.zip'
        $binary=Join-Path $session 'windows'
        [IO.Compression.ZipFile]::ExtractToDirectory($zip,$binary)
        if((Get-FileHash "$binary\HockeyOffice.exe").Hash -ne (Get-FileHash 'artifacts\windows\HockeyOffice.exe').Hash -or
           !(Test-Path "$binary\Compare-Episodes32.cmd") -or !(Test-Path "$binary\Episodes32-Guide.txt")) {
            throw 'Windows archive mismatch'
        }
        $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
        & $compiler /nologo /target:exe "/out:$binary\Screen.exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll .\tools\EpisodeScreens32.cs
        if($LASTEXITCODE){throw 'Cannot compile screen check'}
        Push-Location $binary
        try {
            & .\Screen.exe "$session\screens"
            if($LASTEXITCODE){throw 'Screen check failed'}
        } finally { Pop-Location }
    }
    & .\build.ps1 -Study EpisodeChecks32
    $params=@("$session\results")
    if($Seeds){$params+='--seeds'}
    & .\artifacts\tests\Study.exe @params
    if($LASTEXITCODE){throw 'Episode checks failed'}
    $files=@('skills.csv','pairs.csv')
    if($complete) {
        $files+=@('matches.csv','reverse.csv')
        if($Seeds){$files+='seeds.csv'}
    } else {
        Write-Host 'Optional side tables missing. Only synthetic case hashes can be compared.'
    }
    foreach($f in $files) {
        if((Get-FileHash "$session\results\$f").Hash -ne (Get-FileHash "docs\Episodes32\$f").Hash) {
            throw "Reference drift in $f"
        }
    }
    Write-Host "PASS $($files.Count) reference files"
    if($Package) {
        $testdir=[IO.Directory]::CreateDirectory("$session\offline").FullName
        Copy-Item -LiteralPath .\artifacts\tests\Study.exe -Destination "$testdir\EpisodeChecks32.exe"
        Copy-Item -LiteralPath .\tools\Test-Episodes32.cmd -Destination $testdir
        Copy-Item -LiteralPath .\docs\Episodes32 -Destination "$testdir\report" -Recurse
        Copy-Item -LiteralPath "$session\screens" -Destination $testdir -Recurse
        Compress-Archive -Path "$testdir\*" -DestinationPath 'artifacts\HockeyOffice-Tests-0.41.7-Episodes32.zip' -Force
    }
    if($Rules) {
        & .\build.ps1 -Study RulesCheck321
        & .\artifacts\tests\Study.exe
        if($LASTEXITCODE){throw 'Rules check failed'}
    }
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$before
    Pop-Location
}
