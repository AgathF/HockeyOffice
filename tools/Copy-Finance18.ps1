#requires -Version 7.2
param([Parameter(Mandatory)][string]$Qa,[Parameter(Mandatory)][string]$Report,[Parameter(Mandatory)][string]$Out,[switch]$Integration)
$ErrorActionPreference='Stop'
function Check-File18([string]$File,[string]$Sha){
    if($Sha -notmatch '^[\da-f]{64}$' -or (Get-FileHash -LiteralPath $File).Hash -ne $Sha){throw "Hash $File"}
}
if((git -C $Report rev-parse HEAD) -ne '5f5f3fbffe2af27a26381331b76122d38220a98b' -or (git -C $Report status --porcelain -- docs/Acceptance17/four)){throw 'Report pin'}
$p=Get-Content "$Qa/candidate17/checked.json" -Raw | ConvertFrom-Json
if(!$p.verified -or $p.profile -ne 'four' -or $p.game -ne '45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0' -or $p.checks -ne 'bdae237a26868836f1df02e16a644a25a7ac85b3'){throw 'RC17 receipt'}
Check-File18 $p.ready $p.readyHash
Check-File18 "$Qa/candidate17/windows/HockeyOffice.exe" $p.exe
$seals=Import-Csv "$Report/docs/Acceptance17/four/seals.csv"
$points=[ordered]@{K1=0,30,270,300,330,455,545,635,695,1061,1366,1396,1426,1456,1460; K3=270,455,1061,1091,1095; N1=730,731,1096,1423,1460;V1=730;K2=731;V3=731}
if($Integration){
    $points.K3+=60,210
    $points.K1+=60,851,1216
    $points.K2=731,240,485
    $points.N2=0,147,177
    $points.V3=731,150
}
$dest=New-Item -ItemType Directory -Path $Out
foreach($id in $points.Keys){
    $root="$Qa/candidate17/careers/$id"
    $conf=(Get-Content "$root/run.json" -Raw | ConvertFrom-Json).conf
    if($conf.plan.id -ne $id -or $conf.pin.binding -ne $p.binding){throw "Wrong run $id"}
    foreach($d in $points[$id]){
        $ref=@($seals | Where-Object { $_.id -eq $id -and [int]$_.day -eq $d })
        if($ref.Count -ne 1){throw "Index $id $d"}
        $path="$root/segment-00001/day-$($d.ToString('00000'))"
        if($id -in 'V1','K2','V3' -and $d -in 730,731){
            $path="$Qa/stops/$id"
            $r=Get-Content "$path/receipt.json" -Raw | ConvertFrom-Json
            if($r.id -ne $id -or $r.from -ne $d -or $r.seal -ne $ref[0].seal -or $p.exe -ne $r.exe){throw "Stop $id"}
            Check-File18 "$path/slot.xml" $r.opening
            Check-File18 "$path/result.csv" $r.result
        }
        Check-File18 "$path/seal" $ref[0].seal
        $s=(Get-Content "$path/seal" -Raw).Trim().Split(';')
        if([int]$s[4] -ne $d -or $s[0] -ne 'rc12.1' -or $s[5] -ne $ref[0].status){throw $path}
        Check-File18 "$path/rows.csv" $s[7]
        $file=Join-Path $dest.FullName "$id-$d.xml"
        Copy-Item -LiteralPath "$path/slot.xml" -Destination $file
        Check-File18 $file $s[6]
        Write-Output "PASS $id $d $($s[6])"
    }
}
