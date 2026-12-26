#requires -Version 7.2
# Compile all sources without loading game data or executing network tests.
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $project=[xml](Get-Content HockeyOffice.csproj -Raw)
    $v=(Get-Content VERSION -Raw).Trim()
    if($v -ne $project.Project.PropertyGroup[0].Version -or
       !(Select-String -Quiet -SimpleMatch "AssemblyInformationalVersion(`"$v`")" Build41.cs) -or
       !(Select-String -Quiet -SimpleMatch "string Version = `"$v`"" Snapshots11.cs)){throw 'Version mismatch'}
    if($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$v"){throw 'Tag mismatch'}
    if(Test-Path .git){
        $files=git ls-files
        if($LASTEXITCODE){throw 'Cannot check index'}
    } else {
        $files=Get-ChildItem -File -Recurse | ForEach-Object {
            [IO.Path]::GetRelativePath($PWD.Path,$_.FullName).Replace('\','/')
        } | Where-Object {$_ -notlike 'artifacts/*'}
    }
    $forbidden=@($files -match '(^|/)(LocalPlayers|Portraits|saves)/|(^|/)(intake-076[.](jpg|txt)|Razin[.]jpg|PublicPositions32[.]csv|Birth(9|21)[.]csv|Snapshots11[.]json|club-\d+[.]xml)$|[.](exe|dll|zip|bundle|pfx|pem|hcoop|bak|dat|bin|gz|parquet)$')
    if($forbidden){throw "Unexpected private or generated files ($($forbidden.Count))"}
    foreach($path in 'README.md','BUILD.md','ROADMAP.md','TESTING.md','CONTRIBUTING.md','docs/Release42.md',"changes/$v.md"){
        $doc=Get-Content $path -Raw
        foreach($m in [regex]::Matches($doc,'\]\(([^)#]+)(?:#[^)]*)?\)')){
            $link=$m.Groups[1].Value
            if($link -match '^https?://'){continue}
            if(!(Test-Path -LiteralPath (Join-Path (Split-Path (Resolve-Path $path)) $link))){throw "Broken link in $path -> $link"}
        }
    }
    $locator=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $compiler=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    if(!$compiler){throw 'Roslyn not found'}
    $framework=Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8'
    if(!(Test-Path "$framework/mscorlib.dll")){$framework="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319"}
    $out=(New-Item -ItemType Directory -Force artifacts/check-source).FullName
    $flags=@('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/target:library',
        '/nowarn:0219,0162,0649,0414,0618',"/out:$out/Source42.dll")
    foreach($name in @('mscorlib')+$project.Project.ItemGroup.Reference.Include){
        $ref="$framework/$name.dll"
        if(!(Test-Path $ref)){$ref="$framework/WPF/$name.dll"}
        $flags+="/reference:$ref"
    }
    $flags+=(Get-ChildItem -File -Path '*.cs','HockeyOffice/*.cs','tests/*.cs').FullName
    $rsp="$out/source.rsp"
    [IO.File]::WriteAllLines($rsp,[string[]]($flags | ForEach-Object {'"'+$_+'"'}),[Text.Encoding]::UTF8)
    & $compiler /noconfig "@$rsp"
    if($LASTEXITCODE){throw 'Source compilation failed'}
    if((Get-Item "$out/Source42.dll").VersionInfo.ProductVersion -ne $v){throw 'Incorrect compiled version'}
    "PASS $v code, tests, public tree and documentation links"
} finally {Pop-Location}
