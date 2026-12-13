[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$session=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\missing-'+[guid]::NewGuid().ToString('N')))).FullName
$saved=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Confirm-RejectedPackage([string]$Expected) {
    try { & .\build.ps1 -Package }
    catch {
        if(!$_.Exception.Message.Contains($Expected)){throw}
        Write-Host "PASS refused $Expected"
        return
    }
    throw "Accepted an invalid package ($Expected)"
}
Push-Location $root
try {
    $env:HOCKEY_OPENING31=$null
    [xml]$project=Get-Content HockeyOffice.csproj -Raw -Encoding utf8
    foreach($mode in 'none','p1','sides') {
        $dir=[IO.Directory]::CreateDirectory("$session\$mode").FullName
        $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir\artifacts\scratch").FullName
        Copy-Item -Path *.cs,build.ps1,VERSION,HockeyOffice.csproj,app.manifest -Destination $dir
        Copy-Item -LiteralPath $project.Project.ItemGroup.GameData.Include.Split(';') -Destination $dir
        Copy-Item HockeyOffice $dir -Recurse
        foreach($item in $project.Project.ItemGroup.GameFiles){
            foreach($pattern in $item.Include.Split(';')){
                if($item.Condition -and !(Test-Path $pattern)){continue}
                foreach($file in Get-ChildItem -File $pattern){
                    $target=Join-Path $dir $file.FullName.Substring($root.Length+1)
                    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
                    Copy-Item -LiteralPath $file.FullName -Destination $target
                }
            }
        }
        if($mode -eq 'p1'){Copy-Item PublicPositions32.csv $dir}
        if($mode -eq 'sides'){Copy-Item artifacts\OpeningSides32.dat "$dir\artifacts"}
        Set-Content "$dir\skills-start.csv" 'synthetic data - must not be embedded'
        Push-Location $dir
        try {
            if($mode -eq 'p1'){Confirm-RejectedPackage 'requires locally prepared grants'}
            else{Confirm-RejectedPackage 'requires PublicPositions32.csv'}
            & .\build.ps1
            $game="$dir\artifacts\windows"
            if(Test-Path "$game\skills-start.csv"){throw 'unexpected copied CSV'}
            & $csc /nologo /codepage:65001 /optimize+ "/r:$game\HockeyOffice.exe" "/out:$game\Missing.exe" "$PSScriptRoot\Missing417.cs"
            if($LASTEXITCODE){throw 'build missing probe'}
            & "$game\Missing.exe" $mode
            if($LASTEXITCODE){throw "incomplete EXE $mode"}
            if($mode -eq 'p1'){
                Set-Content artifacts\OpeningSides32.dat 'invalid'
                Confirm-RejectedPackage 'Incorrect Opening v2 grants'
            }
            if($mode -eq 'sides'){
                Set-Content PublicPositions32.csv 'invalid'
                Confirm-RejectedPackage 'Incorrect P1 reference'
            }
        }finally{Pop-Location}
    }
}finally{
    Pop-Location
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$saved
}
