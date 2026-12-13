param(
    [string]$Game = 'F:\KHL\HockeyOffice-Rolling\artifacts\windows\HockeyOffice.exe',
    [string]$OutputCsv = (Join-Path $PSScriptRoot 'order-effects.csv'),
    [int]$Pairs = 22,
    [int]$Samples = 16
)
# Isolated runs only. No UI, Read, Write or Advance. New career, no fixtures added.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ((Get-FileHash -LiteralPath $Game -Algorithm SHA256).Hash -ne '5A8DE490B64CE4C8D7F662DFC370BED144CD0848F580CA3AB9E7A518E0FCBCE7') { throw 'Expected original 0.41.3' }
$dll = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($Game))
$pt = $dll.GetType('HockeyOffice.Player')
$new = $dll.GetType('HockeyOffice.Career').GetMethod('New',[Reflection.BindingFlags]'Static,NonPublic')
$head = $dll.GetType('HockeyOffice.Career').GetMethod('HeadName',[Reflection.BindingFlags]'Instance,NonPublic,Public')
$step = $dll.GetType('HockeyOffice.PeriodGame').GetMethod('Step',[Reflection.BindingFlags]'Instance,NonPublic')
$invariant = [Globalization.CultureInfo]::InvariantCulture
function New-Agreement([string[]]$ids){
    $agreement = [Activator]::CreateInstance($dll.GetType('HockeyOffice.LineAgreement'))
    $agreement.Club=$h
    $agreement.Coach=$head.Invoke($career,[object[]]@($h))
    $agreement.Accepted=$true
    $agreement.Number=1
    $agreement.Until=7
    $agreement.Ids=$ids
    return $agreement
}
$output = @(
    for ($h=0; $h -lt $Pairs; $h++){
        $away = ($h + 1)%22
        $career = $new.Invoke($null, [object[]]@($h,7341))
        $styles = [int[]]@($career.SystemFor($h),$career.SystemFor($away))
        $keepers = [Array]::CreateInstance($pt,2)
        $base = $career.CreateMatch($h,$away,$styles,$keepers,$true,12000)
        $line = @($base.Squad|Where-Object {!$_.Goalie -and !$_.Defender -and $_.Side -eq 0}|Sort-Object Order|Select-Object -First 3 -ExpandProperty Id)
        $pair = @($base.Squad|Where-Object {!$_.Goalie -and $_.Defender -and $_.Side -eq 0}|Sort-Object Order|Select-Object -First 2 -ExpandProperty Id)
        $roster = ($base.Squad.Id|Sort-Object) -join ','
        foreach($variant in 'base','wing_swap','defence_swap'){
            $career.ForwardLine=$null
            $career.DefencePair=$null
            $expectedLine=$line
            $expectedPair=$pair
            if ($variant -eq 'wing_swap'){
                $expectedLine = $line[2,1,0]
                $career.ForwardLine=New-Agreement $expectedLine
            }
            if ($variant -eq 'defence_swap'){
                $expectedPair = $pair[1,0]
                $career.DefencePair=New-Agreement $expectedPair
            }
            for ($s=0;$s -lt $Samples;$s++){
                $seed=12000+$h*100+$s
                $match=$career.CreateMatch($h,$away,$styles,$keepers,$true,$seed)
                $match.Stage=1
                if ((($match.Squad.Id|Sort-Object) -join ',') -cne $roster){throw 'Roster changed'}
                $f=@($match.Squad|Where-Object {!$_.Goalie -and !$_.Defender -and $_.Side -eq 0}|Sort-Object Order|Select-Object -First 3 -ExpandProperty Id) -join '|'
                $d=@($match.Squad|Where-Object {!$_.Goalie -and $_.Defender -and $_.Side -eq 0}|Sort-Object Order|Select-Object -First 2 -ExpandProperty Id) -join '|'
                if ($f -cne ($expectedLine -join '|') -or $d -cne ($expectedPair -join '|')){throw 'Line swap failed'}
                $rate=$match.Rates[0]
                for($p=0;$p -lt 3;$p++){if(!$step.Invoke($match,[object[]]@(1200,$false))){throw 'Period failed'}}
                $shots=0; $cross=0; $xg=0.0; $draws=0; $won=0
                foreach ($shot in $match.ShotLog){
                    if($shot.Side -ne 0 -or $shot.Empty -or $shot.Second -gt 3600){continue}
                    $shots++
                    if($shot.CrossIce){$cross++}
                    $xg+=$shot.Chance
                }
                foreach ($p in $match.Squad){
                    if($p.Side -ne 0){continue}
                    $draws+=$p.DrawsTried
                    $won+=$p.DrawsWon
                }
                [pscustomobject][ordered]@{
                    home=$h; away=$away; seed=$seed; variant=$variant; first_line=$f; first_pair=$d;
                    pregame_rate=$rate.ToString('F8',$invariant);
                    regulation_shots_nonempty=$shots; regulation_cross_nonempty=$cross;
                    regulation_sim_xg_nonempty=$xg.ToString('F6',$invariant);
                    draws_all=$draws; won_all=$won; home_score_final=$match.Score[0]; away_score_final=$match.Score[1]
                }
            }
        }
        if ($career.Games.Count -ne 0){throw 'Unexpected change to career'}
    }
)
$output|Export-Csv -Encoding utf8 -NoTypeInformation -LiteralPath $OutputCsv
Get-FileHash -LiteralPath $OutputCsv

