# Windows distribution stays local. Only the public source tree goes to GitHub.
[CmdletBinding()]
param([switch]$Source, [switch]$LocalInputs)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $v = (Get-Content -LiteralPath VERSION -Raw -Encoding UTF8).Trim()
    if ($v -notmatch '^[0-9.]+-rc[0-9]+-g82-nhl$') { throw 'Check the distribution version.' }
    $dir = Join-Path $root 'artifacts'
    $data = Join-Path $dir 'Nhl82.dat'
    if ($LocalInputs) {
        # A separate, freshly extracted source ZIP may reuse the verified local input files.
        [void][IO.Directory]::CreateDirectory($dir)
        foreach ($rel in 'PublicPositions32.csv','artifacts\OpeningSides32.dat','artifacts\Nhl82.dat') {
            $to = Join-Path $root $rel
            if (Test-Path -LiteralPath $to) { continue }
            foreach ($base in 'F:\KHL\Work-G82-NHL','F:\KHL\Work-G42-Balance') {
                $from = Join-Path $base $rel
                if (Test-Path -LiteralPath $from -PathType Leaf) {
                    Copy-Item -LiteralPath $from -Destination $to
                    break
                }
            }
        }
        if (!(Test-Path -LiteralPath $data -PathType Leaf)) {
            & node tools\Import-Nhl82.mjs
            if ($LASTEXITCODE) { throw 'Local import failed.' }
        }
    }
    if (!(Test-Path -LiteralPath $data -PathType Leaf)) { throw 'Run node tools\Import-Nhl82.mjs first.' }
    $windows = Join-Path $dir "HockeyOffice-Windows-$v.zip"
    $client = Join-Path $dir "HockeyOffice-Client-$v.zip"
    $code = Join-Path $dir "HockeyOffice-Source-$v.zip"
    $binary = Join-Path $dir 'windows\HockeyOffice.exe'
    function Test-HockeyEntry82($archive, $name, $file) {
        $entry = $archive.GetEntry($name)
        if (!$entry) { throw "Missing $name in package" }
        $stream = $entry.Open()
        try {
            $actual = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
            if ($actual -ne (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash) { throw "Package mismatch for $name" }
        } finally { $stream.Dispose() }
    }

    & (Join-Path $root 'build.ps1') -Package
    $zip = [IO.Compression.ZipFile]::OpenRead($windows)
    try {
        if ($zip.Entries.FullName -match '(?i)(Nhl82\.dat|\.hcoop|\.parquet|\.ho31|\.xml$|^artifacts/|^research/)') {
            throw 'Unexpected data in client package.'
        }
        foreach ($name in 'HockeyOffice.exe','Start-G82.cmd','Start-G82-Coop.cmd','docs/G82.md') {
            if (!$zip.GetEntry($name)) { throw "Missing $name" }
        }
        Test-HockeyEntry82 $zip 'HockeyOffice.exe' $binary
    } finally { $zip.Dispose() }
    Copy-Item -LiteralPath $windows -Destination $client -Force
    Copy-Item -LiteralPath $data -Destination (Join-Path $dir 'windows\Nhl82.dat') -Force
    $zip = [IO.Compression.ZipFile]::Open($windows,'Update')
    try {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$data,'Nhl82.dat')
    } finally { $zip.Dispose() }
    $zip = [IO.Compression.ZipFile]::OpenRead($windows)
    try {
        Test-HockeyEntry82 $zip 'Nhl82.dat' $data
        Test-HockeyEntry82 $zip 'HockeyOffice.exe' $binary
    } finally { $zip.Dispose() }
    $files = @($windows,$client)
    if ($Source) {
        if (git status --porcelain --untracked-files=normal) { throw 'Commit the reviewed sources before using -Source.' }
        if ($LASTEXITCODE) { throw 'Git status failed.' }
        git archive --format=zip "--output=$code" HEAD
        if ($LASTEXITCODE) { throw 'Git archive failed.' }
        $zip = [IO.Compression.ZipFile]::OpenRead($code)
        try {
            if (!$zip.GetEntry('tools/Import-Nhl82.mjs') -or !$zip.GetEntry('NhlWorld82.cs') -or
                $zip.Entries.FullName -match '(?i)(Nhl82\.dat|\.hcoop$|^artifacts/|^research/nhl/local/)') {
                throw 'Unexpected source tree contents.'
            }
        } finally { $zip.Dispose() }
        $files += $code
    }
    foreach ($s in 'NHL-Choice.png','NHL-Office.png','NHL-Cap.png','DAL-Opening.csv') {
        $sample = Join-Path $dir "g82\$s"
        if (Test-Path -LiteralPath $sample) { $files += $sample }
    }
    $lines = foreach ($f in $files) {
        $h = (Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash.ToLowerInvariant()
        $h + '  ' + $f.Substring($dir.Length + 1).Replace('\','/')
    }
    [IO.File]::WriteAllLines((Join-Path $dir "SHA256-$v.txt"),[string[]]$lines,[Text.Encoding]::ASCII)
    $lines
} finally { Pop-Location }
