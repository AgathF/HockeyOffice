param(
    [string]$Game = 'F:\KHL\HockeyOffice-Rolling\artifacts\windows\HockeyOffice.exe',
    [string]$OutputCsv = (Join-Path $PSScriptRoot 'scout-probe.csv')
)
# Counterfactual in memory only. Do not write a slot or pass an existing career object here.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ((Get-FileHash -LiteralPath $Game -Algorithm SHA256).Hash -ne '5A8DE490B64CE4C8D7F662DFC370BED144CD0848F580CA3AB9E7A518E0FCBCE7') { throw 'Expected original 0.41.3' }
$dll = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($Game))
$new = $dll.GetType('HockeyOffice.Career').GetMethod('New',[Reflection.BindingFlags]'Static,NonPublic')
$c=$new.Invoke($null,[object[]]@(0,7341))
$target=@($c.Players|Where-Object id -eq 'lis')[0]
$report=[Activator]::CreateInstance($dll.GetType('HockeyOffice.Report'))
$report.PlayerId=$target.Id
$report.Author='Test'
$report.StartedDay=0
$report.ReadyDay=3
$report.Span=2
$report.FinalTerms='Frozen terms'
$c.Day=3
$c.Reports.Add($report)
$before=$target.Attributes[1]
$rows=@(
    foreach ($case in 'before','after'){
        if ($case -eq 'after'){$target.Attributes[1]=$before+4}
        [pscustomobject][ordered]@{
            scenario=$case; id=$target.Id; evaluation_day=$report.ReadyDay;
            reading_day=$c.Day; skill='a1'; simulated_value=$target.Attributes[1]; displayed_band=$c.Skill($target,1);
            final_terms=$report.FinalTerms
        }
    }
)
if ($rows[0].displayed_band -eq $rows[1].displayed_band) {throw 'Expected live read of the current player'}
$rows|Export-Csv -Encoding utf8 -NoTypeInformation -LiteralPath $OutputCsv

