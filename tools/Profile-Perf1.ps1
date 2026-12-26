#requires -Version 7.2
# Roslyn builds a diagnostic executable with probes in disposable source copies only.
[CmdletBinding()]
param([string]$CompilerPath)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    if(!$CompilerPath){
        $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        $CompilerPath=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    $dir=Split-Path $CompilerPath
    foreach($asm in 'Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll'){
        [void][System.Reflection.Assembly]::LoadFrom((Join-Path $dir $asm))
    }
    .\build.ps1 -Study HockeyOffice.PerfStudy1 -CompilerPath $CompilerPath
    $work=(New-Item -ItemType Directory -Force artifacts/perf1-build).FullName
    $response=[IO.File]::ReadAllText("$PWD/artifacts/Study.exe.rsp")
    $targets=@{
        'HockeyOffice\Saves'='Write Read'
        Saves41='Write41 Read41 ReadResults WriteResults'
        'HockeyOffice\Career'='AdvanceAsync FinishLeagueDate PlayLeagueDay PracticeDay ReviewBench ReviewDirectors ExpireStaff SubmitComputerResponses ResolveAgents RunMarketDay AccrueRoster FinanceDay ApplyPlayerModel RestoreCalendar PrepareAccounts Quote Standings VhlTable EstimatedFit TrainStyles FarmMorning'
        'HockeyOffice\Office'='FillMarket RefreshAll ResumeSlot Activate Change'
        'Market62'='MarketDay62 Choose62 Free62 Merit62 Board62 Execute62 Compete62'
        'ScoutAI36'='ScoutAiDay36 ScoutBoard36'
        'ScoutOffice9'='OfficeDay9'
        'ScoutAnnual9'='CheckOffice9'
        'Intel9'='KnowDay9'
        'IntelView9'='CheckIntel9 IntelSlice9'
        'Exit9'='SearchDay9 ValidateExits9'
        'PlayerProfile31'='ValidateProfiles31'
        'RollingArchive'='PrepareResults'
        'FinanceLedger65'='Validate65'
        'Recovery15'='ValidateRecovery15 Recover15'
        'FundAudit16'='ValidateFund16'
        'NhlData82'='ValidateNhl82'
        'DraftContracts84'='ValidateDraft84'
        'InternationalDeals85'='ValidateInternational85'
        'Scoring73'='Round73'
        'InternationalAi85'='InternationalAi85'
        'InternationalSettlement85'='ResolveInternational85'
        'NhlTrade82'='NhlMarketDay82'
        'NhlSimulation82'='PlayNhl82'
        'NhlAdmission15'='PrepareAdvance15'
        'Games73'='LowerEvening73'
        'YouthGames41'='YouthDay41'
        'Domestic15'='StaffDomestic15'
        'Domestic18'='PrepareLower18 PrepareRosters18'
        'LeagueMarket24'='SettleBatch18'
        'FundPolicy16'='DecideFundDay16'
        'Strategy62'='SnapshotFor62 Budget62'
        'Choices17'='Short17 SystemFit17'
        'PortfolioV2'='JointV2'
        'Contracts62'='ListAsset62 Extend62'
        'MarketG41'='Observe41 Demand41'
        'Value41'='MarketFactors41'
        'Needs62'='Needs62 NeedFit62 FitsRoster62'
        'LimitsG41'='Limits41 CheckFinanceDay41 RestoreFinance41'
        'FinanceG41'='Forecast41 Issue41'
        'FinanceForecast65'='Project65'
        'Liquidity17'='Liquidity17 Eligible17'
        'Vacancy18'='StaffNeed18'
        'Calendar18'='Calendar18'
        'Roster419'='DepthSet419 Unit419 Alternative419'
        'Review17'='Evening17'
        'Funding14'='Sweep14'
        'InternationalView85'='OnInternationalMarket85'
        'NhlWorld82'='Domestic82'
        'Tables41'='AddPlayerInfo41'
    }
    foreach($file in $targets.Keys){
        $path=(Get-Item -LiteralPath "$file.cs").FullName
        $code=[IO.File]::ReadAllText($path)
        $methods=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($code).GetRoot().DescendantNodes() |
            Where-Object {$_ -is [Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax] -and $_.Body}
        $inserts=@{}
        foreach($key in $targets[$file].Split(' ')){
            $nodes=@($methods | Where-Object { $_.Identifier.Text -ceq $key })
            if($nodes.Count -ne 1){throw "Ambiguous or missing probe $file.$key"}
            $body=$nodes[0].Body
            $inserts[$body.OpenBraceToken.Span.End]='using(new PerfStudy1.Span("'+$key+'")){'
            $inserts[$body.CloseBraceToken.Span.Start]='}'
        }
        foreach($offset in $inserts.Keys | Sort-Object -Descending){$code=$code.Insert($offset,$inserts[$offset])}
        if($file -eq 'Saves41'){
            foreach($part in 'GameName','MatchesName'){
                $pattern="using (var data = zip.Add($part,"
                if(!$code.Contains($pattern)){throw "missing $part"}
                $code=$code.Replace($pattern,('using(new PerfStudy1.Span("pack'+$part+'"))'+$pattern))
            }
            $pattern='using (var data = Part(zip, GameName).Open())'
            if(!$code.Contains($pattern)){throw 'missing XML reader'}
            $code=$code.Replace($pattern,('using(new PerfStudy1.Span("readGameName"))'+$pattern))
        }
        $copy=Join-Path $work ($file.Replace('\','-')+'.cs')
        if(!$response.Contains($path)){throw "missing source $path"}
        $response=$response.Replace($path,$copy)
        [IO.File]::WriteAllText($copy,$code)
    }
    $rsp=Join-Path $work 'Perf1.rsp'
    [IO.File]::WriteAllText($rsp,$response.Replace('\Study.exe"','\Trace1.exe"'),[Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$rsp"
    if($LASTEXITCODE){throw 'Diagnostic build failed'}
} finally { Pop-Location }
