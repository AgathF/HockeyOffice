#requires -Version 7.2
# Local inputs only. Run HockeyOffice.DateAudit21 against the original dates first.
param([Parameter(Mandatory)][string]$G3,[Parameter(Mandatory)][string]$Nhl)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if((Get-FileHash -LiteralPath $G3).Hash -ne '8B2AC808888C1B7966622C6C4FF0A994934AC3CC9DF7B6EDC4632CC2FB4D5FAB'){throw 'G3 snapshot'}
if((Get-FileHash -LiteralPath $Nhl).Hash -ne '3A49CE821F16A807795471BC2324F28C246FFD051FEF6DE224CC7E325CBE197D'){throw 'NHL opening snapshot'}
$nhlIds=@{}
foreach($row in Import-Csv -LiteralPath $Nhl -Delimiter ';'){$nhlIds.Add("nhl"+$row.nhl_id,$row)}
$g3Ids=@{}
foreach($row in Import-Csv -LiteralPath $G3){$g3Ids.Add($row.player_id,$row)}
$culture=[Globalization.CultureInfo]::InvariantCulture
$found=[Collections.Generic.SortedDictionary[string,string]]::new([StringComparer]::Ordinal)
$overlap=0
$league=0
foreach($person in Import-Csv "$root/artifacts/people21.csv" -Delimiter ';'){
    if($person.type -ne 'absent'){continue}
    $id=$person.id
    $n=$nhlIds[$person.rating]
    $g=$g3Ids[$id]
    if($id.StartsWith('nhl:')){
        if(!$n -or "nhl:$($n.nhl_id)" -cne $id){throw "Missing NHL ID $id"}
        $league++
    }elseif(!$g){throw "Missing G3 ID $id"}
    $date=$null
    if($n){
        if($n.name_ru -cne $person.name){throw "NHL name $id"}
        $date=[datetime]::ParseExact($n.birth_date,'yyyy-MM-dd',$culture)
    }
    if($g){
        if($g.name -cne $person.name){throw "G3 name $id"}
        $second=[datetime]::ParseExact($g.birth_source_raw,'dd.MM.yyyy',$culture)
        if($date){
            if($date -ne $second){throw "Source disagreement $id"}
            $overlap++
        }
        $date=$second
    }
    $ymd=$date.ToString('yyyyMMdd',$culture)
    # MHL 43933. Preserve the seasonal year used by the game for eligibility.
    if($date.Year -ne [int]$person.year -and !($id -ceq 'sim100254' -and $ymd -eq '20061223' -and $person.year -eq '2007')){
        throw "Check year $id"
    }
    $found.Add($id,"$id;$($person.year);$ymd")
}
if($found.Count -ne 589 -or $overlap -ne 18 -or $league -ne 566){throw 'Unexpected opening cohort'}
$path="$root/artifacts/Birth21.csv"
$lines=@('id;seasonYear;yyyyMMdd')+@($found.Values)
[IO.File]::WriteAllLines($path,[string[]]$lines,[Text.UTF8Encoding]::new($false))
"PASS $($found.Count) dates, $league NHL ids, $overlap cross-checks"
(Get-FileHash $path).Hash
