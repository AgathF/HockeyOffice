#requires -Version 7.2
[CmdletBinding()]
param([string]$Control='artifacts/fixed/Study.exe',
      [string]$Candidate='artifacts/candidate/Study.exe',
      [string]$K1)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
Push-Location $root
try {
    $binaries=@{A=(Get-Item -LiteralPath $Control); B=(Get-Item -LiteralPath $Candidate)}
    if($binaries.A.VersionInfo.ProductVersion -cne '0.42.0-rc17-market-fix' -or
       $binaries.B.VersionInfo.ProductVersion -cne '0.42.0-rc17-club-ai-v2'){throw 'Expected market fix and Club AI v2 controls'}
    $output=(New-Item -ItemType Directory -Path ('artifacts/time-'+[guid]::NewGuid().ToString('N'))).FullName
    Write-Output $output
    $samples=@('opening')
    if($K1){
        $slot=Get-Item -LiteralPath $K1
        $samples+='K1'
    }
    foreach($sample in $samples){
        $params=if($sample -eq 'opening'){@()}else{@($slot.FullName,'3')}
        $observations=@{}
        $elapsed=@{A=0.0;B=0.0}
        $cpu=@{A=0.0;B=0.0}
        foreach($key in 'A1','B1','B2','A2'){
            # Keep both versions serial and out of any running season study.
            if(Get-Process -Name Study -ErrorAction SilentlyContinue){throw 'Another Study process is active'}
            $version=$key.Substring(0,1)
            $exe=$binaries[$version].FullName
            $path=Join-Path $output "$sample-$key.log"
            if($sample -eq 'opening'){& $exe > $path}else{& $exe @params > $path}
            if($LASTEXITCODE){throw "Failed $sample $key"}
            $data=Get-Content -LiteralPath $path
            if($data[-1] -notlike 'PASS * days' -or
               $data[0] -notmatch '^Advance (\d+) -> (\d+) ms/day ([0-9.]+) CPU ms/day ([0-9.]+) offers (\d+)$'){
                throw "Unexpected output $sample $key"
            }
            $elapsed[$version]+=[double]$Matches[3]/2
            $cpu[$version]+=[double]$Matches[4]/2
            $result=$Matches[1]+'/'+$Matches[2]+'/'+$Matches[5]+($data[1..($data.Count-1)] -join '|')
            if($observations.ContainsKey($version) -and $observations[$version] -cne $result){
                throw "Repeated decisions differ $sample $version"
            }
            $observations[$version]=$result
            Write-Output "$sample $key $($data[0])"
        }
        foreach($version in 'A','B'){
            Write-Output ("PASS $sample $version mean ms/day {0:F2} CPU ms/day {1:F2}" -f $elapsed[$version],$cpu[$version])
        }
    }
} finally { Pop-Location }
