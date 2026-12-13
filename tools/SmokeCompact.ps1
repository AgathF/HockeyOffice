# Smoke-test a clean release with copies of a post-rollover save and a live season.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$Slot,
    [Parameter(Mandatory)][string]$CurrentSlot,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference = 'Stop'
$archive = (Get-Item -LiteralPath $Zip).FullName
$past = (Get-Item -LiteralPath $Slot).FullName
$live = (Get-Item -LiteralPath $CurrentSlot).FullName
if ($past -eq $live) { throw 'Supply two different test saves.' }
if (Test-Path -LiteralPath $Output) { throw 'Use a fresh output directory.' }
$hashes = @(Get-FileHash -LiteralPath $past,$live)
$dir = (New-Item -ItemType Directory -Path $Output).FullName
$release = Join-Path $dir 'windows'
Expand-Archive -LiteralPath $archive -DestinationPath $release
$app = Join-Path $release 'HockeyOffice.exe'
if (!(Test-Path -LiteralPath $app) -or
    @(Get-ChildItem -LiteralPath "$release/Sound" -Filter '*.mp3' -File).Count -ne 6 -or
    @(Get-ChildItem -LiteralPath "$release/Portraits" -Filter '*.jpg' -File).Count -ne 500 -or
    @(Get-ChildItem -LiteralPath "$release/AwardArt" -Filter '*.jpg' -File).Count -ne 5) { throw 'Incomplete release' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $compiler /nologo /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$release\SmokeCompact.exe" "$PSScriptRoot\SmokeCompact.cs"
if ($LASTEXITCODE) { throw 'SmokeCompact compilation failed.' }

# The two invocations use separate processes. The second must find the first
# process's autosaves on disk with no in-memory state carried over.
$sandbox = (New-Item -ItemType Directory -Path (Join-Path $dir 'isolated')).FullName
try {
    foreach ($pair in @(@('past',$past),@('live',$live))) {
        $folder = (New-Item -ItemType Directory -Path (Join-Path $sandbox $pair[0])).FullName
        [IO.File]::Copy($pair[1], (Join-Path $folder 'club-0.xml'))
    }
    Push-Location $release
    try {
        foreach ($mode in 'exercise','restart') {
            & .\SmokeCompact.exe $app $sandbox "$dir/screens" $mode | Tee-Object -FilePath "$dir/$mode.log"
            if ($LASTEXITCODE) { throw "SmokeCompact $mode failed ($LASTEXITCODE)." }
        }
    } finally { Pop-Location }
} finally {
    # Never follow a redirected directory out of the new test folder.
    $item = Get-Item -LiteralPath $sandbox
    if ($item.Parent.FullName -eq $dir -and $item.Name -eq 'isolated' -and !$item.LinkType) {
        Remove-Item -LiteralPath $item.FullName -Recurse -Force
    }
    foreach ($source in $hashes) {
        if ((Get-FileHash -LiteralPath $source.Path).Hash -ne $source.Hash) { throw 'Input save changed.' }
    }
}
Write-Host 'PASS clean ZIP, two independent Windows processes, original SHA-256 values unchanged.'
