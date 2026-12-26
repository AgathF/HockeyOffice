#requires -Version 7.2
param([Parameter(Mandatory)][ValidateSet("ui","starts","k3","apply","start","legacy")][string]$Mode,
      [string]$Pool,
      [string]$Acceptance="F:\KHL\Work-042-RC14-Acceptance")
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$v=(Get-Content "$root/VERSION" -Raw).Trim()
$run=(New-Item -ItemType Directory -Path "$root/artifacts/Check16-$Mode-$([guid]::NewGuid().ToString('N'))").FullName
$dir=Join-Path $run 'windows'
Write-Output $run
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/HockeyOffice-Windows-$v.zip",$dir)
if((Get-FileHash "$dir/HockeyOffice.exe").Hash -ne (Get-FileHash "$root/artifacts/windows/HockeyOffice.exe").Hash){throw 'EXE'}
$old=$env:LOCALAPPDATA
Push-Location $dir
try{
    if($Mode -eq 'start'){
        $env:LOCALAPPDATA=$run
        & .\Start-HockeyOffice.cmd --check-rc17
        if($LASTEXITCODE){throw 'Start-HockeyOffice.cmd'}
        $profile=if($v -eq '0.42.0-rc18-staff-v3'){'HockeyOffice-042-RC18-Staff-v3-Check'}else{'HockeyOffice-042-RC17-ClubAI-v2-Check'}
        Get-Content "$run/$profile/PASS.txt"
        return
    }
    $slot=$null
    if($Mode -eq 'legacy'){
        $slot=Join-Path $run 'pool.xml'
        Copy-Item -LiteralPath $Pool -Destination $slot
        if((Get-FileHash $slot).Hash -ne '95EBFAE7F34D26664AB64AD7E90F611F34FBF7AA9DB1D9F475A6679A8EAE8023'){throw 'RC15 pool'}
    }elseif($Mode -notin 'ui','starts'){
        $data="$Acceptance/docs/Acceptance14/data"
        if((git -C $Acceptance rev-parse HEAD) -ne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
            (git -C $Acceptance status --porcelain -- docs/Acceptance14/data)){throw 'RC14 baseline'}
        $point=Import-Csv "$data/seals.csv" | Where-Object { $_.id -eq 'K3' -and $_.day -eq 1456 }
        $src="$Acceptance/artifacts/Series14/careers/K3/segment-00001/day-01456"
        if((Get-FileHash "$src/seal").Hash -ne $point.seal){throw 'seal'}
        $meta=(Get-Content "$src/seal" -Raw).Split(';')
        $slot=Join-Path $run 'copy.xml'
        Copy-Item -LiteralPath "$src/slot.xml" -Destination $slot
        if((Get-FileHash $slot).Hash -ne $meta[6] -or (Get-FileHash "$src/rows.csv").Hash -ne $meta[7]){throw 'K3'}
    }
    $vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
    $csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    & $csc /nologo /target:exe /langversion:7.3 /codepage:65001 /reference:HockeyOffice.exe /out:FundSmoke16.exe "$PSScriptRoot/FundSmoke16.cs"
    if($LASTEXITCODE){throw 'Compilation'}
    & .\FundSmoke16.exe $Mode "$run/profile" $slot
    if($LASTEXITCODE){throw "Failed $Mode"}
}finally{Pop-Location;$env:LOCALAPPDATA=$old}
