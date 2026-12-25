#requires -Version 7.2
[CmdletBinding()]
param([ValidateSet('Opening','Cases','Legacy')][string]$Mode='Cases',
      [string]$August,[string]$July,[ValidateRange(1,4)][int]$Workers=2)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $run=(New-Item -ItemType Directory -Path ("artifacts/ai17-"+[Guid]::NewGuid().ToString('N'))).FullName
    Write-Output $run
    if($Mode -eq 'Opening'){
        .\build.ps1 -Study HockeyOffice.Opening17
        $exe=(Get-Item artifacts/tests/Study.exe).FullName
        $seeds=42191,71473,99017,183221,284113,375019,74699,186581
        @($seeds)+@('repeat') | ForEach-Object -Parallel {
            $seed=if($_ -eq 'repeat'){42191}else{$_}
            & $using:exe $seed "$using:run/$_" > "$using:run/$_.log"
            if($LASTEXITCODE){throw "Opening $_"}
        } -ThrottleLimit $Workers
        $check=Get-Content "$run/42191.log" | Where-Object {$_ -notlike 'TIME*'}
        $repeat=Get-Content "$run/repeat.log" | Where-Object {$_ -notlike 'TIME*'}
        if(Compare-Object $check $repeat -CaseSensitive -SyncWindow 0){throw 'Repeat mismatch'}
        $all=foreach($seed in $seeds){
            $rows=Get-Content "$run/$seed.log"
            if($rows[-1] -notlike 'TIME 08/22/2026*' -or ($rows -match '^O\|').Count -ne 21){throw "Incomplete $seed"}
            $rows
        }
        $deals=$all -match '^D\|' | ForEach-Object {
            $x=$_.Split('|')
            if($x[3] -in 'обмен','переход','свободный агент'){
                [pscustomobject]@{buyer=$x[2];kind=$x[3];player=$x[4]}
            }
        }
        $courses=$all -match '^O\|' | ForEach-Object {
            $x=$_.Split('|')
            [pscustomobject]@{club=$x[2];plan=$x[3]}
        }
        $deals | Group-Object kind -NoElement
        $changed=$courses | Group-Object club | Where-Object {($_.Group.plan | Sort-Object -Unique).Count -gt 1}
        Write-Output "PASS repeat, clubs with different courses $($changed.Count), decisions $($deals.Count), players $(($deals.player|Sort-Object -Unique).Count)"
    }else{
        .\build.ps1 -Study HockeyOffice.AI17
        if($Mode -eq 'Cases'){
            & .\artifacts\tests\Study.exe market staff flow season money loans
        }else{
            if((Get-FileHash -LiteralPath $July).Hash -ne '069A721D2EB72FF48BD370D2EE2C0083EA50E3B672D62E577B91B1448C45F238'){throw 'RC16 July fixture'}
            Copy-Item -LiteralPath $July -Destination "$run/july.xml"
            Copy-Item -LiteralPath $August -Destination "$run/august.xml"
            & .\artifacts\tests\Study.exe "$run/august.xml" "$run/july.xml"
        }
        if($LASTEXITCODE){throw "Failed $Mode"}
    }
}finally{Pop-Location}
