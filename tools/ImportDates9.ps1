#requires -Version 7.2
# Optional host data, reconstructed only from the verified G3 census.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$People)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$hash='8659981DE7BED99A6E74826F5AF9DEF1E18AE01501832B7CEED1CEDB70E6A7C2'
if((Get-FileHash -LiteralPath $People).Hash -ne $hash){throw 'Ожидается исходная таблица people.csv проверенного пакета G3.'}

function Get-G9Identity($person) {
    $name=($person.name.ToLowerInvariant().Replace('ё','е') -replace '\(\d{4}\)','' -replace '\s+\p{L}\.','').Trim()
    return "$name|$($person.birth_source_raw)|$($person.game_position)"
}

$source=@{}
foreach($r in Import-Csv -Encoding utf8 -LiteralPath (Join-Path $root 'YouthFull.csv') -Delimiter ';'){
    $source.Add($r.id,$r)
}
$rows=Import-Csv -Encoding utf8 -LiteralPath $People
$adults=@{}
foreach($p in $rows){
    if($p.league -in 'KHL','VHL'){
        $key=Get-G9Identity $p
        $adults[$key]=1+$adults[$key]
    }
}
$positions=@{'Вратарь'='G';'Защитник'='D';'Нападающий'='F'}
$lines=[Collections.Generic.List[string]]::new()
$lines.Add('G9.1;MHL;1')
$seen=@{}
$duplicates=0
foreach($p in $rows){
    if($p.league -ne 'MHL'){continue}
    $r=$source[$p.player_id]
    $date=[DateTime]::ParseExact($p.birth_source_raw,'dd.MM.yyyy',[Globalization.CultureInfo]::InvariantCulture)
    if(!$r -or $p.player_id -cnotmatch '^mhl[0-9]+$' -or $r.id -cne $p.player_id -or
       $p.name -cne $r.name -or $p.club_id -ne $r.mhl -or $p.birth_year_game -ne $r.birth -or
       $positions[$r.position] -ne $p.game_position -or $date.Year -ne [int]$r.birth){
        throw 'Несовпадение анкеты МХЛ с исходным составом.'
    }
    $seen.Add($p.player_id,$true)
    $duplicate=[int]($adults[(Get-G9Identity $p)] -eq 1)
    $duplicates+=$duplicate
    $lines.Add(('{0};{1};{2}' -f $r.id,$date.ToString('yyyyMMdd',[Globalization.CultureInfo]::InvariantCulture),$duplicate))
}
if($seen.Count -ne 1044 -or $duplicates -ne 4){throw 'Непредвиденное изменение числа совпадений МХЛ.'}
$dir=[IO.Directory]::CreateDirectory((Join-Path $root 'artifacts')).FullName
$file=Join-Path $dir 'Birth9.csv'
$bytes=[Text.Encoding]::UTF8.GetBytes(($lines -join [char]10)+[char]10)
if(Test-Path -LiteralPath $file){
    if((Get-FileHash -LiteralPath $file).Hash -ne [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))){
        throw 'Найден другой Birth9.csv. Проверьте копию перед заменой.'
    }
} else {
    $out=[IO.File]::Open($file,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
    try{$out.Write($bytes,0,$bytes.Length)} finally{$out.Dispose()}
}
Write-Output "G9.1 MHL $($seen.Count) · senior aliases $duplicates · $((Get-FileHash -LiteralPath $file).Hash)"
