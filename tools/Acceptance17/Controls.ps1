#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Out,
      [string]$Old='F:\KHL\Work-042-RC14-Acceptance',[switch]$SkipBench)
$ErrorActionPreference='Stop'
$pin=Get-Content "$Series/bound.json" -Raw | ConvertFrom-Json
function Assert-ControlHash($path,$value){
    if(!$value -or (Get-FileHash -LiteralPath $path).Hash -ne $value){throw "Control input $path"}
}
Assert-ControlHash $pin.ready $pin.readyHash
Assert-ControlHash "$($pin.bin)/HockeyOffice.exe" $pin.exe
if((git -C $Old rev-parse HEAD) -cne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (git -C $Old status --porcelain -- docs/Acceptance14/data)){throw 'RC14 registry'}
$seals=Import-Csv "$Old/docs/Acceptance14/data/seals.csv"
$worlds=Import-Csv "$Old/docs/Acceptance14/data/careers.csv"
$Out=[IO.Directory]::CreateDirectory($Out).FullName
$bin="$Out/bin"
if(!(Test-Path $bin)){
    $r=Get-Content $pin.ready -Raw|ConvertFrom-Json
    Assert-ControlHash $r.windowsZip $pin.zip
    [IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)
}
Assert-ControlHash "$bin/HockeyOffice.exe" $pin.exe
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/Controls.exe" "$PSScriptRoot/Read17.cs" "$PSScriptRoot/Controls.cs"
if($LASTEXITCODE){throw 'Controls compilation'}
$signature=(Get-FileHash "$bin/Controls.exe").Hash
$cases=@('K1/30/5/flow','K1/120/3/flow','K1/150/4/flow','K1/240/18/flow','K1/360/6/flow','K3/1456/6/flow','K3/1456/6/economy','V1/210/48/flow')
if(!$SkipBench){$cases+=@('poor','youth','injury','recover','rank','cash','human')|ForEach-Object {"K1/120/0/$_"}}
foreach($case in $cases){
    $id,$day,$steps,$mode=$case.Split('/')
    $dir=Join-Path $Out "$id-$day-$mode"
    $point=$seals | Where-Object { $_.id -eq $id -and $_.day -eq $day }
    $world=$worlds | Where-Object id -eq $id
    $src=Join-Path $Old ("artifacts/Series14/careers/{0}/segment-00001/day-{1:D5}" -f $id,[int]$day)
    Assert-ControlHash "$src/seal" $point.seal
    $meta=(Get-Content "$src/seal" -Raw).Split(';')
    Assert-ControlHash "$src/rows.csv" $meta[7]
    if(Test-Path "$dir/done.json"){
        $done=Get-Content "$dir/done.json" -Raw|ConvertFrom-Json
        if($done.exe -ne $pin.exe -or $done.observer -ne $signature -or $done.case -cne $case -or $done.input -ne $meta[6]){throw 'Incompatible controls'}
        Assert-ControlHash "$dir/local.csv" $done.output
        continue
    }
    if(Test-Path $dir){$retry="$dir-incomplete-$([guid]::NewGuid())";Rename-Item -LiteralPath $dir -NewName (Split-Path $retry -Leaf)}
    [void][IO.Directory]::CreateDirectory($dir)
    Copy-Item -LiteralPath "$src/slot.xml" -Destination "$dir/input.xml"
    Assert-ControlHash "$dir/input.xml" $meta[6]
    & "$bin/Controls.exe" $dir $day $world.seed $world.slot $mode $steps
    if($LASTEXITCODE){throw "Failed $case"}
    [ordered]@{case=$case;exe=$pin.exe;observer=$signature;input=$meta[6];output=(Get-FileHash "$dir/local.csv").Hash} |
        ConvertTo-Json | Out-File "$dir/done.json" -Encoding utf8 -NoClobber
    Write-Output "PASS $case"
}
