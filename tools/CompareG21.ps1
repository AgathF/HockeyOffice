# Join only anonymous diagnostics. This does not certify the physical route.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string[]]$HostLog,
    [Parameter(Mandatory)][string[]]$GuestLog,
    [ValidateSet('pipe-tls','tcp-tls')][string]$Transport='tcp-tls',
    [ValidateRange(1,3)][int]$Seat=1
)
$ErrorActionPreference='Stop'
function Read-G21Rows([string[]]$Files,[string]$Side) {
    $rows=foreach($item in $Files) {
        if ((Get-Content -LiteralPath $item -Encoding UTF8 -TotalCount 1) -cne 'utc;transport;role;slot;event;day;version;public_sha256') {throw 'Unexpected diagnostic header'}
        foreach($row in Import-Csv -LiteralPath $item -Delimiter ';' -Encoding UTF8) {
            if ($row.transport -cne $Transport -or $row.role -notin @('host','guest') -or $row.slot -notmatch '^[0-3]$') {throw 'Wrong transport or role'}
            if ($row.role -ceq $Side -and $row.slot -eq "$Seat" -and $row.event -ceq 'State') {
                if ($row.day -notmatch '^\d+$' -or $row.version -notmatch '^\d+$' -or [Convert]::FromBase64String($row.public_sha256).Length -ne 32) {throw 'Invalid public snapshot'}
                $row
            }
        }
    }
    if (!$rows) {throw "No $Side snapshots. Check transport and seat."}
    $rows
}
$server=@(Read-G21Rows $HostLog 'host')
$client=@(Read-G21Rows $GuestLog 'guest')
foreach ($row in $client) {
    $candidates=@($server | Where-Object { $_.day -eq $row.day -and $_.version -eq $row.version })
    if (!$candidates.Count -or $row.public_sha256 -cnotin $candidates.public_sha256) {throw "Missing or different host state at day $($row.day), revision $($row.version)"}
}
$days=@($client.day | ForEach-Object {[int]$_} | Sort-Object -Unique)
if ($days.Count -lt 2 -or $days[1] -ne $days[0]+1) {throw 'Need snapshots across one day with both players ready'}
"PASS $Transport seat $Seat, $($client.Count) guest snapshots matched the host, days $($days -join ','). Confirm devices, networks and the scenario separately."
