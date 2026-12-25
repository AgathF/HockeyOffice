#requires -Version 7.2
# Read local traces only. Keep the repeated eves out of the matched totals.
param([Parameter(Mandatory)][string]$Before,[Parameter(Mandatory)][string]$After,
      [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExeSha256)
$ErrorActionPreference='Stop'
$oldHash='2aec0578ff2dadfc208b30ef85dfaa74c1a9fab4b933d27fc256dec78f30ff2a'
$newHash=$ExeSha256
if((Get-Item "$After/windows/HockeyOffice.exe").VersionInfo.ProductVersion -cne '0.42.0-rc16-integration' -or
   (Get-Content "$After/windows/VERSION" -Raw).Trim() -cne '0.42.0-rc16-integration' -or $newHash -eq $oldHash){throw 'RC16 version'}
if((Get-FileHash "$Before/windows/HockeyOffice.exe").Hash -ne $oldHash -or
   (Get-FileHash "$After/windows/HockeyOffice.exe").Hash -ne $newHash){throw 'Wrong EXE pair'}
$fields='tag;day;team;contracts;active;depth;reserve;used;limit;floor;relief;exception;filed;calls;deferred;chargeDays;chargeTotal;available;before;stage;rival;own;other;forfeit;shootout;keepers;skaters;ebug;points;after'.Split(';')
function Read-Segment15([string]$path){
    $rows=Get-Content -LiteralPath "$path/trace.csv"
    $games=@($rows -cmatch '^game;' | ConvertFrom-Csv -Delimiter ';' -Header $fields)
    $clock=@($rows -cmatch '^ms;' | ConvertFrom-Csv -Delimiter ';' -Header tag,day,ms)
    $cup=@($rows -cmatch '^cup;' | ConvertFrom-Csv -Delimiter ';' -Header tag,day,team,cost,limit,issue)
    if(!$clock.Count -or !$games.Count -or $games.Count%2 -or $games.Count -ne @($games | Where-Object after).Count -or
        $cup.Count -ne @($games | Where-Object stage -gt 1).Count){throw "Incomplete $path"}
    foreach($side in $cup){
        if($side.issue -ne 'OK' -or [long]$side.cost -gt [long]$side.limit){throw "Cup $path"}
    }
    $bad=@($games | Where-Object { $_.stage -eq 1 -and $_.before -ne 'OK' -and $_.after -ne 'OK' -and $_.forfeit -eq 'False' })
    $gamesBad=@($bad | ForEach-Object { "$($_.day)-$([Math]::Min([int]$_.team,[int]$_.rival))" } | Sort-Object -Unique)
    return @{clock=$clock; games=$games; bad=$bad.Count; affected=$gamesBad.Count; cup=$cup.Count/2}
}
$results=foreach($key in 'FLA','BUF','NSH','CGY','DAL','WSH','VAN','CBJ','DALir','WSHir','CGYok'){
    if((Get-FileHash "$Before/$key/input.xml").Hash -ne (Get-FileHash "$After/$key/input.xml").Hash){throw "Inputs $key"}
    $old=Read-Segment15 "$Before/$key"
    $new=Read-Segment15 "$After/$key"
    $n=$old.clock.Count
    if($n -gt $new.clock.Count -or ($old.clock.day -join ',') -ne ($new.clock[0..($n-1)].day -join ',')){throw "Dates $key"}
    if($new.games | Where-Object {$_.before -ne 'OK' -or $_.after -ne 'OK' -or $_.forfeit -ne 'False'}){throw "Admission $key"}
    [pscustomobject]@{
        Case=$key; Common=$n; Days=$new.clock.Count
        OldMs=[int]$old.clock[-1].ms; NewMs=[int]$new.clock[$n-1].ms; FullMs=[int]$new.clock[-1].ms
        OldGames=$old.games.Count/2; Games=$new.games.Count/2; Cup=$new.cup
        OldSides=$old.bad; OldAffected=$old.affected; NewSides=$new.bad
        Full=@($new.games | Where-Object {$_.keepers -eq 2 -and $_.skaters -eq 18}).Count
        Short=@($new.games | Where-Object {[int]$_.keepers -lt 2 -or [int]$_.skaters -lt 18}).Count
        Ebug=@($new.games | Where-Object {[int]$_.ebug -gt 0}).Count
        Exempt=@($new.games | Where-Object {$_.stage -eq 1 -and [long]$_.exception -gt 0}).Count
        Relief=@($new.games | Where-Object {$_.stage -eq 1 -and [long]$_.relief -gt 0}).Count
    }
}
$sums=[ordered]@{Case='Total'}
foreach($p in $results[0].PSObject.Properties.Name | Where-Object {$_ -ne 'Case'}){
    $sums[$p]=($results | Measure-Object -Property $p -Sum).Sum
}
$results
[pscustomobject]$sums
