param(
    [string]$SourceRoot = 'F:\KHL\HockeyOffice-Rolling',
    [string]$LegacyCsv = (Join-Path (Split-Path -Parent $PSScriptRoot) 'legacy.csv'),
    [string]$OutputCsv = (Join-Path $PSScriptRoot 'exclusions.csv')
)
# Run from PowerShell 7. A loader decision alone does not establish identity.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
function Read-GameTable([string]$Name){Import-Csv -Encoding utf8 -Delimiter ';' -LiteralPath (Join-Path $SourceRoot ($Name + '.csv'))}
function Get-RosterKey($person) {
    $parts=[string[]]($person.name.Trim().ToLowerInvariant().Replace('ё','е') -split ' |-'|Where-Object {$_})
    [Array]::Sort($parts,[StringComparer]::Ordinal)
    return ($parts -join ' ')+'#'+$person.birth
}
function New-Decision($origin,$id,$target,$reason,$name,$club,$birth=''){
    if (!$byId.ContainsKey($target)) {throw "Unknown target $target"}
    $current=$byId[$target]
    [pscustomobject][ordered]@{
        source_table=$origin; source_id=$id; source_club=$club; source_name=$name; source_birth=$birth;
        reason=$reason; game_id=$current.id; league=$current.league; club=$current.club;
        game_name=$current.name; game_year=$current.birth
    }
}
$legacy=Import-Csv -LiteralPath $LegacyCsv -Encoding utf8
$byId=[Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$person=@{}
foreach($p in $legacy){
    $byId.Add($p.id,$p)
    $k=Get-RosterKey $p
    if($person.ContainsKey($k)){throw "Ambiguous name and year $k"}
    $person[$k]=$p.id
}
$aliases=@{}
foreach ($p in Read-GameTable 'ForeignPlayers'){if($p.aliasOf){$aliases[$p.id]=$p.aliasOf}}
$output=@(
    foreach ($r in Read-GameTable 'LeaguePlayers'){
        if ($aliases.ContainsKey($r.id)){
            New-Decision 'LeaguePlayers' $r.id $aliases[$r.id] 'ForeignPlayers.aliasOf' $r.name $r.club
        }elseif ($byId[$r.id].league -eq 'VHL'){
            New-Decision 'LeaguePlayers' $r.id $r.id 'Deals41.start_on_farm' $r.name $r.club
        }
    }
    foreach ($r in Read-GameTable 'VhlAudit'){
        if ($r.khlId){
            New-Decision 'VhlAudit' $r.id $r.khlId 'VhlAudit.khlId' $r.fullName $r.vhl $r.birth
        }
    }
    foreach ($r in Read-GameTable 'YouthFull'){
        if (!$byId.ContainsKey($r.id)){
            $target=$person[(Get-RosterKey $r)]
            New-Decision 'YouthFull' $r.id $target 'Academy41.name_year_only' $r.name $r.mhl $r.birth
        }
    }
)
$output | Export-Csv -NoTypeInformation -Encoding utf8 -LiteralPath $OutputCsv
$output | Group-Object reason | Format-Table Name,Count

