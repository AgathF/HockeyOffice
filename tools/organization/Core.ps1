# Windows PowerShell 5.1 / PowerShell 7. Offline; no game code changes.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Assert-PlainPath([string]$Path) {
    $p = [IO.Path]::GetFullPath($Path)
    while ($p) {
        if (Test-Path -LiteralPath $p) {
            $item = Get-Item -LiteralPath $p -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Reparse point is not supported: $p"
            }
        }
        $parent = [IO.Path]::GetDirectoryName($p)
        if (!$parent -or $parent -eq $p) { break }
        $p = $parent
    }
}
function Ensure-Directory([string]$Path) {
    Assert-PlainPath $Path
    [void][IO.Directory]::CreateDirectory($Path)
}
function Initialize-Organization([string]$Root) {
    $script:OrgRoot = [IO.Path]::GetFullPath($Root)
    if (!(Test-Path -LiteralPath $script:OrgRoot -PathType Container)) { throw "Project root not found: $Root" }
    Assert-PlainPath $script:OrgRoot
    $script:GameRoot = Join-Path $script:OrgRoot 'Game'
    $script:Registry = Join-Path $script:GameRoot 'versions.json'
    Assert-PlainPath $script:GameRoot
}
function Ensure-GameDirectories {
    foreach ($rel in @('Game','Game/Versions','Game/Current','Game/Previous','Game/Candidates',
        'Game/RegistryBackups','Game/Staging','Game/Launcher')) {
        Ensure-Directory (Join-Path $script:OrgRoot $rel)
    }
}
