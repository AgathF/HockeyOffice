#requires -Version 7.2
param([Parameter(Mandatory)][string]$Series,[switch]$Preview)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$Series=(Resolve-Path -LiteralPath $Series).Path
$tool="$root/tools/RC12Checks/rc12.mjs"
if(Test-Path "$Series/checked.json"){throw 'Already bound'}
$b=Get-Content "$Series/bound.json" -Raw | ConvertFrom-Json
$r=Get-Content $b.ready -Raw | ConvertFrom-Json
if($b.version -cne $r.version -or $b.game -cne $r.gameSha -or $b.tree -cne $r.gitTree -or
   (git -C $r.gamePath rev-parse HEAD) -cne $b.game -or (git -C $r.gamePath rev-parse 'HEAD^{tree}') -cne $b.tree -or
   (git -C $r.gamePath branch --show-current) -cne $r.branch -or (git -C $r.gamePath status --porcelain --untracked-files=all) -or
   (Get-FileHash $b.ready).Hash -ne $b.readyHash -or (Get-FileHash $r.verifierPath).Hash -ne $r.verifierSha256){throw 'Game binding changed'}
& $r.verifierPath -Manifest $b.ready
if(!$?){throw 'Game verification'}
& "$root/tools/RC12Checks/Build.ps1" -Series $Series -Preview:$Preview
$bin=(Get-Content "$root/artifacts/RC17Checks/current" -Raw).Trim()
$pin=Get-Content "$bin/pin.json" -Raw | ConvertFrom-Json
$tag=if($Preview){"preview-$([guid]::NewGuid())"}else{'probe'}
$test=(New-Item -ItemType Directory -Path "$Series/$tag-$([guid]::NewGuid())").FullName
node $tool verify --profile=four "--bin=$bin" | Tee-Object -FilePath "$test/verify.txt"
if($LASTEXITCODE){throw 'verify'}
node $tool plan --profile=four > "$test/plan.json"
if($LASTEXITCODE){throw 'plan'}
node "$PSScriptRoot/test-plan.mjs"
if($LASTEXITCODE){throw 'plan verification'}
node "$root/tools/RC12Checks/test-four.mjs" "$test/work" $bin | Tee-Object -FilePath "$test/test.txt"
if($LASTEXITCODE){throw 'test-four'}
node "$root/tools/Acceptance17/test.mjs" "$test/work/probe"
if($LASTEXITCODE){throw 'acceptance17'}
& "$bin/Study.exe" self17 "$test/synthetic"
if($LASTEXITCODE){throw 'fund queue'}
if($Preview){Write-Output "PASS preview $test";return}
if((Get-FileHash $b.ready).Hash -ne $b.readyHash -or $pin.preview){throw 'Changed handoff or preview'}
[ordered]@{
    verified=$true;probe=$test;profile='four';version=$b.version;game=$b.game;tree=$b.tree;checks=$pin.checks
    bin=$bin;pin=(Get-FileHash "$bin/pin.json").Hash;study=$pin.files.'Study.exe';ready=$b.ready;readyHash=$b.readyHash
    zip=$b.zip;exe=$b.exe;cf=$b.cf;binding=$pin.binding;schema=$pin.schema
} | ConvertTo-Json | Out-File "$Series/checked.json" -Encoding utf8 -NoClobber
Write-Output "PASS $Series"
