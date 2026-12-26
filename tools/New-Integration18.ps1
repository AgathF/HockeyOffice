#requires -Version 7.2
# Local handoff, called only after the release tests and a verified commit.
param([Parameter(Mandatory)][string]$Destination,
      [Parameter(Mandatory)][string]$BaseManifest,
      [Parameter(Mandatory)][string]$Verification,
      [Parameter(Mandatory)][string]$RostersSha,
      [Parameter(Mandatory)][string]$StaffSha,
      [string]$Bundle)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path $PSScriptRoot
$dst=[IO.Path]::GetFullPath($Destination)
$v='0.42.0-rc18-integration'
if((Get-Content -LiteralPath "$root/VERSION" -Raw).Trim() -cne $v){throw 'Only the combined game may be delivered'}
$branch="archive/v$v"
$repo='https://github.com/AgathF/HockeyOffice.git'
function Get-Rc18Digest([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
function Invoke-Rc18Git([string]$Path,[string[]]$Arguments){
    $result=git -C $Path @Arguments
    if($LASTEXITCODE){throw "git $Arguments"}
    return $result
}
if(Test-Path -LiteralPath $dst){throw "Use a new directory. Existing handoffs are immutable: $dst"}
$base=Get-Content -LiteralPath $BaseManifest -Raw | ConvertFrom-Json -AsHashtable
if((Get-Rc18Digest $BaseManifest) -cne 'fe3bef527dbc87e5dca5d521e9b69c67b2a718d404c3ea4e3e458dd7f1689c6a' -or
   $base.gameSha -cne '45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0' -or
   $base.gitTree -cne 'ceb97b6bd3e01f42090d3922417b07d9a07b7fcd' -or $base.status -cne 'READY'){throw 'RC17 receipt required'}
$sha=Invoke-Rc18Git $root @('rev-parse','HEAD')
$tree=Invoke-Rc18Git $root @('rev-parse','HEAD^{tree}')
if((Invoke-Rc18Git $root @('status','--porcelain','--untracked-files=all')) -or
   (Invoke-Rc18Git $root @('remote','get-url','origin')) -cne $repo -or
   (Invoke-Rc18Git $root @('branch','--show-current')) -cne $branch -or
   (Invoke-Rc18Git $root @('merge-base',$base.gameSha,'HEAD')) -cne $base.gameSha){throw 'Wrong checkout'}
if($RostersSha -cne '4a6b06603cf1c525a46e7933c4340b2a3e739a83' -or $StaffSha -cne '50d558f1d4341cd539ab05593e8740b177f691b9'){throw 'Wrong RC18 inputs'}
foreach($part in $RostersSha,$StaffSha,'081bf473b0f1418ebe5f353d2a00864a340ab405'){
    if($part -cnotmatch '^[a-f0-9]{40}$' -or (Invoke-Rc18Git $root @('merge-base',$part,'HEAD')) -cne $part){throw 'Missing parent'}
}
if($Bundle){
    $Bundle=(Get-Item -LiteralPath $Bundle).FullName
    Invoke-Rc18Git $root @('bundle','verify',$Bundle)
}else{
    $ref="refs/heads/$branch"
    if((Invoke-Rc18Git $root @('ls-remote','--exit-code','origin',$ref)) -cne "$sha`t$ref"){throw 'GitHub tip'}
}
$winZip="HockeyOffice-Windows-$v.zip"
$srcZip="HockeyOffice-Source-$v.zip"
$sum="SHA256-$v.txt"
$verified=Get-Content -LiteralPath $Verification -Raw | ConvertFrom-Json -AsHashtable
if($verified.version -cne $v -or $verified.exeSha256 -cne (Get-Rc18Digest "$root/artifacts/windows/HockeyOffice.exe") -or
   $verified.windowsZipSha256 -cne (Get-Rc18Digest "$root/artifacts/$winZip")){throw 'Windows test receipt mismatch'}
foreach($mode in 'start','starts','ui','stops'){if($verified.checks[$mode] -cne 'PASS'){throw "Check $mode"}}
# Prove that the actual source delivery can be built with only the distributed inputs.
$test=(New-Item -ItemType Directory -Path "$root/artifacts/rebuild18-$([guid]::NewGuid().ToString('N'))").FullName
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/$srcZip","$test/source")
[IO.Compression.ZipFile]::ExtractToDirectory("$root/artifacts/$winZip","$test/windows")
& "$test/source/tools/Restore-RC4.ps1" -WindowsDirectory "$test/windows"
# build.ps1 reads optional MSBuild attributes. Use the same scope as a normal build.
& {
    Set-StrictMode -Off
    & "$test/source/build.ps1" -Package
}
$rebuild=Get-Rc18Digest "$test/source/artifacts/windows/HockeyOffice.exe"
if($rebuild -cne (Get-Rc18Digest "$test/windows/HockeyOffice.exe")){throw 'Clean EXE mismatch'}
$game=Join-Path $dst 'Game'
$win=Join-Path $dst 'windows'
[void](New-Item -ItemType Directory -Path $dst)
Invoke-Rc18Git $root @('clone','--no-hardlinks','--single-branch','-b',$branch,$root,$game)
Invoke-Rc18Git $game @('remote','set-url','origin',$repo)
foreach($file in $winZip,$srcZip,$sum){Copy-Item -LiteralPath "$root/artifacts/$file" -Destination $dst}
[IO.Compression.ZipFile]::ExtractToDirectory("$dst/$winZip",$win)
& "$game/tools/Restore-RC4.ps1" -WindowsDirectory $win
$r=[ordered]@{
    status='READY'
    date=[DateTimeOffset]::Now.ToString('o')
    version=$v
    branch=$branch
    profile='four'
    baseSha='4bba412fd8365a63bd10ea9a0a5a5f1b7a382eba'
    financeSha='081bf473b0f1418ebe5f353d2a00864a340ab405'
    rostersSha=$RostersSha
    staffSha=$StaffSha
    rostersTree=Invoke-Rc18Git $root @('rev-parse',"$RostersSha^{tree}")
    staffTree=Invoke-Rc18Git $root @('rev-parse',"$StaffSha^{tree}")
    financeTree='912827f163c56f4a2f637a86038b8f9fa0abdbbc'
    baseTree='5a2a23df288ca2b561596e8f0f1d75cbf3904b0e'
    gameSha=$sha
    gitTree=$tree
    checksBaseSha='5f5f3fbffe2af27a26381331b76122d38220a98b'
    rc17ObserverSha='bdae237a26868836f1df02e16a644a25a7ac85b3'
    boardVersion=2
    playerSkills='v6.1 full'
    startDate='2026-08-01'
    initialClubs=84
    aiVariant='RC18-Integration'
    aiVersion=2
    gamePath=$game
    windowsPath=$win
    windowsZip=Join-Path $dst $winZip
    sourceZip=Join-Path $dst $srcZip
    sha256File=Join-Path $dst $sum
    exePath=Join-Path $win 'HockeyOffice.exe'
    financePath=Join-Path $game 'ClubFinance65.csv'
    buildPath=Join-Path $game 'BUILD.md'
    integrationDocPath=Join-Path $game 'docs\RC18-Integration.md'
    reportPath=Join-Path $game 'docs\RC18-Integration.md'
    changeLogPath=Join-Path $game 'CHANGELOG.md'
    verifierPath=Join-Path $game 'tools\Verify-Integration18.ps1'
    financeReportPath=Join-Path $game 'docs\RC18-Finance.md'
    staffReportPath=Join-Path $game 'docs\RC18-Staff.md'
    rostersReportPath=Join-Path $game 'docs\RC18-Rosters.md'
    reproducibleExeSha256=$rebuild
    verification=$verified
    acceptanceNote='Single-player candidate. Independent paired series and 9 x 4 are pending.'
}
foreach($field in 'financeVersion','financeLabel','ledgerVersion','fundVersion','saveFormat','resources','embeddedResources'){
    $r[$field]=$base[$field]
}
foreach($key in 'windowsZip','sourceZip','sha256File','exePath','financePath','buildPath','integrationDocPath','reportPath','changeLogPath','verifierPath','financeReportPath','staffReportPath','rostersReportPath'){
    $r[($key -creplace 'Path$','')+'Sha256']=Get-Rc18Digest $r[$key]
}
if($Bundle){
    $r.publicationStatus='BUNDLE_VERIFIED'
    $r.bundlePath=$Bundle
    $r.bundle=$Bundle
    $r.bundleSha256=Get-Rc18Digest $Bundle
}else{
    $r.publicationStatus='PUBLISHED_VERIFIED'
    $r.publishedSha=$sha
    $r.commitUrl="https://github.com/AgathF/HockeyOffice/commit/$sha"
}
$staging=Join-Path $dst ('.'+[guid]::NewGuid().ToString('N')+'.tmp')
[IO.File]::WriteAllText($staging,($r | ConvertTo-Json -Depth 10))
& "$game/tools/Verify-Integration18.ps1" -Manifest $staging
[IO.File]::Move($staging,(Join-Path $dst 'READY.json'))
Write-Output "READY $dst $sha"
