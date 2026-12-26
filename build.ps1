[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$Package,
    [switch]$Tester,
    [ValidateRange(0, 1000)][int]$Seasons = 0,
    [int]$Seed = 42191,
    [ValidatePattern('^[a-zA-Z_][\w.]*$')][string]$Study,
    [ValidateSet('Auto','Roslyn','Sdk')][string]$Toolchain = 'Auto',
    [string]$CompilerPath
)
$ErrorActionPreference = 'Stop'
if ($Tester) { $Package = $true }
Push-Location $PSScriptRoot

function Find-HockeyCompiler {
    if ($CompilerPath) { return (Get-Item -LiteralPath $CompilerPath).FullName }
    $locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $locator) {
        return (& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1)
    }
}

function Invoke-HockeyBuild {
    param([string]$Entry)
    $out = if ($Entry) { 'artifacts/tests' } else { 'artifacts/windows' }
    $target = if ($Entry) { 'Study.exe' } else { 'HockeyOffice.exe' }
    $dir = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot $out)).FullName
    if ($csc) {
        $mode = if ($Entry) { 'exe' } else { 'winexe' }
        $main = if ($Entry) { $Entry } else { 'HockeyOffice.Program' }
        $flags = @('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/optimize+','/deterministic+',
            '/nowarn:0219,0162,0649,0414,0618','/win32manifest:app.manifest',"/target:$mode","/main:$main","/out:$dir\$target")
        $names = @('mscorlib') + $project.Project.ItemGroup.Reference.Include
        foreach ($name in $names) {
            $dll = Join-Path $framework "$name.dll"
            if (!(Test-Path -LiteralPath $dll)) { $dll = Join-Path $framework "WPF\$name.dll" }
            $flags += "/reference:$dll"
        }
        foreach ($csv in Get-Item -LiteralPath $tables) { $flags += "/resource:$($csv.FullName),$($csv.Name)" }
        if (Test-Path -LiteralPath 'artifacts/OpeningSides32.dat') {
            $flags += '/resource:artifacts/OpeningSides32.dat,OpeningSides32.dat'
        }
        $flags += '/resource:artifacts/Snapshots11.json,Snapshots11.json'
        $flags += (Get-ChildItem -File -Path '*.cs','HockeyOffice/*.cs').FullName
        if ($Entry) { $flags += (Get-ChildItem -File -Path 'tests/*.cs').FullName }
        # The complete source list exceeds the Windows command line length.
        $rsp = Join-Path $PSScriptRoot "artifacts/$target.rsp"
        [IO.File]::WriteAllLines($rsp, [string[]]($flags | ForEach-Object { '"' + $_ + '"' }), [Text.Encoding]::UTF8)
        & $csc /noconfig "@$rsp"
        if ($LASTEXITCODE) { throw "Roslyn compilation failed: $main" }
        foreach ($relative in $gameFiles) {
            $destination = Join-Path $dir $relative
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
            [IO.File]::Copy((Join-Path $PSScriptRoot $relative), $destination, $true)
        }
    } else {
        # Switching the entry point between runs must also refresh Study.exe.
        $buildArgs = @('build','HockeyOffice.csproj','-c','Release','--no-incremental','-o',$dir)
        if ($Entry) { $buildArgs += "-p:Study=$Entry" }
        & dotnet @buildArgs
        if ($LASTEXITCODE) { throw "SDK compilation failed: $target $Entry" }
    }
    $pack = Join-Path $PSScriptRoot 'artifacts/Skills343.gz'
    if (Test-Path -LiteralPath $pack) {
        Copy-Item -LiteralPath $pack -Destination $dir -Force
    }
    foreach($name in 'Skills61.gz','Opening11.dat','Snapshots11.json','OpeningRC8.dat','Skills344.gz','LegacyRC6.bin','Birth9.csv','Birth21.csv'){
        if(Test-Path "artifacts/$name"){
            if($name -eq 'Birth21.csv' -and (Get-FileHash "artifacts/$name").Hash -ne '7F539ECFF91A2BDBD256B6BCFED7D0CBFAE271C60311EF4B9E58D3459B83FB1B'){throw 'Birth21.csv'}
            Copy-Item "artifacts/$name" -Destination $dir -Force
        }elseif($name -in 'Birth9.csv','Birth21.csv' -and (Test-Path -LiteralPath "$dir/$name")){
            Remove-Item -LiteralPath "$dir/$name"
        }
    }
    $history = Join-Path $PSScriptRoot 'artifacts/History51.gz'
    if (Test-Path -LiteralPath $history) {
        Copy-Item -LiteralPath $history -Destination $dir -Force
    }
    if (Test-Path 'artifacts/Draft84.dat') { Copy-Item 'artifacts/Draft84.dat' -Destination $dir -Force }
    if (Test-Path 'artifacts/Nhl82.dat') { Copy-Item 'artifacts/Nhl82.dat' -Destination $dir -Force }
    $product = (Get-Item -LiteralPath (Join-Path $dir $target)).VersionInfo
    if ($product.FileVersion -ne $fileVersion) { throw 'VERSION must match Build41.cs' }
    Write-Host "$target $($product.ProductVersion) $Entry -> $dir"
}

function New-HockeyPackage {
    # Never package everything in the output directory. It can contain old saves or music.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $dir = Join-Path $PSScriptRoot 'artifacts/windows'
    $product = (Get-Item (Join-Path $dir 'HockeyOffice.exe')).VersionInfo.ProductVersion
    if ($product -cne $version) { throw "ProductVersion must match VERSION" }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$dir\HockeyOffice.exe"))
    foreach ($resource in 'PublicPositions32.csv','OpeningSides32.dat','RatesG41.csv','ClubFinance65.csv','StaffPool18.csv') {
        $stream = $assembly.GetManifestResourceStream($resource)
        if (!$stream) { throw "Missing embedded $resource" }
        $inputFile = if ($resource -eq 'OpeningSides32.dat') { $sides } else { $resource }
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash $inputFile).Hash) { throw "Embedded digest $resource" }
        } finally { $stream.Dispose() }
    }
    # Verify the full pack and its canonical digest with the exact assembly being shipped.
    $reader=$assembly.GetType('HockeyOffice.OpeningSkills341',$true).GetMethod('Read',[Reflection.BindingFlags]'Static,NonPublic')
    [void]$reader.Invoke($null, [object[]]@(,[IO.File]::ReadAllBytes("$dir/Skills344.gz")))
    $receipt=$assembly.GetType('HockeyOffice.Snapshots11',$true).GetProperty('Client',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    if($receipt -ne (Get-FileHash "$dir/Snapshots11.json").Hash){throw 'Wrong RC14 snapshot receipt'}
    if($receipt -ne 'f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2'){throw 'RC14 requires full + v2'}
    $full=$assembly.GetType('HockeyOffice.OpeningSkills341',$true).GetMethod('ReadFull',[Reflection.BindingFlags]'Static,NonPublic')
    [void]$full.Invoke($null, [object[]]@(,[IO.File]::ReadAllBytes("$dir/Skills61.gz")))
    $exe = @('HockeyOffice.exe')
    if(Test-Path 'artifacts/Birth9.csv'){ $exe += 'Birth9.csv' }
    if(Test-Path 'artifacts/Birth21.csv'){ $exe += 'Birth21.csv' }
    if (!$csc -and (Test-Path -LiteralPath "$dir\HockeyOffice.exe.config")) { $exe += 'HockeyOffice.exe.config' }
    $kind = if ($Tester) { 'Tester' } else { 'Windows' }
    Write-HockeyArchive $dir $kind ($exe + @('Skills61.gz','Opening11.dat','Snapshots11.json','OpeningRC8.dat','Skills344.gz','LegacyRC6.bin','Skills343.gz','History51.gz','Nhl82.dat','Draft84.dat') + $gameFiles)
}

function Write-HockeyArchive([string]$dir, [string]$kind, [string[]]$files) {
    $path = Join-Path $PSScriptRoot "artifacts/HockeyOffice-$kind-$version.zip"
    $temp = "$path.$([Guid]::NewGuid().ToString('N')).tmp"
    try {
        $zip = [IO.Compression.ZipFile]::Open($temp, 'Create')
        try {
            foreach ($file in $files) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $dir $file), $file.Replace('\','/'))
            }
            if ($kind -eq 'Tester') {
                # Only this explicit private export includes the display name and the game headshot.
                $personal = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'HockeyOffice\LocalPlayers'
                Add-Type -AssemblyName System.Drawing
                $player = (Get-Content -LiteralPath (Join-Path $personal 'intake-076.txt') -Raw -Encoding UTF8).Trim()
                if ($player -notmatch "^[\p{L} .-]{1,80}$") { throw 'Invalid local player name' }
                $photo = [Drawing.Image]::FromFile((Join-Path $personal 'intake-076.jpg'))
                try {
                    if ($photo.Width -ne 160 -or $photo.Height -ne 160 -or
                        $photo.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Jpeg.Guid) {
                        throw 'Expected a 160 x 160 JPEG game portrait'
                    }
                } finally { $photo.Dispose() }
                foreach ($item in 'intake-076.txt','intake-076.jpg') {
                    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $personal $item), "LocalPlayers/$item")
                }
            }
        } finally { $zip.Dispose() }
        Move-Item -LiteralPath $temp -Destination $path -Force
        Write-Host "Packed $path"
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    }
}

try {
    $project = [xml](Get-Content -LiteralPath 'HockeyOffice.csproj' -Raw -Encoding UTF8)
    $version = (Get-Content -LiteralPath VERSION -Raw -Encoding UTF8).Trim()
    if ($version -notmatch '^(\d+\.\d+\.\d+)(?:-rc(\d+)(?:-(?:merge|lan|g23-sport|g23|g231|g232-club|g231-club|g24-leagues|g42-balance|g341-skills|g342-skills|g343-skills|g82-nhl|g84-merge|g84-draft|g85-international|g36-scouting|pretest|review|leagues|country|staff|staff-v2|staff-v3|skills|integration|performance-v1|finance|data|g43|g43-save|windows|nhl|rosters|fund|ai|market-fix|club-ai-v2|g9[1-6]|g9-mammoth(?:-v2)?))?)?$') { throw 'Invalid VERSION.' }
    $fileVersion = '{0}.{1}' -f $Matches[1], [int]$Matches[2]
    if ($Package -and !(Test-Path -LiteralPath 'PublicPositions32.csv')) { throw 'Release requires PublicPositions32.csv (see BUILD.md)' }
    if ((Test-Path -LiteralPath 'PublicPositions32.csv') -and (Get-FileHash 'PublicPositions32.csv').Hash -ne '27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA') { throw 'Incorrect P1 reference' }
    if ($Package -and !(Test-Path 'artifacts/Skills343.gz')) { throw 'Private host data required. See docs/G343.md.' }
    if ($Package -and (!(Test-Path 'artifacts/History51.gz') -or (Get-FileHash 'artifacts/History51.gz').Hash -ne '32D4EDCF96FA59EE5733E84C5D0405E0DDC36AB1450A373D4F04714E05247B1F')) { throw 'Missing or unexpected host history. See docs/G51.md.' }
    if ($Package -and (Get-FileHash 'artifacts/Skills343.gz').Hash -ne 'EDCC8732B36BFC4DAACC865F0C4C4472EEB225E562BCBD4B30BAB264718475B5') { throw 'Expected Skills343 v5.1' }
    if ($Package -and (Get-FileHash 'artifacts/Nhl82.dat').Hash -ne '5A07B43B7C1647BFC2130AF990E7E7A87D9B536A414B86AFB345CF465008CFDB') { throw 'Expected NHL-Opening-v3' }
    if ($Package -and (Get-FileHash 'artifacts/Draft84.dat').Hash -ne '3B2DEDAA055907D1E7C41974A98DD307DA0DA7B74A9FE371C6EFC93D118B65C9') { throw 'Expected Draft84 snapshot' }
    if ($Package -and (Get-FileHash 'artifacts/OpeningRC8.dat').Hash -ne '97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b') { throw 'Expected RC8 opening supplement' }
    if ($Package -and (Get-FileHash 'artifacts/Skills344.gz').Hash -ne 'fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51') { throw 'Expected Skills344 v6' }
    if ($Package -and (Get-FileHash 'artifacts/LegacyRC6.bin').Hash -ne '1B108E1462F005715BE2139365F8749E68013DAAAB9847F1FE5D03F324217117') { throw 'Expected frozen RC6 executable' }
    if(!(Test-Path 'artifacts/Snapshots11.json')) {throw 'Choose the RC11 snapshots with tools/Pack-RC11.py first. See BUILD.md.'}
    if ($Package -and (Get-FileHash 'artifacts/Opening11.dat').Hash -ne '0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac') {throw 'Expected Opening11.dat VHL v2'}
    if ($Package -and (Get-FileHash 'artifacts/Skills61.gz').Hash -ne '77c67f7aee6d1fd23746f98c490c7f5f2b9d69fff3f2e5909cb578f12b45b62f') {throw 'Expected Skills61.gz full'}
    $sides = 'artifacts/OpeningSides32.dat'
    if ($Package -and !(Test-Path -LiteralPath $sides)) { throw 'Opening v2 requires locally prepared grants (see docs/OpeningV2/README.md)' }
    if ((Test-Path -LiteralPath $sides) -and (Get-FileHash $sides).Hash -ne 'D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443') { throw 'Incorrect Opening v2 grants' }
    if ($version -cne $project.Project.PropertyGroup[0].Version) { throw 'VERSION must match HockeyOffice.csproj' }
    $public = $project.Project.ItemGroup.GameData.Include.Split(';')
    $tables = @($public) + 'Seasons22.csv'
    if (Test-Path -LiteralPath 'PublicPositions32.csv') { $tables += 'PublicPositions32.csv' }
    $gameFiles = @(
        $public
        foreach ($item in $project.Project.ItemGroup.GameFiles) {
            foreach ($pattern in $item.Include.Split(';')) {
                if ($item.Condition -and !(Test-Path -Path $pattern)) { continue }
                foreach ($file in Get-ChildItem -File -Path $pattern) {
                    if ($file.Name -in 'PublicPositions32.csv','intake-076.jpg') { continue }
                    $file.FullName.Substring($PSScriptRoot.Length + 1)
                }
            }
        }
    )
    $csc = if ($Toolchain -ne 'Sdk') { Find-HockeyCompiler }
    if ($csc) {
        $framework = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
        if (!(Test-Path -LiteralPath "$framework\mscorlib.dll")) {
            $framework = [Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
            if (!(Test-Path -LiteralPath "$framework\WPF\PresentationCore.dll")) {
                $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
            }
        }
        Write-Host "Roslyn: $csc | References: $framework"
    } elseif ($Toolchain -eq 'Roslyn' -or !(Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw 'Install Visual Studio Build Tools with Roslyn, pass -CompilerPath, or install .NET SDK and the .NET Framework 4.8 Developer Pack.'
    }
    if (!$Study -or $Test -or $Package) { Invoke-HockeyBuild }
    if ($Test) {
        Invoke-HockeyBuild 'Run'
        Push-Location 'artifacts/tests'
        try {
            & .\Study.exe Tests41 TestCoaches TestLines TestTables TestPlayoff TestYouth GuiVhl RegressionG1 CompactChecks RollingChecks CoopChecks LinkChecks ProfilesCheck31 ContractCheck31 ViewerCheck31 RulesCheck321
            if ($LASTEXITCODE) { throw 'Regression tests failed' }
        } finally { Pop-Location }
    }
    if ($Seasons -gt 0) {
        Invoke-HockeyBuild 'Season41'
        & .\artifacts\tests\Study.exe $Seasons $Seed 'artifacts/study'
        if ($LASTEXITCODE) { throw 'Season study failed' }
    }
    if ($Study) { Invoke-HockeyBuild $Study }
    if ($Package) { New-HockeyPackage }
} finally { Pop-Location }
