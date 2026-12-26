#requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('Core','Privacy','UI','Growth','Business','Calendar','Rare','Long','Package','Cross')]
    [string[]]$Group=@('Core'),
    [string]$OldCopies,
    [ValidateRange(60,200)][int]$Days=86
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$wasHome=$env:HOCKEY_HOME
$wasFinance=$env:HOCKEY_FINANCE_RC10
Push-Location $root
try {
    $out=(New-Item -ItemType Directory -Path "artifacts/check-g9-$([guid]::NewGuid().ToString('N'))").FullName
    $env:HOCKEY_HOME=$out
    $env:HOCKEY_FINANCE_RC10=$null
    Write-Output $out
    function Invoke-HockeyStudy9([string]$Name,[string[]]$Parameters=@()) {
        & .\build.ps1 -Study "HockeyOffice.$Name"
        & .\artifacts\tests\Study.exe @Parameters
        if($LASTEXITCODE){throw "$Name returned $LASTEXITCODE"}
    }
    & .\build.ps1 -Package:($Group -contains 'Package')
    foreach($part in $Group){
        switch($part){
            Core {
                if($OldCopies){ Invoke-HockeyStudy9 Release9 @((Get-Item -LiteralPath $OldCopies).FullName) }
                else{ Invoke-HockeyStudy9 Release9 }
                foreach($study in 'Gate9','Class9Test','YouthDeals9Test','IceTest9','Exit9Test'){Invoke-HockeyStudy9 $study}
            }
            Cross {Invoke-HockeyStudy9 Cross9Test}
            Privacy {
                Invoke-HockeyStudy9 IntelTest9 @("$out/Intel.csv")
                Invoke-HockeyStudy9 Judgement9Test
                Invoke-HockeyStudy9 PrivacyDesk9Test
                Invoke-HockeyStudy9 Scouting36Checks @("$out/desk",'solo')
            }
            UI {
                Invoke-HockeyStudy9 Office9Test @("$out/Office.csv")
                Invoke-HockeyStudy9 YouthDesk9Test
                Invoke-HockeyStudy9 CoachDesk9Test
            }
            Growth {
                foreach($study in 'Dates9Test','Body9Test','Learn9Test','BenchTest9','Intern9Test','Paths9Test'){Invoke-HockeyStudy9 $study}
                Invoke-HockeyStudy9 Generations9 @('--demo')
                Invoke-HockeyStudy9 Outcomes9 @('lag',"--output=$out")
            }
            Business {
                Invoke-HockeyStudy9 Finance18 @('calendar','market','window','queue')
                Invoke-HockeyStudy9 Fund16Checks @('income','loans','rules','queue')
                Invoke-HockeyStudy9 FinanceChecks65 @('debt','rc12')
                Invoke-HockeyStudy9 Rosters18
                Invoke-HockeyStudy9 Staff18 @('unit')
            }
            Calendar { Invoke-HockeyStudy9 Calendar9 @("$out/calendar.csv","$Days") }
            Rare {
                Invoke-HockeyStudy9 Generations9 @('2400',"$out/balance")
                Invoke-HockeyStudy9 Outcomes9 @('panel','rates','lag','route',"--output=$out/balance")
            }
            Long { & .\tools\Check-Era9.ps1 }
            Package { & .\tools\Cold9.ps1 }
        }
    }
} finally {
    $env:HOCKEY_HOME=$wasHome
    $env:HOCKEY_FINANCE_RC10=$wasFinance
    Pop-Location
}
