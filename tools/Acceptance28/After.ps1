param([string]$Folder='artifacts/four',[switch]$WaitForMatrix)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$bin=(Resolve-Path 'artifacts/bin28').Path
# Independent post-season control. All writes are on fresh copies outside the nine careers.
$queue=@((Import-Csv "$PSScriptRoot/runs.csv").id)
$running=@{}
$failed=0
while($queue.Count -or $running.Count){
    foreach($id in @($running.Keys)){
        $proc=$running[$id]
        if(!$proc.HasExited){continue}
        $proc.WaitForExit()
        $line=Get-Content "$root/$id/next.log" -Tail 1
        "$id $line"
        if($proc.ExitCode -ne 0 -or $line -notmatch '^PASS next .*day=1462 '){$failed++}
        $running.Remove($id)
    }
    foreach($id in @($queue)){
        if($running.Count -ge 3){break}
        $dir="$root/$id"
        if(!(Select-String -Quiet -Pattern '^PASS 1461' "$dir/run.log")){
            if($WaitForMatrix -and !(Select-String -Quiet -Pattern '^FAIL ' "$dir/run.log")){continue}
            "$id no final checkpoint"
            $failed++
        }else{
            if(Test-Path "$dir/next.log"){throw "Already tested $id"}
            $proc=Start-Process -FilePath "$bin/Probe28.exe" -WorkingDirectory $PWD.Path -WindowStyle Hidden -ArgumentList @('next',('"'+$dir+'/1461.xml"')) -RedirectStandardOutput "$dir/next.log" -RedirectStandardError "$dir/next-error.log" -PassThru
            $proc.PriorityClass='BelowNormal'
            $running[$id]=$proc
        }
        $queue=@($queue|Where-Object {$_ -ne $id})
    }
    if($queue.Count -or $running.Count){Start-Sleep -Seconds 5}
}
if($failed){throw "$failed incomplete follow-ups"}
