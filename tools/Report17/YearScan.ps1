#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Out,
    [string[]]$Worlds=@('K1','K2','K3','V1','V2','V3','N1','N2','N3'),
    [int[]]$Years=@(2026,2027,2028,2029))
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$pin=Get-Content "$Series/checked.json" -Raw | ConvertFrom-Json
if($pin.version -cne '0.42.0-rc17-ai' -or (Get-FileHash $pin.ready).Hash -ne $pin.readyHash){throw 'Game'}
$Out=[IO.Directory]::CreateDirectory($Out).FullName
$bin="$Out/bin"
$r=Get-Content $pin.ready -Raw | ConvertFrom-Json
if((Get-FileHash $r.windowsZip).Hash -ne $pin.zip){throw 'Archive'}
if(!(Test-Path $bin)){[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)}
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Binary'}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/YearScan.exe" "$root/tools/Acceptance17/Read17.cs" "$PSScriptRoot/YearScan.cs"
if($LASTEXITCODE){throw 'Compile'}
$study=(Get-FileHash "$bin/YearScan.exe").Hash
foreach($year in $Years){
    $day=([datetime]::new($year+1,7,31)-[datetime]::new(2026,8,1)).Days
    foreach($id in $Worlds){
        $point="$Out/$id-$year"
        $paths=@(Get-Item "$Series/careers/$id/segment-*/day-$('{0:d5}' -f $day)" -ErrorAction Ignore)
        if(!$paths.Count){continue}
        if($paths.Count -ne 1){throw "Check duplicate $id $day"}
        $path=$paths[0].FullName
        $meta=(Get-Content "$path/seal" -Raw).Split(';')
        $seal=(Get-FileHash "$path/seal").Hash
        if(Test-Path "$point/proof.json"){
            $proof=Get-Content "$point/proof.json" -Raw | ConvertFrom-Json
            if($proof.seal -ne $seal -or $proof.study -ne $study -or $proof.exe -ne $pin.exe -or
                (Get-FileHash "$point/private.csv").Hash -ne $proof.digest){throw "Proof $id $year"}
            continue
        }
        $point=[IO.Directory]::CreateDirectory($point).FullName
        if(!(Test-Path "$point/slot.xml")){Copy-Item "$path/slot.xml" "$point/slot.xml"}
        if((Get-FileHash "$point/slot.xml").Hash -ne $meta[6] -or (Get-FileHash "$path/rows.csv").Hash -ne $meta[7]){throw 'Seal'}
        $info=(Get-Content "$Series/careers/$id/run.json" -Raw | ConvertFrom-Json).conf.plan
        $t=if($id -eq 'N1'){60}elseif($id -eq 'N2'){58}elseif($id -eq 'N3'){83}else{$info.club}
        & "$bin/YearScan.exe" $point $t $info.seed $day
        if($LASTEXITCODE){throw "Read $id $year"}
        [ordered]@{study=$study;exe=$pin.exe;opening=$meta[6];day=$day;seal=$seal;
            digest=(Get-FileHash "$point/private.csv").Hash} | ConvertTo-Json | Out-File "$point/proof.json" -Encoding utf8 -NoClobber
        Write-Output "PASS $id $year"
    }
}
