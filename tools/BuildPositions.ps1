[CmdletBinding()]
param([string]$BaselineSlot)
$ErrorActionPreference = 'Stop'
if ($BaselineSlot) { $BaselineSlot=(Resolve-Path -LiteralPath $BaselineSlot).Path }
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $version=(Get-Content VERSION -Raw).Trim()
    $folder=[IO.Directory]::CreateDirectory((Join-Path $PWD 'artifacts/Positions')).FullName
    $shots=[IO.Directory]::CreateDirectory((Join-Path $folder 'screens')).FullName
    $pack=Join-Path $folder "HockeyOffice-Positions-Windows-$version.zip"
    & .\build.ps1 -Test -Package *>&1 | Tee-Object -FilePath "$folder\regression.log"
    if ($LASTEXITCODE) {throw 'Regression tests failed'}
    & .\build.ps1 -Study HockeyOffice.PositionChecks
    $testArgs=@($shots)
    if ($BaselineSlot) { $testArgs+=$BaselineSlot }
    & .\artifacts\tests\Study.exe @testArgs 2>&1 | Tee-Object -FilePath "$folder\positions.log"
    if ($LASTEXITCODE) {throw 'Position tests failed'}

    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $csc)) { $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    $flags=@('/nologo','/codepage:65001','/optimize+','/win32manifest:app.manifest','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
    & $csc @flags /target:winexe "/out:$folder\PositionExamples.exe" HockeyOffice\PositionMap.cs tests\PositionExamples.cs
    if ($LASTEXITCODE) {throw 'Examples build failed'}
    Copy-Item -LiteralPath "artifacts/HockeyOffice-Windows-$version.zip" -Destination $pack -Force
    $archive=[IO.Compression.ZipFile]::Open($pack,'Update')
    try {
        $more=@{
            'PositionExamples.exe'="$folder\PositionExamples.exe"
            'POSITIONS.txt'='docs/Positions/TEST-BUILD.txt'
            'Data/README.txt'='docs/Positions/SCHEMA.txt'
        }
        foreach ($name in $more.Keys) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Resolve-Path -LiteralPath $more[$name]).Path,$name)
        }
        $entries=@($archive.Entries.FullName)
        if ($entries -match '(^|/)(PositionTestSaves|position-fit\.csv|Study\.exe|profile\.)|\.xml$|\.tmp$') {
            throw 'Unexpected test data in package'
        }
        if (@($entries -match '^Portraits/.*\.jpg$').Count -ne 500 -or @($entries -match '^Sound/.*\.mp3$').Count -ne 6) {
            throw 'Missing portraits or sounds'
        }
    } finally { $archive.Dispose() }

    # Extract under this project. A redirected Windows temp path can contain
    # a '#' that .NET Framework interprets as a URI fragment in Assembly.LoadFrom.
    $scratch=Join-Path $folder ('ho-zip-'+[Guid]::NewGuid().ToString('N'))
    $log=Join-Path $folder 'zip-smoke.log'
    [IO.File]::WriteAllText($log,'')
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory($pack,$scratch)
        & $csc @flags /target:exe "/out:$scratch\SmokePositions.exe" tools\SmokePositions.cs
        if ($LASTEXITCODE) {throw 'Smoke build failed'}
        Push-Location $scratch
        try {
            foreach ($mode in 'examples','first','restart') {
                $result=& .\SmokePositions.exe $mode $shots 2>&1
                $result | Tee-Object -FilePath $log -Append
                if ($LASTEXITCODE) {throw "Clean ZIP test failed: $mode"}
            }
        } finally { Pop-Location }
    } finally {
        $tempRoot=[IO.Path]::GetFullPath($folder).TrimEnd('\')+'\'
        $absolute=[IO.Path]::GetFullPath($scratch)
        if ($absolute.StartsWith($tempRoot,[StringComparison]::OrdinalIgnoreCase) -and
            [IO.Path]::GetFileName($absolute) -match '^ho-zip-[0-9a-f]{32}$' -and
            (Test-Path -LiteralPath $absolute)) { Remove-Item -LiteralPath $absolute -Recurse -Force }
    }
    Get-FileHash -LiteralPath $pack | Format-List
} finally { Pop-Location }
