param([string]$Base="$PSScriptRoot/../../Work-G42-Balance/artifacts/windows")
$ErrorActionPreference='Stop'
$root=(Get-Item "$PSScriptRoot/..").FullName
$dir=[IO.Directory]::CreateDirectory("$root/artifacts/old341").FullName
$locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
Copy-Item -LiteralPath "$Base/HockeyOffice.exe" -Destination $dir
Push-Location $dir
try {
    & $csc /nologo /codepage:65001 /r:HockeyOffice.exe "$root/tools/Baseline341.cs"
    if($LASTEXITCODE){throw 'Baseline compilation'}
    & .\Baseline341.exe
    if($LASTEXITCODE){throw 'Baseline new game'}
    Get-FileHash g42.csv,g42-office.csv,previous.xml | Format-List Path,Hash
} finally {Pop-Location}
