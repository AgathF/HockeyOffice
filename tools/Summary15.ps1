#requires -Version 7.2
# Export only club-level comparisons. Do not copy the replay directories.
param([Parameter(Mandatory)][string[]]$Old,[Parameter(Mandatory)][string[]]$New,
      [Parameter(Mandatory)][string]$ExeSha,[string]$Output)
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=Split-Path $PSScriptRoot
if(!$Output){$Output=Join-Path $root "artifacts/summary15-$([guid]::NewGuid())"}
$dir=New-Item -ItemType Directory -Path $Output
$cases=@{}
$cash=[Collections.Generic.List[object]]::new()
function Read-Row($rows,$pattern){
    $matchesFound=@($rows -match $pattern)
    if($matchesFound.Count -ne 1){throw "Missing or duplicate row $pattern"}
    return $matchesFound[0].Split(';')
}
function Amount([long]$value){return [decimal]$value/$scale}
$report=foreach($version in 'RC14','RC15'){
    $runs=if($version -eq 'RC14'){$Old}else{$New}
    $sha=if($version -eq 'RC14'){'2aec0578ff2dadfc208b30ef85dfaa74c1a9fab4b933d27fc256dec78f30ff2a'}else{$ExeSha}
    foreach($run in $runs){
        if((Get-FileHash "$run/bin/HockeyOffice.exe").Hash -ne $sha){throw 'Wrong executable'}
        foreach($item in Get-ChildItem -LiteralPath $run -Directory |Where-Object Name -ne 'bin'){
            $case=$item.Name
            $id,$day,$t=$case.Split('-')
            $rows=Get-Content "$item/report.csv" -Encoding utf8
            $f=Read-Row $rows '^finance;'
            if($f[2] -eq $f[3]){continue}
            $key="$case-$($f[3])"
            $digest=(Get-FileHash "$item/slot.xml").Hash
            if($version -eq 'RC14'){
                if($cases.ContainsKey($key)){throw "Duplicate $key"}
                $cases[$key]=$digest
            }else{
                if($cases[$key] -ne $digest){throw "Input mismatch $key"}
                $cases.Remove($key)
            }
            $start=Read-Row $rows '^depth;start;'
            $end=Read-Row $rows '^depth;end;'
            $games=Read-Row $rows '^games;'
            $net=0
            if(([datetime]$start[3]).AddDays(1).Month -ne ([datetime]$end[3]).AddDays(1).Month){
                $audit=Read-Row $rows "^audit;end;$t;"
                $net=$audit[7]
            }
            $scale=if([int]$t -ge 52){10}else{1}
            $moves=@{}
            foreach($line in ($rows -match '^moves;')){
                $m=$line.Split(';')
                $moves[$m[2]]=[int]$m[3]
            }
            $played=foreach($line in ($rows -match '^match;')){
                $m=$line.Split(';')
                "$($m[1]) $($m[3]) $($m[6]):$($m[7]) $($m[10])+$($m[11]) $($m[12]):$($m[13])"
            }
            [pscustomobject]@{
                id=$id;slot=$t;version=$version;start=$start[3];end=$end[3]
                ownStart=$start[4];availableStart=$start[5];injured=$start[7];reserve=$start[8];expiring=$start[9]
                expired=[int]$moves['истечение'];renewed=[int]$moves['продление'];calls=[int]$moves['вызов']
                relief=[int]$moves['подмена'];ownEnd=$end[4]
                availableAfterDay=if($rows -match '^reserve;'){$end[5]}
                gamesVHL=$games[1];technicalVHL=$games[2];matches=($played -join ' | ')
                currency=if($scale -eq 1){'RUB'}else{'USD'}
                annualStart=Amount $start[13];annualEnd=Amount $end[13]
                cashStart=Amount $f[4];cashEnd=Amount $f[5];inflow=Amount $f[6];outflow=Amount $f[7]
                debtStart=Amount $f[8];debtEnd=Amount $f[9];accrued=Amount $f[10];due=Amount $f[11]
                oldPaid=Amount $f[12];currentPaid=Amount $f[13];lateDays=$f[14];longest=$f[15]
                interest=Amount $f[16];aid=Amount $f[17];loan=Amount $f[18];leagueNet=Amount $net
                reloads=@($rows -match '^roundtrip;\d+;PASS').Count
            }
            if($day -ne 1456){continue}
            $teams=if($id -eq 'K3'){0,6,8,11,13,16,19,44,50}elseif($id -eq 'V2'){56,81}
            foreach($team in $teams){
                $b=Read-Row $rows "^audit;start;$team;"
                $a=Read-Row $rows "^audit;end;$team;"
                if([long]$b[4]+[long]$a[15]-[long]$a[16] -ne [long]$a[4] -or
                   [long]$b[5]+[long]$a[14]-[long]$a[9]-[long]$a[10] -ne [long]$a[5]){throw "Balance $case $team"}
                $cash.Add([pscustomobject]@{
                    id=$id;slot=$team;version=$version;start=$start[3];end=$end[3]
                    currency=if($scale -eq 1){'RUB'}else{'USD'}
                    cashStart=Amount $b[4];cashEnd=Amount $a[4];inflow=Amount $a[15];outflow=Amount $a[16]
                    debtStart=Amount $b[5];debtEnd=Amount $a[5];due=Amount $a[14];oldPaid=Amount $a[9];currentPaid=Amount $a[10]
                    annualWages=Amount $a[6];bought=$a[8];leagueNet=Amount $a[7]
                    dueYTD=Amount $a[11];oldPaidYTD=Amount $a[12];currentPaidYTD=Amount $a[13]
                })
            }
        }
    }
}
if($cases.Count -gt 0 -or !$report.Count){throw 'Unpaired replays'}
$report|Sort-Object id,start,end,slot,version |Export-Csv "$dir/RC15-Replays.csv" -NoTypeInformation
$cash|Sort-Object id,slot,version |Export-Csv "$dir/RC15-Cash.csv" -NoTypeInformation
Write-Output $dir.FullName
