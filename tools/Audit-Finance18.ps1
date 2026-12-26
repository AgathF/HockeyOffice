#requires -Version 7.2
param([Parameter(Mandatory)][string]$Research,[Parameter(Mandatory)][string]$Report)
$ErrorActionPreference='Stop'
function Check-Revision18([string]$Path,[string]$Sha){
    if((git -C $Path rev-parse HEAD) -ne $Sha -or (git -C $Path status --porcelain --untracked-files=no)){throw "Revision $Path"}
}
Check-Revision18 $Research 089c214b2c5e7e3519febcdcb7d72de9b30c0197
Check-Revision18 $Report 5f5f3fbffe2af27a26381331b76122d38220a98b
$inputs=Join-Path $Research 'research/ClubFinance-v1/inputs'
$cf=Import-Csv "$PSScriptRoot/../ClubFinance65.csv" | Where-Object id -like 'K*'
$raw=Import-Csv "$inputs/khl.csv"
$src=Import-Csv "$inputs/khl_sources.csv"
$assume=Import-Csv "$inputs/assumptions.csv"
if($cf.Count -ne 22 -or $raw.Count -ne 714 -or $src.Count -ne 107 -or $raw.Where({$_.source_id -notin $src.source_id})){throw 'CF1 inventory'}
foreach($p in $cf){
    $x=$assume.Where({$_.club_id -eq $p.id})
    if($x.Count -ne 1 -or [long]$p.region -ne [long]([double]$x[0].regional_share*[long]$p.core) -or
       [long]$p.core -ne [long]$x[0].core*1000000 -or [long]$p.core -ne [long]$p.external+[long]$p.region -or
       $p.currency -ne 'RUB' -or [long]$p.partner -ne [long]$x[0].other_sponsors*1000000 -or
       !$raw.Where({$_.club_id -eq $p.id})){throw "Terms $($p.id)"}
    $net=[long]$p.league-[math]::Floor(0.15*[long]$p.league)
    "$($p.id) $($x[0].channel) core $($p.external)+$($p.region) partners $($p.partner) league net $net"
}
$four=Join-Path $Report 'docs/Acceptance17/four'
$rows=@{}
foreach($name in 'accounts','focus','savings','requests','balances','liquidity','fundTotals','floor','licensing','strategy'){
    $rows[$name]=Import-Csv "$four/$name.csv"
    if(!$rows[$name].Count){throw "Missing $name"}
}
foreach($x in $rows.accounts){
    if([decimal]$x.income-[decimal]$x.expense+[decimal]$x.paid-[decimal]$x.due -ne [decimal]$x.preFunding){throw "flow $($x.id)"}
}
foreach($x in $rows.fundTotals){
    if([long]$x.seed+[long]$x.contributed+[long]$x.sanctions+[long]$x.repaid-[long]$x.issued -ne [long]$x.cash -or
       [long]$x.issued-[long]$x.repaid -ne [long]$x.body){throw "Fund $($x.id)"}
}
foreach($x in $rows.balances){
    if([long]$x.cash -ne [long]$x.reserved+[long]$x.free){throw 'Daily liquidity'}
}
$years=$rows.accounts.Where({$_.id -eq 'K1' -and $_.slot -eq 11})
foreach($x in $years){
    $diff=[long]$x.cash-[long]$x.opening
    if($diff -ne [long]$x.income-[long]$x.expense+[long]$x.netFund+[long]$x.aid+[long]$x.borrowed-[long]$x.repaid){throw "K1 cash $($x.year)"}
    "K1 $($x.year) preFunding $($x.preFunding) cash change $diff unpaid $($x.july) tail $($x.tail) age $($x.ageJuly)"
}
$r=$rows.requests
$z=$r.Where({[long]$_.approved -gt 0 -and [long]$_.issued -eq 0})
$part=$r.Where({[long]$_.issued -gt 0 -and [long]$_.issued -lt [long]$_.approved})
$possible=$rows.accounts.Where({[int]$_.atLimit -and [int]$_.priorWithoutIssue -and [long]$_.july -gt 0})
$frequent=$rows.strategy.Where({[int]$_.changes -ge 6})
$min=($rows.liquidity | Measure-Object minFree -Minimum).Minimum
"Approvals $($r.Where({[long]$_.approved -gt 0}).Count), zero $($z.Count), partial $($part.Count), exposed $($possible.Count), minFree $min"
"Frequent $($frequent.Count) risks $(($frequent | Measure-Object risks -Sum).Sum) cover $(($frequent | Measure-Object cover -Sum).Sum)"
if($z.Count -ne 31 -or $part.Count -ne 20 -or $possible.Count -ne 35 -or $min -ne 379801420){throw 'Horizon mismatch'}
"PASS RC17 historical audit, $($rows.accounts.Count) club seasons"
