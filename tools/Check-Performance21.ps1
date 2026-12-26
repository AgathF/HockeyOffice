#requires -Version 7.2
# Run only on a local copy of a normalized RC20 solo slot. Never overwrite it.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Snapshot,
    [ValidateSet('Opening','Fixtures','Season','Other')][string]$Case='Other',
    [ValidateRange(1,60)][int]$Days=7,
    [switch]$Measure
)
$ErrorActionPreference='Stop'
$source=(Resolve-Path -LiteralPath $Snapshot).Path
Push-Location (Split-Path $PSScriptRoot)
try {
    $old=(Get-FileHash -LiteralPath $source).Hash
    $work=New-Item -ItemType Directory -Path "artifacts/check21-$([guid]::NewGuid().ToString('N'))" -Force
    $inputCopy=Join-Path $work 'control.xml'
    Copy-Item -LiteralPath $source -Destination $inputCopy
    .\tools\Index-Perf1.ps1
    $study='.\artifacts\tests\Study.exe'
    $file=& $study prepare $inputCopy
    if($LASTEXITCODE -or !(Test-Path -LiteralPath $file)){throw 'HM46 migration failed'}
    if($Measure){
        $modes=@('io','days')
        if($Case -in 'Opening','Season'){$modes+='ui'}
        foreach($mode in $modes){
            $n=if($mode -eq 'days'){$Days}elseif($mode -eq 'io'){3}else{2}
            & $study $mode $file $n > "$work/$mode.csv" 2> "$work/$mode.log"
            if($LASTEXITCODE){throw "Measurement failed for $mode"}
        }
    }
    & .\artifacts\tests\Index1.exe pair21 $inputCopy $Days > "$work/pair.csv"
    if($LASTEXITCODE -or !(Select-String -Quiet -LiteralPath "$work/pair.csv" -Pattern ',equalSlot,1,bool$')){
        throw 'Final states differ'
    }
    .\build.ps1 -Study HockeyOffice.Performance21
    function Invoke-PerformanceCheck21([string]$Mode){
        if($Mode -in 'compare','storage'){& $study $Mode $inputCopy $file}
        else {& $study $Mode $file}
        if($LASTEXITCODE){throw "Check failed for $Mode"}
    }
    Invoke-PerformanceCheck21 compare
    if($Case -eq 'Opening'){Invoke-PerformanceCheck21 plan}
    if($Case -eq 'Fixtures'){
        Invoke-PerformanceCheck21 pending
        Invoke-PerformanceCheck21 storage
        Invoke-PerformanceCheck21 office
    }
    if((Get-FileHash -LiteralPath $source).Hash -ne $old){throw 'Input changed'}
    "PASS, $Days paired days. Results at $work"
} finally { Pop-Location }
