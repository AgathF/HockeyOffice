[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive, [Parameter(Mandatory)][string]$Report, [string]$Run="cases18")
$ErrorActionPreference='Stop'
if ($Run -notmatch '^[a-zA-Z0-9_-]+$') { throw 'Use a new run name' }
$root=New-Item -ItemType Directory -Path "$PSScriptRoot/../artifacts/$Run"
$index=Import-Csv "$Report/four/seals.csv"
$points=@{V3=0,150,180,210;N1=998,1028,1058,1088,1095,1096,1126,1153;N2=0,147,177;K3=60,90,150,210,240,515,545,575,1216;K2=485,515;K1=60,90}
function Assert-Digest($File,$Value) {
    if((Get-FileHash -LiteralPath $File).Hash -ne $Value){throw "Invalid digest $File"}
}
foreach($id in $points.Keys) {
    $career="$Archive/candidate17/careers/$id"
    $conf=(Get-Content "$career/run.json" -Raw | ConvertFrom-Json).conf
    $segment="$career/segment-00001"
    $meta=Get-Content "$segment/segment.json" -Raw | ConvertFrom-Json
    if($conf.plan.id -ne $id -or $conf.pin.game -ne '45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0' -or $conf.pin.finance -ne 'CF1'){throw "Mismatch $id"}
    foreach($day in $points[$id]){
        $folder="$segment/day-{0:D5}" -f $day
        $row=@($index | Where-Object { $_.id -eq $id -and [int]$_.day -eq $day })
        if($row.Count -ne 1){throw "No unique seal for $id $day"}
        Assert-Digest "$folder/seal" $row[0].seal
        $fields=(Get-Content "$folder/seal") -split ';'
        if($fields[1] -ne $meta.identity -or $fields[4] -ne "$day" -or $fields[8] -ne $row[0].slotBytes){throw "Wrong segment $folder"}
        Assert-Digest "$folder/rows.csv" $fields[7]
        Assert-Digest "$folder/slot.xml" $fields[6]
        $path="$root/$id-$day.xml"
        Copy-Item -LiteralPath "$folder/slot.xml" -Destination $path
        Assert-Digest $path $fields[6]
    }
    "Verified $id $($points[$id].Count)"
}
foreach($id in 'K2','V1','V3'){
    $folder="$Archive/stops/$id"
    $receipt=Get-Content "$folder/receipt.json" -Raw | ConvertFrom-Json
    if($receipt.id -ne $id){throw $id}
    Assert-Digest "$folder/result.csv" $receipt.result
    Assert-Digest "$folder/seal" $receipt.seal
    $fields=(Get-Content "$folder/seal") -split ';'
    Assert-Digest "$folder/rows.csv" $fields[7]
    Assert-Digest "$folder/slot.xml" $fields[6]
    "Verified stop $id $($receipt.from)"
}
