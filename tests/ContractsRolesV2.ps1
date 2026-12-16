[CmdletBinding()]
param(
    [string]$GameDirectory = (Join-Path $PSScriptRoot '..\artifacts\windows'),
    [string]$OldSave
)
$ErrorActionPreference='Stop'
function Assert-HockeyResult([bool]$Pass,[string]$Name) {
    if (!$Pass) {throw "FAILED $Name"}
    Write-Output "OK $Name"
}
$root=(Resolve-Path -LiteralPath $GameDirectory).Path
$scratch=Join-Path $env:TEMP ('HockeyOffice-Contracts-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($scratch)
$prevHome=$env:HOCKEY_HOME
$prevOpening=$env:HOCKEY_OPENING31
$env:HOCKEY_HOME=$scratch
$env:HOCKEY_OPENING31=$null
$previousDirectory=[Environment]::CurrentDirectory
Push-Location -LiteralPath $root
try {
    [Environment]::CurrentDirectory=$root
    $exe=Join-Path $root 'HockeyOffice.exe'
    $assembly=[Reflection.Assembly]::LoadFrom($exe)
    $flags=[Reflection.BindingFlags]'Public,NonPublic,Instance'
    $careerType=$assembly.GetType('HockeyOffice.Career',$true)
    $record=$careerType.GetMethod('RecordRoles42',$flags)
    $advice=$careerType.GetMethod('OfferPreview42',$flags)
    $discuss=$careerType.GetMethod('RoleAnswer42',$flags)
    $short=$careerType.GetMethod('Shortfall42',$flags)
    $c=$careerType.GetMethod('New',[Reflection.BindingFlags]'Static,Public').Invoke($null,[object[]]@([int]0))
    $leivo=$c.Players | Where-Object Id -eq 'sim100024' | Select-Object -First 1
    Assert-HockeyResult ($leivo.Wage -eq 70 -and $leivo.OpeningCommercial -eq 50) '70 total with 50 included'
    $leivo.TermsG41.TeamMax=4
    $leivo.TermsG41.IndividualMax=5
    $leivo.TermsG41.PointsTarget=1
    $capture=$careerType.GetMethod('CapCharge',$flags)
    Assert-HockeyResult ($capture.Invoke($c,@($leivo.PSObject.BaseObject)) -eq 70) 'no contingent reserve'
    $reserve=$careerType.GetMethod('WinReserve41',$flags)
    Assert-HockeyResult ($reserve.Invoke($c,@(0)) -eq 0) 'no team reserve'
    $own=@($c.Players | Where-Object {$_.Team -eq 0 -and !$_.Relief -and !$_.JuniorRights})
    $f=$own | Where-Object Position -eq 'Нападающий' | Select-Object -First 1
    $d=$own | Where-Object Position -eq 'Защитник' | Select-Object -First 1
    $g=@($own | Where-Object Position -eq 'Вратарь' | Select-Object -First 2)
    $fa=$c.Players | Where-Object {$_.Team -lt 0 -and !$_.Retired} | Sort-Object Overall -Descending | Select-Object -First 1
    $preview=$advice.Invoke($c,@($fa.PSObject.BaseObject,25,2,2,0))
    Assert-HockeyResult ($preview.Contains('потолком') -and $preview.Contains('Запрос') -and $preview.Contains('10 игр')) 'salary, role and projected cap'
    [void]$c.Offer($fa,1,2,2,0,30)
    Assert-HockeyResult ($fa.Team -lt 0 -and $c.AgentOffers.Count -eq 0) 'minimum salary and legacy signing field do not buy a star'
    $oldWage=$f.Wage
    $oldTerm=$f.ContractEnd41
    $f.Role=$null
    $args42=[object[]]@($f.PSObject.BaseObject,0,$false,$false)
    [void]$discuss.Invoke($c,$args42)
    Assert-HockeyResult ($args42[3] -and !$f.Role) 'preview has no effect'
    $args42[2]=$true
    [void]$discuss.Invoke($c,$args42)
    Assert-HockeyResult ($f.Role -eq 'Ротация' -and $f.Wage -eq $oldWage -and $f.ContractEnd41 -eq $oldTerm) 'agreement keeps salary and duration'
    $args42[1]=2
    [void]$discuss.Invoke($c,$args42)
    Assert-HockeyResult (!$args42[3] -and $f.Role -eq 'Ротация') 'rejected revision keeps prior role'
    $w=New-Object HockeyOffice.IceWindow42
    $w.Games=10
    $w.Played=8
    $w.Top=7
    $w.Seconds=8*960
    Assert-HockeyResult (!$short.Invoke($c,@($f.PSObject.BaseObject,$w.PSObject.BaseObject,2)) -and [bool]$short.Invoke($c,@($d.PSObject.BaseObject,$w.PSObject.BaseObject,2))) '16 minutes distinguishes forwards and defenders'
    $w.Top=0
    $w.Seconds=8*900
    $f.BirthYear=1999
    Assert-HockeyResult ([bool]$short.Invoke($c,@($f.PSObject.BaseObject,$w.PSObject.BaseObject,2))) 'leader needs top lines or special teams'
    $w.Kill=240
    $w.Power=240
    Assert-HockeyResult (!$short.Invoke($c,@($f.PSObject.BaseObject,$w.PSObject.BaseObject,2))) 'power play and penalty kill count'
    $w.Starts=0
    $w.Relief=2
    $w.GoalieSeconds=36000
    $w.Seconds=3200
    Assert-HockeyResult (!$short.Invoke($c,@($g[1].PSObject.BaseObject,$w.PSObject.BaseObject,0)) -and [bool]$short.Invoke($c,@($g[1].PSObject.BaseObject,$w.PSObject.BaseObject,1))) 'two substantial relief appearances'
    $w.Starts=5
    Assert-HockeyResult ([bool]$short.Invoke($c,@($g[0].PSObject.BaseObject,$w.PSObject.BaseObject,2))) 'starts alone insufficient'
    $w.Seconds=18000
    Assert-HockeyResult (!$short.Invoke($c,@($g[0].PSObject.BaseObject,$w.PSObject.BaseObject,2))) 'starter carries half the load'
    $game=New-Object HockeyOffice.PeriodGame
    $game.Stage=1
    $game.Period=3
    $game.Home=0
    $game.Away=1
    $game.Score[0]=1
    foreach($p in @($f.PSObject.BaseObject,$d,$g[0],$g[1])) {
        $p.Role='Ведущая роль'
        $p.ReviewFrom=0
        $p.ReturnDay=0
        $p.RehabDays=0
        $p.Usage42=New-Object HockeyOffice.RoleUse42
        $p.Usage42.Club=0
        $p.Usage42.Current.Games=9
        $sk=New-Object HockeyOffice.MatchPlayer
        $sk.Id=$p.Id
        $sk.Played=$true
        $sk.Goalie=$p.Position -eq 'Вратарь'
        $sk.IceSeconds=60
        $game.Squad.Add($sk)
    }
    $game.Squad[2].IceSeconds=2700
    $game.Squad[3].IceSeconds=900
    $f.Usage42.Current.Played=9
    $f.Usage42.Current.Seconds=540
    $d.ReturnDay=4
    $c.Day=1
    $game.Day=1
    $trust=$f.TrustOwner
    $journal=$c.Accounts[0].Journal
    $entries=$journal.Count
    [void]$careerType.GetMethod('PayBonus',$flags).Invoke($c,@($game.PSObject.BaseObject))
    [void]$careerType.GetMethod('PaySigning',$flags).Invoke($c,@($f.PSObject.BaseObject,10))
    [void]$careerType.GetMethod('SettleExtras41',$flags).Invoke($c,@($true,[int]$leivo.Team))
    Assert-HockeyResult ($journal.Count -eq $entries -and $leivo.TermsG41.TeamPaidYear -ne $c.SeasonYear) 'no new payouts'
    [void]$record.Invoke($c,@($game.PSObject.BaseObject))
    [void]$record.Invoke($c,@($game.PSObject.BaseObject))
    Assert-HockeyResult ($f.Usage42.Misses -eq 1 -and $f.TrustOwner -eq ($trust-2) -and $f.Usage42.Previous.Average -eq 60) 'one-minute shifts fail, one penalty'
    Assert-HockeyResult ($g[0].Usage42.Previous.Starts -eq 1 -and $g[1].Usage42.Previous.Relief -eq 1) 'starter and substitute from same sheet'
    Assert-HockeyResult ($d.Usage42.Current.Games -eq 9 -and $d.Usage42.Ignored -eq 1) 'injury skipped'
    $d.ReturnDay=0
    $d.RehabDays=2
    $c.Day=2
    $game.Day=2
    $f.Usage42.Current.Games=9
    [void]$record.Invoke($c,@($game.PSObject.BaseObject))
    $renew=$careerType.GetMethod('Renew41',$flags).Invoke($c,@($f.PSObject.BaseObject,1,100,2))
    Assert-HockeyResult ($renew.Contains('отказывается') -and $d.Usage42.Current.Games -eq 9) 'renewal refused, rehab excused'
    $c.Day=3
    $game.Day=3
    $f.Usage42.Current.Games=9
    [void]$record.Invoke($c,@($game.PSObject.BaseObject))
    $card=$careerType.GetMethod('RoleCard42',$flags).Invoke($c,@($f.PSObject.BaseObject))
    Assert-HockeyResult ($card.Contains('Прошу обмен') -and $f.Usage42.Misses -eq 3) 'trade request after three missed periods'
    if ($OldSave) {
        $copy=Join-Path $scratch 'old.xml'
        Copy-Item -LiteralPath $OldSave -Destination $copy
        $legacy=[HockeyOffice.Saves]::Read($copy)
        Assert-HockeyResult ($legacy.Players.Count -gt 0) 'opens an old slot copy'
    }
    $clean=$careerType.GetMethod('New',[Reflection.BindingFlags]'Static,Public').Invoke($null,[object[]]@([int]0))
    $person=$clean.Players | Where-Object Team -eq 0 | Select-Object -First 1
    $person.Usage42=New-Object HockeyOffice.RoleUse42
    $person.Usage42.Current.Games=4
    $person.Usage42.Current.Seconds=1960
    $person.Usage42.Misses=1
    $person.Usage42.LastDay=$clean.Day
    $paid=New-Object HockeyOffice.ClubEntry
    $paid.Description='Командная премия за победу'
    $paid.Bonus=350000
    [void]$careerType.GetMethod('Post',$flags).Invoke($clean,@(0,$paid.PSObject.BaseObject))
    $slot=Join-Path $scratch 'roundtrip.xml'
    [HockeyOffice.Saves]::Write($clean,$slot)
    $loaded=[HockeyOffice.Saves]::Read($slot)
    $after=$loaded.Players | Where-Object Id -eq $person.Id | Select-Object -First 1
    Assert-HockeyResult ($after.Usage42.Current.Seconds -eq 1960 -and $after.Usage42.Misses -eq 1 -and
        @($loaded.Accounts[0].Journal | Where-Object Bonus -eq 350000).Count -eq 1) 'usage and historical payment survive save/load'
    'PASS Contracts v2'
} finally {
    Pop-Location
    [Environment]::CurrentDirectory=$previousDirectory
    $env:HOCKEY_HOME=$prevHome
    $env:HOCKEY_OPENING31=$prevOpening
}
