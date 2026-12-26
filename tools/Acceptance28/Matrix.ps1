param([string]$Folder='artifacts/four',[int]$Days=1461)
$ErrorActionPreference='Stop'
$bin=(Resolve-Path 'artifacts/bin28').Path
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne '99530F0FA3ADE26845A03E5CD1AD13B3ED65B90D4307DE7AA9B26BCA4B401B8E'){throw 'RC28 required'}
$homeDir=(New-Item -ItemType Directory -Path $Folder).FullName
Get-FileHash "$bin/Run28.exe" | Select-Object -ExpandProperty Hash | Set-Content "$homeDir/runner.txt"
$running=@{}
foreach($r in Import-Csv "$PSScriptRoot/runs.csv"){
    $id=$r.id
    $dir=(New-Item -ItemType Directory -Path "$homeDir/$id").FullName
    $args28=@(('"'+$dir+'"'),$r.seed,$r.club,$r.dynamic,$Days)
    $proc=Start-Process -FilePath "$bin/Run28.exe" -WorkingDirectory $bin -WindowStyle Hidden -ArgumentList $args28 -RedirectStandardOutput "$dir/run.log" -RedirectStandardError "$dir/error.log" -PassThru
    $proc.PriorityClass='BelowNormal'
    $running[$id]=$proc
    "$id $($proc.Id)"
}
$failed=0
while($running.Count){
    foreach($id in @($running.Keys)){
        $proc=$running[$id]
        if(!$proc.HasExited){continue}
        $proc.WaitForExit()
        "$id exit $($proc.ExitCode)"
        if($proc.ExitCode -ne 0){$failed++}
        $running.Remove($id)
    }
    if($running.Count){Start-Sleep -Seconds 5}
}
if($failed){throw "$failed incomplete worlds"}
