#requires -Version 7.2
# Read-only verification of the local handoff. No launcher, network or matrix.
param([Parameter(Mandatory)][string]$Manifest)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$r=Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json -AsHashtable
if($r.status -cne 'READY' -or $r.version -cne '0.42.0-rc16-integration' -or
   $r.branch -cne "archive/v$($r.version)" -or $r.gameSha -cnotmatch '^[a-f0-9]{40}$' -or
   $r.gitTree -cnotmatch '^[a-f0-9]{40}$' -or $r.checksBaseSha -cne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   $r.nhlSha -cne 'c79d281cd7e93d13dae87813a73f55ccb58c81bc' -or $r.rostersSha -cne 'ec73583beba76279cd753c932f34ba9318df9cc2' -or
   $r.fundSha -cnotmatch '^[a-f0-9]{40}$' -or $r.fundVersion -ne 1 -or $r.saveFormat -ne 6 -or
   $r.publicationStatus -notin 'PUBLISHED_VERIFIED','BUNDLE_VERIFIED' -or !$r.date -or
   $r.ledgerVersion -ne 2 -or $r.financeVersion -ne 1 -or $r.profile -cne 'four'){
    throw 'Wrong RC16 handoff, check rig or finance schema'
}
$game=$r.gamePath
$win=$r.windowsPath
function Assert-Rc16Hash([string]$Path,[string]$Expected) {
    if(![IO.Path]::IsPathFullyQualified($Path) -or $Expected -cnotmatch '^[0-9a-f]{64}$' -or
       (Get-FileHash -LiteralPath $Path).Hash -ne $Expected){throw "Wrong path or SHA-256 for $Path"}
}
function Read-Rc16Git([string[]]$Arguments) {
    $value=git --no-optional-locks -C $game @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $value
}
if((Read-Rc16Git @('remote','get-url','origin')) -cne 'https://github.com/AgathF/HockeyOffice.git' -or
   (Read-Rc16Git @('branch','--show-current')) -cne $r.branch -or
   (Read-Rc16Git @('rev-parse','HEAD')) -cne $r.gameSha -or
   (Read-Rc16Git @('rev-parse','HEAD^{tree}')) -cne $r.gitTree -or
   (Read-Rc16Git @('show','-s','--format=%P','HEAD')) -cne "7c36c39e0807e8f380e322036ced14f26c130061 $($r.fundSha)" -or
   (Read-Rc16Git @('status','--porcelain','--untracked-files=all'))){throw 'Wrong or dirty game checkout'}
if(![IO.Path]::IsPathFullyQualified($game) -or ![IO.Path]::IsPathFullyQualified($win) -or
   $r.exePath -ne (Join-Path $win 'HockeyOffice.exe') -or $r.financePath -ne (Join-Path $game 'ClubFinance65.csv') -or
   $r.integrationDocPath -ne (Join-Path $game 'docs\RC16-Integration.md')){throw 'Wrong delivery paths'}
if($r.publicationStatus -ceq 'PUBLISHED_VERIFIED'){
    if($r.publishedSha -cne $r.gameSha -or $r.commitUrl -cne "https://github.com/AgathF/HockeyOffice/commit/$($r.gameSha)"){throw 'Published SHA'}
}else{
    Assert-Rc16Hash $r.bundle $r.bundleSha256
    if((Read-Rc16Git @('bundle','list-heads',$r.bundle,"refs/heads/$($r.branch)")) -cne "$($r.gameSha) refs/heads/$($r.branch)"){throw 'Bundle tip'}
}
foreach($sha in $r.nhlSha,$r.rostersSha,$r.fundSha){
    Read-Rc16Git @('merge-base','--is-ancestor',$sha,'HEAD')
}
Read-Rc16Git @('merge-base','--is-ancestor',$r.rostersSha,$r.fundSha)
Assert-Rc16Hash $r.integrationDocPath $r.integrationDocSha256
Assert-Rc16Hash (Join-Path $game 'BUILD.md') $r.buildSha256
foreach($dir in $game,$win){
    if((Get-Content -LiteralPath "$dir/VERSION" -Raw).Trim() -cne $r.version){throw "VERSION in $dir"}
}
$exe=Join-Path $win 'HockeyOffice.exe'
Assert-Rc16Hash $exe $r.exeSha256
Assert-Rc16Hash $r.windowsZip $r.windowsZipSha256
Assert-Rc16Hash $r.sourceZip $r.sourceZipSha256
Assert-Rc16Hash $r.sha256File $r.sha256FileSha256
if((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -cne $r.version){throw 'EXE version'}
$csv=Join-Path $game 'ClubFinance65.csv'
Assert-Rc16Hash $csv $r.financeSha256
Assert-Rc16Hash (Join-Path $win 'ClubFinance65.csv') $r.financeSha256
$lines=@("$($r.windowsZipSha256)  HockeyOffice-Windows-$($r.version).zip",
    "$($r.sourceZipSha256)  HockeyOffice-Source-$($r.version).zip","$($r.exeSha256)  windows/HockeyOffice.exe")
if(Compare-Object $lines @(Get-Content -LiteralPath $r.sha256File) -CaseSensitive){throw 'Wrong checksum list'}
# Compare the actual Source ZIP to a fresh archive from the accepted tree. No writes in the delivery.
function Read-Rc16Entries([IO.Compression.ZipArchive]$Archive){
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
    try { $expected=@(Read-Rc16Entries $fresh) } finally { $fresh.Dispose() }
} finally { $mem.Dispose(); $p.Dispose() }
$source=[IO.Compression.ZipFile]::OpenRead($r.sourceZip)
try {
    $actual=@(Read-Rc16Entries $source)
    if(Compare-Object $expected $actual -CaseSensitive){throw 'Source content differs from tree'}
} finally { $source.Dispose() }
if($r.financeSha256 -cne '84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0' -or
   (Get-Content -LiteralPath $csv -TotalCount 1).Split(',')[0] -cne 'CF1'){throw 'Not the accepted CF1'}
$inputs=@('PublicPositions32.csv','OpeningSides32.dat','History51.gz','Skills343.gz','Nhl82.dat',
    'Draft84.dat','LegacyRC6.bin','Skills344.gz','OpeningRC8.dat','Skills61.gz','Opening11.dat','Snapshots11.json')
if(Compare-Object $inputs @($r.resources.Keys) -CaseSensitive){throw 'Wrong restore list'}
foreach($name in $inputs){
    $path=if($name -eq 'PublicPositions32.csv'){"$game/$name"}else{"$game/artifacts/$name"}
    Assert-Rc16Hash $path $r.resources[$name]
    if($name -notin 'PublicPositions32.csv','OpeningSides32.dat'){Assert-Rc16Hash "$win/$name" $r.resources[$name]}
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
            Assert-Rc16Hash $path $r.embeddedResources[$name]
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
        Assert-Rc16Hash (Join-Path $win $entry.FullName) $expected
    }
} finally { $zip.Dispose() }
Write-Output "PASS $($r.gameSha) tree $($r.gitTree), $($files.Count) Windows files, $($actual.Count) sources, 12 inputs, $($found.Count) embedded, CF1 / ledger v2 / fund v1"
