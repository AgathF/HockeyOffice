#requires -Version 7.2
# Offline verification only. Never print the local name or upload archives.
param([string]$Directory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if(!$Directory){$Directory=Join-Path $root 'artifacts'}
$v=(Get-Content "$root/VERSION" -Raw).Trim()
$local=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'HockeyOffice/LocalPlayers'
$private=@('LocalPlayers/intake-076.txt','LocalPlayers/intake-076.jpg')
$expectedName=(Get-Content "$local/intake-076.txt" -Raw -Encoding utf8).Trim()
if($expectedName -notmatch '^И[\p{L}-]+ Т[\p{L}-]+ Варламов$'){throw 'Full tester name required'}
$hashes=@{}
Add-Type -AssemblyName System.Drawing
foreach($kind in 'Windows','Tester'){
    $path=Join-Path $Directory "HockeyOffice-$kind-$v.zip"
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    try{
        $list=@($zip.Entries.FullName)
        if(($list|Sort-Object -Unique).Count -ne $list.Count -or
            ($list -match '(^/|\\|:|(^|/)\.\.?(/|$)|^Guest|^artifacts/|^tests/|^tools/|^docs/|[.](hcoop|xml|log|bak|pdb|bin|zip|ps1|cs)$)')){throw "Unexpected entry in $kind"}
        foreach($need in 'Start-HockeyOffice.cmd','HockeyOffice.exe','HockeyOffice-042-Feedback.html','HockeyOffice-042-Feedback.txt','First-5-minutes.txt','VERSION','Birth9.csv','Birth21.csv'){
            if($need -cnotin $list){throw "Missing $need"}
        }
        if(@($list -match '[.](cmd|exe)$').Count -ne 2){throw 'Unexpected launcher'}
        $profiles=@($list -match '(LocalPlayers|intake-076)')
        if($kind -eq 'Windows' -and $profiles.Count){throw 'Profile in Windows'}
        if($kind -eq 'Tester' -and ($profiles.Count -ne 2 -or (Compare-Object $private $profiles -CaseSensitive))){throw 'Wrong profile pair'}
        foreach($entry in $zip.Entries){
            $key=$entry.FullName
            $stream=$entry.Open()
            try{$digest=(Get-FileHash -InputStream $stream).Hash}finally{$stream.Dispose()}
            if($key -cin $private){
                if($digest -ne (Get-FileHash "$local/$($entry.Name)").Hash){throw 'Local profile mismatch'}
                if($key.EndsWith('.jpg')){
                    $stream=$entry.Open()
                    try{
                        $photo=[Drawing.Image]::FromStream($stream)
                        try{
                            if($photo.Width -ne 160 -or $photo.Height -ne 160 -or
                               $photo.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Jpeg.Guid){throw 'Expected JPEG 160 x 160'}
                        }finally{$photo.Dispose()}
                    }finally{$stream.Dispose()}
                }
            }elseif($kind -eq 'Windows'){
                $hashes[$key]=$digest
                if($key -match '[.](txt|csv|html|cmd|json|md|exe)$'){
                    $stream=$entry.Open()
                    $buf=[IO.MemoryStream]::new()
                    try{
                        $stream.CopyTo($buf)
                        $bytes=$buf.ToArray()
                        if([Text.Encoding]::UTF8.GetString($bytes).Contains($expectedName) -or
                           [Text.Encoding]::Unicode.GetString($bytes).Contains($expectedName)){throw 'Personal name in common data'}
                    }finally{$stream.Dispose();$buf.Dispose()}
                }
            }elseif($hashes[$key] -ne $digest){throw "Not identical in both packages: $key"}
        }
        if($kind -eq 'Tester' -and $list.Count -ne ($hashes.Count+2)){throw 'Missing shared files'}
        "PASS $kind · $($list.Count) files · $($profiles.Count) profile entries"
    }finally{$zip.Dispose()}
}
"PASS same EXE and common files, full name, JPEG 160 x 160 · $($hashes['HockeyOffice.exe'])"
