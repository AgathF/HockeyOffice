#requires -Version 7.2
# Paired experiment, no changes to the game workspace.
[CmdletBinding()]
param([string]$CompilerPath)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    if(!$CompilerPath){
        $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        $CompilerPath=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    .\build.ps1 -Study HockeyOffice.PerfStudy1 -CompilerPath $CompilerPath
    $work=(New-Item -ItemType Directory -Force artifacts/perf1-index).FullName
    $response=[IO.File]::ReadAllText("$PWD/artifacts/Study.exe.rsp")
    $sources=@{
        'CommerceArchive21'=@{
            'var current=First21(Date);'='if(PerfStudy1.FullHistory21)return;var current=First21(Date);'
            'if(!(e.Detail6?.StockPaid>0)'='if(PerfStudy1.FullHistory21 || !(e.Detail6?.StockPaid>0)'
        }
        'ClubStaff232'=@{'Guid.NewGuid().ToString("N")'='PerfStudy1.BidLabel1()'}
    }
    foreach($file in 'InternationalDeals85','DayMarket42','LeagueMarket24','ListingBidders87','Listings87','LeagueDecisions24'){
        $sources[$file]=@{'Wire.NewId()'='PerfStudy1.BidLabel1()'}
    }
    foreach($file in $sources.Keys){
        $path=(Get-Item -LiteralPath "$file.cs").FullName
        $code=[IO.File]::ReadAllText($path)
        foreach($key in $sources[$file].Keys){
            if(!$code.Contains($key)){throw "missing pattern in $file"}
            $code=$code.Replace($key,$sources[$file][$key])
        }
        $copy=Join-Path $work ($file.Replace('\','-')+'.cs')
        if(!$response.Contains($path)){throw "missing source $path"}
        $response=$response.Replace($path,$copy)
        [IO.File]::WriteAllText($copy,$code)
    }
    $rsp=Join-Path $work 'Index1.rsp'
    [IO.File]::WriteAllText($rsp,$response.Replace('\Study.exe"','\Index1.exe"'),[Text.Encoding]::UTF8)
    & $CompilerPath /noconfig /define:PERF_INDEX1 "@$rsp"
    if($LASTEXITCODE){throw 'Diagnostic build failed'}
} finally { Pop-Location }
