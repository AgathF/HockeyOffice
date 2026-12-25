#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[Parameter(Mandatory)][string]$Out)
# Read only three fragments from the verified format 6 container. Never export player IDs or medical records.
$ErrorActionPreference='Stop'
function Read-CareerSection([string]$id,[int]$day,[string[]]$sections){
    $place=Get-Item "$Series/careers/$id/segment-*/day-$('{0:d5}' -f $day)"
    if(@($place).Count -ne 1 -or (Get-FileHash "$($place.FullName)/seal").Hash -ne $confirmed.seal){throw 'Seal'}
    $src="$($place.FullName)/slot.xml"
    if((Get-FileHash $src).Hash -ne (Get-Content "$($place.FullName)/seal" -Raw).Split(';')[6]){throw 'SHA'}
    $z=[IO.Compression.ZipFile]::OpenRead($src)
    try{
        $reader=[IO.StreamReader]::new($z.GetEntry('career.xml').Open())
        $s=$reader.ReadToEnd()
        foreach($k in $sections){
            $i=$s.IndexOf("<$k>",[System.StringComparison]::Ordinal)
            $j=$s.IndexOf("</$k>",$i,[System.StringComparison]::Ordinal)
            if($i -lt 0 -or $j -lt $i){throw $k}
            $doc=[xml]::new()
            $doc.XmlResolver=$null
            $doc.LoadXml($s.Substring($i,$j-$i+$k.Length+3))
            $doc.DocumentElement
        }
    }finally{$reader.Dispose();$z.Dispose()}
}

$seals=Import-Csv "$Out/seals.csv"
$summary=foreach($x in @(@('V3',180,11),@('V3',210,11),@('V3',240,11),@('K3',240,83),@('K3',270,83),
    @('N2',0,12),@('N2',147,12),@('N2',177,12),@('N2',207,12))){
    $id,$day,$t=$x
    $confirmed=$seals | Where-Object {$_.id -eq $id -and [int]$_.day -eq $day}
    if(@($confirmed).Count -ne 1){throw 'Missing checkpoint'}
    $sections=if($day -eq 0){@('Players','Farm')}else{@('Players','Farm','Injuries')}
    $f=Read-CareerSection $id $day $sections
    $query='Player[Team='+$t+' and Position="Вратарь"]'
    $main=$f[0].SelectNodes($query)
    $farm=$f[1].SelectNodes($query)
    $injuries=foreach($player in $main){
        if($day -gt 0){$f[2].SelectNodes('Injury[PlayerId="'+$player.Id+'" and Day>140]')}
    }
    $spans=$injuries | Sort-Object -Property @{Expression={[int]$_.Day}} | ForEach-Object {$_.Day+'-'+$_.ReturnDay}
    [pscustomobject]@{
        id=$id;slot=$t;day=$day;date=$confirmed.date;main=$main.Count;farm=$farm.Count
        availableByReturn=@($main | Where-Object {[int]$_.ReturnDay -le $day}).Count
        intervalsSinceDay141=$spans -join '|';seal=$confirmed.seal
    }
}
$summary | Export-Csv "$Out/keepers.csv" -NoTypeInformation -Encoding utf8BOM
$summary | Format-Table id,slot,day,main,farm,availableByReturn,intervalsSinceDay141
