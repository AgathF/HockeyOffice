#requires -Version 7.2
param([Parameter(Mandatory)][string]$Root,[Parameter(Mandatory)][string]$Tables)
$ErrorActionPreference='Stop'
$Root=(Resolve-Path $Root).Path
$series="$Root/candidate17"
$pin=Get-Content "$series/checked.json" -Raw | ConvertFrom-Json
if($pin.version -cne '0.42.0-rc17-ai' -or (Get-FileHash $pin.ready).Hash -ne $pin.readyHash){throw 'Game'}
$r=Get-Content $pin.ready -Raw | ConvertFrom-Json
if((Get-FileHash $r.windowsZip).Hash -ne $pin.zip){throw 'Archive'}
$seals=Import-Csv "$Tables/seals.csv"
$worlds=Import-Csv "$Tables/careers.csv"
$work=[IO.Directory]::CreateDirectory("$Root/gate-groups").FullName
$bin="$work/bin"
if(!(Test-Path $bin)){[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)}
if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $pin.exe){throw 'Binary'}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/GateCopy.exe" "$PSScriptRoot/../Acceptance17/Read17.cs" "$PSScriptRoot/GateCopy.cs"
if($LASTEXITCODE){throw 'Compile'}
$study=(Get-FileHash "$bin/GateCopy.exe").Hash
$pending=foreach($game in Import-Csv "$Tables/gateReview.csv" | Where-Object {$_.league -eq 'ВХЛ' -and $_.flag -eq '0'}){
    $id=$game.id
    $day=([datetime]::ParseExact($game.date,'yyyy-MM-dd',[cultureinfo]::InvariantCulture)-[datetime]::new(2026,8,1)).Days
    $prior=$seals | Where-Object {$_.id -eq $id -and [int]$_.day -lt $day} | Select-Object -Last 1
    if(!$prior -or $day-[int]$prior.day -gt 30){throw "Missing checkpoint for $id $day"}
    # Previously completed single-fixture copies remain usable for exactly their pair.
    $single="$Root/gate-$id-$($day)b"
    if(Test-Path "$single/receipt.json"){
        $receipt=Get-Content "$single/receipt.json" -Raw | ConvertFrom-Json
        if($receipt.id -ne $id -or $receipt.target -ne $day -or $receipt.exe -ne $pin.exe -or
            (Get-FileHash "$single/result.csv").Hash -ne $receipt.result -or
            (Get-FileHash "$single/slot.xml").Hash -ne $receipt.opening){throw 'Evidence'}
        $first=(Get-Content "$single/result.csv" -TotalCount 1).Split(';')
        if($first[2..3] -contains $game.slot -and $first[2..3] -contains $game.opponent){continue}
    }
    $clubs=@([int]$game.slot,[int]$game.opponent) | Sort-Object
    [pscustomobject]@{world=$id;prior=$prior;group="$id-$($prior.day)";day=$day;line="$day;$($clubs[0]);$($clubs[1])"}
}
foreach($part in $pending | Group-Object group){
    $world=$part.Group[0].world
    $before=$part.Group[0].prior
    $from=[int]$before.day
    $until=($part.Group.day | Measure-Object -Maximum).Maximum
    $case=@($worlds | Where-Object {$_.id -eq $world})
    if($case.Count -ne 1 -or $until -gt [int]$case[0].days){throw 'Case'}
    $path="$work/$($part.Name)"
    $lines=@($part.Group.line | Sort-Object -Unique)
    if(Test-Path "$path/receipt.json"){
        $receipt=Get-Content "$path/receipt.json" -Raw | ConvertFrom-Json
        if($receipt.id -ne $world -or $receipt.target -ne $until -or $receipt.seal -ne $before.seal -or
            $receipt.study -ne $study -or $receipt.exe -ne $pin.exe -or
            (Get-FileHash "$path/result.csv").Hash -ne $receipt.result -or
            (Get-FileHash "$path/slot.xml").Hash -ne $receipt.opening -or
            (Compare-Object $lines (Get-Content "$path/fixtures.csv"))){throw "Evidence $path"}
        continue
    }
    $d=@(Get-Item "$series/careers/$world/segment-*/day-$('{0:d5}' -f $from)" | Where-Object {(Get-FileHash "$($_.FullName)/seal").Hash -eq $before.seal})
    if($d.Count -ne 1){throw 'Seal'}
    $sha=(Get-Content "$($d[0].FullName)/seal" -Raw).Split(';')[6]
    [void][IO.Directory]::CreateDirectory($path)
    foreach($file in 'slot.xml','seal','rows.csv'){Copy-Item "$($d[0].FullName)/$file" "$path/$file"}
    if((Get-FileHash "$path/slot.xml").Hash -ne $sha){throw 'Input'}
    $lines | Set-Content "$path/fixtures.csv" -Encoding utf8
    & "$bin/GateCopy.exe" $path $from $until $case[0].seed $case[0].slot
    if($LASTEXITCODE){throw "Diagnostic $world $from"}
    if((Get-FileHash "$path/slot.xml").Hash -ne $sha -or @(Get-Content "$path/result.csv").Count -ne 3*$lines.Count){throw 'Copy'}
    [ordered]@{study=$study;exe=$pin.exe;opening=$sha;id=$world;from=$from;target=$until;seal=$before.seal;
        result=(Get-FileHash "$path/result.csv").Hash} | ConvertTo-Json | Out-File "$path/receipt.json" -Encoding utf8 -NoClobber
    Write-Output "PASS $world $from to $until / $($lines.Count) fixtures"
}
