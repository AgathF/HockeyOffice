# Recheck an exported observation table without launching the game.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Csv,[ValidateSet('pipe','tcp')][string]$Transport)
$ErrorActionPreference='Stop'
$all=@(Import-Csv -LiteralPath $Csv -Delimiter ';' -Encoding UTF8)
if($all.Count -ne 234){throw 'Expected 234 observations'}
$actual=if($Transport -eq 'tcp'){'127.0.0.1'}elseif($Transport){'pipe'}else{$all[0].transport}
if($actual -cnotin @('127.0.0.1','pipe') -or @($all | Where-Object { $_.transport -cne $actual }).Count){throw 'Transport mismatch'}
foreach($n in 2,4){
    $rows=@($all|Where-Object participants -eq "$n")
    $expected=if($n -eq 2){69}else{165}
    if($rows.Count -ne $expected){throw "Missing rows for $n managers"}
    $season=@($rows | Where-Object operation -ceq 'season')
    if($season.Count -ne $n -or ($season.seat -join ',') -cne ((0..($n-1)) -join ',')){throw "Missing season per seat for $n"}
    Write-Output "PASS $n distinct season samples"
    $seen=0
    $lastDay=0
    $lastVersion=0
    $previous=''
    foreach($row in $rows){
        if($row.seat -eq '0'){
            $previous=$row
            $seen++
            if([int]$row.day -lt $lastDay -or [long]$row.version -lt $lastVersion){throw 'out-of-order sample'}
            $lastDay=[int]$row.day
            $lastVersion=[long]$row.version
        }
        foreach($key in 'transport','participants','operation','day','version','public_sha256'){
            if(!$previous -or $row.$key -cne $previous.$key){throw "Divergence $key at sample $seen"}
        }
        if([Convert]::FromBase64String($row.public_sha256).Length -ne 32){throw 'bad digest'}
    }
    $pids=@($rows.pid|Select-Object -Unique)
    $hosts=@($rows|Where-Object seat -eq '0'|Select-Object -ExpandProperty pid -Unique)
    if($hosts.Count -ne 2 -or $pids.Count -ne $n+1){throw 'missing host restart or clients'}
    $offers=@($rows|Where-Object operation -eq 'simultaneous-bids')
    if($offers.Count -ne $n -or @($offers|Where-Object offers -eq '1').Count -ne 2 -or ($offers|Measure-Object -Property offers -Sum).Sum -ne 2){throw 'bid visibility'}
    foreach($op in 'skip-denied','loss-before','loss-after-commit','rejoin','ready-repeat','offer-repeat','private-card','two-replays','summary','restart'){
        if(!($rows.operation -contains $op)){throw "No $op"}
    }
    $final=$rows|Select-Object -Last $n
    if(@($final.seat|Select-Object -Unique).Count -ne $n -or @($final|Where-Object day -ne '67').Count -ne 0){throw 'incomplete recovery'}
    Write-Output "PASS $($rows[0].transport), $n managers, $seen host snapshots, $($rows.Count) observations, $($pids.Count) PIDs including replacement host, day $lastDay"
}