# Run after Study.exe (Skills341Checks). Compile a second test with changed inputs.
# No source CSV, user files, goals or results of the first probe are overwritten.
$ErrorActionPreference='Stop'
$root=(Get-Item "$PSScriptRoot/..").FullName
$dir=[IO.Directory]::CreateDirectory("$root/artifacts/contrast341").FullName
$locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
$text=[IO.File]::ReadAllText("$root/artifacts/Study.exe.rsp")
if(!$text.Contains('/main:HockeyOffice.Skills341Checks')){throw 'Build Skills341Checks first'}
foreach($file in 'LeagueSkillInputs.csv','PlayerRates.csv','PlayerEvidence.csv','PlayerContext.csv','Age41.csv','SeasonReview.csv','PlayerMeasurements.csv'){
    $rows=[IO.File]::ReadAllLines("$root/$file")
    $changed=0
    for($i=1;$i -lt $rows.Length;$i++){
        $cells=$rows[$i].Split(';')
        if($file -in 'LeagueSkillInputs.csv','PlayerRates.csv'){
            if($cells[1] -ne '2026'){continue}
            $cells[3]='777'
            $cells[4]='991'
            $cells[7]='1'
        }elseif($file -eq 'PlayerContext.csv'){$cells[1]='captain'}
        elseif($file -eq 'Age41.csv'){$cells[1]='45'}
        elseif($file -eq 'SeasonReview.csv'){$cells[5]='500'}
        elseif($file -eq 'PlayerMeasurements.csv'){$cells[2]='211';$cells[3]='115'}
        else{$cells[1]='90';$cells[2]='99';$cells[4]='45'}
        $changed++
        $rows[$i]=$cells -join ';'
    }
    if(($file -eq 'LeagueSkillInputs.csv' -and $changed -ne 463) -or ($file -eq 'PlayerRates.csv' -and $changed -ne 542)){throw $file}
    [IO.File]::WriteAllLines("$dir/$file",$rows,[Text.Encoding]::UTF8)
    if(!$text.Contains("$root\$file,")){throw "No embedded input $file"}
    $text=$text.Replace("$root\$file,","$dir\$file,")
    Write-Output "$file $changed"
}
$text=$text.Replace("$root\artifacts\tests\Study.exe","$dir\Contrast.exe")
[IO.File]::WriteAllText("$dir/Contrast.rsp",$text,[Text.Encoding]::UTF8)
Copy-Item -LiteralPath "$root/artifacts/Skills341.gz" -Destination $dir -Force
Push-Location $root
try {
    & $csc /noconfig "@$dir/Contrast.rsp"
    if($LASTEXITCODE){throw 'Contrast compilation'}
    & "$dir/Contrast.exe" contrast
    if($LASTEXITCODE){throw 'Opening changed'}
} finally {Pop-Location}
