[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OpeningRun,
    [Parameter(Mandatory)][string]$Legacy,
    [Parameter(Mandatory)][string]$OldExe
)
# Private, precompiled offline kit. Publish this script only, never its output.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$run=(Resolve-Path $OpeningRun).Path
$cuts=(Resolve-Path $Legacy).Path
$old=(Resolve-Path $OldExe).Path
$dir=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\kit-'+[guid]::NewGuid().ToString('N')))).FullName
$saved=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Confirm-Input417([string]$FileName,[string]$Digest){
    if((Get-FileHash -LiteralPath $FileName).Hash -ne $Digest){throw "Wrong input $FileName"}
}
Push-Location $root
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir\scratch").FullName
    $env:HOCKEY_OPENING31=$null
    $kit=[IO.Directory]::CreateDirectory("$dir\kit").FullName
    [IO.Compression.ZipFile]::ExtractToDirectory("$root\artifacts\HockeyOffice-Windows-0.41.7.zip","$kit\game")
    Confirm-Input417 "$kit\game\HockeyOffice.exe" (Get-FileHash artifacts\windows\HockeyOffice.exe).Hash
    Confirm-Input417 "$run\control\artifacts\windows\HockeyOffice.exe" '4C67DD20D77AC9BDA2979FC57BE4F8754CFAF6397DCDCF6EB01251649C7175C9'
    Confirm-Input417 $old '5A8DE490B64CE4C8D7F662DFC370BED144CD0848F580CA3AB9E7A518E0FCBCE7'
    Confirm-Input417 "$cuts\strict\opening.ho31" 'F3793C8BD573C5B5004CD2B46FC3F064257CD1C4D1C5D53BB118882D7237677A'
    Confirm-Input417 "$cuts\archive\opening.ho31" '08D991AE70D79C978F15C042C45886E47B905C03289017959D5B4A801D12F70E'
    Confirm-Input417 "$run\prep\strict\opening.ho31" '397E6F74D3D5D7DC559AA3539079C00D4DAD2BDDDDB40CAC7CA5F17643605213'
    Confirm-Input417 "$run\prep\archive\opening.ho31" '8467C295C1F8EF327FD37BE32D8F2CB8C7B7E943A9C78A82BF229CCF3413451B'
    New-Item -ItemType Directory "$kit\base","$kit\old" | Out-Null
    Copy-Item $old "$kit\old\HockeyOffice.exe"
    Copy-Item "$run\control\artifacts\windows\HockeyOffice.exe" "$kit\base"
    Copy-Item PublicPositions32.csv,artifacts\OpeningSides32.dat,docs\OpeningV2\match.csv "$kit"
    foreach($mode in 'strict','archive'){
        New-Item -ItemType Directory "$kit\original\$mode","$kit\prepared\$mode","$kit\data\$mode" | Out-Null
        Copy-Item "$cuts\$mode\opening.ho31" "$kit\original\$mode"
        Copy-Item "$run\prep\$mode\opening.ho31" "$kit\prepared\$mode"
        foreach($file in 'position-fit.csv','sources.csv','skills-start.csv'){
            Copy-Item "$run\pkg\$mode\$file" "$kit\data\$mode"
        }
    }
    & .\build.ps1 -Study Offline417
    Copy-Item artifacts\tests\Study.exe "$kit\Check417.exe"
    foreach($part in 'base','game'){
        & $csc /nologo /codepage:65001 /optimize+ "/r:$kit\$part\HockeyOffice.exe" "/out:$kit\$part\Compare.exe" tools\MotionBinary.cs tests\MotionClip.cs
        if($LASTEXITCODE){throw 'build compare'}
        & $csc /nologo /codepage:65001 /optimize+ "/r:$kit\$part\HockeyOffice.exe" "/out:$kit\$part\Season417.exe" tools\Season417.cs
        if($LASTEXITCODE){throw 'build season'}
    }
    & $csc /nologo /codepage:65001 /optimize+ "/out:$kit\Smoke.exe" tools\SmokeG31.cs
    if($LASTEXITCODE){throw 'build smoke'}
    & $csc /nologo /optimize+ /r:Microsoft.CSharp.dll "/out:$kit\CompatG2.exe" tools\CompatG2.cs
    if($LASTEXITCODE){throw 'build old slot'}
    & $csc /nologo /optimize+ "/out:$kit\Frames321.exe" tools\Frames321.cs
    if($LASTEXITCODE){throw 'build frames'}
    Copy-Item tools\Offline417.md "$kit\README.md"
    [IO.File]::WriteAllLines("$kit\Demo.cmd",@('@echo off','cd /d "%~dp0"','Check417.exe demo'),[Text.Encoding]::ASCII)
    [IO.File]::WriteAllLines("$kit\Test-417.cmd",@('@echo off','cd /d "%~dp0"','Check417.exe','if errorlevel 1 exit /b 1'),[Text.Encoding]::ASCII)
    $manifest=Get-ChildItem $kit -Recurse -File|Sort-Object FullName|ForEach-Object {
        (Get-FileHash -LiteralPath $_.FullName).Hash+'  '+$_.FullName.Substring($kit.Length+1)
    }
    [IO.File]::WriteAllLines("$kit\inputs.sha256",[string[]]$manifest,[Text.Encoding]::UTF8)
    $zip="$root\artifacts\HockeyOffice-Tests-0.41.7.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($kit,"$dir\tests.zip")
    Copy-Item "$dir\tests.zip" $zip -Force
    Write-Host "Packed $zip"
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$saved
    Pop-Location
}
