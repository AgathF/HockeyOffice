# Inspect only the staged source tree and the two candidate ZIPs.
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $v=(Get-Content VERSION -Raw).Trim()
    $hostFiles=@('Skills343.gz','Nhl82.dat','History51.gz','Draft84.dat')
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
                'Guest' { 'HockeyOffice.exe','Start-G85-Coop.cmd','VERSION','THIRD_PARTY_NOTICES.md' }
                'Windows' {
                    @('HockeyOffice.exe','Start-G85.cmd','Start-G85-Coop.cmd','Start-G85-Demo.cmd',
                      'Demo-G322.cmd','VERSION','docs/Goalie322.md','docs/G85-International.md',
                      'docs/G84-Draft.md','docs/G84-Picks.md','docs/G84-Development.md')+$hostFiles
                }
                'Source' {
                    'HockeyOffice.csproj','build.ps1','tools/Verify-G85.ps1','AGENTS.md',
                    'Start-G85.cmd','Start-G85-Coop.cmd','Start-G85-Demo.cmd','Demo-G322.cmd',
                    'docs/G85-International.md','docs/Goalie322.md','GoalieDemo322.cs','GoaliePlay322.cs',
                    'International85.cs','InternationalAi85.cs','InternationalDeals85.cs','InternationalSettlement85.cs',
                    'InternationalView85.cs','InternationalWindow85.cs',
                    'tests/International85Checks.cs','tests/GoalieNhl85Checks.cs','tests/Routes85Checks.cs','tests/Expiry85Checks.cs','tests/Desk85Checks.cs',
                    'Draft84.cs','tests/Draft84Checks.cs','tools/Import-Draft84.mjs',
                    'research/g84/PickOwners84.parquet','research/g84/DraftWeights84.parquet'
                }
            }
            foreach($n in $need) { if($n -cnotin $names){throw "Missing $kind $n"} }
            if($kind -eq 'Source' -and $names.Count -ne $expected.Count) {throw 'Source archive count'}
            if($kind -eq 'Guest' -and ($names|Where-Object {$_ -notin $need -and $_ -ne 'HockeyOffice.exe.config'})) {throw 'Unexpected guest file'}
            if($kind -ne 'Windows' -and ($entries | Where-Object { $_.Name -in $hostFiles })) {throw 'Private data in archive'}
            if(($names|Sort-Object -Unique).Count -ne $entries.Count -or ($names -match '(^|/)(artifacts/|PublicPositions32[.]csv$|OpeningSides32[.]dat$)|[.]hcoop|[.]bak$|club-[0-9]+[.]xml|^[./]?[.]/')){throw 'Unexpected ZIP contents'}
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
