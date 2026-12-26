#requires -Version 7.2
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive, [Parameter(Mandatory)][string]$Report)
$ErrorActionPreference='Stop'
$start=[datetime]::new(2026,8,1)
$trades=Import-Csv "$Report/four/trades.csv"
$seals=Import-Csv "$Report/four/seals.csv"
$all=foreach($world in ($trades | Group-Object id)){
    $id=$world.Name
    $years=@($world.Group.year | Sort-Object -Unique)
    $until=([datetime]::new([int]$years[-1]+1,8,1)-$start).Days
    $roles=@{}
    $moves=foreach($check in ($seals | Where-Object id -eq $id)){
        $folder="$Archive/candidate17/careers/$id/segment-00001/day-$(([int]$check.day).ToString('D5'))"
        if((Get-FileHash "$folder/seal").Hash -ne $check.seal){throw "seal $id $($check.day)"}
        $hash=((Get-Content "$folder/seal") -split ';')[7]
        if((Get-FileHash "$folder/rows.csv").Hash -ne $hash){throw "rows $id $($check.day)"}
        $rows=[IO.File]::ReadAllText("$folder/rows.csv")
        foreach($row in [regex]::Matches($rows,'(?m)^active;.+')){
            $f=$row.Value.Split(';')
            $roles[$f[4]]=$f[5]
        }
        foreach($row in [regex]::Matches($rows,'(?m)^audit17;\d+;move;\d+;[^;]+;(переход|обмен);.+;(КХЛ;ВХЛ|ВХЛ;КХЛ);')){
            $f=$row.Value.Split(';')
            if([int]$f[3] -lt $until){
                [pscustomobject]@{Team=$id;Day=[int]$f[3];Kind=$f[5];Player=$f[8];Fee=[int]$f[10];From=$f[22]}
            }
        }
    }
    foreach($m in $moves){
        $m | Add-Member -NotePropertyName Role -NotePropertyValue $roles[$m.Player] -PassThru
    }
}
foreach($item in ($all | Group-Object From,Kind)){
    $g=@($item.Group | Where-Object Role -eq 'Вратарь')
    [pscustomobject]@{Flow=$item.Name;Count=$item.Count;Paid=@($item.Group | Where-Object Fee -gt 0).Count
        Goalies=$g.Count;FirstWindow=@($g | Where-Object Day -le 177).Count
        Unknown=@($item.Group | Where-Object { !$_.Role }).Count}
}
