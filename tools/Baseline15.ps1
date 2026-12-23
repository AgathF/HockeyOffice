#requires -Version 7.2
# July sensitivity on frozen RC14 decisions. This is not a replay of any game.
param([string]$Acceptance='F:\KHL\Work-042-RC14-Acceptance',[string]$Output)
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=Split-Path $PSScriptRoot
if(!$Output){$Output=Join-Path $root "artifacts/baseline15-$([guid]::NewGuid())"}
$dir=New-Item -ItemType Directory -Path $Output
$d=Join-Path $Acceptance 'docs/Acceptance14/data'
if((git -C $Acceptance rev-parse HEAD) -ne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (git -C $Acceptance status --porcelain -- docs/Acceptance14/data)){throw 'RC14 data mismatch'}
$run=Get-Content "$d/run.json" -Raw |ConvertFrom-Json
if($run.checks -ne '297b8d646d742a27dd1136cd910fae4f55b9058b' -or
   $run.game -ne '8515486e63accc38f552322e6aaac58131e69c76' -or
   $run.exe -ne '2aec0578ff2dadfc208b30ef85dfaa74c1a9fab4b933d27fc256dec78f30ff2a' -or
   (Get-FileHash "$root/ClubFinance65.csv").Hash -ne $run.cf){throw 'Stand / CF1'}
$proof=Import-Csv "$d/proof.csv"
foreach($name in 'YUG-K3','AKM-V3','NKH-V1'){
    if(@($proof|Where-Object { $_.mode -eq 'replay' -and $_.case -eq $name -and $_.result -eq 'PASS' }).Count -ne 1){
        throw "Missing RC14 proof $name"
    }
}
function Index-Table($name){
    $map=@{}
    foreach($row in Import-Csv "$d/$name.csv"){
        if($row.coverage -eq 'partial'){continue}
        $key="$($row.id)/$($row.year)/$($row.slot)"
        if($map.ContainsKey($key)){throw "$name $key"}
        $map[$key]=$row
    }
    return $map
}
$units=Index-Table units
$depth=Index-Table depth
$market=Index-Table marketClub
$limits=Index-Table domestic
$finance=Index-Table finance
$terms=Import-Csv "$root/ClubFinance65.csv" |Group-Object slot -AsHashTable -AsString
$careers=Import-Csv "$d/careers.csv"
$matched=@($careers |Where-Object seasons -eq '4' |ForEach-Object id)
$risk=Import-Csv "$d/clubRisk.csv" | Where-Object period -eq '1-4'
$club=Import-Csv "$d/byClub.csv" |Where-Object { $_.period -eq '1-3' -and $_.model -eq 'Integration' }
if($finance.Count -ne 29*84 -or $matched.Count -ne 7){throw 'coverage'}
foreach($row in $risk){
    $all=@($finance.Values |Where-Object club -eq $row.club)
    $set=@($all |Where-Object { $_.id -in $matched -and $_.year -lt 2029 -and [double]$_.overdue -gt 0 })
    if($all.Count -ne 29 -or @($all |Where-Object { [double]$_.overdue -gt 0 }).Count -ne $row.july -or
       $set.Count -ne ($club |Where-Object club -eq $row.club).july){throw "club totals $($row.club)"}
}
$rows=foreach($key in $finance.Keys){
    $f=$finance[$key]
    $u=$units[$key];$m=$market[$key];$z=$depth[$key]
    $p=$terms[$f.slot][0]
    if(!$u -or !$m -or !$z -or $u.league -ne $f.league -or $p.id -ne $f.club){throw "join $key"}
    $scale=if($f.currency -eq 'USD'){10}else{1}
    $v=$f.league -eq 'ВХЛ'
    $n=$f.league -eq 'НХЛ'
    $basis=if($v){[math]::Min([double]$limits[$key].limit,70000000.0+0.22*[double]$p.core)}
        elseif($n){if($f.year -eq 2026){76900000.0}else{83900000.0}}
        elseif($f.year -eq 2026){525000000.0}else{600000000.0}
    $ratio=if($v){1.05}elseif($n){1.25}else{1.20}
    $claim=0.0;$canGive=0.0
    # Annual proxy. No inference about the availability of any specific loan or player.
    if([double]$f.overdue -gt 0 -and [double]$f.transferOut -eq 0 -and [double]$f.due -le $basis*$ratio -and
       ([double]$f.openingArrears -gt 0 -or [int]$f.longest -ge 30)){
        $claim=[math]::Min([double]$f.overdue,$basis*$(if($v){0.25}else{0.50}))
    }
    if([double]$f.overdue -eq 0 -and [double]$f.aid -eq 0 -and [int]$f.lossYears -eq 0){
        $headroom=[double]$f.cash-([double]$p.reserve/$scale)-[double]$f.expense/4-[double]$f.farmReserved-[double]$f.principal
        $earned=([double]$f.adjusted-[double]$f.transferIn)/5
        $canGive=[math]::Max(0.0,[math]::Min($earned,[math]::Min($headroom,([double]$p.reference/$scale/8))))
    }
    $old=[math]::Min([double]$f.openingArrears,[double]$f.paid)
    if([math]::Abs([double]$f.openingArrears+[double]$f.due-[double]$f.paid-[double]$f.overdue) -gt 0.11){throw "FIFO $key"}
    [pscustomobject]@{
        id=$f.id; year=[int]$f.year; league=$f.league; slot=[int]$f.slot; name=$f.name; currency=$f.currency
        income=[double]$f.income; expense=[double]$f.expense; fixed=[double]$f.otherDue; plan=[double]$f.plan
        owner=[double]$f.owner; region=[double]$f.region; leagueIncome=[double]$f.leagueIncome; partners=[double]$f.partners
        otherCosts=([double]$f.expense-[double]$f.paid); principal=[double]$f.principal; transferOut=[double]$f.transferOut
        opening=[double]$f.opening; cash=[double]$f.cash; oldDebt=[double]$f.openingArrears; debt=[double]$f.overdue
        accrued=[double]$f.accrual; due=[double]$f.due; oldPaid=$old; currentPaid=([double]$f.paid-$old)
        lateDays=[int]$f.lateDays; continuous=[int]$f.continuous; adjusted=[double]$f.adjusted; aid=[double]$f.aid
        expired=[int]$m.expired; renewed=[int]$m.renewals; free=[int]$m.free; transfersIn=[int]$m.arrivals
        minG=[int]$z.minG; minD=[int]$z.minD; minF=[int]$z.minF; minSkaters=[int]$u.minSkaters
        noGoalie=[int]$u.none; under12=[int]$u.under12; claim=$claim; canGive=$canGive; scenarioNet=0.0; scenarioDebt=0.0
    }
}
foreach($group in ($rows |Sort-Object id,year,slot |Group-Object id,year,league)){
    $ask=($group.Group |Measure-Object claim -Sum).Sum
    $offer=($group.Group |Measure-Object canGive -Sum).Sum
    $total=[math]::Min($ask,$offer)
    foreach($row in $group.Group){
        if($total -gt 0){$row.scenarioNet=$total*($row.claim/$ask-$row.canGive/$offer)}
        $row.scenarioDebt=[math]::Max(0.0,$row.debt-[math]::Max(0.0,$row.scenarioNet))
    }
    if([math]::Abs(($group.Group|Measure-Object scenarioNet -Sum).Sum) -gt .01){throw 'conservation'}
}
$summary=foreach($g in ($rows|Group-Object year,league)){
    $r=$g.Group
    $report=$r[0]
    $paired=@($r|Where-Object { $_.id -in $matched })
    [pscustomobject]@{
        year=$report.year;league=$report.league;n=$r.Count;matched=$paired.Count
        pairedExpired=($paired|Measure-Object expired -Sum).Sum;pairedRenewed=($paired|Measure-Object renewed -Sum).Sum
        pairedFree=($paired|Measure-Object free -Sum).Sum;pairedArrivals=($paired|Measure-Object transfersIn -Sum).Sum
        july=@($r|Where-Object debt -gt 0).Count;pairedJuly=@($paired|Where-Object debt -gt 0).Count
        priorDebt=@($r|Where-Object oldDebt -gt 0).Count;continued=@($r|Where-Object { $_.oldDebt -gt 0 -and $_.debt -gt 0 }).Count
        julyScenario=@($r|Where-Object scenarioDebt -gt .01).Count
        due=[math]::Round(($r|Measure-Object due -Sum).Sum,1);lateDays=($r|Measure-Object lateDays -Sum).Sum
        debt=[math]::Round(($r|Measure-Object debt -Sum).Sum,1);debtScenario=[math]::Round(($r|Measure-Object scenarioDebt -Sum).Sum,1)
        under12=($r|Measure-Object under12 -Sum).Sum;noGoalie=($r|Measure-Object noGoalie -Sum).Sum
    }
}
$summary |Sort-Object year,league |Export-Csv "$dir/RC15-Baseline.csv" -NoTypeInformation
foreach($item in $rows){
    foreach($column in 'oldPaid','currentPaid','otherCosts','claim','canGive','scenarioNet','scenarioDebt'){
        $item.$column=[math]::Round([double]$item.$column,1)
    }
}
$rows |Where-Object { ($_.id -eq 'K3' -and $_.slot -in 0,6,8,11,13,16,19,44,50) -or
    ($_.id -eq 'V3' -and $_.slot -eq 22) -or ($_.slot -eq 56 -and ($_.year -eq 2029 -or $_.id -eq 'V2')) } |
    Sort-Object id,slot,year |Export-Csv "$dir/RC15-Controls.csv" -NoTypeInformation
$summary |Sort-Object year,league | Format-Table year,league,n,matched,july,pairedJuly,priorDebt,continued,julyScenario,under12,noGoalie
Write-Output $dir.FullName
