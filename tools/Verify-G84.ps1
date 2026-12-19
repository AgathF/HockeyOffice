# Inspect only the staged source tree and the two candidate ZIPs.
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $v=(Get-Content VERSION -Raw).Trim()
    $hostFiles=@('Skills343.gz','Nhl82.dat','History51.gz')
    if($v.EndsWith('-draft')) { $hostFiles+='Draft84.dat' }
    $source="artifacts/HockeyOffice-Source-$v.zip"
    $tree=git write-tree
    if($LASTEXITCODE) {throw 'Cannot determine tree'}
    git archive --format=zip "--output=$source" $tree
    if($LASTEXITCODE) {throw 'Cannot package source'}
    $expected=@(git ls-tree -r --name-only $tree)
    $digests=@()
    foreach($kind in 'Windows','Guest','Source') {
        $path="artifacts/HockeyOffice-$kind-$v.zip"
        $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $path))
        try {
            $entries=@($zip.Entries|Where-Object { $_.Name })
            $names=@($entries.FullName)
            $need=switch($kind) {
                'Guest' { 'HockeyOffice.exe','Start-G84-Coop.cmd','VERSION','THIRD_PARTY_NOTICES.md' }
                'Windows' { @('HockeyOffice.exe','Start-G84.cmd','Start-G84-Coop.cmd','VERSION','docs/G84-Merge.md')+$hostFiles }
                'Source' { 'HockeyOffice.csproj','build.ps1','tests/Integration84Checks.cs','tools/Verify-G84.ps1','AGENTS.md' }
            }
            if($v.EndsWith('-draft')){
                if($kind -eq 'Windows'){$need+=@('Start-G84-Demo.cmd','docs/G84-Draft.md','docs/G84-Picks.md','docs/G84-Development.md')}
                if($kind -eq 'Source'){$need+=@('Draft84.cs','tests/Draft84Checks.cs','tools/Import-Draft84.mjs','research/g84/PickOwners84.parquet','research/g84/DraftWeights84.parquet')}
            }
            foreach($n in $need) { if($n -cnotin $names){throw "Missing $kind $n"} }
            if($kind -eq 'Source' -and $names.Count -ne $expected.Count) {throw 'Source archive count'}
            if($kind -eq 'Guest' -and ($names|Where-Object {$_ -notin $need -and $_ -ne 'HockeyOffice.exe.config'})) {throw 'Unexpected guest file'}
            if($kind -ne 'Windows' -and ($hostFiles|Where-Object {$_ -in $names})) {throw 'Private data in archive'}
            if(($names|Sort-Object -Unique).Count -ne $entries.Count -or ($names -match '(^|/)artifacts/|[.]hcoop|[.]bak$|club-[0-9]+[.]xml|^[./]?[.]/')){throw 'Unexpected ZIP contents'}
            foreach($entry in $entries) {
                $s=$entry.Open()
                try {
                    if($kind -eq 'Source'){ $s.CopyTo([IO.Stream]::Null) }
                    else {
                        $n=$entry.FullName
                        if((Get-FileHash -InputStream $s).Hash -ne (Get-FileHash -LiteralPath "artifacts/windows/$n").Hash){throw "Digest $kind $n"}
                    }
                } finally { $s.Dispose() }
            }
            Write-Host "PASS $kind $($entries.Count) files"
        } finally { $zip.Dispose() }
        $digests+=((Get-FileHash $path).Hash.ToLowerInvariant()+'  '+(Split-Path $path -Leaf))
    }
    $digests|Set-Content "artifacts/SHA256-$v.txt" -Encoding ASCII
    $digests
} finally { Pop-Location }
