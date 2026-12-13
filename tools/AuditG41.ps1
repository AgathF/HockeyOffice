# Read aggregate data only. No game, save or external service is needed.
param([string]$Research, [string]$Folder="$PSScriptRoot/../docs/G41")
$ErrorActionPreference='Stop'
if ($Research) {
    [void](New-Item -ItemType Directory -Force $Folder)
    foreach ($pair in @(@("ska-month.csv",61),@("floor-audit.csv",6))) {
        $rows=Get-Content -LiteralPath (Join-Path $Research $pair[0]) -TotalCount $pair[1]
        [IO.File]::WriteAllText([IO.Path]::GetFullPath((Join-Path $Folder $pair[0])),($rows -join [char]10)+[char]10)
    }
}
$months=Import-Csv "$Folder/ska-month.csv"
$checks=Import-Csv "$Folder/floor-audit.csv"
if ($months.Count -ne 60 -or $checks.Count -ne 5) {throw 'Expected five August to July seasons'}
[long]$balance=340000000
[long]$flow=0
$legacy=0
$first=$null
$monthly=@{}
for($i=0;$i -lt 60;$i++) {
    $row=$months[$i]
    $date=[datetime]::new(2026,8,1).AddMonths($i).ToString('yyyy-MM')
    $net=0L
    foreach($key in $row.PSObject.Properties.Name) {
        if ($key -in 'month','Opening','Closing','Net') { continue }
        $amount=[long]$row.$key
        $monthly[$key]+=$amount
        if($key -in 'Founder','Region','League','Events','Passes','DebtFlow','Tickets','Food','Drinks','Merch','Parking','Partners','Other') {$net+=$amount}
        else {$net-=$amount}
    }
    if ($row.month -ne $date -or $balance -ne [long]$row.Opening -or $net -ne [long]$row.Net) {throw $date}
    $balance+=$net
    $flow+=$net
    if ($balance -ne [long]$row.Closing) {throw $date}
    if ($balance -lt 0 -and !$first) { $first=$date }
    if ($i%12 -eq 11) {
        $check=$checks[[int][Math]::Floor($i/12)]
        if([int]$check.Year -ne 2026+[Math]::Floor($i/12) -or [decimal]$check.interim_threshold_mln -ne .90*[int]$check.FloorM -or $check.official_breaches -ne 'unknown') {throw 'Incorrect threshold or unsupported claim'}
        $legacy+=[int]$check.BelowFloorClubDays
        Write-Output "$date  $balance"
    }
}
if ($balance -ne -115789686 -or $legacy -ne 310 -or $first -ne '2030-06') {throw 'Unexpected baseline'}
Write-Output "Pass. Net $flow, first negative month $first, legacy club days $legacy"
$monthly.GetEnumerator() | Sort-Object Name | ForEach-Object {Write-Output "$($_.Name)  $($_.Value)"}
