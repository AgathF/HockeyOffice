#requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('Zip','Integration','Finance','Inputs')][string]$Mode='Zip',
    [string]$Inputs=(Split-Path (Split-Path $PSScriptRoot)),
    [string]$Python='python',
    [string]$FinanceFixtures,
    [string]$ZipRun
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts/rc12-'+$Mode+'-'+[guid]::NewGuid().ToString('N')))).FullName
$envNames='LOCALAPPDATA','HOCKEY_HOME','HOCKEY_FINANCE_RC10','HOCKEY_OPENING31','HOCKEY_G21_LOG'
$old=@{}
foreach($name in $envNames){$old[$name]=[Environment]::GetEnvironmentVariable($name)}
function Expand-Rc12Windows {
    $v=(Get-Content VERSION -Raw).Trim()
    if($v -ne '0.42.0-rc12-integration'){throw 'Expected RC12'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$root\artifacts\HockeyOffice-Windows-$v.zip","$work\Windows")
    $env:LOCALAPPDATA=[IO.Directory]::CreateDirectory("$work\Profile").FullName
}
function Test-Rc12Inputs {
    # Corrupt only files extracted to this new, disposable directory.
    foreach($name in 'ClubFinance65.csv','Skills344.gz','Skills61.gz','OpeningRC8.dat','Opening11.dat','Snapshots11.json'){
        $path=Join-Path "$work\Windows" $name
        $expected=[IO.File]::ReadAllBytes($path)
        $broken=$expected.Clone()
        $i=[int]($broken.Length/2)
        $broken[$i]=$broken[$i] -bxor 1
        $env:HOCKEY_HOME="$work\Profile\$name-check"
        $info=[Diagnostics.ProcessStartInfo]::new("$work\Windows\HockeyOffice.exe",'--check-rc12')
        $info.UseShellExecute=$false
        $info.RedirectStandardError=$true
        $info.CreateNoWindow=$true
        try {
            [IO.File]::WriteAllBytes($path,$broken)
            $proc=[Diagnostics.Process]::Start($info)
            $errorText=$proc.StandardError.ReadToEndAsync()
            if(!$proc.WaitForExit(25000)){ $proc.Kill(); throw "Timeout for $name" }
            $log=$errorText.GetAwaiter().GetResult()
            if($proc.ExitCode -ne 1 -or (Test-Path $env:HOCKEY_HOME) -or $log -notmatch 'InvalidDataException'){
                throw "Expected early refusal for $name. $log"
            }
            Write-Host "PASS refused $name before profile"
        } finally { [IO.File]::WriteAllBytes($path,$expected) }
    }
}
Push-Location $root
try {
    Write-Host $work
    foreach($name in $envNames|Where-Object {$_ -ne 'LOCALAPPDATA'}){[Environment]::SetEnvironmentVariable($name,$null)}
    $env:HOCKEY_HOME=$work
    switch ($Mode) {
        Inputs {
            Expand-Rc12Windows
            Test-Rc12Inputs
        }
        Zip {
            Expand-Rc12Windows
            $check="$work\Profile\HockeyOffice-042-RC12-Check"
            & "$work\Windows\Start-HockeyOffice.cmd" --check-rc12
            if($LASTEXITCODE -or !(Test-Path "$check\PASS.txt")){throw 'RC12 CMD failed'}
            Get-Content "$check\PASS.txt"
            & $Python -X utf8 -B tools\Audit-RC11.py $check --root $Inputs
            if($LASTEXITCODE){throw 'ZIP data comparison failed'}
            $framework=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
            & "$framework/csc.exe" /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$work\Windows\Startup.exe" "$PSScriptRoot\Startup-RC7.cs"
            if($LASTEXITCODE){throw 'UI probe compilation failed'}
            & "$work\Windows\Startup.exe" "$work\UI" --rc12
            if($LASTEXITCODE){throw 'UI probe failed'}
        }
        Integration {
            if(!$ZipRun -or !$FinanceFixtures){throw 'Specify -ZipRun and -FinanceFixtures. See BUILD.md.'}
            $check=Join-Path $ZipRun 'Profile\HockeyOffice-042-RC12-Check'
            $data="$Inputs\Work-042-RC11-Data\artifacts"
            $review="$data\Review-RC11-Data"
            $slot=@(Get-ChildItem $check -Recurse -Filter 'auto-*.xml' -File)
            if($slot.Count -ne 1){throw 'Expected a single new SKA slot from Zip'}
            Copy-Item -LiteralPath $slot[0].FullName -Destination "$work\RC12.slot"
            Copy-Item -LiteralPath "$Inputs\Work-042-RC10-Integration\artifacts\qa\k1.xml" -Destination "$work\RC10.slot"
            Copy-Item -LiteralPath "$data\qa11\full.xml" -Destination "$work\Data.slot"
            Copy-Item -LiteralPath "$review\Payers.csv" -Destination $work
            Copy-Item -LiteralPath "$FinanceFixtures\delegated.xml" -Destination "$work\Finance.slot"
            foreach($n in 'Aid','Partial'){Copy-Item -LiteralPath "$FinanceFixtures\$n.xml" -Destination "$work\$n.slot"}
            & $Python -X utf8 -B tools\Audit-RC12.py $work --damage
            if($LASTEXITCODE){throw 'Corruption fixtures'}
            .\build.ps1 -Study HockeyOffice.Rc12Checks
            & .\artifacts\tests\Study.exe pay depth transactions saves reject
            if($LASTEXITCODE){throw 'Solo integration checks'}
            & $Python -X utf8 -B tools\Audit-RC12.py $work --check $check --review $review
            if($LASTEXITCODE){throw 'Independent comparison'}
        }
        Finance {
            .\build.ps1 -Study HockeyOffice.FinanceChecks65
            & .\artifacts\tests\Study.exe rc12 commerce debt legacy
            if($LASTEXITCODE){throw 'K1 finance comparison'}
        }
    }
} finally {
    Pop-Location
    foreach($name in $envNames){[Environment]::SetEnvironmentVariable($name,$old[$name])}
}
