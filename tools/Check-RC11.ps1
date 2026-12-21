#requires -Version 7.2
# Offline only. Every run creates a clean scratch directory, never a user's installed profile.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Zip','Game','Old','Variants')][string]$Mode,
    [string]$Python='python',
    [string]$Inputs=(Split-Path (Split-Path $PSScriptRoot)),
    [string]$FullSlot
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$inputsRoot=(Get-Item -LiteralPath $Inputs).FullName
$work=Join-Path $root ("artifacts/rc11-$Mode-"+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Write-Output $work
$oldHome=$env:HOCKEY_HOME
$oldLocal=$env:LOCALAPPDATA
function Invoke-Rc11Study([string]$folder,[string]$profile,[string[]]$cases) {
    $env:HOCKEY_HOME=$profile
    Push-Location $folder
    try {
        .\build.ps1 -Study HockeyOffice.Rc11Checks
        Push-Location artifacts\tests
        try {
            & .\Study.exe @cases
            if($LASTEXITCODE){throw "RC11 test failure $cases"}
        } finally {Pop-Location}
    } finally {Pop-Location}
}
Push-Location $root
try {
    $version=(Get-Content VERSION -Raw).Trim()
    switch ($Mode) {
        Zip {
            foreach($kind in 'Windows','Guest'){
                [IO.Compression.ZipFile]::ExtractToDirectory("$root\artifacts\HockeyOffice-$kind-$version.zip","$work\$kind")
            }
            if((Get-FileHash "$work\Windows\HockeyOffice.exe").Hash -ne (Get-FileHash "$work\Guest\HockeyOffice.exe").Hash){
                throw 'Guest version mismatch'
            }
            if(Get-ChildItem "$work\Guest" -File | Where-Object Extension -in '.dat','.gz','.bin','.json','.xml','.hcoop'){
                throw 'Guest payload'
            }
            $env:LOCALAPPDATA="$work\Profile"
            [void][IO.Directory]::CreateDirectory($env:LOCALAPPDATA)
            $check="$env:LOCALAPPDATA\HockeyOffice-042-RC11-Check"
            & "$work\Windows\Start-HockeyOffice.cmd" --check-rc11
            if($LASTEXITCODE -or !(Test-Path "$check\PASS.txt")){throw 'Isolated CMD startup failed'}
            Get-Content "$check\PASS.txt"
            & $Python -B tools\Audit-RC11.py $check --root $inputsRoot
            if($LASTEXITCODE){throw 'Live comparison failed'}
        }
        Game { Invoke-Rc11Study $root $work @('start','growth','corrupt','commands','screens') }
        Old {
            $fixtures=@{
                'rc6.hcoop'='Work-042-RC7-Skills\artifacts\check\rc6.hcoop'
                'rc7.slot'='Work-042-RC7-Skills\artifacts\check\gains.hcoop'
                'rc8.slot'='Work-042-RC8-Pretest\artifacts\check8\gains.hcoop'
                'rc9.slot'='Work-042-RC9-Integration\artifacts\runA\K1\opening.xml'
                'rc10.slot'='Work-042-RC10-Integration\artifacts\qa\k1.xml'
            }
            foreach($entry in $fixtures.GetEnumerator()){
                $from=Join-Path $inputsRoot $entry.Value
                $to=Join-Path $work $entry.Key
                Copy-Item -LiteralPath $from -Destination $to
                if((Get-FileHash $from).Hash -ne (Get-FileHash $to).Hash){throw 'Fixture copy'}
            }
            Invoke-Rc11Study $root $work @('old')
        }
        Variants {
            if(!$FullSlot){throw 'Provide the disposable full.xml from Game with -FullSlot'}
            $saved=(Get-Item -LiteralPath $FullSlot).FullName
            foreach($pair in 'v6-v2','v61-full-rc8','v6-rc8'){
                $choice=$pair.LastIndexOf('-')
                $src="$work\$pair"
                [IO.Compression.ZipFile]::ExtractToDirectory("$root\artifacts\HockeyOffice-Source-$version.zip",$src)
                & "$src\tools\Restore-RC4.ps1" -WindowsDirectory "$inputsRoot\Work-042-RC10-Integration\artifacts\windows"
                & $Python -B "$src\tools\Pack-RC11.py" --root $inputsRoot --skills $pair.Substring(0,$choice) --opening $pair.Substring($choice+1)
                if($LASTEXITCODE){throw 'Variant pack'}
                $profile="$src\artifacts\profile"
                [void][IO.Directory]::CreateDirectory($profile)
                Copy-Item -LiteralPath $saved -Destination "$profile\full.xml"
                Invoke-Rc11Study $src $profile @('rollback')
            }
        }
    }
} finally {
    $env:HOCKEY_HOME=$oldHome
    $env:LOCALAPPDATA=$oldLocal
    Pop-Location
}
