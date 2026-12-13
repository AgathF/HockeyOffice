# Run from either clean two-PC kit. Only validated CSV rows ever enter the output.
[CmdletBinding()]
param([ValidateSet('host','guest')][Parameter(Mandatory)][string]$Role)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$mode=(Get-Content -LiteralPath "$root\Scenario.txt" -Raw).Trim()
if($mode -cnotin @('LAN','IP')){throw 'Wrong kit'}
$dir=Join-Path $root 'IP-Check-Private\IP-Check-Logs'
$header='utc;transport;role;slot;event;day;version;public_sha256'
$rows=[Collections.Generic.List[string]]::new()
$stamp='[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z'
$event='(Open|Stop|End|Invite|Revoke|Exclude|Accepted|Return|Refused|Expired|Version|Pin|Timeout|Unreachable|Permission|Busy|Disconnected|Invalid)'
foreach($file in Get-ChildItem -LiteralPath $dir -File -Filter 'G21-*.csv'){
    if($file.Length -gt 3MB -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid input file'}
    $lines=[IO.File]::ReadAllLines($file.FullName)
    if($lines[0] -cne $header){throw 'Unexpected log header'}
    foreach($line in ($lines | Select-Object -Skip 1)){
        if($line -cmatch "^$stamp;tcp-tls;$Role;[0-3];State;[0-9]{1,9};[0-9]{1,19};[a-zA-Z0-9+/]{43}=$"){
            if([Convert]::FromBase64String($line.Split(';')[7]).Length -ne 32){throw 'Invalid digest'}
        } elseif($line -cnotmatch "^$stamp;tcp-tls;$Role;[0-3];$event;;;$"){
            throw 'Unexpected line. Use a fresh kit for each role and scenario.'
        }
        $rows.Add($line)
    }
}
if(!($rows -cmatch ';State;')){throw 'No public snapshots. Verify the connection and the selected role.'}
$path=Join-Path $root ("0.41.6-$mode-$Role-"+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'.csv')
if(Test-Path -LiteralPath $path){throw 'Output exists'}
[IO.File]::WriteAllLines($path,[string[]](@($header)+@($rows | Sort-Object)),[Text.Encoding]::UTF8)
Write-Output "Share this CSV only: $path"
