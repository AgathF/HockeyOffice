#requires -Version 7.2
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Manifest,[Parameter(Mandatory)][string]$Destination,
      [Parameter(Mandatory)][ValidateSet(16,17)][int]$Release)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$Manifest=(Resolve-Path -LiteralPath $Manifest).Path
$mh=(Get-FileHash $Manifest).Hash
$raw=Get-Content $Manifest -Raw
$r=$raw | ConvertFrom-Json -AsHashtable
# ConvertFrom-Json may already have converted an offset timestamp to local time.
$json=[Text.Json.JsonDocument]::Parse([string]$raw)
try { $stamp=$json.RootElement.GetProperty('date').GetString() } finally { $json.Dispose() }
if(Test-Path (Join-Path (Split-Path $Manifest) 'BLOCKED.json')){throw 'Blocked handoff'}
$base='622f3c86435d33da32274cd0eb8434f543829157'
$stand='01c07e5d7aff5677b61192b9487475ffe2869d0a'
$origin='https://github.com/AgathF/HockeyOffice.git'
$v=if($Release -eq 16){'0.42.0-rc16-integration'}else{'0.42.0-rc17-ai'}
function Assert-Hash($File,$Value){
    if(!$File -or ![IO.Path]::IsPathFullyQualified($File) -or $Value -notmatch '^[a-f0-9]{64}$' -or
       (Get-FileHash -LiteralPath $File).Hash -ne $Value){throw "Hash $File"}
}
function Test-Tree17($Dir,$Branch,$Sha,$Tree,$Parent){
    if((git -C $Dir remote get-url origin) -cne $origin -or (git -C $Dir branch --show-current) -cne $Branch -or
       (git -C $Dir rev-parse HEAD) -cne $Sha -or (git -C $Dir rev-parse 'HEAD^{tree}') -cne $Tree -or
       (git -C $Dir status --porcelain --untracked-files=all) -or $LASTEXITCODE){throw "Checkout $Dir"}
    git -C $Dir merge-base --is-ancestor $Parent $Sha
    if($LASTEXITCODE){throw "Ancestry $Dir"}
}
if($r.version -cne $v -or $r.status -cne 'READY' -or $r.branch -cne "archive/v$v" -or
   $r.profile -cne 'four' -or $r.checksBaseSha -cne $stand -or $stamp -notmatch '(Z|[+-]\d\d:\d\d)$' -or
   $r.financeVersion -ne 1 -or $r.financeLabel -cne 'CF1' -or $r.ledgerVersion -ne 2 -or $r.fundVersion -ne 1 -or
   $r.financeSha256 -ne '84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0' -or
   $r.saveFormat -lt 6 -or $r.resources.Count -ne 12 -or $r.gameSha -cnotmatch '^[a-f0-9]{40}$' -or
   $r.gitTree -cnotmatch '^[a-f0-9]{40}$'){throw 'Invalid handoff'}
if($Release -eq 16){
    if($r.gameSha -cne $base -or $r.gitTree -cne '60d8e72f1630541080c0943f63584916307cfc1f' -or
       $r.exeSha256 -ne '1e1bf4016934850fc223b2f905c900891d0575662fd36ed9f292680c752d2ce3' -or $r.saveFormat -ne 6){throw 'Wrong baseline'}
    $verify='Verify-Integration16.ps1'
}else{
    if($r.baseSha -cne $base -or $r.gameSha -ceq $base -or $r.aiVariant -cne 'RC17-AI' -or $r.aiVersion -ne 1){throw 'RC17 provenance'}
    $verify='Verify-AI17.ps1'
}
$checks=git -C $root rev-parse HEAD
$checksTree=git -C $root rev-parse 'HEAD^{tree}'
Test-Tree17 $root 'research/rc17-acceptance-v1' $checks $checksTree $stand
Test-Tree17 $r.gamePath $r.branch $r.gameSha $r.gitTree $base
foreach($key in 'exe','windowsZip','sourceZip','finance','verifier'){
    $path=if($key.EndsWith('Zip')){$r[$key]}else{$r[$key+'Path']}
    Assert-Hash $path $r[$key+'Sha256']
}
$script=Join-Path $r.gamePath "tools/$verify"
if((Resolve-Path $script).Path -ne $r.verifierPath){throw 'Verifier path'}
if($r.publicationStatus -ceq 'PUBLISHED_VERIFIED'){
    $tip=git -C $r.gamePath ls-remote --exit-code origin "refs/heads/$($r.branch)"
    if($LASTEXITCODE -or $tip -cne "$($r.gameSha)$([char]9)refs/heads/$($r.branch)"){throw 'Remote tip'}
}elseif($r.publicationStatus -ceq 'BUNDLE_VERIFIED'){
    Assert-Hash $r.bundle $r.bundleSha256
    git -C $r.gamePath bundle verify $r.bundle
    if($LASTEXITCODE -or (git -C $r.gamePath bundle list-heads $r.bundle "refs/heads/$($r.branch)") -cne "$($r.gameSha) refs/heads/$($r.branch)"){throw 'Bundle'}
}else{throw 'Publication state'}
& $script -Manifest $Manifest
if(!$?){throw 'Package verification'}
if(Test-Path $Destination){throw 'Use a new private directory'}
$dest=(New-Item $Destination -ItemType Directory).FullName
$bin=Join-Path $dest 'windows'
[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)
Assert-Hash "$bin/HockeyOffice.exe" $r.exeSha256
Assert-Hash "$bin/ClubFinance65.csv" $r.financeSha256
if((Get-Item "$bin/HockeyOffice.exe").VersionInfo.ProductVersion -cne $v){throw 'EXE version'}
$data=Get-Content "$PSScriptRoot/resources.json" -Raw | ConvertFrom-Json -AsHashtable
foreach($key in $data.Keys){
    if($r.resources[$key] -ne $data[$key]){throw "Input changed $key"}
    if(Test-Path "$bin/$key"){Assert-Hash "$bin/$key" $data[$key]}
}
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 "/reference:$bin/HockeyOffice.exe" "/out:$bin/Probe17.exe" "$PSScriptRoot/Read17.cs" "$PSScriptRoot/Probe17.cs"
if($LASTEXITCODE){throw 'Observer compilation'}
Assert-Hash $Manifest $mh
[ordered]@{
    ready=$Manifest; readyHash=$mh; game=$r.gameSha; tree=$r.gitTree; version=$v; exe=$r.exeSha256
    checks=$checks; checksTree=$checksTree; inputs=$data; cf=$r.financeSha256; schema=$r.saveFormat
    bin=$bin; observer=(Get-FileHash "$bin/Probe17.exe").Hash; zip=$r.windowsZipSha256
} | ConvertTo-Json -Depth 4 | Out-File "$dest/bound.json" -NoClobber -Encoding utf8
