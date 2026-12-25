#requires -Version 7.2
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Series,[switch]$Preview)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$Series=(Resolve-Path -LiteralPath $Series).Path
$b=Get-Content "$Series/bound.json" -Raw | ConvertFrom-Json -AsHashtable
if((Get-FileHash $b.ready).Hash -ne $b.readyHash -or (Test-Path (Join-Path (Split-Path $b.ready) 'BLOCKED.json'))){throw 'Changed handoff'}
$r=Get-Content $b.ready -Raw | ConvertFrom-Json -AsHashtable
if($r.version -cnotin '0.42.0-rc16-integration','0.42.0-rc17-ai' -or
   $r.branch -cne "archive/v$($r.version)" -or $r.status -cne 'READY' -or $r.profile -cne 'four' -or
   $b.game -cne $r.gameSha -or $b.exe -ne $r.exeSha256 -or $b.tree -cne $r.gitTree -or
   $b.zip -ne $r.windowsZipSha256 -or $b.cf -ne $r.financeSha256 -or $b.schema -ne $r.saveFormat -or
   $r.ledgerVersion -ne 2 -or $r.fundVersion -ne 1 -or $r.financeVersion -ne 1 -or
   $r.checksBaseSha -cne '01c07e5d7aff5677b61192b9487475ffe2869d0a' -or
   (Get-FileHash $r.windowsZip).Hash -ne $b.zip){throw 'Use Confirm.ps1 on the required package'}
$checkPaths=@('tests/RC12Checks','tools/RC12Checks','tools/Acceptance17','tools/Acceptance14')
if((git -C $root branch --show-current) -cne 'research/rc17-acceptance-v1' -or
   (git -C $root remote get-url origin) -cne 'https://github.com/AgathF/HockeyOffice.git'){throw 'Stand identity'}
git -C $root merge-base --is-ancestor $r.checksBaseSha HEAD
if($LASTEXITCODE){throw 'Stand ancestry'}
if($Preview){
    $checkSha=git -C $root write-tree
    if($LASTEXITCODE -or (git -C $root diff --name-only -- @checkPaths)){throw 'Stage checks first'}
}else{
    $checkSha=git -C $root log -1 --format=%H -- @checkPaths
    if((git -C $root status --porcelain --untracked-files=all -- @checkPaths) -or $LASTEXITCODE){throw 'Commit checks first'}
}
if($checkSha -cnotmatch '^[a-f0-9]{40}$'){throw 'Stand revision'}
$build=[IO.Directory]::CreateDirectory("$root/artifacts/RC17Checks").FullName
$bin="$build/bin-$([guid]::NewGuid().ToString('N'))"
[IO.Compression.ZipFile]::ExtractToDirectory($r.windowsZip,$bin)
$exe="$bin/HockeyOffice.exe"
if((Get-FileHash $exe).Hash -ne $b.exe -or (Get-Item $exe).VersionInfo.ProductVersion -cne $r.version){throw 'Windows EXE'}
# Only compile the observer. No game sources in the compilation.
$vs=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
$sources=@(git -C $root ls-files -- 'tests/RC12Checks/*.cs' 'tools/Acceptance17/Read17.cs' | ForEach-Object {Join-Path $root $_})
& $csc /nologo /target:exe /langversion:latest /optimize+ /deterministic /codepage:65001 /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "/reference:$exe" "/out:$bin/Study.exe" @sources
if($LASTEXITCODE){throw 'Observer build'}
Set-Content "$bin/schema.txt" $r.saveFormat -Encoding ascii
$files=[ordered]@{}
foreach($file in Get-ChildItem -LiteralPath $bin -File -Recurse){
    $name=[IO.Path]::GetRelativePath($bin,$file.FullName)
    $files[$name]=(Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()
}
$inputs=Get-Content "$root/tools/Acceptance17/resources.json" -Raw | ConvertFrom-Json -AsHashtable
foreach($name in $inputs.Keys){if($r.resources[$name] -ne $inputs[$name]){throw "Changed input $name"}}
$inputs['ClubFinance65.csv']=$r.financeSha256
$pin=[ordered]@{
    game=$b.game;tree=$b.tree;checks=$checkSha;preview=$Preview.IsPresent;version=$r.version
    branch=$r.branch;binding=(Get-FileHash "$Series/bound.json").Hash;readyHash=$b.readyHash
    preliminary=$false;finance='CF1';inputs=$inputs;files=$files;profile='four'
    ledger=2;fund=1;schema=$r.saveFormat;lastDay=1461;interval=30
    starts=(Get-FileHash "$PSScriptRoot/runs-four.csv").Hash.ToLowerInvariant()
    legacy=$inputs['LegacyRC6.bin'];shipping=$b.exe;resources=$r.embeddedResources
}
$pin|ConvertTo-Json -Depth 6 | Set-Content "$bin/pin.json" -Encoding utf8
$pointer="$build/$([guid]::NewGuid()).tmp"
Set-Content $pointer $bin -Encoding utf8
[IO.File]::Move($pointer,"$build/current",$true)
Write-Output "Observer $bin, game $($pin.game), checks $checkSha"
