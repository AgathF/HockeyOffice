[CmdletBinding()]
param([switch]$Test, [switch]$Package, [int]$Seasons = 0, [int]$Seed = 42191)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
function Invoke-HockeyBuild {
    param([string]$Study = '')
    $out = if ($Study) { 'artifacts/tests' } else { 'artifacts/windows' }
    $buildArgs = @('build','HockeyOffice.csproj','-c','Release','-o',$out)
    if ($Study) { $buildArgs += "-p:Study=$Study" }
    & dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) { throw "Build failed $Study" }
}
try {
    Invoke-HockeyBuild
    if ($Test) {
        Invoke-HockeyBuild 'Run'
        & ./artifacts/tests/Study.exe Tests41 TestCoaches TestLines TestTables TestPlayoff TestYouth GuiVhl
        if ($LASTEXITCODE -ne 0) {throw 'Regression tests failed'}
    }
    if ($Seasons -gt 0) {
        Invoke-HockeyBuild 'Season41'
        & ./artifacts/tests/Study.exe $Seasons $Seed 'artifacts/study'
        if ($LASTEXITCODE -ne 0) {throw 'Season study failed'}
    }
    if ($Package) {
        Compress-Archive -Path 'artifacts/windows/*' -DestinationPath 'artifacts/HockeyOffice-Windows-0.41.zip' -Force
    }
} finally { Pop-Location }
