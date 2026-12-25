#requires -Version 7.2
# Local handoff, called only after the release tests and a verified commit.
param([Parameter(Mandatory)][string]$Destination,
      [Parameter(Mandatory)][string]$BaseManifest,
      [Parameter(Mandatory)][string]$Verification,
      [string]$Bundle)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path $PSScriptRoot
$dst=[IO.Path]::GetFullPath($Destination)
$v='0.42.0-rc17-ai'
$branch="archive/v$v"
$repo='https://github.com/AgathF/HockeyOffice.git'
function Get-Ai17Digest([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
function Invoke-Ai17Git([string]$Path,[string[]]$Arguments){
    $result=git -C $Path @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $result
}
if(Test-Path -LiteralPath $dst){throw "Use a new directory. Existing handoffs are immutable: $dst"}
$base=Get-Content -LiteralPath $BaseManifest -Raw | ConvertFrom-Json -AsHashtable
if($base.gameSha -cne '622f3c86435d33da32274cd0eb8434f543829157' -or
   $base.gitTree -cne '60d8e72f1630541080c0943f63584916307cfc1f' -or $base.status -cne 'READY'){throw 'RC16 required'}
$sha=Invoke-Ai17Git $root @('rev-parse','HEAD')
$tree=Invoke-Ai17Git $root @('rev-parse','HEAD^{tree}')
if((Invoke-Ai17Git $root @('status','--porcelain','--untracked-files=all')) -or
   (Invoke-Ai17Git $root @('remote','get-url','origin')) -cne $repo -or
   (Invoke-Ai17Git $root @('branch','--show-current')) -cne $branch -or
   (Invoke-Ai17Git $root @('merge-base',$base.gameSha,'HEAD')) -cne $base.gameSha){throw 'Wrong checkout'}
if($Bundle){
    $Bundle=(Get-Item -LiteralPath $Bundle).FullName
    Invoke-Ai17Git $root @('bundle','verify',$Bundle)
}else{
    $ref="refs/heads/$branch"
    if((Invoke-Ai17Git $root @('ls-remote','--exit-code','origin',$ref)) -cne "$sha`t$ref"){throw 'GitHub tip'}
}
$winZip="HockeyOffice-Windows-$v.zip"
$srcZip="HockeyOffice-Source-$v.zip"
$sum="SHA256-$v.txt"
# Prove that the actual source delivery can be built with only the distributed inputs.
$test=(New-Item -ItemType Directory -Path "$root/artifacts/rebuild17-$([guid]::NewGuid().ToString('N'))").FullName
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/$srcZip","$test/source")
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/$winZip","$test/windows")
& "$test/source/tools/Restore-RC4.ps1" -WindowsDirectory "$test/windows"
# build.ps1 reads optional MSBuild attributes. Use the same scope as a normal build.
& {
    Set-StrictMode -Off
    & "$test/source/build.ps1" -Package
}
$rebuild=Get-Ai17Digest "$test/source/artifacts/windows/HockeyOffice.exe"
if($rebuild -cne (Get-Ai17Digest "$test/windows/HockeyOffice.exe")){throw 'Clean EXE mismatch'}
$game=Join-Path $dst 'Game'
$win=Join-Path $dst 'windows'
[void](New-Item -ItemType Directory -Path $dst)
Invoke-Ai17Git $root @('clone','--no-hardlinks','--single-branch','-b',$branch,$root,$game)
Invoke-Ai17Git $game @('remote','set-url','origin',$repo)
foreach($file in $winZip,$srcZip,$sum){Copy-Item -LiteralPath "$root/artifacts/$file" -Destination $dst}
[IO.Compression.ZipFile]::ExtractToDirectory("$dst/$winZip",$win)
& "$game/tools/Restore-RC4.ps1" -WindowsDirectory $win
$r=[ordered]@{
    status='READY'
    date=[DateTimeOffset]::Now.ToString('o')
    version=$v
    branch=$branch
    profile='four'
    baseSha=$base.gameSha
    gameSha=$sha
    gitTree=$tree
    checksBaseSha=$base.checksBaseSha
    aiVariant='RC17-AI'
    aiVersion=1
    gamePath=$game
    windowsPath=$win
    windowsZip=Join-Path $dst $winZip
    sourceZip=Join-Path $dst $srcZip
    sha256File=Join-Path $dst $sum
    exePath=Join-Path $win 'HockeyOffice.exe'
    financePath=Join-Path $game 'ClubFinance65.csv'
    buildPath=Join-Path $game 'BUILD.md'
    integrationDocPath=Join-Path $game 'docs\RC17-AI.md'
    reportPath=Join-Path $game 'docs\RC17-AI.md'
    changeLogPath=Join-Path $game 'CHANGELOG.md'
    verifierPath=Join-Path $game 'tools\Verify-AI17.ps1'
    reproducibleExeSha256=$rebuild
    verification=$Verification
    acceptanceNote='Single-player candidate. Independent paired series and 9 x 4 are pending.'
}
foreach($field in 'nhlSha','rostersSha','mergeSha','fundSha','financeVersion','financeLabel','ledgerVersion','fundVersion','saveFormat','resources','embeddedResources'){
    $r[$field]=$base[$field]
}
foreach($key in 'windowsZip','sourceZip','sha256File','exePath','financePath','buildPath','integrationDocPath','reportPath','changeLogPath','verifierPath'){
    $r[($key -creplace 'Path$','')+'Sha256']=Get-Ai17Digest $r[$key]
}
if($Bundle){
    $r.publicationStatus='BUNDLE_VERIFIED'
    $r.bundle=$Bundle
    $r.bundleSha256=Get-Ai17Digest $Bundle
}else{
    $r.publicationStatus='PUBLISHED_VERIFIED'
    $r.publishedSha=$sha
    $r.commitUrl="https://github.com/AgathF/HockeyOffice/commit/$sha"
}
$staging=Join-Path $dst ('.'+[guid]::NewGuid().ToString('N')+'.tmp')
[IO.File]::WriteAllText($staging,($r | ConvertTo-Json -Depth 10))
& "$game/tools/Verify-AI17.ps1" -Manifest $staging
[IO.File]::Move($staging,(Join-Path $dst 'READY.json'))
Write-Output "READY $dst $sha"
