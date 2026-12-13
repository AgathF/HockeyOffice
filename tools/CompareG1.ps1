[CmdletBinding()]
param([Parameter(Mandatory)][string]$Before,[Parameter(Mandatory)][string]$After,[switch]$Acceptance)
$ErrorActionPreference='Stop'
function Read-CareerRows([string]$Dir,[string]$Table) {
    Import-Csv -Encoding UTF8 -LiteralPath "$Dir/$Table.csv" -Delimiter ';'
}
function Compare-CareerRows([string]$Table,[string[]]$Excluded) {
    $left=@(Read-CareerRows $Before $Table)
    $right=@(Read-CareerRows $After $Table)
    if(!$left.Count -or $left.Count -ne $right.Count){throw "$Table row count differs or is zero"}
    $names=@($left[0].PSObject.Properties.Name | Where-Object {$_ -notin $Excluded})
    $other=@($right[0].PSObject.Properties.Name | Where-Object {$_ -notin $Excluded})
    if(($names -join ';') -cne ($other -join ';')){throw "$Table schema differs"}
    for($i=0;$i -lt $left.Count;$i++){
        foreach($key in $names){
            if($left[$i].$key -cne $right[$i].$key){throw "$Table row $i $key differs"}
        }
    }
    Write-Output "PASS $Table $($left.Count) rows x $($names.Count) columns"
}
$hardware='PreReviewWallSeconds SimulationSeconds DayMeanMs MsPerKHLMatch DayMedianMs DayP95Ms AugustMs GC0 GC2 WorkingSetBytes PeakWorkingSetBytes SaveSeconds SaveBytes WallSeconds CumulativeSeconds' -split ' '
Compare-CareerRows seasons $hardware
Compare-CareerRows clubs @()
Compare-CareerRows loads @('Bytes','LoadSeconds','LoadedWorkingSetBytes','IndexBytes')
Compare-CareerRows replays @('DetailsMs','FramesMs')
$seasons=@(Read-CareerRows $After seasons)
$loads=@(Read-CareerRows $After loads)
if($loads.Count -ne $seasons.Count -or @(Read-CareerRows $After replays).Count -ne 3*$loads.Count -or
   @(Read-CareerRows $After clubs).Count -ne 22*$seasons.Count){throw 'Incomplete evidence'}
$sum=0
for($i=0;$i -lt $seasons.Count;$i++){
    $s=$seasons[$i]
    $sum+=[int]$s.REGFixtures+[int]$s.POFixtures
    if($sum -ne $s.ArchiveCount -or $sum -ne $loads[$i].Matches -or $s.Year -ne $loads[$i].Year -or
       $s.SaveBytes -ne $loads[$i].Bytes -or $s.Clubs -ne 22 -or $s.REGFixtures -ne 748 -or !$s.Cup){
        throw "Calendar/archive mismatch $($s.Year)"
    }
}
if($Acceptance){
    if($seasons.Count -ne 5 -or $sum -ne 4147 -or $loads[4].Frames -ne 3031500){throw 'Wrong SKA control'}
    foreach($row in $seasons){
        if($row.Seed -ne '42191' -or $row.ManagedClub -ne '0' -or $row.DelegateDepth -ne 'True'){throw 'Wrong configuration'}
        foreach($field in 'REGForfeit','POForfeit','OverCapClubDays','DuplicatePlayerIDs','BalanceMismatch'){
            if($row.$field -ne '0'){throw "$field nonzero"}
        }
    }
    $original=@(Read-CareerRows $Before seasons)
    $ratio=[double]$seasons[4].SimulationSeconds/[double]$seasons[0].SimulationSeconds
    $saving=1-[double]$seasons[4].SimulationSeconds/[double]$original[4].SimulationSeconds
    if($ratio -gt 2 -or $saving -lt .30){throw "Performance targets missed. ratio=$ratio saving=$saving"}
    Write-Output ("PASS time reduction {0:F2}% Y5/Y1 {1:F3}" -f ($saving*100),$ratio)
}
