# Verify two already built archives. Do not copy the user's profile into the public build.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot
$version = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
$profile = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'HockeyOffice\LocalPlayers'
$names = 'LocalPlayers/intake-076.txt','LocalPlayers/intake-076.jpg'
$hashes = @{}
$blank = Join-Path $root ("artifacts/qa76-" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($blank)
$binding = [Reflection.BindingFlags]'Static,NonPublic'
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $root 'artifacts/windows/HockeyOffice.exe')))
$type = $assembly.GetType('HockeyOffice.Mammoth9',$true)
$public = $type.GetField('PublicName',$binding).GetRawConstantValue()
$full = (Get-Content -LiteralPath (Join-Path $profile 'intake-076.txt') -Raw -Encoding UTF8).Trim()
if (!$full -or $full -ceq $public) { throw 'Tester must have a distinct local alias' }

foreach ($kind in 'Windows','Tester') {
    $files = @{}
    $install = Join-Path $blank $kind
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $root "artifacts/HockeyOffice-$kind-$version.zip"))
    try {
        foreach ($entry in $zip.Entries) {
            $path = $entry.FullName
            if ($files.ContainsKey($path)) { throw "Duplicate entry $path" }
            $stream = $entry.Open()
            try { $files[$path] = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
            if ($path -like 'LocalPlayers/*') {
                if ($kind -eq 'Windows' -or $path -notin $names) { throw "Unexpected profile entry $path" }
                $original = Join-Path $profile $entry.Name
                if ($files[$path] -ne (Get-FileHash -LiteralPath $original).Hash) { throw 'Profile mismatch' }
                [void][IO.Directory]::CreateDirectory((Join-Path $install 'LocalPlayers'))
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $install $path))
            }
        }
    } finally { $zip.Dispose() }
    foreach ($path in 'HockeyOffice.exe','AwardArt/76-hidden.png','AwardArt/76.png') {
        $built = Join-Path $root "artifacts/windows/$path"
        if ($files[$path] -ne (Get-FileHash -LiteralPath $built).Hash) { throw "Stale file $path" }
    }
    $folder = $type.GetMethod('Folder',$binding).Invoke($null,[object[]]@([string]$install,[string]$blank))
    $actual = $type.GetMethod('ReadName',$binding).Invoke($null,[object[]]@([string]$folder))
    if ($kind -eq 'Windows') {
        if ($actual -cne $public) { throw 'Public name mismatch' }
        foreach ($path in $names) {
            $digest = (Get-FileHash -LiteralPath (Join-Path $profile (Split-Path $path -Leaf))).Hash
            if ($files.Values -contains $digest) { throw 'Personal data in normal ZIP' }
        }
        $hashes = $files
    } else {
        if ($actual -cne $full -or $files.Count -ne $hashes.Count+2) { throw 'Tester profile mismatch' }
        $image = [Drawing.Image]::FromFile((Join-Path $folder 'intake-076.jpg'))
        try {
            if ($image.Width -ne 160 -or $image.Height -ne 160) { throw 'Incorrect headshot size' }
        } finally { $image.Dispose() }
        foreach ($path in $hashes.Keys) {
            if ($files[$path] -ne $hashes[$path]) { throw "Builds differ at $path" }
        }
    }
    Write-Host "PASS $kind $($files.Count) files, fresh user profile"
}
