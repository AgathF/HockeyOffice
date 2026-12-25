#requires -Version 7.2
param([Parameter(Mandatory)][string]$Root,[Parameter(Mandatory)][string]$Tables)
$ErrorActionPreference='Stop'
$seals=Import-Csv "$Tables/seals.csv"
foreach($game in Import-Csv "$Tables/gateReview.csv" | Where-Object {$_.league -eq 'ВХЛ' -and $_.flag -eq '0'}){
    $id=$game.id
    $day=([datetime]::ParseExact($game.date,'yyyy-MM-dd',[cultureinfo]::InvariantCulture)-[datetime]::new(2026,8,1)).Days
    $through=$seals | Where-Object {$_.id -eq $id -and [int]$_.day -ge $day} | Select-Object -First 1
    if(!$through){throw "Missing checkpoint for $id $day"}
    $folder="$Root/gate-$id-$($day)b"
    if(Test-Path "$folder/receipt.json"){
        $receipt=Get-Content "$folder/receipt.json" -Raw | ConvertFrom-Json
        if($receipt.id -ne $id -or $receipt.target -ne $day -or (Get-FileHash "$folder/result.csv").Hash -ne $receipt.result -or
            (Get-FileHash "$folder/slot.xml").Hash -ne $receipt.opening){throw 'Evidence'}
        continue
    }
    & "$PSScriptRoot/GateCopy.ps1" -Series "$Root/candidate17" -Out $folder -Id $id -Day $day -Slot $game.slot -Through $through.day
}
