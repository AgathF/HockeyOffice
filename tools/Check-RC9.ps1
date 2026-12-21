#requires -Version 7.2
param([Parameter(Mandatory)][string]$Destination,
      [Parameter(Mandatory)][string]$Rc8Slot,
      [Parameter(Mandatory)][string]$NewSlot,
      [string]$Runner='artifacts/tests/Study.exe')
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
$before=@{}
try {
    if(Test-Path -LiteralPath $Destination){throw 'Use a fresh destination.'}
    $base=(New-Item $Destination -ItemType Directory).FullName
    $src=Get-FileHash -LiteralPath $Rc8Slot,$NewSlot
    foreach($name in 'HOCKEY_HOME','LOCALAPPDATA','APPDATA','TEMP','TMP'){
        $before[$name]=[Environment]::GetEnvironmentVariable($name)
    }
    function Invoke-OfflineCheck9([string]$case,[string[]]$options) {
        $key=($case+'-'+($options -join '-')).TrimEnd('-')
        $home9=(New-Item (Join-Path $base $key) -ItemType Directory).FullName
        foreach($k in $before.Keys){[Environment]::SetEnvironmentVariable($k,$home9)}
        if($case -eq 'prior'){
            Copy-Item $Rc8Slot "$home9/rc8.hcoop"
            $options=@("$home9/rc8.hcoop")
        }
        if($case -eq 'export'){$options=@($NewSlot)}
        if($case -in 'Scouting36Checks','CheckEconomy41'){$options=@($home9)}
        & $Runner $case @options *> "$base/$key.log"
        $status=$LASTEXITCODE
        "$key;$status"|Add-Content "$base/status.csv" -Encoding UTF8
        Write-Output "$key $status"
    }
    foreach($case in 'prior','export','International85Checks','Routes85Checks','Expiry85Checks',
             'Rc5Paths','Rc5Listings','Rc5Waivers','Rc5Money','Rc6Staff','Rc6Finance',
             'Scouting36Checks','Draft84Checks','CheckEconomy41','Rc5Advice'){
        Invoke-OfflineCheck9 $case @()
    }
    Invoke-OfflineCheck9 'NhlChecks82' @('pay','trade','coop')
    Invoke-OfflineCheck9 'BalanceProbe42' @('form','conditions','styles')
    foreach($mode in 'cash','growth','value','pace','trade','funds','capacity','sale','free'){
        Invoke-OfflineCheck9 'CheckBalance42' @($mode)
    }
    foreach($mode in 'checks','finance','switch','additional'){
        Invoke-OfflineCheck9 'Check7' @($mode)
    }
    foreach($f in $src){
        if((Get-FileHash $f.Path).Hash -ne $f.Hash){throw 'Input fixture changed'}
    }
    if(Select-String -Quiet -Path "$base/status.csv" -Pattern ';(?!0$)'){throw 'Review failed checks in status.csv'}
} finally {
    foreach($name in $before.Keys){[Environment]::SetEnvironmentVariable($name,$before[$name])}
    Pop-Location
}
