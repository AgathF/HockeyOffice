#requires -Version 7.2
# Run the pinned independent RC28 observers on a local copy of the 0.42.0 executable.
param([string]$WindowsZip,[switch]$PrepareOnly,
      [string]$Compiler='C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if(!$WindowsZip){$WindowsZip="$root/artifacts/HockeyOffice-Windows-0.42.0.zip"}
$zip=(Resolve-Path -LiteralPath $WindowsZip).Path
$work=(New-Item -ItemType Directory -Path "$root/artifacts/acceptance42-$([guid]::NewGuid().ToString('N'))").FullName
$sha='44e399f8344b6bec9131db5a8365428859d35dcb'
$exe='6E3852388B808616570B42EEA109AB4A967E9DAD180035CDCC4B9493E89974F9'
Push-Location $work
try{
    "Local results: $work"
    git -C $root archive --format=zip "--output=$work/observer.zip" $sha tools/Acceptance28
    if($LASTEXITCODE){throw 'Fetch the documented research branch first'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$work/observer.zip",$work)
    $obs="$work/tools/Acceptance28"
    $bin="$work/artifacts/bin28"
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$bin)
    if((Get-FileHash "$bin/HockeyOffice.exe").Hash -ne $exe -or
       (Get-Content "$bin/VERSION" -Raw).Trim() -ne '0.42.0' -or
       (Test-Path "$bin/LocalPlayers")){throw 'Expected original 0.42.0 Windows executable, no tester profile'}
    foreach($tool in 'Run','Read','Probe','Bench'){
        & $Compiler /nologo /optimize+ /platform:x64 /langversion:latest "/r:$bin/HockeyOffice.exe" "/out:$bin/${tool}28.exe" "$obs/$tool.cs"
        if($LASTEXITCODE){throw "Compile $tool"}
    }
    # Keep the nine original starts and all acceptance assertions.
    $path="$obs/Matrix.ps1"
    $script=[IO.File]::ReadAllText($path)
    $rc28='99530F0FA3ADE26845A03E5CD1AD13B3ED65B90D4307DE7AA9B26BCA4B401B8E'
    if(!$script.Contains($rc28)){throw 'Unknown matrix version'}
    [IO.File]::WriteAllText($path,$script.Replace($rc28,$exe).Replace('RC28 required','0.42.0 required'))
    if($PrepareOnly){return}
    & $path
    & "$obs/After.ps1"
    & "$bin/Read28.exe" artifacts/four
    if($LASTEXITCODE){throw 'Read failed'}
    node "$obs/Summary.mjs" artifacts/four artifacts/results --complete
    if($LASTEXITCODE){throw 'Acceptance incomplete'}
}finally{Pop-Location}
