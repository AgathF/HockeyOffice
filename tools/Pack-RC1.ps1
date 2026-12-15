#requires -Version 7.0
# Run from the local RC1 worktree. This tool does not write to the index, push or run network tests.
[CmdletBinding()]
param([string]$Root = (Get-Location).Path, [string]$CompilerPath)
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Windows x64 and .NET Framework 4.8 required' }
$Root = (Resolve-Path -LiteralPath $Root).Path
$version = '0.42.0-rc1'
$branch = 'archive/v0.42-rc1'
$preview = '97d63c1b3a7800eba5f2aadb8d85164b50c813cd'
function Invoke-RcGit {
    & git -C $Root @args
    if ($LASTEXITCODE) { throw "Git failed: $args" }
}
if ((Invoke-RcGit branch --show-current) -cne $branch) { throw "Expected $branch" }
$head = Invoke-RcGit rev-parse HEAD
Invoke-RcGit merge-base --is-ancestor $preview $head
if ((Get-Content -Raw -LiteralPath "$Root\VERSION").Trim() -cne $version) { throw "Expected local $version sources" }
$privateInputs = @('PublicPositions32.csv','artifacts/OpeningSides32.dat')
$required = @('DealWindows42.cs','Honours42.cs','Packages42.cs','Release42.cs','Settlement42.cs','Start-RC1.cmd','tests/RC1.cs')
foreach ($file in ($privateInputs + $required + 'RatesG41.csv')) {
    if (!(Test-Path -LiteralPath "$Root\$file" -PathType Leaf)) { throw "Missing $file" }
}
if (Invoke-RcGit ls-files -- @privateInputs) { throw 'Private input tracked by Git' }
$allowed = $required + @(
    'VERSION','Build41.cs','build.ps1','HockeyOffice.csproj','EpisodeWindow32.cs','app.manifest',
    'HockeyOffice/Program.cs','HockeyOffice/Career.cs','HockeyOffice/ClubMessage.cs',
    'HockeyOffice/Office.cs','HockeyOffice/OfficePositions.cs','Roster419.cs','SwapWindow419.cs',
    'HistoryDeals5.cs','LimitsG41.cs','HistoryAwards5.cs','Value41.cs','FinanceG41.cs',
    'Decisions419.cs','ContractsG41.cs','Deals41.cs','MarketG41.cs','Planning41.cs',
    'README.md','BUILD.md','G5.md','docs/GOAL-STATUS.md','tools/SmokeRC1.cs','tools/Pack-RC1.ps1'
)
$edited = @(Invoke-RcGit diff --name-only $head --)
$untracked = @(Invoke-RcGit ls-files --others --exclude-standard -- '*.cs' '*.csproj' '*.cmd' '*.ps1')
foreach ($file in ($edited + $untracked)) {
    if ($allowed -cnotcontains $file) { throw "Review unexpected change before packaging: $file" }
}
$delivery = Join-Path $Root 'artifacts\delivery'
if ((Test-Path -LiteralPath $delivery) -and (Get-ChildItem -LiteralPath $delivery -Force | Select-Object -First 1)) {
    throw "Delivery already contains files: $delivery"
}
$work = [IO.Directory]::CreateDirectory((Join-Path $Root ('artifacts\pack-'+[guid]::NewGuid().ToString('N').Substring(0,8)))).FullName
$stage = [IO.Directory]::CreateDirectory("$work\delivery").FullName
$src = "$work\src"
$sourceZip = "$stage\HockeyOffice-Source-$version.zip"
$windowsZip = "$stage\HockeyOffice-Windows-$version.zip"
# Start with the tracked tree. Only named source files and the two private inputs can be overlaid.
Invoke-RcGit archive --format=zip "-o" $sourceZip $head
$overlay = @{}
foreach ($file in ($edited + $untracked + $required + $privateInputs)) {
    $overlay[$file] = (Get-Item -LiteralPath "$Root\$file").FullName
}
$report = [IO.Path]::GetFullPath("$PSScriptRoot\..\docs\GOAL-STATUS.md")
$smoke = Join-Path $PSScriptRoot 'SmokeRC1.cs'
if (!(Test-Path -LiteralPath $smoke)) { throw 'SmokeRC1.cs missing from packaging tools' }
if (!(Get-Content -LiteralPath "$Root\docs\GOAL-STATUS.md" -First 1).Contains('0.42 RC1')) {
    $audit = [IO.File]::ReadAllText($report)
    $start = $audit.IndexOf('# HockeyOffice 0.42 RC1 · состояние')
    if ($start -lt 0) { throw 'Missing RC1 audit in delivery tools' }
    [IO.File]::WriteAllText("$work\audit.md",$audit.Substring($start))
    $overlay['docs/GOAL-STATUS.md'] = "$work\audit.md"
}
# The local RC1 code may still have the Preview manuals. Replace only known Preview introductions.
foreach ($doc in 'README.md','G5.md','BUILD.md') {
    $s = [IO.File]::ReadAllText("$Root\$doc").Replace([string][char]13,'')
    if ($s.StartsWith('# HockeyOffice 0.42 RC1')) { continue }
    $lines = $s.Split([char]10)
    if ($doc -eq 'README.md' -and $lines[0] -eq '# HockeyOffice 0.41.9 + G5 Preview' -and $lines[19] -eq '## Что добавилось в G3') {
        $s = "# HockeyOffice 0.42 RC1" + [Environment]::NewLine + [Environment]::NewLine +
            'Windows x64, .NET Framework 4.8. Запустите **Start-RC1.cmd** для отдельного профиля. [Управление, обмены, расторжения и проверки](docs/GOAL-STATUS.md).' +
            [Environment]::NewLine + [Environment]::NewLine + ($lines[17..($lines.Length-1)] -join [char]10)
        $s = $s.Replace('версии игры 0.41.9','той же версии игры')
    } elseif ($doc -eq 'G5.md' -and $lines[28] -eq '## Для интеграции с 0.41.9' -and $lines[39] -eq '## Краткая основа решений') {
        $s = (@('# HockeyOffice 0.42 RC1 · История и статистика G5','','Запуск через Start-RC1.cmd. Переносите старые слоты в копиях.','') +
            $lines[4..27] + $lines[39..($lines.Length-1)]) -join [char]10
    } elseif ($doc -eq 'BUILD.md' -and $lines[13] -eq '## Проверки 0.41.9') {
        $s = (@('# HockeyOffice 0.42 RC1 · сборка','', 'Для Windows ZIP выполните .\build.ps1 -Toolchain Roslyn -Package. Точечный стенд собирается через .\build.ps1 -Toolchain Roslyn -Study CheckRC1. Запуск из отдельного профиля через .\artifacts\tests\Study.exe .\artifacts\check. Не запускайте общий ключ -Test, он включает сеть.', '') +
            $lines[2..12] + @('## Архив инструкций','') + $lines[13..($lines.Length-1)]) -join [char]10
    } else { throw "Review changed manual $doc" }
    [IO.File]::WriteAllText("$work\$doc",$s)
    $overlay[$doc] = "$work\$doc"
}
$zip = [IO.Compression.ZipFile]::Open($sourceZip,'Update')
try {
    foreach ($entry in $overlay.Keys) {
        $old = $zip.GetEntry($entry)
        if ($old) { $old.Delete() }
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$overlay[$entry],$entry)
    }
} finally { $zip.Dispose() }
[IO.Compression.ZipFile]::ExtractToDirectory($sourceZip,$src)
foreach ($file in ($required + $privateInputs + 'RatesG41.csv')) {
    if ((Get-FileHash -LiteralPath "$src\$file").Hash -ne (Get-FileHash -LiteralPath "$Root\$file").Hash) {
        throw "Source ZIP mismatch: $file"
    }
}
if (!$CompilerPath) {
    $vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $CompilerPath = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
}
if (!$CompilerPath) { throw 'Roslyn not found. Use -CompilerPath.' }
$CompilerPath = (Resolve-Path -LiteralPath $CompilerPath).Path
$oldTemp,$oldTmp,$oldHome,$oldOpening = $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31
Push-Location $src
try {
    $env:TEMP = $env:TMP = $env:HOCKEY_HOME = [IO.Directory]::CreateDirectory("$work\check").FullName
    $env:HOCKEY_OPENING31 = $null
    & "$src\build.ps1" -CompilerPath $CompilerPath -Toolchain Roslyn -Package
    if ($LASTEXITCODE) { throw 'Build failed' }
    Copy-Item -LiteralPath "$src\artifacts\HockeyOffice-Windows-$version.zip" -Destination $windowsZip
    [IO.Compression.ZipFile]::ExtractToDirectory($windowsZip,"$stage\Windows")
    $exe = "$stage\Windows\HockeyOffice.exe"
    foreach ($item in 'Start-RC1.cmd','HockeyOffice.exe','docs/GOAL-STATUS.md','VERSION') {
        if (!(Test-Path -LiteralPath "$stage\Windows\$item")) { throw "Windows ZIP missing $item" }
    }
    if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -cne $version) { throw 'Wrong product' }
    if ((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath "$src\artifacts\windows\HockeyOffice.exe").Hash) { throw 'Windows EXE mismatch' }
    & $CompilerPath /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.dll /r:System.Drawing.dll "/out:$work\SmokeRC1.exe" $smoke
    if ($LASTEXITCODE) { throw 'Probe compilation failed' }
    Set-Location -LiteralPath "$stage\Windows"
    & "$work\SmokeRC1.exe" $exe
    if ($LASTEXITCODE) { throw "Office launch failed: $LASTEXITCODE" }
    Set-Location -LiteralPath $stage
    $manifest = foreach ($file in "HockeyOffice-Windows-$version.zip","HockeyOffice-Source-$version.zip",'Windows/HockeyOffice.exe') {
        (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash + '  ' + $file
    }
    [IO.File]::WriteAllLines("$stage\SHA256-$version.txt",[string[]]$manifest)
} finally {
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31 = $oldTemp,$oldTmp,$oldHome,$oldOpening
    Pop-Location
}
if ((Invoke-RcGit rev-parse HEAD) -cne $head) { throw 'Source HEAD changed during build' }
[void][IO.Directory]::CreateDirectory($delivery)
foreach ($item in Get-ChildItem -LiteralPath $stage) {
    if (Test-Path -LiteralPath (Join-Path $delivery $item.Name)) { throw "Destination already exists: $($item.Name)" }
    Move-Item -LiteralPath $item.FullName -Destination $delivery -ErrorAction Stop
}
Write-Output $manifest
Write-Output "Run $delivery\Windows\Start-RC1.cmd"
Write-Output 'Source ZIP contains private inputs. Do not upload it to GitHub. Verify the game commit separately.'
