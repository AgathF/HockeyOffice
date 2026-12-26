#requires -Version 7.2
# Local single-player Windows package. Run after build.ps1 -Package in a scratch checkout.
param([Parameter(Mandatory)][string]$Slots,[Parameter(Mandatory)][string]$Receipt,[switch]$Preflight)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$receiptFile=[IO.Path]::GetFullPath($Receipt)
if(Test-Path -LiteralPath $receiptFile){throw 'Use a fresh receipt path'}
$v=(Get-Content -LiteralPath "$root/VERSION" -Raw).Trim()
$expected=if($Preflight){'0.42.0-rc18-finance'}else{'0.42.0-rc18-integration'}
if($v -cne $expected){throw "Expected $expected"}
$zip="$root/artifacts/HockeyOffice-Windows-$v.zip"
$exe="$root/artifacts/windows/HockeyOffice.exe"
function Get-Digest18([string]$file){ (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant() }
$hash=Get-Digest18 $exe
$archive=Get-Digest18 $zip
$checks=[ordered]@{}
foreach($mode in 'start','starts','ui','stops'){
    if($mode -eq 'stops'){
        $result=@(& "$PSScriptRoot/Check-StopsV2.ps1" -Slots $Slots)
        foreach($row in 'V1 730 -> 735','K2 731 -> 737','V3 731 -> 739'){
            if($result -cnotcontains "PASS Windows ZIP $row save/reload"){throw "Missing $row"}
        }
        if(@($result -match 'deals=[1-9]').Count -ne 3){throw 'No active trade'}
    }else{
        $result=@(& "$PSScriptRoot/Check-Fund16.ps1" -Mode $mode)
        if($mode -eq 'starts' -and @($result -match '^PASS .+ 84 clubs / save / reload / next day').Count -ne 3){throw 'Starts'}
        if($mode -eq 'ui' -and (!($result -match 'PASS Windows UI') -or !($result -match 'PASS Windows budget'))){throw 'Desks'}
    }
    if($LASTEXITCODE -or (Get-Digest18 $exe) -cne $hash -or (Get-Digest18 $zip) -cne $archive){throw "Changed package or error in $mode"}
    $checks[$mode]='PASS'
    $result
}
$r=[ordered]@{date=[DateTimeOffset]::Now.ToString('o');version=$v;exeSha256=$hash;windowsZipSha256=$archive;checks=$checks}
[IO.File]::WriteAllText($receiptFile,($r | ConvertTo-Json -Depth 4))
Write-Output "PASS $v $hash"
