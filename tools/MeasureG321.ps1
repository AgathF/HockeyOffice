[CmdletBinding()]
param([string]$Data=(Join-Path $PSScriptRoot '..\docs\G321'),[string]$Output)
$ErrorActionPreference='Stop'
if(!$Output){$Output=Join-Path $Data 'summary.csv'}
$culture=[Globalization.CultureInfo]::InvariantCulture
$columns=@('goals','shots','saves','penaltyMin','draws','stops','offside','icing','OT','series','attempts','conversions','penaltyShots','clock','frames','ms','packedBytes')
$lines=[Collections.Generic.List[string]]::new()
$lines.Add('version;stage;n;metric;sum;mean;median;p95')
function Add-Measure321([string]$version,[string]$stage,[string]$metric,[double[]]$values){
    $n=$values.Count
    if(!$n){throw 'Empty sample'}
    [Array]::Sort($values)
    $sum=($values|Measure-Object -Sum).Sum
    $mid=($values[[int][Math]::Floor(($n-1)/2)]+$values[[int][Math]::Floor($n/2)])/2
    $p95=$values[[int][Math]::Ceiling(.95*$n)-1]
    $lines.Add([string]::Format($culture,'{0};{1};{2};{3};{4:0.###};{5:0.#####};{6:0.###};{7:0.###}',[object[]]@($version,$stage,$n,$metric,$sum,($sum/$n),$mid,$p95)))
}
$baseline=Import-Csv -Encoding UTF8 -Delimiter ';' (Join-Path $Data 'before.csv')
$final=Import-Csv -Encoding UTF8 -Delimiter ';' (Join-Path $Data 'after.csv')
if($baseline.Count -ne 240 -or $final.Count -ne $baseline.Count){throw 'Unpaired sample'}
for($i=0;$i -lt $final.Count;$i++){
    foreach($key in 'seed','stage','home','away'){if($baseline[$i].$key -ne $final[$i].$key){throw "Unmatched $key $i"}}
    $r=$final[$i]
    if([int]$r.frames*5 -ne [int]$r.clock -or [int]$r.goals+[int]$r.saves -ne [int]$r.shots -or
       ($r.stage -eq 2 -and $r.series -eq 1)){throw "Totals $i"}
}
foreach($version in 'before','after'){
    $dataSet=if($version -eq 'before'){$baseline}else{$final}
    foreach($stage in 'all','1','2'){
        $set=@($dataSet|Where-Object {$stage -eq 'all' -or $_.stage -eq $stage})
        foreach($key in $columns){
            if($version -eq 'before' -and $key -in 'stops','offside','icing','penaltyShots'){continue}
            Add-Measure321 $version $stage $key @($set|ForEach-Object {[double]::Parse($_.$key,$culture)})
        }
        Add-Measure321 $version $stage finalGoals @($set|ForEach-Object {[int]$_.goals+[int]$_.series})
    }
}
$scores=Import-Csv -Encoding UTF8 -Delimiter ';' (Join-Path $PSScriptRoot '..\LeagueScores_2026-12-06.csv')
Add-Measure321 'KHL' '1' 'finalGoals' @($scores|ForEach-Object {[int]$_.homeFinal+[int]$_.awayFinal})
Add-Measure321 'KHL' '1' 'OT' @($scores|ForEach-Object {[int]($_.finish -ne '60')})
Add-Measure321 'KHL' '1' 'series' @($scores|ForEach-Object {[int]($_.finish -eq [string][char]0x411)})
[IO.File]::WriteAllText([IO.Path]::GetFullPath($Output),($lines -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
Write-Host "PASS matched inputs, totals and distribution summary $Output"
