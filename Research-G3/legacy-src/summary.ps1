param(
    [string]$InputCsv = (Join-Path $PSScriptRoot 'order-effects.csv'),
    [string]$OutputCsv = (Join-Path $PSScriptRoot 'order-summary.csv')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$inputRows=Import-Csv -Encoding utf8 -LiteralPath $InputCsv
$baseline=@{}
foreach ($r in $inputRows){if($r.variant -eq 'base'){$baseline.Add($r.seed,$r)}}
$inv = [Globalization.CultureInfo]::InvariantCulture
function Format-Number([double]$n){$n.ToString('F6',$inv)}
$output=@(
    foreach ($variant in 'wing_swap','defence_swap'){
        $rows=@($inputRows|Where-Object variant -eq $variant)
        if ($rows.Count -ne $baseline.Count){throw 'Incomplete pairs'}
        foreach ($metric in 'pregame_rate','regulation_shots_nonempty','regulation_cross_nonempty','regulation_sim_xg_nonempty','draws_all','won_all','home_score_final','away_score_final'){
            $delta = [System.Collections.Generic.List[double]]::new()
            $before=0.0; $after=0.0; $absolute=0.0; $neq=0
            $pairSums=@{}
            foreach ($r in $rows){
                $b=$baseline[$r.seed]
                if ($b.home -cne $r.home -or $b.away -cne $r.away) {throw 'Clubs mismatch'}
                $x=[double]$b.$metric; $y=[double]$r.$metric
                $before+=$x; $after+=$y; $d=$y-$x
                $delta.Add($d);$absolute+=[math]::Abs($d)
                if ($x -ne $y) {$neq++}
                if (!$pairSums.ContainsKey($r.home)) {$pairSums[$r.home]=0.0}
                $pairSums[$r.home]+=$d
            }
            $n=$rows.Count
            [pscustomobject][ordered]@{
                variant=$variant; metric=$metric; n=$n;
                baseline_mean=Format-Number ($before/$n); modified_mean=Format-Number ($after/$n);
                paired_mean_delta=Format-Number (($after-$before)/$n); mean_absolute_delta=Format-Number ($absolute/$n);
                unequal=$neq; positive_mean_clubs=@($pairSums.Values|Where-Object {$_ -gt 0}).Count;
                negative_mean_clubs=@($pairSums.Values|Where-Object {$_ -lt 0}).Count
            }
        }
    }
)
$output| Export-Csv -Encoding utf8 -NoTypeInformation -LiteralPath $OutputCsv

