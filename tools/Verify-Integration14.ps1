#requires -Version 7.2
# Read-only verification of the local handoff. No launcher, network or matrix.
param([Parameter(Mandatory)][string]$Manifest)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$r=Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json -AsHashtable
if($r.status -cne 'READY' -or $r.version -cne '0.42.0-rc14-integration' -or
   $r.branch -cne "archive/v$($r.version)" -or $r.gameSha -cnotmatch '^[a-f0-9]{40}$' -or
   $r.gitTree -cnotmatch '^[a-f0-9]{40}$' -or $r.checksSha -cne 'ee505bd9360e974a8df81381bb8758beff86a658' -or
   $r.acceptanceChecksSha -cne '297b8d646d742a27dd1136cd910fae4f55b9058b' -or
   $r.ledgerVersion -ne 2 -or $r.financeVersion -ne 1 -or $r.profile -cne 'four'){
    throw 'Wrong RC14 handoff, check rig or finance schema'
}
$game=$r.gamePath
$win=$r.windowsPath
function Assert-Rc14Hash([string]$Path,[string]$Expected) {
    if(![IO.Path]::IsPathFullyQualified($Path) -or $Expected -cnotmatch '^[0-9a-f]{64}$' -or
       (Get-FileHash -LiteralPath $Path).Hash -ne $Expected){throw "Wrong path or SHA-256 for $Path"}
}
function Read-Rc14Git([string[]]$Arguments) {
    $value=git --no-optional-locks -C $game @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $value
}
if((Read-Rc14Git @('remote','get-url','origin')) -cne 'https://github.com/AgathF/HockeyOffice.git' -or
   (Read-Rc14Git @('branch','--show-current')) -cne $r.branch -or
   (Read-Rc14Git @('rev-parse','HEAD')) -cne $r.gameSha -or
   (Read-Rc14Git @('rev-parse','HEAD^{tree}')) -cne $r.gitTree -or
   (Read-Rc14Git @('show','-s','--format=%P','HEAD')) -cne '2a55a819dd50dddf24bc779ce9c27ad47472b658 9dc247397fb5a967b2caea088d8c516a35dbc035' -or
   (Read-Rc14Git @('status','--porcelain','--untracked-files=all'))){throw 'Wrong or dirty game checkout'}
foreach($dir in $game,$win){
    if((Get-Content -LiteralPath "$dir/VERSION" -Raw).Trim() -cne $r.version){throw "VERSION in $dir"}
}
$exe=Join-Path $win 'HockeyOffice.exe'
Assert-Rc14Hash $exe $r.exeSha256
Assert-Rc14Hash $r.windowsZip $r.windowsZipSha256
Assert-Rc14Hash $r.sourceZip $r.sourceZipSha256
Assert-Rc14Hash $r.sha256File $r.sha256FileSha256
if((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -cne $r.version){throw 'EXE version'}
$csv=Join-Path $game 'ClubFinance65.csv'
Assert-Rc14Hash $csv $r.financeSha256
if($r.financeSha256 -cne '84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0' -or
   (Get-Content -LiteralPath $csv -TotalCount 1).Split(',')[0] -cne 'CF1'){throw 'Not the accepted CF1'}
$inputs=@('PublicPositions32.csv','OpeningSides32.dat','History51.gz','Skills343.gz','Nhl82.dat',
    'Draft84.dat','LegacyRC6.bin','Skills344.gz','OpeningRC8.dat','Skills61.gz','Opening11.dat','Snapshots11.json')
if(Compare-Object $inputs @($r.resources.Keys) -CaseSensitive){throw 'Wrong restore list'}
foreach($name in $inputs){
    $path=if($name -eq 'PublicPositions32.csv'){"$game/$name"}else{"$game/artifacts/$name"}
    Assert-Rc14Hash $path $r.resources[$name]
    if($name -notin 'PublicPositions32.csv','OpeningSides32.dat'){Assert-Rc14Hash "$win/$name" $r.resources[$name]}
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
            Assert-Rc14Hash $path $r.embeddedResources[$name]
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
        Assert-Rc14Hash (Join-Path $win $entry.FullName) $expected
    }
} finally { $zip.Dispose() }
Write-Output "PASS $($r.gameSha) tree $($r.gitTree), $($files.Count) Windows files, 12 inputs, $($found.Count) embedded, CF1 / ledger v2"
