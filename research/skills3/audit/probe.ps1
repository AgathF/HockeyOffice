[CmdletBinding()]
param([string]$CompilerPath, [string]$Package)
$ErrorActionPreference = 'Stop'
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
$work=[IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot local)).FullName
if ($Package) {
    $Package=(Resolve-Path -LiteralPath $Package).Path
    foreach ($table in 'archive/skills-start.csv','archive/position-fit.csv','archive/sources.csv','routes.csv'){
        if (!(Test-Path -PathType Leaf -LiteralPath "$Package/$table")) {throw "Missing $table"}
    }
}
Push-Location $work
$oldHome = $env:HOCKEY_HOME
try {
    $env:HOCKEY_HOME = Join-Path $work 'scratch'
    $project=[xml](Get-Content -Raw -Encoding utf8 "$root/HockeyOffice.csproj")
    if (!$CompilerPath) {
        $vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
        $CompilerPath = & $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    $fx=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
    if (!(Test-Path "$fx/mscorlib.dll")) { $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319' }
    $flags = @('/nologo','/nostdlib+','/codepage:65001','/langversion:7.3','/optimize+','/deterministic+',
               '/nowarn:0219,0162,0649,0414,0618','/target:exe','/main:G34Probe',"/out:$work\Probe.exe")
    foreach ($name in (@('mscorlib') + $project.Project.ItemGroup.Reference.Include)) {
        $dll = Join-Path $fx "$name.dll"
        if (!(Test-Path -LiteralPath $dll)) { $dll = Join-Path $fx "WPF\$name.dll" }
        $flags += "/reference:$dll"
    }
    # The game's ReadRows opens adjacent CSVs if an embedded table is absent.
    # Omit four resources only. Vary local copies between fresh processes.
    $inputs = @('LeagueSkillInputs','PlayerRates','PlayerEvidence','PlayerContext')
    foreach ($csv in $project.Project.ItemGroup.GameData.Include.Split(';')) {
        Copy-Item -LiteralPath "$root/$csv" -Destination $work
        if ([IO.Path]::GetFileNameWithoutExtension($csv) -notin $inputs) {
            $flags += "/resource:$root\$csv,$csv"
        }
    }
    $flags += (Get-ChildItem -File -Path "$root/*.cs","$root/HockeyOffice/*.cs").FullName
    $flags += "$PSScriptRoot/Probe.cs","$root/tests/Import31.cs"
    [IO.File]::WriteAllLines("$work/probe.rsp", [string[]]($flags | ForEach-Object { '"' + $_ + '"' }), [Text.Encoding]::UTF8)
    & $CompilerPath /noconfig "@$work/probe.rsp"
    if ($LASTEXITCODE) {throw 'Compile error'}
    if ($Package) {
        & "$work/Probe.exe" package $Package "$work/comparison"
        if ($LASTEXITCODE) {throw 'Import31 failed'}
        $routes = @(Import-Csv -Encoding UTF8 "$Package/routes.csv" | Where-Object directory -eq 'archive')
        $expected = ($routes | ForEach-Object { if ($_.position -eq 'G') {24} else {34} } | Measure-Object -Sum).Sum
        $ids = @(Import-Csv -Encoding UTF8 "$Package/archive/position-fit.csv" | ForEach-Object { $_.player_id })
        if (!$expected -or (Compare-Object @($routes.player_id) $ids)) {throw 'Roster export mismatch'}
        $diff = @(Import-Csv -Encoding UTF8 "$work/comparison/archive/diff.csv" | Where-Object { $_.action -in 'same','proposed' })
        if ($diff.Count -ne $expected) {throw 'Incomplete Import31 comparison'}
        Write-Host "Verified archive: $($ids.Count) player IDs, $expected skills. No import performed."
    } else {
        $utf8=[Text.UTF8Encoding]::new($false)
        foreach ($mode in 'full','L','R','LR','E','C','LREC') {
            for($i=0; $i -lt $inputs.Length; $i++){
                $file=$inputs[$i]+'.csv'
                $data=[IO.File]::ReadAllLines("$root/$file")
                if ($mode.Contains('LREC'[$i])) {
                    if ($i -le 1) { $data=@($data | Where-Object { $_.Split(';')[1] -ne '2026' }) }
                    elseif ($i -eq 2) {
                        # Preserve ages/notes and neutralize only undated games.
                        for($j=1;$j -lt $data.Length;$j++){
                            $r=$data[$j].Split(';')
                            $r[1]='0'
                            $data[$j]=$r -join ';'
                        }
                    } else { $data=@($data[0]) }
                }
                [IO.File]::WriteAllLines("$work/$file",$data,$utf8)
            }
            & "$work/Probe.exe" "$work/$mode.csv"
            if ($LASTEXITCODE) {throw "Probe failed for $mode"}
        }
        Get-Content full.csv -Encoding UTF8 | ConvertFrom-Csv | Select-Object id,league,position | Export-Csv -NoTypeInformation -Encoding UTF8 roster.csv
    }
} finally {
    $env:HOCKEY_HOME=$oldHome
    Pop-Location
}
