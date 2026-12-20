#requires -Version 7.2
[CmdletBinding(DefaultParameterSetName='Game')]
param(
    [Parameter(Mandatory,ParameterSetName='Game')][string]$Rc6Fixture,
    [Parameter(ParameterSetName='Game')][string]$Python='python',
    [Parameter(ParameterSetName='Game')][switch]$WithoutResearch,
    [Parameter(Mandatory,ParameterSetName='Startup')][switch]$Startup
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=Join-Path $root ('artifacts/rc7-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Write-Output $work
$old=$env:HOCKEY_HOME
$env:HOCKEY_HOME=$work
Push-Location $root
try {
    if($Startup) {
        $bin=Join-Path $work 'Windows'
        $version=(Get-Content VERSION -Raw).Trim()
        [IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/HockeyOffice-Windows-$version.zip",$bin)
        $framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
        & "$framework/csc.exe" /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$bin\Startup.exe" "$PSScriptRoot\Startup-RC7.cs"
        if($LASTEXITCODE){throw 'ZIP probe compilation failed'}
        Push-Location $bin
        try {
            & .\Startup.exe $work
            if($LASTEXITCODE){throw "ZIP probe failed ($LASTEXITCODE)"}
        } finally {Pop-Location}
        return
    }
    # Prepared RC6 Coverage starting world, never a user's active slot.
    $source=(Get-Item -LiteralPath $Rc6Fixture).FullName
    $digest=(Get-FileHash -LiteralPath $source).Hash
    $copy=Join-Path $work 'rc6.hcoop'
    Copy-Item -LiteralPath $source -Destination $copy
    .\build.ps1 -Study HockeyOffice.Rc7Skills
    & .\artifacts\tests\Study.exe
    if($LASTEXITCODE){throw "Game checks failed ($LASTEXITCODE)"}
    if((Get-FileHash -LiteralPath $source).Hash -ne $digest -or (Get-FileHash -LiteralPath $copy).Hash -ne $digest){
        throw 'Unexpected write to RC6 fixture'
    }
    if(!$WithoutResearch){
        & $Python -B tools/Audit-RC7.py $work
        if($LASTEXITCODE){throw 'Loaded data mismatch'}
    }
} finally {
    $env:HOCKEY_HOME=$old
    Pop-Location
}
