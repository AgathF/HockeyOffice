#requires -Version 7.2
[CmdletBinding()]
param([string]$Game = "$PSScriptRoot/../..", [string]$Data, [string]$CompilerPath, [switch]$Preview,
      [ValidateSet('decade','four')][string]$Profile='decade',
      [string]$AcceptedGame,[string]$ExpectedVersion,[string]$Windows,[string]$ExeSha256,
      [string]$FinanceSha256,[ValidateRange(1,99)][int]$FinanceVersion=1)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$Game = (Resolve-Path -LiteralPath $Game).Path
if (!$Data) { $Data = $Game }
$Data = (Resolve-Path -LiteralPath $Data).Path
function Read-Revision([string]$repo, [string[]]$paths) {
    $id = git -C $repo log -1 --format=%H -- @paths
    if ($LASTEXITCODE -or $id -notmatch '^[0-9a-f]{40}$') { throw "Missing commit in $repo" }
    return $id
}
$gamePaths = @('.',':!tests/RC12Checks',':!tools/RC12Checks',':!docs/RC12-Checks.md')
$checkPaths = @('tests/RC12Checks','tools/RC12Checks')
$version = (Get-Content -LiteralPath "$Game/VERSION" -Raw).Trim()
$four=$Profile -eq 'four'
if (!$four -and $version -notin '0.42.0-rc11-finance','0.42.0-rc12-integration','0.42.0-rc13-g43','0.42.0-rc13-g43-save') { throw "Unsupported VERSION $version" }
$finance = $version -eq '0.42.0-rc11-finance'
$gameSha = Read-Revision $Game $gamePaths
if ($four) {
    $gameTree = git -C $Game rev-parse 'HEAD^{tree}'
    if ($version -cne $ExpectedVersion -or $version -cnotmatch '^0\.42\.0-rc14(?:-[a-z0-9.-]+)?$' -or
        $AcceptedGame -cnotmatch '^[0-9a-f]{40}$' -or $gameSha -cne $AcceptedGame -or
        (git -C $Game rev-parse HEAD) -cne $AcceptedGame -or $gameTree -cnotmatch '^[0-9a-f]{40}$') { throw 'Wrong RC14 game revision or version' }
    $shipping = Join-Path (Resolve-Path -LiteralPath $Windows).Path 'HockeyOffice.exe'
    if ($ExeSha256 -notmatch '^[0-9a-f]{64}$' -or (Get-FileHash $shipping).Hash -ne $ExeSha256 -or
        (Get-Content "$Windows/VERSION" -Raw).Trim() -cne $version -or
        (Get-FileHash "$Windows/LegacyRC6.bin").Hash -ne '1b108e1462f005715be2139365f8749e68013daaab9847f1fe5d03f324217117') {throw 'Wrong RC14 Windows build'}
    if ($FinanceSha256 -notmatch '^[0-9a-f]{64}$' -or (Get-FileHash "$Game/ClubFinance65.csv").Hash -ne $FinanceSha256) {
        throw 'Wrong RC14 finance input'
    }
}
$save13 = $version -eq '0.42.0-rc13-g43-save'
$rc13 = $save13 -or $version -eq '0.42.0-rc13-g43'
if ($rc13) {
    $revision = git -C $Game rev-parse HEAD
    $gameTree = git -C $Game rev-parse 'HEAD^{tree}'
    $expectedTree = if ($save13) {'7e5d2fc15530ba6480de36a47a4d7b215eb9bdfc'} else {'978c187397d37a44e1b0da9e5bc9358f06d7eeb4'}
    $expectedSha = if ($save13) {'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe'} else {'7e46dbb19e521a7e1613d01f1c83105fdd4440ac'}
    $expectedExe = if ($save13) {'17db8b4120dd4b638f088669f1a298df0df4ba03045f49282ad071ee2fdd9479'} else {'a36e546f3874152fea7a2bf069fd27f40345f1a18900e7bb0e2c6ff89b2c30a1'}
    if ($revision -ne $gameSha -or $gameTree -ne $expectedTree -or $gameSha -ne $expectedSha) { throw 'Wrong RC13 commit or tree' }
    $shipping = "$Data/artifacts/Play-RC13/HockeyOffice.exe"
    if ((Get-FileHash $shipping).Hash -ne $expectedExe) {
        throw 'Use the tested unpacked RC13 Windows build'
    }
}
if ($finance -and $gameSha -ne '740d1d3ddab2876c2d3f8121b0e55c370d4959d3') { throw 'Use the published Finance history' }
if ($Preview) {
    $checkSha = git -C $root write-tree
    if ($LASTEXITCODE -or (git -C $root diff --name-only -- @checkPaths)) { throw 'Stage checks before preview' }
} else {
    $checkSha = Read-Revision $root $checkPaths
    if ((git -C $root status --porcelain --untracked-files=all -- @checkPaths) -or $LASTEXITCODE) { throw 'Commit the checks before building' }
}
if ((git -C $Game diff --name-only HEAD -- @gamePaths) -or $LASTEXITCODE) { throw 'Commit the game first' }
$kit=if($four){'RC14Checks'}else{'RC12Checks'}
$build = [IO.Directory]::CreateDirectory("$root/artifacts/$kit").FullName
$tmp = [IO.Directory]::CreateDirectory("$build/temp-$([guid]::NewGuid().ToString('N'))").FullName
$stage = "$tmp/src"
try {
    foreach ($pair in @(@($Game,$gameSha,'game'),@($root,$checkSha,'checks'))) {
        $paths = if ($pair[2] -eq 'checks') { $checkPaths } else { $gamePaths }
        $zip = "$tmp/$($pair[2]).zip"
        $crlf = if (($rc13 -or $four) -and $pair[2] -eq 'game') {'true'} else {'false'}
        git -C $pair[0] -c "core.autocrlf=$crlf" archive --format=zip --output=$zip $pair[1] -- @paths
        if ($LASTEXITCODE) { throw 'git archive' }
        [IO.Compression.ZipFile]::ExtractToDirectory($zip,$stage,$true)
    }
    # The unmodified study builder sees only top-level tests/*.cs. No install or package build.
    Copy-Item -Path "$stage/tests/RC12Checks/*.cs" -Destination "$stage/tests"
    [void][IO.Directory]::CreateDirectory("$stage/artifacts")
    $required = [ordered]@{
        'PublicPositions32.csv'='27cc6fc799fd2846ee1e6963abf0dd12926c8fb2c4ae27de7e483730d0e233ba'
        'OpeningSides32.dat'='d84f99ab595b38d54359e75deae5177be934b4ec2f2b45e47897e1ea12f83443'
        'Skills344.gz'='fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51'
        'OpeningRC8.dat'='97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b'
        'Skills343.gz'='edcc8732b36bfc4daacc865f0c4c4472eeb225e562bcbd4b30bab264718475b5'
        'History51.gz'='32d4edcf96fa59ee5733e84c5d0405e0ddc36ab1450a373d4f04714e05247b1f'
        'Nhl82.dat'='5a07b43b7c1647bfc2130af990e7e7a87d9b536a414b86afb345cf465008cfdb'
        'Draft84.dat'='3b2dedaa055907d1e7c41974a98dd307da0da7b74a9fe371c6efc93d118b65c9'
    }
    if (!$finance) {
        $required['Skills61.gz']='77c67f7aee6d1fd23746f98c490c7f5f2b9d69fff3f2e5909cb578f12b45b62f'
        $required['Opening11.dat']='0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac'
        $required['Snapshots11.json']='f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2'
    }
    foreach ($name in $required.Keys) {
        $rel = if ($name -eq 'PublicPositions32.csv') { $name } else { "artifacts/$name" }
        if ((Get-FileHash -LiteralPath "$Data/$rel").Hash -ne $required[$name]) { throw "Wrong snapshot $name" }
        Copy-Item -LiteralPath "$Data/$rel" -Destination "$stage/$rel"
    }
    $required['ClubFinance65.csv']='58d5639c8dec9a84de87ff3ec115412e7aed597d4a25e12fd0ee8a6db27cd0c5'
    if ($rc13) {
        $cf = [Text.Encoding]::UTF8.GetBytes([IO.File]::ReadAllText("$stage/ClubFinance65.csv").Replace("`r`n","`n"))
        if ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($cf)) -ne $required['ClubFinance65.csv']) { throw 'Wrong normalized CF1' }
        $required['ClubFinance65.csv']='84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0'
    }
    if ($four) {
        $required['ClubFinance65.csv']=$FinanceSha256.ToLowerInvariant()
        $header=(Get-Content -LiteralPath "$stage/ClubFinance65.csv" -TotalCount 1).Split(',')[0]
        if ($header -cne "CF$FinanceVersion") { throw 'Wrong finance version' }
    }
    if ((Get-FileHash -LiteralPath "$stage/ClubFinance65.csv").Hash -ne $required['ClubFinance65.csv']) { throw 'Wrong CF1' }
    $opts = @{ Study='HockeyOffice.Rc12CareerStudy' }
    if ($CompilerPath) { $opts.CompilerPath=$CompilerPath }
    if ($rc13 -or $four) {
        # Rebuild the actual Windows entry point using precisely the same game sources.
        $shippingOpts = @{}
        if ($CompilerPath) { $shippingOpts.CompilerPath=$CompilerPath }
        & "$stage/build.ps1" @shippingOpts
        if ((Get-FileHash "$stage/artifacts/windows/HockeyOffice.exe").Hash -ne (Get-FileHash $shipping).Hash) { throw 'Game EXE mismatch' }
    }
    & "$stage/build.ps1" @opts
    $bin = "$stage/artifacts/tests"
    $files = [ordered]@{}
    foreach ($file in Get-ChildItem -LiteralPath $bin -File | Where-Object Extension -In '.csv','.dat','.gz','.json','.exe') {
        $files[$file.Name] = (Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()
    }
    foreach ($k in $required.Keys) {
        if ($k -notin 'PublicPositions32.csv','OpeningSides32.dat' -and $files[$k] -ne $required[$k]) { throw "Missing runtime file $k" }
    }
    $pin = [ordered]@{ game=$gameSha; checks=$checkSha; preview=$Preview.IsPresent; version=$version; preliminary=$finance; finance='CF1'; inputs=$required; files=$files }
    if ($four) {
        $pin.profile='four'
        if ($version -ceq '0.42.0-rc14-integration') { $pin.ledger=2 }
        $pin.finance="CF$FinanceVersion"
        $pin.lastDay=1461
        $pin.starts=(Get-FileHash "$PSScriptRoot/runs-four.csv").Hash.ToLowerInvariant()
        $pin.legacy=(Get-FileHash "$Windows/LegacyRC6.bin").Hash.ToLowerInvariant()
    }
    if ($rc13 -or $four) {
        $pin.tree=$gameTree
        $pin.shipping=(Get-FileHash $shipping).Hash.ToLowerInvariant()
        $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($shipping))
        $pin.resources=[ordered]@{}
        foreach ($name in $assembly.GetManifestResourceNames()) {
            $s=$assembly.GetManifestResourceStream($name)
            try { $pin.resources[$name]=(Get-FileHash -InputStream $s).Hash.ToLowerInvariant() } finally { $s.Dispose() }
        }
        foreach ($name in $files.Keys) {
            if ($name -match '[.](dat|gz|json)$' -and (Get-FileHash (Join-Path (Split-Path $shipping) $name)).Hash -ne $files[$name]) {
                throw "Windows input mismatch $name"
            }
        }
    }
    $pin | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$bin/pin.json" -Encoding utf8
    $dest = "$build/bin-$([guid]::NewGuid().ToString('N'))"
    [IO.Directory]::Move($bin,$dest)
    $pointer = "$build/$([guid]::NewGuid()).tmp"
    Set-Content -LiteralPath $pointer -Value $dest -Encoding utf8
    [IO.File]::Move($pointer,"$build/current", $true)
    Write-Host "Study only. game $gameSha checks $checkSha. $dest"
} finally {
    $real = (Resolve-Path -LiteralPath $tmp).Path
    if ((Split-Path -Parent $real) -eq $build -and (Split-Path -Leaf $real) -match '^temp-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $real -Recurse -Force
    }
}
