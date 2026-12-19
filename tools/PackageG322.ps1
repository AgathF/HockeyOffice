#Requires -Version 7.2
# Private distribution only. The four local inputs must never enter the public Git tree.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $out = Join-Path $root 'artifacts'
    $version = (Get-Content -LiteralPath 'VERSION' -Raw).Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+-rc\d+-g322-goalie$') { throw 'Unexpected candidate' }
    $tracked = @(git -c core.quotepath=false ls-files --cached)
    if ($LASTEXITCODE -or 'HockeyOffice.csproj' -notin $tracked -or 'tools/PackageG322.ps1' -notin $tracked) {
        throw 'Run this packager from the G322 Git checkout.'
    }
    git diff --quiet --
    if ($LASTEXITCODE) { throw 'Review unstaged changes before packaging.' }
    $inputs = @('PublicPositions32.csv','artifacts/OpeningSides32.dat','artifacts/Skills343.gz','artifacts/History51.gz')
    $source = $tracked + $inputs
    foreach ($name in $source) {
        if ($name -match '(^[/"\\]|:|(^|/)(\.git|\.env[^/]*|saves?|\.\.)(/|$)|\.(pfx|pem|key|hcoop\w*|ho31|hs41|user|bak|bundle)$|(^|/)club[^/]*\.xml$)') {
            throw "Unexpected source entry $name"
        }
        if (($name -like 'artifacts/*' -and $name -notin $inputs) -or ($name -in $inputs -and $name -in $tracked)) {
            throw "Check local input $name"
        }
        $item = Get-Item -Force -LiteralPath (Join-Path $root $name)
        if ($item.PSIsContainer -or $item.LinkType) { throw "Expected a regular file $name" }
    }
    & (Join-Path $root 'build.ps1') -Package
    $srcPath = Join-Path $out "HockeyOffice-Source-$version.zip"
    $temp = "$srcPath.$([Guid]::NewGuid().ToString('N')).tmp"
    try {
        $zip = [IO.Compression.ZipFile]::Open($temp,'Create')
        try {
            foreach ($name in $source) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $root $name),$name)
            }
        } finally { $zip.Dispose() }
        Move-Item -LiteralPath $temp -Destination $srcPath -Force
    } finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp } }

    $guest = @('HockeyOffice.exe','Start-G322-Coop.cmd','VERSION','THIRD_PARTY_NOTICES.md')
    $windows = $guest + @('Skills343.gz','History51.gz','Start-G322.cmd','Demo-G322.cmd','G322.md','docs/Goalie322.md')
    if (Test-Path -LiteralPath "$out/windows/HockeyOffice.exe.config") {
        $guest += 'HockeyOffice.exe.config'
        $windows += 'HockeyOffice.exe.config'
    }
    $hashes = foreach ($kind in 'Windows','Guest','Source') {
        $file = "HockeyOffice-$kind-$version.zip"
        $path = Join-Path $out $file
        $dir = if ($kind -eq 'Source') { $root } else { Join-Path $out 'windows' }
        $expected = switch ($kind) { 'Source' { $source } 'Guest' { $guest } 'Windows' { $windows } }
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $zip = [IO.Compression.ZipFile]::OpenRead($path)
        try {
            foreach ($entry in $zip.Entries) {
                $name = $entry.FullName
                if (!$seen.Add($name) -or $name -match '(^/|\\|:|(^|/)\.\.(/|$))') { throw "Unsafe entry $name" }
                $stream = $entry.Open()
                try { $actual = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
                finally { $stream.Dispose() }
                if ($actual -cne (Get-FileHash -LiteralPath (Join-Path $dir $name)).Hash) { throw "Mismatch $kind $name" }
            }
            foreach ($name in $expected) { if (!$seen.Contains($name)) { throw "Missing $kind $name" } }
            if ($kind -ne 'Windows' -and $seen.Count -ne $expected.Count) { throw "Unexpected files in $kind" }
            Write-Host "Verified $kind ($($seen.Count) files)"
        } finally { $zip.Dispose() }
        "$((Get-FileHash -LiteralPath $path).Hash)  $file"
    }
    foreach ($clip in 'G322-Pass.gif','G322-Turnover.gif') {
        $path = Join-Path $out "g322/$clip"
        if (Test-Path -LiteralPath $path) { $hashes += "$((Get-FileHash -LiteralPath $path).Hash)  $clip" }
    }
    $hashes | Set-Content -Encoding ascii -LiteralPath (Join-Path $out "SHA256-$version.txt")
    $hashes
} finally { Pop-Location }
