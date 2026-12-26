# Inspect only the staged source tree and the two candidate ZIPs.
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $v=(Get-Content VERSION -Raw).Trim()
    $rules=if($v -in '0.42.0-rc14-finance','0.42.0-rc14-nhl','0.42.0-rc14-integration','0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration','0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'0.42.0-rc14-windows'}else{$v}
    $hostFiles=@('Skills61.gz','Opening11.dat','Snapshots11.json','OpeningRC8.dat','Skills344.gz','LegacyRC6.bin','Skills343.gz','Nhl82.dat','History51.gz','Draft84.dat')
    $source="artifacts/HockeyOffice-Source-$v.zip"
    git -c core.whitespace=cr-at-eol diff --cached --check
    if($LASTEXITCODE){throw 'Review the staged diff first'}
    $tree=git write-tree
    if($LASTEXITCODE) {throw 'Cannot determine tree'}
    # The source delivery uses the receipts in Windows to restore the game.
    # Historical research, per-player extracts and old debug output stay out.
    $paths=@('.')
    if($rules -in '0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
        $paths+=@(':(exclude)research/**',':(exclude)KHL_2026-08-01_research.json',
            ':(exclude)docs/*.csv',':(exclude)docs/*.log',':(exclude)docs/*.html',
            ':(exclude)docs/*.png',':(exclude)docs/*.txt')
    }
    git -c core.autocrlf=true archive --format=zip "--output=$source" $tree -- @paths
    if($LASTEXITCODE) {throw 'Cannot package source'}
    $expected=@(git ls-files -- @paths)
    $digests=@()
    foreach($kind in 'Windows','Source') {
        $path="artifacts/HockeyOffice-$kind-$v.zip"
        $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $path))
        try {
            $entries=@($zip.Entries|Where-Object { $_.Name })
            $names=@($entries.FullName)
            $need=switch($kind) {
                'Windows' {
                    if($v -in '0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'StaffPool18.csv'}
                    if($v -eq '0.42.0'){'HockeyOffice-042-Feedback.html'}else{'Start-RC6.cmd','Start-Control-RC10.cmd','Demo/Goalie.cmd','Demo/Draft.cmd'}
                    @('HockeyOffice.exe','Start-HockeyOffice.cmd',
                      'VERSION','THIRD_PARTY_NOTICES.md','First-5-minutes.txt','HockeyOffice-042-Feedback.txt')+@($hostFiles|Where-Object {$v -ne '0.42.0' -or $_ -ne 'LegacyRC6.bin'})
                }
                'Source' {
                    if($v -in '0.42.0-rc30-integration','0.42.0'){'StaffPay30.cs','tests/Staff30.cs','docs/RC30.md'}
                    if($v -in '0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Pay29.cs','VhlDepth29.cs','tests/Vhl29.cs','docs/RC29.md'}
                    if($v -in '0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Office28.cs','ClubHome28.cs','Squad28.cs','CoopOffice28.cs','tests/Office28.cs','docs/RC28.md'}
                    if($v -in '0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Knowledge27.cs','tests/Knowledge27.cs','docs/RC27.md'}
                    if($v -in '0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Agenda26.cs','Favorites26.cs','Office26.cs','CoopOffice26.cs','tests/Manager26.cs','docs/RC26.md'}
                    if($v -in '0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Review72.cs','tests/Licensing23.cs','docs/RC23.md',
                        'OfficeUi21.cs','TermHelp21.cs','Birth21.cs','Statistics21.cs','TesterView21.cs',
                        'tests/UI21.cs','tests/DateAudit21.cs','tools/Import-Birth21.ps1','tools/Check-Birth21.ps1','tools/Check-Ui21.ps1','docs/RC25.md',
                        'CommerceArchive21.cs','Box21.cs','Rows21.cs','Archive21.cs','MarketIndex21.cs','Plans21.cs',
                        'tests/Performance21.cs','tools/Index-Perf1.ps1','tools/Check-Performance21.ps1','docs/Performance21.md'}
                    if($v -in '0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Seasons22.csv','Archive22.cs','tests/Seasons22.cs','docs/RC22.md'}
                    if($v -in '0.42.0-rc18-staff-v3','0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'CoachDevelopment18.cs','tests/CoachYear18.cs','docs/RC18-Staff-v3.md'}
                    if($v -in '0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'StaffPool18.csv','StaffPool18.cs','Invited18.cs','docs/RC18-Staff-v2.md','tests/Bench18.cs'}
                    if($v -in '0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'Promotion21.cs','tests/Promotion21.cs','docs/RC21.md'}
                    if($v -in '0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){'VhlControl20.cs','VhlReset20.cs','tests/Vhl20.cs','docs/RC20.md'}
                    if($v -in '0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){
                        'Retirement19.cs','tests/Careers19.cs','tests/Review19.cs','docs/RC19/README.md',
                        'docs/RC19/follow-up.mjs','Release9.cs','Mammoth9.cs','tests/Mammoth9Test.cs'
                    }
                    if($v -in '0.42.0-rc18-integration','0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0'){
                        'Calendar18.cs','Commitments18.cs','RosterBudget18.cs','Domestic18.cs','ReturnTrades18.cs','MarketRosters18.cs',
                        'StaffMarket18.cs','Trial18.cs','Vacancy18.cs','tests/Rosters18.cs','tests/Staff18.cs','tests/Finance18.cs',
                        'tests/Integration18.cs','tools/Copy-Finance18.ps1','tools/Verify-Integration18.ps1','tools/Check-Integration18.ps1',
                        'tools/New-Integration18.ps1','tools/Test-Handoff18.ps1','docs/RC18-Integration.md','docs/RC18-Finance.md',
                        'docs/RC18-Staff.md','docs/RC18-Rosters.md'
                    }
                    if($v -in '0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'EvidenceV2.cs','InterimV2.cs','PortfolioV2.cs','docs/ClubAI-v2.md','tests/ClubControlV2.cs','tests/StopsV2.cs','tests/StaffV2.cs','tests/EvidenceV2.cs','tests/PlanV2.cs','tests/DatesV2.cs','tests/ClubAiV2.cs','tools/Check-StopsV2.ps1','tools/CheckStopsV2.cs','tools/Time-ClubAIv2.ps1'}
                    if($v -in '0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'Mandate17.cs','Review17.cs','Choices17.cs','Liquidity17.cs','docs/RC17-AI.md','tools/Verify-AI17.ps1','tools/New-AI17.ps1','tools/Check-AI17.ps1','tests/Opening17.cs','tests/AI17.cs'}
                    if($v -in '0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'FundLedger16.cs','FundAudit16.cs','FundPolicy16.cs','FundDesk16.cs','tests/Fund16Checks.cs','tools/Check-Fund16.ps1','tools/FundSmoke16.cs','docs/RC16-Fund.md','FinancialReview16.cs','tests/Integration16.cs','docs/RC16-Integration.md','tools/Verify-Integration16.ps1'}
                    if($v -in '0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'NhlAdmission15.cs','NhlPlanning15.cs','tools/ReplayNhl15.cs','tools/DeskNhl15.cs','tools/Check-Nhl15.ps1','tools/Compare-Nhl15.ps1','tests/Nhl15.cs','docs/RC15-NHL.md'}
                    if($v -in '0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'Domestic15.cs','Recovery15.cs','tests/Rosters15.cs','docs/RC15-Rosters.md','tools/Baseline15.ps1','tools/Replay15.ps1','tools/ReplayRosters15.cs','tools/Summary15.ps1','tools/RC15-Baseline.csv','tools/RC15-Controls.csv','tools/RC15-Replays.csv','tools/RC15-Cash.csv'}
                    if($v -in '0.42.0-rc14-integration','0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'docs/RC14-Integration.md','CHANGELOG.md','tests/Integration14.cs','tools/Verify-Integration14.ps1'}
                    if($v -in '0.42.0-rc14-nhl','0.42.0-rc14-integration','0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'NhlReturn14.cs','tests/Nhl14.cs','tests/Shootout14.cs','docs/RC14-NHL.md','tools/Nhl14.csv','tools/Check-Nhl14.ps1'}
                    if($v -in '0.42.0-rc14-finance','0.42.0-rc14-integration','0.42.0-rc16-integration','0.42.0-rc17-ai','0.42.0-rc17-market-fix','0.42.0-rc17-club-ai-v2','0.42.0-rc18-finance','0.42.0-rc18-rosters','0.42.0-rc18-staff','0.42.0-rc18-staff-v2','0.42.0-rc18-staff-v3','0.42.0-rc18-integration'){'Funding14.cs','FarmAid14.cs','FarmDesk14.cs','tests/Finance14.cs','tests/Finance14Unit.cs','tests/Finance14Replay.cs','tests/Finance14Short.cs','docs/RC14-Finance.md','tools/Finance14-inputs.mjs','tools/Finance14-report.mjs','tools/Finance14.csv'}
                    if($rules -eq '0.42.0-rc14-windows'){'Desk14.cs','Views14.cs','tests/Money14.cs','docs/RC14-Windows.md','tools/Windows14.cs','tools/Windows14.ps1','tools/Windows14.csv'}
                    'HockeyOffice.csproj','build.ps1','tools/Verify-RC4.ps1','tools/Restore-RC4.ps1','tools/Smoke-RC4.ps1','tools/Smoke-RC4.cs','AGENTS.md',
                    'Start-HockeyOffice.cmd','Demo/Goalie.cmd','Demo/Draft.cmd','docs/RC4-Pretest.md',
                    'First-5-minutes.txt','HockeyOffice-042-Feedback.txt','docs/G36.md','Menu36.cs','ScoutAI36.cs','tests/Rc4Checks.cs','tests/Scouting36Checks.cs',
                    'docs/G85-International.md','docs/Goalie322.md','GoalieDemo322.cs','GoaliePlay322.cs',
                    'International85.cs','InternationalAi85.cs','InternationalDeals85.cs','InternationalSettlement85.cs',
                    'InternationalView85.cs','InternationalWindow85.cs',
                    'tests/International85Checks.cs','tests/GoalieNhl85Checks.cs','tests/Routes85Checks.cs','tests/Expiry85Checks.cs','tests/Desk85Checks.cs',
                    'Draft84.cs','tests/Draft84Checks.cs','tools/Import-Draft84.mjs'
                    if($rules -in '0.42.0-rc13-g43-save','0.42.0-rc14-windows'){'SaveNumber13.cs','tests/SaveNumber13Checks.cs','docs/RC13-Save.md'}
                    if($rules -in '0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){'tests/CapAudit13.cs','docs/RC13-G43.md'}
                    if($rules -in '0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
                        'docs/RC11-Finance.md','tools/Pack-Finance65.mjs','ClubFinance65.csv','FinanceLedger65.cs',
                        'FinanceTerms65.cs','FinanceDesk65.cs','FinanceForecast65.cs','tests/FinanceShadow65.cs','tests/FinanceChecks65.cs'
                        'Opening11.cs','Snapshots11.cs','OwnerStart11.cs','tests/Rc11Checks.cs','tests/Rc11Screens.cs',
                        'tools/Pack-RC11.py','tools/Audit-RC11.py','tools/Check-RC11.ps1','docs/RC11-Data.md',
                        'docs/RC12-Integration.md','tests/Rc12Checks.cs','tools/Audit-RC12.py','tools/Check-RC12.ps1',
                        'tools/Startup-RC7.cs','Start-Control-RC10.cmd'
                    }
                    if($rules -in '0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
                        'docs/RC9-Integration.md','tests/Rc9Checks.cs','tests/Rc9Decade.cs','tests/Rc9Report.cs',
                        'tools/Check-RC9.ps1','tools/Summarize-RC9.py','tools/RC9-runs.csv'
                        if($rules -in '0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
                            'docs/RC10-Integration.md','docs/RC10-Data.md','tests/Rc10Checks.cs','tests/Rc10Replay.cs',
                            'tests/Rc10Audit.cs','tests/Rc10Forfeits.cs','tools/Stage-RC10.py','tools/Followup-RC10.py',
                            'Emergency88.cs','Roster88.cs','GoalieGame88.cs','Funding65.cs'
                        }
                    }else{'research/g84/PickOwners84.parquet','research/g84/DraftWeights84.parquet'}
                    if($rules -in '0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
                        'OpeningRC8.cs','DevelopmentRC8.cs','tools/Pack-RC8.py','tools/Check-RC8.ps1','tools/Audit-RC8.py','tests/Rc8Snapshot.cs','tests/Rc8Pretest.cs','docs/RC8-Pretest.md'
                    }
                    if($rules -in '0.42.0-rc7-skills','0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows') {
                        'Legacy344.cs','Start-RC6.cmd','Start-RC6-Coop.cmd','tools/Pack-RC7.py','tools/Audit-RC7.py',
                        'tests/Rc7Skills.cs','tests/Rc7Cards.cs','tests/Rc7Career.cs','tests/Rc7Coop.cs','tests/Rc7Ice.cs'
                        'CountryFacts64.csv','Captains64.csv','StaffMail64.cs','StaffDesk64.cs','CoachSignals64.cs','FinanceSignals64.cs',
                        'Importance64.cs','docs/RC6-Staff.md','tests/Rc6Quota.cs','tests/Rc6Staff.cs','tests/Rc6Importance.cs',
                        'tests/Rc6Coverage.cs','tests/Rc6Finance.cs','tools/Check-RC6.ps1','docs/RC6-Sources.md'
                        if($rules -notin '0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){'docs/RC6-Coverage.csv'}
                    }
                    if($rules -in '0.42.0-rc5-leagues','0.42.0-rc5-country','0.42.0-rc6-staff','0.42.0-rc7-skills','0.42.0-rc8-pretest','0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows') {
                        'docs/RC5-Leagues.md','docs/RC5-Sources.md','docs/RC5-World.md','docs/RC5-Finance.md','docs/Waivers87.md',
                        'CareerWorld86.cs','ClubMoney86.cs','StaffAdvice86.cs','DraftPlan86.cs','MarketPaths87.cs',
                        'Listings87.cs','ListingBidders87.cs','ListingDesk87.cs','WaiverDesk87.cs','WaiverRules87.cs','WaiverSettlement87.cs',
                        'tools/Check-RC5.ps1','tests/Rc5Overview.cs','tests/Rc5World.cs','tests/Rc5Money.cs','tests/Rc5Advice.cs',
                        'tests/Rc5Paths.cs','tests/Rc5Listings.cs','tests/Rc5Waivers.cs','tests/Rc5Menus.cs'
                    }
                }
            }
            if($rules -in '0.42.0-rc9-integration','0.42.0-rc10-integration','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save','0.42.0-rc14-windows'){
                if($names -match '(^research/|_research[.]json|[.](parquet|jsonl)$|^docs/.*[.](csv|log|html|png|txt)$)'){
                    throw "Research or legacy output in $kind"
                }
            }
            if($v -in '0.42.0-rc19-integration','0.42.0-rc20-integration','0.42.0-rc21-integration','0.42.0-rc22-integration','0.42.0-rc25-integration','0.42.0-rc26-integration','0.42.0-rc27-integration','0.42.0-rc28-integration','0.42.0-rc29-integration','0.42.0-rc30-integration','0.42.0' -and ($names -match '(^|/)LocalPlayers/|(^|/)intake-076[.](jpg|txt)$')){throw 'Local profile'}
            foreach($n in $need) { if($n -cnotin $names){throw "Missing $kind $n"} }
            if($kind -eq 'Source' -and (Compare-Object $expected $names -CaseSensitive)) {throw 'Source archive differs from index'}
            if($kind -eq 'Windows' -and ($names | Where-Object {
                $_ -match '[.]cmd$' -and $_ -notin $need
            })) {throw 'Unexpected Windows content'}
            if($kind -eq 'Windows' -and ($names -match '(^Guest|Coop|Two-Players|^tests/|^tools/|^docs/|[.](cs|ps1|pdb)$)')){throw 'Unexpected Windows content'}
            if($kind -ne 'Windows' -and ($entries | Where-Object { ( $_.Name -in $hostFiles -or $_.Name -in 'Birth9.csv','Birth21.csv','people21.csv' ) })) {throw 'Private data in archive'}
            if(($names|Sort-Object -Unique).Count -ne $entries.Count -or ($names -match '(^|/)(artifacts/|PublicPositions32[.]csv$|OpeningSides32[.]dat$)|[.]hcoop|[.]bak$|club-[0-9]+[.]xml|^[./]?[.]/')){throw 'Unexpected ZIP contents'}
            foreach($entry in $entries) {
                $s=$entry.Open()
                try {
                    if($kind -eq 'Source'){ $s.CopyTo([IO.Stream]::Null) }
                    else {
                        $n=$entry.FullName
                        if((Get-FileHash -InputStream $s).Hash -ne (Get-FileHash -LiteralPath "artifacts/windows/$n").Hash){throw "Digest $kind $n"}
                    }
                } finally { $s.Dispose() }
            }
            Write-Host "PASS $kind $($entries.Count) files"
        } finally { $zip.Dispose() }
        $digests+=((Get-FileHash $path).Hash.ToLowerInvariant()+'  '+(Split-Path $path -Leaf))
    }
    $digests+=((Get-FileHash 'artifacts/windows/HockeyOffice.exe').Hash.ToLowerInvariant()+'  windows/HockeyOffice.exe')
    $digests|Set-Content "artifacts/SHA256-$v.txt" -Encoding ASCII
    Write-Host "Windows EXE SHA256 $((Get-FileHash 'artifacts/windows/HockeyOffice.exe').Hash)"
    $digests
} finally { Pop-Location }
