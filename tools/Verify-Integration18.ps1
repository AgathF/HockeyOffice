#requires -Version 7.2
# Read-only. Published candidates require a live GitHub branch check.
param([Parameter(Mandatory)][string]$Manifest)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$r=Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json -AsHashtable
if($r.status -cne 'READY' -or $r.version -cne '0.42.0-rc18-integration' -or
   $r.branch -cne "archive/v$($r.version)" -or $r.gameSha -cnotmatch '^[a-f0-9]{40}$' -or
   $r.gitTree -cnotmatch '^[a-f0-9]{40}$' -or $r.checksBaseSha -cne '5f5f3fbffe2af27a26381331b76122d38220a98b' -or
   $r.baseSha -cne '4bba412fd8365a63bd10ea9a0a5a5f1b7a382eba' -or
   $r.rc17ObserverSha -cne 'bdae237a26868836f1df02e16a644a25a7ac85b3' -or
   $r.aiVariant -cne 'RC18-Integration' -or $r.aiVersion -ne 2 -or $r.boardVersion -ne 2 -or
   $r.financeSha -cne '081bf473b0f1418ebe5f353d2a00864a340ab405' -or $r.financeTree -cne '912827f163c56f4a2f637a86038b8f9fa0abdbbc' -or
   $r.rostersSha -cne '4a6b06603cf1c525a46e7933c4340b2a3e739a83' -or $r.rostersTree -cne '77257da67263499e9521b7f3de4fcebed91af3f4' -or
   $r.staffSha -cne '50d558f1d4341cd539ab05593e8740b177f691b9' -or $r.staffTree -cne '29b6380db2c468e79af49df81a081a9b3a610ecc' -or
   $r.baseTree -cne '5a2a23df288ca2b561596e8f0f1d75cbf3904b0e' -or $r.initialClubs -ne 84 -or
   $r.startDate -cne '2026-08-01' -or $r.playerSkills -cne 'v6.1 full' -or !$r.verification -or $r.financeLabel -cne 'CF1' -or
   $r.fundVersion -ne 1 -or $r.saveFormat -ne 6 -or
   $r.publicationStatus -notin 'PUBLISHED_VERIFIED','BUNDLE_VERIFIED' -or !$r.date -or
   $r.ledgerVersion -ne 2 -or $r.financeVersion -ne 1 -or $r.profile -cne 'four'){
    throw 'Wrong RC18 handoff, check rig or finance schema'
}
$game=$r.gamePath
$win=$r.windowsPath
function Assert-Rc18Hash([string]$Path,[string]$Expected) {
    if(![IO.Path]::IsPathFullyQualified($Path) -or $Expected -cnotmatch '^[0-9a-f]{64}$' -or
       (Get-FileHash -LiteralPath $Path).Hash -ne $Expected){throw "Wrong path or SHA-256 for $Path"}
}
function Read-Rc18Git([string[]]$Arguments) {
    $value=git --no-optional-locks -C $game @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $value
}
if((Read-Rc18Git @('remote','get-url','origin')) -cne 'https://github.com/AgathF/HockeyOffice.git' -or
   (Read-Rc18Git @('branch','--show-current')) -cne $r.branch -or
   (Read-Rc18Git @('rev-parse','HEAD')) -cne $r.gameSha -or
   (Read-Rc18Git @('rev-parse','HEAD^{tree}')) -cne $r.gitTree -or
   (Read-Rc18Git @('merge-base',$r.baseSha,'HEAD')) -cne $r.baseSha -or
   (Read-Rc18Git @('status','--porcelain','--untracked-files=all'))){throw 'Wrong or dirty game checkout'}
if(![IO.Path]::IsPathFullyQualified($game) -or ![IO.Path]::IsPathFullyQualified($win) -or
   $r.exePath -ne (Join-Path $win 'HockeyOffice.exe') -or $r.financePath -ne (Join-Path $game 'ClubFinance65.csv') -or
   $r.integrationDocPath -ne (Join-Path $game 'docs\RC18-Integration.md')){throw 'Wrong delivery paths'}
if($r.buildPath -ne (Join-Path $game 'BUILD.md') -or
   $r.changeLogPath -ne (Join-Path $game 'CHANGELOG.md') -or
   $r.verifierPath -ne (Join-Path $game 'tools\Verify-Integration18.ps1') -or
   $r.reproducibleExeSha256 -cne $r.exeSha256 -or $r.reportPath -ne $r.integrationDocPath -or
   (Read-Rc18Git @('rev-parse',"$($r.baseSha)^{tree}")) -cne '5a2a23df288ca2b561596e8f0f1d75cbf3904b0e'){
    throw 'Wrong provenance or report'
}
foreach($prior in '45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0','5371120a8efb2f035586b9cd7e4bf6048d96d3de'){
    if((Read-Rc18Git @('merge-base',$prior,$r.baseSha)) -cne $prior){throw 'Missing RC17 predecessor'}
}
foreach($part in 'finance','rosters','staff'){
    $commit=$r[$part+'Sha']
    $tree=$r[$part+'Tree']
    $report=$r[$part+'ReportPath']
    if($commit -cnotmatch '^[a-f0-9]{40}$' -or $tree -cnotmatch '^[a-f0-9]{40}$' -or
       (Read-Rc18Git @('merge-base',$r.baseSha,$commit)) -cne $r.baseSha -or
       (Read-Rc18Git @('merge-base',$commit,'HEAD')) -cne $commit -or
       (Read-Rc18Git @('rev-parse',"$commit^{tree}")) -cne $tree -or
       (Read-Rc18Git @('show',"$($commit):VERSION")) -cne "0.42.0-rc18-$part" -or
       $report -ne (Join-Path $game "docs/RC18-$part.md")){throw "Provenance $part"}
    Assert-Rc18Hash $report $r[$part+'ReportSha256']
}
$deliveryRoot=Split-Path (Get-Item -LiteralPath $Manifest).FullName
if($game -ne (Join-Path $deliveryRoot 'Game') -or $win -ne (Join-Path $deliveryRoot 'windows') -or
   $r.windowsZip -ne (Join-Path $deliveryRoot "HockeyOffice-Windows-$($r.version).zip") -or
   $r.sourceZip -ne (Join-Path $deliveryRoot "HockeyOffice-Source-$($r.version).zip") -or
   $r.sha256File -ne (Join-Path $deliveryRoot "SHA256-$($r.version).txt")){throw 'Mixed delivery roots'}
if((Get-Content "$game/HockeyOffice/Saves.cs" -Raw) -cnotmatch 'Format84\s*=\s*c\.Active65\?6:' -or
   (Get-Content "$game/Mandate17.cs" -Raw) -cnotmatch 'new Mandate17\{Version=2,' -or
   (Get-Content "$game/FundLedger16.cs" -Raw) -cnotmatch 'public int Version=1;' -or
   (Get-Content "$game/FinanceLedger65.cs" -Raw) -cnotmatch 'Version\s*=\s*2'){throw 'Save format, board or finance reader'}
$stamp=Get-Content -LiteralPath $Manifest -Raw
if($stamp -cnotmatch '"date"\s*:\s*"\d{4}-\d\d-\d\dT[^"]+(Z|[+-]\d\d:\d\d)"'){throw 'Time zone missing'}
Assert-Rc18Hash $r.verifierPath $r.verifierSha256
Assert-Rc18Hash $r.changeLogPath $r.changeLogSha256
if($r.publicationStatus -ceq 'PUBLISHED_VERIFIED'){
    if($r.publishedSha -cne $r.gameSha -or $r.commitUrl -cne "https://github.com/AgathF/HockeyOffice/commit/$($r.gameSha)"){throw 'Published SHA'}
    $ref="refs/heads/$($r.branch)"
    if((Read-Rc18Git @('ls-remote','--exit-code','origin',$ref)) -cne "$($r.gameSha)`t$ref"){throw 'GitHub tip'}
}else{
    Assert-Rc18Hash $r.bundle $r.bundleSha256
    if((Read-Rc18Git @('bundle','list-heads',$r.bundle,"refs/heads/$($r.branch)")) -cne "$($r.gameSha) refs/heads/$($r.branch)"){throw 'Bundle tip'}
}
if($r.publicationStatus -ceq 'BUNDLE_VERIFIED'){Read-Rc18Git @('bundle','verify',$r.bundle)}
Assert-Rc18Hash $r.integrationDocPath $r.integrationDocSha256
Assert-Rc18Hash $r.reportPath $r.reportSha256
Assert-Rc18Hash (Join-Path $game 'BUILD.md') $r.buildSha256
foreach($dir in $game,$win){
    if((Get-Content -LiteralPath "$dir/VERSION" -Raw).Trim() -cne $r.version){throw "VERSION in $dir"}
}
$exe=Join-Path $win 'HockeyOffice.exe'
Assert-Rc18Hash $exe $r.exeSha256
Assert-Rc18Hash $r.windowsZip $r.windowsZipSha256
if($r.verification.version -cne $r.version -or $r.verification.exeSha256 -cne $r.exeSha256 -or
   $r.verification.windowsZipSha256 -cne $r.windowsZipSha256){throw 'Unverified EXE'}
foreach($mode in 'start','starts','ui','stops'){if($r.verification.checks[$mode] -cne 'PASS'){throw "Check $mode"}}
Assert-Rc18Hash $r.sourceZip $r.sourceZipSha256
Assert-Rc18Hash $r.sha256File $r.sha256FileSha256
if((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -cne $r.version){throw 'EXE version'}
$csv=Join-Path $game 'ClubFinance65.csv'
Assert-Rc18Hash $csv $r.financeSha256
Assert-Rc18Hash (Join-Path $win 'ClubFinance65.csv') $r.financeSha256
$lines=@("$($r.windowsZipSha256)  HockeyOffice-Windows-$($r.version).zip",
    "$($r.sourceZipSha256)  HockeyOffice-Source-$($r.version).zip","$($r.exeSha256)  windows/HockeyOffice.exe")
if(Compare-Object $lines @(Get-Content -LiteralPath $r.sha256File) -CaseSensitive){throw 'Wrong checksum list'}
# Compare the actual Source ZIP to a fresh archive from the accepted tree. No writes in the delivery.
function Read-Rc18Entries([IO.Compression.ZipArchive]$Archive){
    foreach($e in $Archive.Entries | Where-Object Name){
        $stream=$e.Open()
        try { $e.FullName+' '+(Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
    }
}
$proc=[Diagnostics.ProcessStartInfo]::new('git')
$proc.UseShellExecute=$false
$proc.RedirectStandardOutput=$true
$proc.CreateNoWindow=$true
$proc.WorkingDirectory=$game
foreach($arg in @('-c','core.autocrlf=true','archive','--format=zip',$r.gitTree,'--','.',
    ':(exclude)research/**',':(exclude)KHL_2026-08-01_research.json',':(exclude)docs/*.csv',
    ':(exclude)docs/*.log',':(exclude)docs/*.html',':(exclude)docs/*.png',':(exclude)docs/*.txt')){$proc.ArgumentList.Add($arg)}
$mem=[IO.MemoryStream]::new()
$p=[Diagnostics.Process]::Start($proc)
try {
    $p.StandardOutput.BaseStream.CopyTo($mem)
    $p.WaitForExit()
    if($p.ExitCode){throw 'Cannot read the accepted tree'}
    $mem.Position=0
    $fresh=[IO.Compression.ZipArchive]::new($mem,[IO.Compression.ZipArchiveMode]::Read)
    try { $expected=@(Read-Rc18Entries $fresh) } finally { $fresh.Dispose() }
} finally { $mem.Dispose(); $p.Dispose() }
$source=[IO.Compression.ZipFile]::OpenRead($r.sourceZip)
try {
    $actual=@(Read-Rc18Entries $source)
    if(Compare-Object $expected $actual -CaseSensitive){throw 'Source content differs from tree'}
} finally { $source.Dispose() }
if($r.financeSha256 -cne '84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0' -or
   (Get-Content -LiteralPath $csv -TotalCount 1).Split(',')[0] -cne 'CF1'){throw 'Not the accepted CF1'}
$inputs=@('PublicPositions32.csv','OpeningSides32.dat','History51.gz','Skills343.gz','Nhl82.dat',
    'Draft84.dat','LegacyRC6.bin','Skills344.gz','OpeningRC8.dat','Skills61.gz','Opening11.dat','Snapshots11.json')
if(Compare-Object $inputs @($r.resources.Keys) -CaseSensitive){throw 'Wrong restore list'}
$receipt=($r.resources.Keys | Sort-Object | ForEach-Object {"$_="+$r.resources[$_]}) -join ','
if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($receipt))) -cne
   '0D33786A96EB540D2AB8D2A1E1C2559DAE3026CDE7BA78F2D71777E0A110BDCC'){throw 'Different RC18 inputs'}
foreach($name in $inputs){
    $path=if($name -eq 'PublicPositions32.csv'){"$game/$name"}else{"$game/artifacts/$name"}
    Assert-Rc18Hash $path $r.resources[$name]
    if($name -notin 'PublicPositions32.csv','OpeningSides32.dat'){Assert-Rc18Hash "$win/$name" $r.resources[$name]}
}
# Compare every embedded table to the source file and the receipt, without running game code.
$stream=[IO.File]::OpenRead($exe)
try {
    $pe=[System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $meta=[System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $data=$pe.GetSectionData($pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress)
        $found=@{}
        foreach($handle in $meta.ManifestResources){
            $entry=$meta.GetManifestResource($handle)
            $name=$meta.GetString($entry.Name)
            if($name -cnotmatch '^[A-Za-z0-9_.-]+$' -or $found.ContainsKey($name)){throw "Bad resource $name"}
            $offset=[int]$entry.Offset
            $len=[BitConverter]::ToInt32([byte[]]$data.GetContent($offset,4),0)
            $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([byte[]]$data.GetContent(($offset+4),$len)))
            if($hash -ne $r.embeddedResources[$name]){throw "Embedded resource $name"}
            $path=if($name -in 'OpeningSides32.dat','Snapshots11.json'){"$game/artifacts/$name"}else{"$game/$name"}
            Assert-Rc18Hash $path $r.embeddedResources[$name]
            $found[$name]=$true
        }
        if($found.Count -ne $r.embeddedResources.Count -or $found.Count -ne 53){throw 'Wrong embedded resource list'}
    } finally { $pe.Dispose() }
} finally { $stream.Dispose() }
# The accepted extraction must stay untouched, even test drivers live elsewhere.
$zip=[IO.Compression.ZipFile]::OpenRead($r.windowsZip)
try {
    $files=@(Get-ChildItem -LiteralPath $win -File -Recurse -Force | ForEach-Object {
        [IO.Path]::GetRelativePath($win,$_.FullName).Replace('\','/')
    })
    $entries=@($zip.Entries | Where-Object Name)
    if(Compare-Object $files @($entries.FullName) -CaseSensitive){throw 'Windows file list differs from ZIP'}
    foreach($entry in $entries){
        $s=$entry.Open()
        try { $expected=(Get-FileHash -InputStream $s).Hash.ToLowerInvariant() } finally { $s.Dispose() }
        Assert-Rc18Hash (Join-Path $win $entry.FullName) $expected
    }
} finally { $zip.Dispose() }
Write-Output "PASS $($r.gameSha) tree $($r.gitTree), $($files.Count) Windows files, $($actual.Count) sources, 12 inputs, $($found.Count) embedded, CF1 / ledger v2 / fund v1"
