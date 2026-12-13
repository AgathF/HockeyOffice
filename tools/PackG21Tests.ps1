[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME)
Push-Location $root
try {
    $out=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\kit-'+[guid]::NewGuid().ToString('N')))).FullName
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$out\temp").FullName
    [void][IO.Directory]::CreateDirectory("$out\tests\TCP")
    foreach ($pair in 'Run|Checks.exe','IpScreens|Screens.exe','LanSeries|TCP\HockeyCheck.exe','LinkChecks|TCP\LinkChecks.exe') {
        $items=$pair.Split('|')
        .\build.ps1 -Study $items[0]
        Copy-Item -LiteralPath 'artifacts\tests\Study.exe' -Destination "$out\tests\$($items[1])"
    }
    Copy-Item -LiteralPath 'tools\CheckG2Log.ps1','tools\Test-G2-TCP.cmd' -Destination "$out\tests\TCP"
    Copy-Item -LiteralPath 'tools\CompareG21.ps1','tools\Test-G21.ps1','G21-Guide.md','tools\TESTS-G21.md' -Destination "$out\tests"
    $label=(Get-Item "$out\tests\Checks.exe").VersionInfo.ProductVersion.Replace(' ','-')
    $zip=Join-Path $root "artifacts\HockeyOffice-Tests-$label.zip"
    Compress-Archive -Path "$out\tests\*" -DestinationPath $zip -Force
    Write-Output "Tests $zip"
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME=$before
    Pop-Location
}
