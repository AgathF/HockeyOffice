# Add independent inclusive timers to a disposable copy. No hooks in the game or normal study.
param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$Target)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Source).Path
if(Test-Path $Target){throw 'Use a new empty destination.'}
$Target=(New-Item -ItemType Directory $Target).FullName
Get-ChildItem $root -Exclude artifacts,bin,obj,.git | Copy-Item -Destination $Target -Recurse
Copy-Item "$PSScriptRoot/../tests/Season41.cs" "$Target/tests/Season41.cs" -Force
$methods='TrackDevelopment TrackOffice ReviewRoles FinanceDay RunMarketDay FarmMorning OpenNewSeason CheckSeasonAwards AccrueRoster FarmEvening OpenComputerSearch ReleaseAgents040 RecoverMorale ExpireStaff ResolveAgents TrainStyles SubmitComputerResponses ReportRecoveries AdvanceAsync PlayLeagueDay PracticeDay LoadFor Payroll SigningCharge FarmPayroll Standings Gate Reconcile SettleGate CreateMatch FinishPlayedMatch RankUnit CanRegister Bond ProtectedFunds TradeValue OfficialMatch CoverGoal CanApproach FillGaps ReadNewMarketResults RestoreCalendar' -split ' '
$file="$Target/HockeyOffice/Career.cs"
$content=[IO.File]::ReadAllText($file)
foreach($method in $methods){
    $pattern='(?ms)^(\t\t(?:private|internal|public) [^\r\n]*? '+$method+'\([^\r\n]*\)\s*\{)(.*?)(^\t\t\})'
    if(![regex]::IsMatch($content,$pattern)){ throw "Missing $method" }
    $content=[regex]::Replace($content,$pattern,('$1 using (new CostG1("'+$method+'")) {$2} $3'))
}
foreach($call in 'YouthDay41()','TopBonus41()','ReviewDeals41()','Saves.PackOfficial41(g)'){
    $stmt=if($call -like 'Saves.*'){"g.ArchivedSheet = $call;"}else{"$call;"}
    $content=$content.Replace($stmt,('using(new CostG1("'+$call+'")) { '+$stmt+' }'))
}
[IO.File]::WriteAllText($file,$content)
$study="$Target/tests/Season41.cs"
[IO.File]::WriteAllText($study,([IO.File]::ReadAllText($study).Replace('row.Flush(summary);','row.Flush(summary); CostG1.Dump(directory, year);')))
Copy-Item "$PSScriptRoot/CostG1.cs" "$Target/CostG1.cs"

