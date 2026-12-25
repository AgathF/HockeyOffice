#requires -Version 7.2
param([Parameter(Mandatory)][string]$Acceptance,
    [Parameter(Mandatory)][string]$Manifest,
    [Parameter(Mandatory)][string]$WindowsZip,
    [Parameter(Mandatory)][string]$ExeSha256,
    [string[]]$Case=@('DAL','WSH','DALstop','WSHstop','BUF','FLA','NSH','CGY','CGYok','DALir','WSHir','VAN','CBJ'),
    [switch]$Baseline,[switch]$Capture,[switch]$Detail,[string]$Eves,[switch]$Desk,[string]$Artifacts13)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$Acceptance=(Get-Item -LiteralPath $Acceptance).FullName
$data=Join-Path $Acceptance 'docs/Acceptance14/data'
$r=Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json -AsHashtable
if((Get-FileHash $Manifest).Hash -ne '48F5089979D2355352720A501B9DB0CF90E720B47C1C94B6FA134C940749DC35'){throw 'Wrong RC14 manifest'}
if((git --no-optional-locks -C $Acceptance rev-parse HEAD) -ne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (git --no-optional-locks -C $Acceptance status --porcelain -- docs/Acceptance14/data) -or
   (Get-FileHash $Manifest).Hash -ne (Get-Content "$data/run.json" -Raw | ConvertFrom-Json).readyHash){throw 'Acceptance binding'}
& "$root/tools/Verify-Integration14.ps1" -Manifest $Manifest
$version=if($Baseline){$r.version}else{'0.42.0-rc16-integration'}
if($Baseline -and ($ExeSha256 -ne $r.exeSha256 -or (Get-FileHash $WindowsZip).Hash -ne $r.windowsZipSha256)){throw 'RC14 binary'}
$dir=Join-Path $root "artifacts/Nhl15-$version-$([guid]::NewGuid().ToString('N').Substring(0,8))"
$bin=Join-Path $dir 'windows'
[IO.Compression.ZipFile]::ExtractToDirectory((Get-Item -LiteralPath $WindowsZip).FullName,$bin)
$exe="$bin/HockeyOffice.exe"
if($ExeSha256 -notmatch '^[a-f0-9]{64}$' -or (Get-FileHash $exe).Hash -ne $ExeSha256 -or
   (Get-Item $exe).VersionInfo.ProductVersion -cne $version -or
   (Get-Content "$bin/VERSION" -Raw).Trim() -cne $version){throw 'EXE or VERSION mismatch'}
foreach($name in $r.resources.Keys){
    if($name -notin 'PublicPositions32.csv','OpeningSides32.dat' -and
       (Get-FileHash "$bin/$name").Hash -ne $r.resources[$name]){throw $name}
}
$pe=[Reflection.PortableExecutable.PEReader]::new([IO.File]::OpenRead($exe))
try{
    $meta=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
    $block=$pe.GetSectionData($pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress)
    $seen=@{}
    foreach($h in $meta.ManifestResources){
        $m=$meta.GetManifestResource($h)
        $name=$meta.GetString($m.Name)
        $len=[BitConverter]::ToInt32([byte[]]$block.GetContent([int]$m.Offset,4),0)
        $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([byte[]]$block.GetContent(([int]$m.Offset+4),$len)))
        if($hash -ne $r.embeddedResources[$name] -or $seen.ContainsKey($name)){throw $name}
        $seen[$name]=$true
    }
    if($seen.Count -ne 53){throw 'Embedded tables'}
}finally{$pe.Dispose()}
Write-Output "BOUND $version $ExeSha256 $dir"
$locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$csc=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /langversion:7.3 /codepage:65001 /optimize+ "/reference:$exe" "/out:$bin/ReplayNhl15.exe" "$root/tools/ReplayNhl15.cs"
if($LASTEXITCODE){throw 'Replay driver'}
$plan=@{
    DAL='N1 237 257 60'; WSH='N3 602 623 83'; DALstop='N1 255 257 60'; WSHstop='N3 621 623 83'
    BUF='K1 120 149 54'; FLA='K2 210 238 63,81'; NSH='V2 1126 1156 68'; CGY='V3 1156 1164 57'
    CGYok='K2 1126 1156 57'; DALir='N1 117 123 60'; WSHir='N3 87 107 83'
    VAN='K1 1216 1225 80'; CBJ='N2 848 862 56,67'
    NSHearly='V2 1061 1067 68'; LAKgrace='N3 117 122 64'
    DAL13='N1 117 124 60'; WSH13='N3 87 108 83'; VGK13='K1 180 185 81'; CGY13='K2 1126 1156 57'
}
# The original LTIR and full-contract controls differ from the same dates in Series14.
$archived=@{
    DAL13='E4EC19F67DAADA6663BCFD1EAF6449C9915B5F74457E79F3AAE218871ADBAF81'
    WSH13='6E67C50E56FCC4612421E0B2DD536369DEAA974E19CF3E74E33D54D023F0B0DA'
    VGK13='3A1B8DDD720272B9587C2ED112B0031EE4B5C5F6AEBCC6B2C3FE2E68C315A0DB'
    CGY13='46D521407480BF4076E442958F1DE6BADB768D9756710E1210BF435151A4395A'
}
# Save files captured with -Baseline -Capture. Pin each independently.
$late=@{
    BUFstop='BUF 147 149 C9A7C7883E47ABA99899A58EE4C3BC7EA3483102A08B0710C4ECC051F6C8DDE5'
    FLAstop='FLA 218 220 F1E9445BB740780701368642B65E1AD767A4F3A4FEB3EF75CF536F94BB186317'
    VGKstop='FLA 234 236 C74E95122E3D97C77A1F51B39A650594F9ED7D7AE39B8814F4DE33CBB54B0253'
    NSHstop='NSH 1154 1156 DE63FBF7C896FB2F58D1F399F7693F684652AFA8ABC2F6B8A4991074C4DD3938'
    CGYstop='CGY 1162 1164 F32C526BE150763F3BE14B630512E6D3E2D7CB3350036E30CE35BA549CAAC887'
}
$seals=Import-Csv "$data/seals.csv"
$worlds=Import-Csv "$data/careers.csv"
$previous=$env:HOCKEY_HOME
$oldFinance=$env:HOCKEY_FINANCE_RC10
try{
    $env:HOCKEY_HOME="$dir/home"
    $env:HOCKEY_FINANCE_RC10=$null
    if($Desk){
        if($Baseline){throw 'Windows RC16 required'}
        $Case=@('DALstop','WSHstop')
    }
    foreach($label in $Case){
        $start=$label
        if($late.ContainsKey($label)){
            if(!$Eves -or $Baseline){throw 'Use -Eves <RC14 capture directory> with RC16'}
            $start,$eve,$end,$hash=$late[$label].Split(' ')
        }
        $id,$from,$to,$teams=$plan[$start].Split(' ')
        $world=$worlds | Where-Object id -eq $id
        $relative='{0}/segment-00001/day-{1:D5}' -f $id,[int]$from
        if($archived.ContainsKey($start)){
            if(!$Artifacts13){throw 'Use -Artifacts13 <archive root> for original controls'}
            $origin=if($id -in 'N1','N3'){'Watch13/Diagnostics-20261223-054225'}else{'Matrix13'}
            $src=Join-Path $Artifacts13 "$origin/$relative"
            $at=@{seal=$archived[$start]; status='verified'}
        }else{
            $at=$seals | Where-Object { $_.id -eq $id -and $_.day -eq $from }
            $src=Join-Path $Acceptance "artifacts/Series14/careers/$relative"
        }
        if(!$at -or (Get-FileHash "$src/seal").Hash -ne $at.seal){throw "Seal $label"}
        $seal=(Get-Content "$src/seal" -Raw).Split(';')
        if($seal[4] -ne $from -or $seal[5] -ne $at.status -or (Get-FileHash "$src/rows.csv").Hash -ne $seal[7]){throw "Log $label"}
        $out=New-Item -ItemType Directory -Path "$dir/$label"
        $inputPath="$src/slot.xml"
        if($start -ne $label){
            if((Get-FileHash $inputPath).Hash -ne $seal[6]){throw 'Parent'}
            $from=$eve
            $to=$end
            $inputPath="$Eves/$start/eve-$from.xml"
        }else{$hash=$seal[6]}
        Copy-Item -LiteralPath $inputPath -Destination "$out/input.xml"
        if((Get-FileHash "$out/input.xml").Hash -ne $hash){throw "Slot $label"}
        Write-Output "RUN $label $from $to $hash"
        if($Desk){continue}
        & "$bin/ReplayNhl15.exe" $out.FullName $label $from $to $teams $world.slot $world.seed $world.dynamic $Baseline.IsPresent $Capture.IsPresent $Detail.IsPresent
        if($LASTEXITCODE){throw "Failed $label"}
    }
    if($Desk){
        & $csc /nologo /langversion:7.3 /codepage:65001 "/reference:$exe" "/win32manifest:$root/app.manifest" "/out:$bin/DeskNhl15.exe" "$root/tools/DeskNhl15.cs"
        if($LASTEXITCODE){throw 'WinForms driver'}
        $p=Start-Process -FilePath "$bin/DeskNhl15.exe" -WorkingDirectory $bin -WindowStyle Hidden -ArgumentList ('"'+$dir+'"') -PassThru
        if(!$p.WaitForExit(180000)){$p.Kill(); throw "Timeout $dir"}
        Get-Content "$dir/ui.log"
        if($p.ExitCode){throw 'WinForms'}
    }
}finally{$env:HOCKEY_HOME=$previous; $env:HOCKEY_FINANCE_RC10=$oldFinance}
