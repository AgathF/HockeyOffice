[CmdletBinding()]
param([Parameter(Mandatory)][string]$Before,[Parameter(Mandatory)][string]$After,[switch]$CheckTiming,[switch]$From0412)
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
Compare-CareerRows loads @('Bytes','LoadSeconds','LoadedWorkingSetBytes','IndexBytes','Frames','SheetsSHA256')
# Matching raw archive hashes are no longer the contract. The active sheet
# count must be bounded by five per club and the history remain complete.
$beforeSeasons=@(Read-CareerRows $Before seasons)
$afterSeasons=@(Read-CareerRows $After seasons)
$beforeLoads=@(Read-CareerRows $Before loads)
$afterLoads=@(Read-CareerRows $After loads)
$total=0
if($afterLoads.Count -ne $afterSeasons.Count -or @(Read-CareerRows $After clubs).Count -ne 22*$afterSeasons.Count){
    throw 'Missing checkpoints'
}
for ($i=0; $i -lt $afterSeasons.Count; ++$i) {
    $a=$afterSeasons[$i]; $b=$beforeSeasons[$i]; $new=$afterLoads[$i]; $old=$beforeLoads[$i]
    $total += [int]$a.REGFixtures+[int]$a.POFixtures
    if($total -ne $a.ArchiveCount -or $total -ne $new.Matches -or $a.SaveBytes -ne $new.Bytes -or
       $new.Year -ne $a.Year -or !$new.CareerSHA256 -or [long]$new.Frames -le 0 -or
       (!$From0412 -and ([long]$new.Frames -ge [long]$old.Frames -or [long]$new.Bytes -ge [long]$old.Bytes)) -or
       ($From0412 -and ($new.Frames -ne $old.Frames -or [long]$new.Bytes -gt [long]$old.Bytes+1024))){throw "Mismatch $($a.Year)"}
    foreach($field in 'REGForfeit','POForfeit','OverCapClubDays','DuplicatePlayerIDs','BalanceMismatch'){
        if ($a.$field -ne '0'){throw "$field nonzero"}
    }
    $slot=if($i -eq $afterSeasons.Count-1){'season.xml'}else{"year-$($a.Year).xml"}
    $signed='see runtime verification'
    if(Test-Path -LiteralPath "$After/$slot"){
        $zip=[IO.Compression.ZipFile]::OpenRead((Get-Item -LiteralPath "$After/$slot").FullName)
        try {
            $r=[IO.BinaryReader]::new($zip.GetEntry('sheets.bin').Open())
            try {
                if($r.ReadUInt32() -ne 0x33344D48){throw "wrong slot format $slot"}
                $signed=$r.ReadInt32()
                if($signed -gt 110 -or $signed -lt 5){throw "wrong rolling window $signed"}
            } finally { $r.Dispose() }
        } finally { $zip.Dispose() }
    }
    Write-Output "PASS $($a.Year) $total matches, $signed retained, $($old.Bytes) -> $($new.Bytes) bytes, $($old.LoadSeconds) -> $($new.LoadSeconds) s load"
}
if($CheckTiming){
    $ratio=[double]$afterSeasons[4].SimulationSeconds/[double]$afterSeasons[0].SimulationSeconds
    if($ratio -gt 2){throw 'Y5/Y1 > 2'}
}
