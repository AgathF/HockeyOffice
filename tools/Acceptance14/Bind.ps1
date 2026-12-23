#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Game,
    [Parameter(Mandatory)][string]$Ready,
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$Series,
    [Parameter(Mandatory)][string]$AcceptedGame,
    [Parameter(Mandatory)][string]$GameTree,
    [Parameter(Mandatory)][string]$ZipSha256,
    [Parameter(Mandatory)][string]$ExeSha256,
    [Parameter(Mandatory)][string]$FinanceSha256,
    [Parameter(Mandatory)][int]$FinanceVersion
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$tool="$root/tools/RC12Checks/rc12.mjs"
$version='0.42.0-rc14-integration'
$base='ee505bd9360e974a8df81381bb8758beff86a658'
$nhl='2a55a819dd50dddf24bc779ce9c27ad47472b658'
$finance='9dc247397fb5a967b2caea088d8c516a35dbc035'
$Ready=(Resolve-Path -LiteralPath $Ready).Path
$readyHash=(Get-FileHash $Ready).Hash
$receipt=Get-Content $Ready -Raw
if ((Test-Path (Join-Path (Split-Path $Ready) 'BLOCKED.json')) -or !$receipt.Contains($AcceptedGame) -or !$receipt.Contains($version)) {throw 'Handoff'}
$r=$receipt | ConvertFrom-Json
if($r.status -cne 'READY' -or $r.gameSha -cne $AcceptedGame -or $r.gitTree -cne $GameTree -or
    $r.profile -cne 'four' -or $r.windowsZipSha256 -ne $ZipSha256 -or $r.exeSha256 -ne $ExeSha256 -or
    $r.financeSha256 -ne $FinanceSha256 -or $r.financeVersion -ne $FinanceVersion -or $r.ledgerVersion -ne 2 -or
    $r.checksSha -cne $base -or $r.acceptanceChecksSha -cne (git -C $root log -1 --format=%H -- tests/RC12Checks tools/RC12Checks)){
    throw 'Wrong game or rig in handoff'
}
$Game=(Resolve-Path -LiteralPath $Game).Path
$Zip=(Resolve-Path -LiteralPath $Zip).Path
if ((git -C $Game remote get-url origin) -ne 'https://github.com/AgathF/HockeyOffice.git' -or
    (git -C $Game rev-parse HEAD) -cne $AcceptedGame -or (git -C $Game rev-parse 'HEAD^{tree}') -cne $GameTree -or
    (git -C $Game status --porcelain --untracked-files=all) -or (Get-Content "$Game/VERSION" -Raw).Trim() -cne $version) {throw 'Game version, tree or status'}
git -C $root merge-base --is-ancestor $base HEAD
if ($LASTEXITCODE) {throw 'Stand ancestry'}
if ((git -C $Game show -s --format=%P HEAD) -cne "$nhl $finance") {throw 'Expected both game parents'}
& "$Game/tools/Verify-Integration14.ps1" -Manifest $Ready
foreach ($ancestor in @($nhl,$finance)) {
    git -C $Game merge-base --is-ancestor $ancestor $AcceptedGame
    if($LASTEXITCODE) {throw "Game ancestry $ancestor"}
}
if ((Get-FileHash $Zip).Hash -ne $ZipSha256 -or (Get-FileHash "$Game/ClubFinance65.csv").Hash -ne $FinanceSha256) {throw 'Shipping or finance'}
if(Test-Path $Series){throw 'Use a new series path'}
$Series=(New-Item -ItemType Directory -Path $Series).FullName
$windows=Join-Path $Series 'Windows'
[IO.Compression.ZipFile]::ExtractToDirectory($Zip,$windows)
if ((Get-FileHash "$windows/HockeyOffice.exe").Hash -ne $ExeSha256 -or (Get-Content "$windows/VERSION" -Raw).Trim() -cne $version){throw 'Windows mismatch'}
& "$Game/tools/Restore-RC4.ps1" -WindowsDirectory $windows
if ((git -C $Game status --porcelain --untracked-files=all)) {throw 'Expected only ignored runtime inputs'}
& "$root/tools/RC12Checks/Build.ps1" -Game $Game -Profile four -AcceptedGame $AcceptedGame -ExpectedVersion $version -Windows $windows -ExeSha256 $ExeSha256 -FinanceSha256 $FinanceSha256 -FinanceVersion $FinanceVersion
$bin=(Get-Content "$root/artifacts/RC14Checks/current" -Raw).Trim()
$pin=Get-Content "$bin/pin.json" -Raw | ConvertFrom-Json
if ($pin.preview -or $pin.preliminary -or $pin.lastDay -ne 1461 -or $pin.profile -ne 'four' -or $pin.ledger -ne 2 -or
    $pin.shipping -ne $ExeSha256 -or $pin.tree -ne $GameTree -or $pin.game -ne $AcceptedGame -or
    $pin.checks -ne (git -C $root log -1 --format=%H -- tests/RC12Checks tools/RC12Checks)) {throw 'Bad pin'}
node $tool verify --profile=four "--bin=$bin" "--accept=$AcceptedGame" | Tee-Object -FilePath "$Series/verify.txt"
if($LASTEXITCODE){throw 'verify'}
node $tool plan --profile=four > "$Series/plan.json"
if($LASTEXITCODE){throw 'plan'}
node "$PSScriptRoot/test-plan.mjs"
if($LASTEXITCODE){throw 'plan verification'}
node "$root/tools/RC12Checks/test-four.mjs" "$Series/probe" | Tee-Object -FilePath "$Series/probe.txt"
if($LASTEXITCODE){throw 'test-four'}
if((Get-FileHash $Ready).Hash -ne $readyHash){throw 'Handoff changed'}
[ordered]@{
    verified=$true;probe=$true;profile='four';version=$version;game=$AcceptedGame;tree=$GameTree;checks=$pin.checks
    bin=$bin;pin=(Get-FileHash "$bin/pin.json").Hash;study=$pin.files.'Study.exe';ready=$Ready;readyHash=$readyHash
    zip=$ZipSha256;exe=$ExeSha256;cf=$FinanceSha256;cfVersion=$FinanceVersion;nhl=$nhl;finance=$finance
} | ConvertTo-Json | Out-File -LiteralPath "$Series/checked.json" -Encoding utf8 -NoClobber
Write-Output "PASS $Series"
