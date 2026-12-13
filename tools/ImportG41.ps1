param([Parameter(Mandatory)] [string]$Research, [string]$Destination = "$PSScriptRoot/../RatesG41.csv")
$ErrorActionPreference = 'Stop'
$root = Join-Path $Research 'Recheck/Pay-142'
$all = Import-Csv "$Research/salaries.csv"
$approved = Import-Csv "$root/G4-Pay-Start.csv"
$review = Import-Csv "$root/G4-Pay-Changes-142.csv"
$types = (Import-Csv "$root/types-diff.csv").player_id
$index = @{}
foreach ($p in $all) {
    if($p.as_of -ne '2026-08-01' -or $p.season -ne '2026/27' -or $index.ContainsKey($p.player_id)){throw $p.player_id}
    $index[$p.player_id]=$p
}
if ($review.Count -ne 142 -or $approved.Count -ne 51) { throw 'Unexpected snapshot' }
$rows = [Collections.Generic.List[string]]::new()
$rows.Add('id;club;endSeason;totalRub;adIncludedRub;through;twoWay;confidence;asPublished;source;farmRub;scope')
function Add-RateG41($p,$yr,$total,$ad,$end,$two,$confidence,$on,$url,$farm,$scope) {
    if (!$on -or $on -ge '2026-08-01' -or !$url -or $url.Contains(';') -or [long]$ad -gt [long]$total -or $total%1000000) { throw $p.player_id }
    $rows.Add((@($p.player_id,$p.club_id,$yr,$total,[int]$ad,$end,[int]$two,$confidence,$on,$url,[long]$farm,$scope) -join ';'))
}
$chosen=@{}
foreach($p in $all.Where({$_.league -eq 'KHL' -and $_.pre_start_candidate_rub})) {
    if ([long]$p.base_rub + [long]$p.ad_rub -ne [long]$p.pre_start_candidate_rub) {throw $p.player_id}
    $chosen.Add($p.player_id,$p)
    Add-RateG41 $p 2027 $p.pre_start_candidate_rub $p.ad_rub $p.contract_end_checked ($p.contract_type_checked -eq 'two-way') $p.confidence $p.base_published_on $p.base_source 0 $p.package_scope
}
foreach ($p in $approved) {
    $id=$p.player_id
    $checked=$review.Where({$_.player_id -ceq $id -and $_.action -eq 'start' -and $_.start_known_rub -eq $p.start_known_rub})
    if($checked.Count -ne 1 -or $index[$id].club_id -ne $p.club_id -or $p.as_of -ne '2026-08-01' -or $p.auto_add_ad -ne 'no' -or $p.auto_add_bonus -ne 'no'){throw $id}
    $chosen.Add($id,$p)
    $scope=if($p.start_total_unsplit_rub){'total'}else{'rate'}
    Add-RateG41 $p 2027 $p.start_known_rub 0 $p.contract_end ($types -contains $id) $p.confidence $p.amount_published_on $p.amount_source 0 $scope
}
if($chosen.Count -ne 64) {throw 'Expected 64 dated candidates'}
$rates=Import-Csv "$Research/additional-rates.csv" | Where-Object { $_.published_on -and $_.published_on -lt '2026-08-01' -and $_.confidence -ne 'low' -and $_.post_start -eq 'False' -and $chosen.ContainsKey($_.player_id) }
foreach ($p in $rates) {
    $year=[int]$p.season.Substring(0,4)+1
    if($p.rate_league -eq 'VHL'){
        for ($i=1;$i -lt $rows.Count;$i++){
            $q=$rows[$i].Split(';')
            if($q[0] -ceq $p.player_id -and $q[2] -eq $year){$q[10]=$p.rate_rub;$rows[$i]=$q -join ';'}
        }
    } else {
        Add-RateG41 $p $year ([long]$p.rate_rub+[long]$p.ad_rub) $p.ad_rub '' $false $p.confidence $p.published_on $p.source 0 'schedule'
    }
}
# A public term may be usable even where the money was withheld.
foreach($p in $review.Where({$_.action -ne 'start' -and ($_.type_mismatch -eq 'yes' -or $_.end_mismatch -eq 'yes')})){
    if (!$p.event_published_on -or $p.event_published_on -ge '2026-08-01' -or !$p.contract_end){ continue }
    Add-RateG41 $p 2027 '' 0 $p.contract_end ($p.contract_event -eq 'two_way') $p.event_source_kind $p.event_published_on $p.event_source 0 'terms_only'
}
[IO.File]::WriteAllText([IO.Path]::GetFullPath($Destination),($rows -join [char]10)+[char]10)
