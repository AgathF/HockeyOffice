param([Parameter(Mandatory)][string]$Zip,[Parameter(Mandatory)][string]$Slot,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$slotPath=(Resolve-Path $Slot).Path
if(Test-Path -LiteralPath $Output){throw 'Use a fresh output folder'}
$dir=(New-Item -ItemType Directory $Output).FullName
Expand-Archive -LiteralPath $Zip -DestinationPath "$dir/windows"
$app="$dir/windows/HockeyOffice.exe"
if(!(Test-Path -LiteralPath $app) -or @(Get-ChildItem "$dir/windows/Sound/*.mp3").Count -ne 6 -or @(Get-ChildItem "$dir/windows/Portraits/*.jpg").Count -ne 500){throw 'Incomplete release'}
$csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $csc /nologo /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$dir\windows\Smoke.exe" "$PSScriptRoot\SmokeWindowsG1.cs"
if ($LASTEXITCODE){throw 'Smoke build failed'}
Push-Location "$dir/windows"
try {
    & .\Smoke.exe $app $slotPath "$dir/screens"
    if($LASTEXITCODE){throw 'Smoke test failed'}
} finally {Pop-Location}

