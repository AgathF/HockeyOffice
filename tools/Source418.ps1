[CmdletBinding()]
param([string]$Revision='HEAD')
# A private source kit consists of the exact Git tree plus two pinned inputs.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=Split-Path -Parent $PSScriptRoot
$session=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\src-'+[guid]::NewGuid().ToString('N')))).FullName
$saved=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
function Get-Entries418([string]$Archive) {
    $z=[IO.Compression.ZipFile]::OpenRead($Archive)
    try{
        foreach($file in $z.Entries | Sort-Object FullName){
            if(!$file.Name){continue}
            $s=$file.Open()
            try { $file.FullName+' '+(Get-FileHash -InputStream $s).Hash }
            finally{$s.Dispose()}
        }
    }finally{$z.Dispose()}
}
Push-Location $root
try {
    $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$session\scratch").FullName
    $env:HOCKEY_OPENING31=$null
    $tree=git rev-parse --verify "$Revision^{tree}"
    if($LASTEXITCODE){throw 'Revision is not a Git tree'}
    $path="$session\source.zip"
    git archive --format=zip -o $path $tree
    if($LASTEXITCODE){throw 'git archive failed'}
    $z=[IO.Compression.ZipFile]::Open($path,'Update')
    try{
        foreach($name in 'PublicPositions32.csv','artifacts/OpeningSides32.dat'){
            if($z.GetEntry($name)){throw 'Private data was tracked'}
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,(Join-Path $root $name),$name)
        }
    }finally{$z.Dispose()}
    [IO.Compression.ZipFile]::ExtractToDirectory($path,"$session\source")
    Push-Location "$session\source"
    try {
        & .\build.ps1 -Package
        $expected=Get-Entries418 "$root\artifacts\HockeyOffice-Windows-0.41.8.zip"
        $actual=Get-Entries418 "$PWD\artifacts\HockeyOffice-Windows-0.41.8.zip"
        if(Compare-Object $expected $actual){throw 'Windows package content drift'}
        $hash=(Get-FileHash artifacts\windows\HockeyOffice.exe).Hash
        if($hash -ne (Get-FileHash "$root\artifacts\windows\HockeyOffice.exe").Hash){throw 'EXE drift'}
        Write-Host "PASS tree $tree files $($actual.Count) EXE $hash"
    }finally{Pop-Location}
    Copy-Item $path "$root\artifacts\HockeyOffice-Source-0.41.8.zip" -Force
}finally{
    Pop-Location
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$saved
}
