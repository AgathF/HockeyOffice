# Run this script from the extracted test kit. Only pipes and loopback are used.
[CmdletBinding()]
param([ValidateSet('pipe','tcp','both')][string]$Transport='both')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$session=[IO.Directory]::CreateDirectory((Join-Path $root ('Result-'+[guid]::NewGuid().ToString('N')))).FullName
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_G21_LOG,$env:HOCKEY_OPENING31)
$failed=[Collections.Generic.List[string]]::new()
function Set-G21Profile([string]$Name) {
    $env:HOCKEY_HOME=$env:TEMP=$env:TMP=[IO.Directory]::CreateDirectory("$session\private\$Name").FullName
    $env:HOCKEY_G21_LOG=$null
    $env:HOCKEY_OPENING31=$null
}
function Invoke-G21Check([string]$Name,[string]$Program,[string[]]$Params) {
    & $Program @Params 2>&1 | Tee-Object -FilePath "$session\$Name.log"
    $rc=$LASTEXITCODE
    "$Name;$rc" | Add-Content "$session\codes.csv" -Encoding ASCII
    if ($rc) {$failed.Add($Name)}
}
try {
    Write-Output "Results $session"
    Set-Content "$session\codes.csv" 'test;exit_code' -Encoding ASCII
    if ($Transport -ne 'tcp') {
        Set-G21Profile 'entry'
        $env:HOCKEY_G21_LOG='1'
        Invoke-G21Check 'entry' "$root\Checks.exe" @('IpChecks')
        if (!$failed.Contains('entry')) {
            $audit=(Get-ChildItem "$env:HOCKEY_HOME\IP-Check-Logs\*.csv").FullName
            & "$root\CompareG21.ps1" -HostLog $audit -GuestLog $audit -Transport pipe-tls | Tee-Object "$session\audit-check.log"
            Copy-Item -LiteralPath $audit -Destination "$session\audit.csv"
        }
        Set-G21Profile 'guards'
        Invoke-G21Check 'guards' "$root\Checks.exe" @('IpGuardChecks')
        Set-G21Profile 'screens'
        Invoke-G21Check 'screens' "$root\Screens.exe" @("$session\screens")
    }
    foreach ($mode in 'pipe','tcp') {
        if ($Transport -ne 'both' -and $Transport -ne $mode) {continue}
        Set-G21Profile "link-$mode"
        Invoke-G21Check "link-$mode" "$root\TCP\LinkChecks.exe" @($mode)
        foreach ($suite in 'g2','g21') {
            $name="$suite-$mode"
            Set-G21Profile $name
            $params=@($mode,"$session\$name.csv")
            if ($suite -eq 'g21') {$params+='ip'}
            Invoke-G21Check $name "$root\TCP\HockeyCheck.exe" $params
            if (!$failed.Contains($name)) {
                & "$root\TCP\CheckG2Log.ps1" "$session\$name.csv" -Transport $mode | Tee-Object "$session\$name-check.log"
                $log=Get-Content -LiteralPath "$session\$name.log" -Raw
                $markers=@('PASS child input with and without BOM','PASS G321 all 2 clients, public shootout','PASS G321 all 4 clients, public shootout','PASS 234 public state / privacy checks')
                if($suite -eq 'g21'){$markers+=@('PASS G21 bilateral sale','PASS G21 three managers')}
                foreach($marker in $markers){if(!$log.Contains($marker)){throw "Missing $marker in $name"}}
            }
        }
    }
    Write-Output "Keep private/ local. Results $session"
    if($failed.Count){throw "Failed tests: $($failed -join ', '). Check codes.csv and the corresponding log."}
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_G21_LOG,$env:HOCKEY_OPENING31=$before
}
