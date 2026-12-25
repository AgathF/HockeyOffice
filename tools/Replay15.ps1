#requires -Version 7.2
param(
    [Parameter(Mandatory)][string]$Game,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ExeSha,
    [string]$Acceptance='F:\KHL\Work-042-RC14-Acceptance',
    [string]$Ready='F:\KHL\RC14-Acceptance\READY.json',
    [string[]]$Cases=@('K3/1126/50/8/save','V3/761/22/10/save','K3/1031/50/5','V3/665/22/6')
)
$ErrorActionPreference='Stop'
function Check-Digest($path,$hash) {
    if(!$hash -or (Get-FileHash -LiteralPath $path).Hash -ne $hash){throw "SHA256 mismatch $path"}
}
$root=Split-Path $PSScriptRoot
$Game=(Resolve-Path -LiteralPath $Game).Path
$data=Join-Path $Acceptance 'docs/Acceptance14/data'
if((git -C $Acceptance rev-parse HEAD) -ne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (git -C $Acceptance status --porcelain -- docs/Acceptance14/data)){throw 'Use the clean RC14 acceptance tables'}
Check-Digest $Ready '48f5089979d2355352720a501b9db0cf90e720b47c1c94b6fa134c940749dc35'
$r=Get-Content $Ready -Raw | ConvertFrom-Json
$ver=(Get-Content "$Game/VERSION" -Raw).Trim()
if((Get-Item "$Game/HockeyOffice.exe").VersionInfo.ProductVersion -ne $ver){throw 'EXE / VERSION mismatch'}
if($ver -eq $r.version){
    if($ExeSha -ne $r.exeSha256){throw 'Wrong RC14 baseline'}
}elseif($ver -ne '0.42.0-rc16-integration' -or $ExeSha -eq $r.exeSha256){throw 'Wrong RC16'}
Check-Digest "$Game/HockeyOffice.exe" $ExeSha
Check-Digest "$Game/ClubFinance65.csv" $r.financeSha256
& "$root/tools/Restore-RC4.ps1" -WindowsDirectory $Game
$run=New-Item -ItemType Directory -Path "$root/artifacts/Replay15-$([guid]::NewGuid())"
$bin=Join-Path $run 'bin'
Copy-Item -LiteralPath $Game -Destination $bin -Recurse
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:7.3 /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/ReplayRosters15.exe" "$PSScriptRoot/ReplayRosters15.cs"
if($LASTEXITCODE){throw 'Replay driver compilation'}
$seals=Import-Csv "$data/seals.csv"
$careers=Import-Csv "$data/careers.csv"
Write-Output "$run $ver $ExeSha"
$oldHome=$env:HOCKEY_HOME
try {
    foreach($case in $Cases){
        if($case -notmatch '^[KVN][1-3]/\d+/\d+/\d+(/(save|spot))?$'){throw "Invalid case $case"}
        $id,$day,$t,$n,$save=$case.Split('/')
        $point=$seals | Where-Object { $_.id -eq $id -and $_.day -eq $day }
        $career=$careers | Where-Object id -eq $id
        if(!$point -or !$career){throw $case}
        $src=Join-Path $Acceptance ("artifacts/Series14/careers/{0}/segment-00001/day-{1:D5}" -f $id,[int]$day)
        Check-Digest "$src/seal" $point.seal
        $meta=(Get-Content "$src/seal" -Raw).Split(';')
        if($meta[4] -ne $day -or $meta[5] -ne $point.status){throw 'Wrong seal'}
        Check-Digest "$src/rows.csv" $meta[7]
        $out=New-Item -ItemType Directory -Path (Join-Path $run "$id-$day-$t")
        Copy-Item -LiteralPath "$src/slot.xml" -Destination $out
        Check-Digest "$out/slot.xml" $meta[6]
        $env:HOCKEY_HOME="$out/profile"
        Push-Location $out
        try {
            Write-Output "$case $($meta[6])"
            & "$bin/ReplayRosters15.exe" $ExeSha.ToUpperInvariant() "$out/slot.xml" $meta[6].ToUpperInvariant() $day $t $n $career.slot $career.seed ($save ?? 'plain') | Tee-Object -FilePath "$out/report.csv"
            if($LASTEXITCODE){throw "Replay failed $case"}
        } finally {Pop-Location}
    }
} finally {$env:HOCKEY_HOME=$oldHome}
