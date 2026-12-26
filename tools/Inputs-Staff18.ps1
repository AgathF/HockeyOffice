#requires -Version 7.2
param([Parameter(Mandatory)][string]$Four,[Parameter(Mandatory)][string]$Local,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$root=(New-Item -ItemType Directory -Path $Out -Force).FullName
$table=Import-Csv "$Four/seals.csv"
function Test-Staff18File([string]$Path,[string]$Expected) {
    if((Get-FileHash -LiteralPath $Path).Hash -ne $Expected){throw "Hash mismatch $Path"}
}
function Copy-Staff18Slot($Id,$Day,[string]$StopPath='') {
    $row=@($table.Where({$_.id -eq $Id -and [int]$_.day -eq $Day}))
    if($row.Count -ne 1 -or $row[0].stateAreas -ne 11){throw "Unknown point $Id $Day"}
    $folder=if($StopPath){$StopPath}else{"$Local/candidate17/careers/$Id/segment-00001/day-{0:00000}" -f [int]$Day}
    Test-Staff18File "$folder/seal" $row[0].seal
    $seal=(Get-Content "$folder/seal" -Raw).Trim().Split(';')
    if($seal[4] -ne $Day -or $seal[8] -ne $row[0].slotBytes){throw 'Invalid seal'}
    Test-Staff18File "$folder/rows.csv" $seal[7]
    $file="$root/$Id-$Day.xml"
    if($StopPath){
        $r=Get-Content "$folder/receipt.json" -Raw | ConvertFrom-Json
        $expected=Import-Csv "$Four/stops.csv" | Where-Object id -eq $Id
        if($r.id -ne $Id -or $r.seal -ne $row[0].seal -or $r.opening -ne $seal[6] -or $r.opening -ne $expected.input -or $r.result -ne $expected.proof){throw "Invalid receipt $Id"}
        Test-Staff18File "$folder/result.csv" $r.result
        $file="$root/stop-$Id.xml"
    }
    if(!(Test-Path $file)){Copy-Item -LiteralPath "$folder/slot.xml" -Destination $file}
    Test-Staff18File $file $seal[6]
}
foreach($entry in (Import-Csv "$Four/stops.csv")){Copy-Staff18Slot $entry.id $entry.lastDay "$Local/stops/$($entry.id)"}
$cases=@('N2 0 12 0','K1 851 16 2','V2 851 11 2','K1 851 39 1','K2 485 75 1','K2 240 2 19',
    'K1 725 16 6','V2 725 11 6','K1 725 39 6','K1 730 16 2','V2 730 11 2','K2 364 75 2','K1 730 39 2','K1 821 16 2','V2 821 11 2','K2 455 75 2','K1 821 39 2','K1 1216 11 0')
foreach($case in $cases){$id,$day,$unused=$case.Split(' '); Copy-Staff18Slot $id $day}
$cases | Set-Content "$root/cases.txt" -Encoding ascii
$slumps=Import-Csv "$Four/slumps.csv" | Where-Object { [int]$_.losses -ge 10 -and $_.human -eq '0' -and $_.duringRun -eq '0' -and $_.outstanding -eq '0' -and $_.closed -eq '0'}
if($slumps.Count -ne 33){throw 'Wrong acceptance revision'}
$points=foreach($s in $slumps){
    $point=$table.Where({$_.id -eq $s.id -and $_.date -le $s.to}) | Sort-Object date | Select-Object -Last 1
    Copy-Staff18Slot $s.id $point.day
    "$($s.id) $($point.day) $($s.slot) 0 $($s.from) $($s.to)"
}
$points | Set-Content "$root/slumps.txt" -Encoding ascii
"PASS $($points.Count) slump probes, $($cases.Count) controls, 3 receipts, $((Get-ChildItem "$root/*.xml").Count) copies"
