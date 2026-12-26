#requires -Version 7.2
# Optional independent check. Only public numeric NHL IDs are sent to the league.
# Use the local ID/date receipt to recheck the import without repeating requests.
param([switch]$Online)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$receipt=Join-Path $root 'artifacts/nhl21-checked.csv'
$dates=@{}
foreach($row in Import-Csv "$root/artifacts/Birth21.csv" -Delimiter ';'){$dates.Add($row.id,$row.yyyyMMdd)}
if($dates.Count -ne 589){throw 'Expected the complete supplement'}
$persons=Import-Csv "$root/artifacts/people21.csv" -Delimiter ';'|Where-Object {$_.type -eq 'absent' -and $_.rating -cmatch '^nhl[0-9]+$'}
if($persons.Count -ne 584){throw 'Check the opening population'}
$known=@{}
if($Online){
    foreach($person in $persons){
        $id=$person.rating.Substring(3)
        $record=$null
        for($attempt=0;$attempt -lt 2;$attempt++){
            try{
                $record=Invoke-RestMethod -Uri "https://api-web.nhle.com/v1/player/$id/landing" -TimeoutSec 12
                break
            }catch{
                if($_.Exception.Response -or $attempt -eq 1){throw}
                Start-Sleep -Seconds 2
            }
        }
        if($record.playerId -ne $id -or !$record.birthDate){throw "Missing or ambiguous profile $id"}
        $known.Add($id,($record.birthDate -replace '-',''))
        Start-Sleep -Milliseconds 375
    }
    $known.GetEnumerator()|Sort-Object Key|ForEach-Object {"$($_.Key);$($_.Value)"}|Set-Content -LiteralPath $receipt -Encoding ascii
}else{
    foreach($line in Get-Content -LiteralPath $receipt){
        $id,$date=$line.Split(';')
        $known.Add($id,$date)
    }
}
foreach($p in $persons){
    $id=$p.rating.Substring(3)
    if(!$known.ContainsKey($id) -or $known[$id] -ne $dates[$p.id]){throw "Check NHL profile $id"}
    $dates.Remove($p.id)
}
if(($dates.Keys|Sort-Object) -join ',' -ne 'free-kruch,free-verba,sim100041,sim100254,sim100386'){throw 'Review the MHL cross-check'}
'PASS 584 NHL dates. Five league profiles are linked in docs/RC25.md.'
