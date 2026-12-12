[CmdletBinding()]
param([switch]$Test,[switch]$Package,[switch]$Analysis)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $out = Join-Path $PSScriptRoot 'build'
    $app = Join-Path $out 'HockeyOffice'
    New-Item -ItemType Directory -Force $app | Out-Null
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    $sources = (Get-ChildItem *.cs).FullName
    $csv = Get-ChildItem *.csv
    $resources = @($csv | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" })
    $flags = '/nologo','/codepage:65001','/optimize+','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll'
    $wpf=Join-Path (Split-Path $csc) 'WPF'
    $flags += @("/r:$wpf\PresentationCore.dll","/r:$wpf\WindowsBase.dll")
    & $csc @flags /target:winexe /main:HockeyOffice.Program /win32manifest:HockeyOffice.manifest "/out:$app\HockeyOffice.exe" @resources @sources
    if ($LASTEXITCODE) { throw 'Application compilation failed.' }
    $csv | Copy-Item -Destination $app -Force
    Copy-Item -LiteralPath 'KHL_2026-08-01_research.json' -Destination $app -Force
    Copy-Item -LiteralPath 'AwardArt' -Destination $app -Recurse -Force
    # Refresh the effects even when the previous build still has retired music.
    $sound = Join-Path $app 'Sound'
    New-Item -ItemType Directory -Force $sound | Out-Null
    foreach ($legacy in 'lobby1.mp3','lobby2.mp3','lobby3.mp3','ice1.mp3','ice2.mp3','ice3.mp3','Music-Credits.txt') {
        $path = Join-Path $sound $legacy
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    $oldGuide = Join-Path $app 'changes/MenuMusic.md'
    if (Test-Path -LiteralPath $oldGuide) { Remove-Item -LiteralPath $oldGuide }
    $effects = 'click','close','sign','goal','shot','whistle'
    foreach ($effect in $effects) {
        Copy-Item -LiteralPath "Sound/$effect.mp3" -Destination $sound -Force
    }
    Copy-Item -LiteralPath 'Portraits' -Destination $app -Recurse -Force
    foreach ($name in 'README.md','CHANGELOG.md','THIRD_PARTY_NOTICES.md','CoachReview.md','ROADMAP.md','changes','docs') {
        if (Test-Path $name) { Copy-Item -LiteralPath $name -Destination $app -Recurse -Force }
    }
    if ($Analysis) {
        foreach ($type in 'TrackingSampleCheck','ModelComparisonCheck','CareerSimulationCheck','TravelSampleCheck','BalanceStudy','DecadeStudy') {
            & $csc @flags /target:exe "/main:$type" "/out:$out\$type.exe" @resources @sources
            if ($LASTEXITCODE) { throw "Analysis compilation failed: $type" }
        }
    }
    if ($Test) {
        # Keep test executable alongside application data for WinForms and resource smoke checks.
        $runner = Join-Path $app 'HockeyOffice.Check.exe'
        & $csc @flags /target:exe /main:HockeyOffice.Check "/out:$runner" @resources @sources
        if ($LASTEXITCODE) { throw 'Test compilation failed.' }
        Push-Location $app
        try {
            & $runner
            if ($LASTEXITCODE) { throw "Regression suite failed ($LASTEXITCODE)." }
        } finally { Pop-Location; Remove-Item -LiteralPath $runner }
    }
    if ($Package) {
        $version = (Get-Content -Raw -Encoding UTF8 VERSION).Trim()
        if ($version -notmatch '^\d+\.\d+(\.\d+)?$') { throw 'Invalid VERSION.' }
        # Explicit inputs also keep local saves and old test files out of the distribution.
        $ship = @('HockeyOffice.exe','Portraits','AwardArt','KHL_2026-08-01_research.json','README.md','CHANGELOG.md','THIRD_PARTY_NOTICES.md','CoachReview.md','ROADMAP.md','changes','docs') + $csv.Name
        $paths = $ship | ForEach-Object { Join-Path $app $_ }
        $packagePath = Join-Path $out "HockeyOffice-Windows-$version.zip"
        Compress-Archive -LiteralPath $paths -DestinationPath $packagePath -Force
        # The local Sound folder can contain a personal soundtrack. Ship only these six effects.
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::Open($packagePath, 'Update')
        try {
            foreach ($effect in $effects) {
                [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $sound "$effect.mp3"), "Sound/$effect.mp3")
            }
        } finally { $archive.Dispose() }
    }
} finally { Pop-Location }
