# Run after VerifyRolling.ps1, sequentially. Every sample uses a fresh process.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Pair,[string]$Executables=$Pair,
      [Parameter(Mandatory)][string]$Output,[int[]]$Days=@(150,231,364,365),
      [ValidateRange(1,21)][int]$Samples=3)
$ErrorActionPreference='Stop'
$root=(New-Item -ItemType Directory -Path $Output).FullName
$rows=@(
    foreach($d in $Days){
        foreach($n in 1..$Samples){
            $versions=if($n%2){'0.41.2','0.41.3'}else{'0.41.3','0.41.2'}
            foreach($version in $versions){
                $slot=(Get-Item "$Pair\$version\day-$d.xml")
                $data=& "$Executables\$version\Verify.exe" $root timing $slot.FullName
                if($LASTEXITCODE){throw "Timing failed: $d $version"}
                $cells=$data.Split(';')
                if([int]$cells[0] -ne $d -or $cells.Count -ne 4){throw "Unexpected sample: $data"}
                [pscustomobject]@{Version=$version;Day=$d;Run=$n;Games=$cells[1];Bytes=$slot.Length;
                    ReadMs=$cells[2].Replace(',','.');WriteMs=$cells[3].Replace(',','.')}
            }
        }
    }
)
$rows | Export-Csv "$root\times.csv" -NoTypeInformation -Encoding UTF8 -Delimiter ';'
foreach($group in ($rows | Group-Object Day,Version)){
    $r=@($group.Group | ForEach-Object {[double]$_.ReadMs} | Sort-Object)
    $w=@($group.Group | ForEach-Object {[double]$_.WriteMs} | Sort-Object)
    $i=[int][Math]::Floor($Samples/2)
    "$($group.Name) $($group.Group[0].Bytes) bytes, median of $Samples, read $($r[$i]) ms, write $($w[$i]) ms"
}
