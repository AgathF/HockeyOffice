#requires -Version 7.2
param([Parameter(Mandatory)][string]$Bin,[Parameter(Mandatory)][string]$Out,
      [string]$Old='F:\KHL\Work-042-RC14-Acceptance',[string]$Florida,
      [ValidateSet('N1','N3','K1','K3','FLA')][string[]]$Cases=@('N1','N3','K1','K3'))
$ErrorActionPreference='Stop'
$Out=[IO.Directory]::CreateDirectory($Out).FullName
if((git -C $Old rev-parse HEAD) -cne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (git -C $Old status --porcelain -- docs/Acceptance14/data)){throw 'RC14 registry'}
$seals=Import-Csv "$Old/docs/Acceptance14/data/seals.csv"
$pin=Get-Content "$Bin/pin.json" -Raw|ConvertFrom-Json
foreach($file in $pin.files.PSObject.Properties){
    if((Get-FileHash -LiteralPath (Join-Path $Bin $file.Name)).Hash -ne $file.Value){throw "Changed runtime $($file.Name)"}
}
foreach($id in $Cases){
    $day=@{N1=255;N3=621;K1=120;K3=1456;FLA=218}[$id]
    $steps=@{N1=2;N3=2;K1=1;K3=5;FLA=2}[$id]
    if($id -eq 'FLA'){
        $src=$Florida
        $expected='f1e9445bb740780701368642b65e1ad767a4f3a4feb3ef75cf536f94bb186317'
    }else{
        $point=$seals | Where-Object { $_.id -eq $id -and $_.day -eq $day }
        $dir=Join-Path $Old ("artifacts/Series14/careers/{0}/segment-00001/day-{1:D5}" -f $id,[int]$day)
        if((Get-FileHash "$dir/seal").Hash -ne $point.seal){throw 'Seal'}
        $meta=(Get-Content "$dir/seal" -Raw).Split(';')
        if((Get-FileHash "$dir/rows.csv").Hash -ne $meta[7]){throw 'History'}
        $src="$dir/slot.xml"
        $expected=$meta[6]
    }
    if(Test-Path "$Out/$id.xml"){throw 'New path per probe'}
    Copy-Item -LiteralPath $src -Destination "$Out/$id.xml"
    & "$Bin/Study.exe" spot17 "$Out/$id.xml" $expected "$Out/$id" $steps
    if($LASTEXITCODE){throw "Spot $id"}
    $lines=Get-Content "$Out/$id/audit.csv"
    $gates=@($lines | Where-Object {$_ -match '^audit17;\d+;gate;'})
    $technical=@($lines | Where-Object {$_ -match '^technical;'})
    $issues=@($gates | Where-Object {$_.Split(';')[19]})
    if($gates.Count -ne 2*@($lines | Where-Object {$_ -match '^game;'}).Count){throw 'Gate count'}
    [ordered]@{id=$id;input=$expected;exe=$pin.shipping;days=$steps;sides=$gates.Count;technical=$technical.Count;
        issues=$issues.Count;output=(Get-FileHash "$Out/$id/out.xml").Hash;rows=(Get-FileHash "$Out/$id/audit.csv").Hash} |
        ConvertTo-Json | Out-File "$Out/$id/check.json" -Encoding utf8 -NoClobber
    Write-Output "$id sides $($gates.Count) technical $($technical.Count) review $($issues.Count)"
}
