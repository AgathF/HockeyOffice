# Run in a Git clone. Only the test fixture changes, inside disposable git archives.
[CmdletBinding()]
param([string]$Candidate='HEAD')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot\..\..").Path
$dir=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\wide-'+[guid]::NewGuid().ToString('N')))).FullName
$before=@($env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31)
Push-Location $root
try {
    $fixture=[IO.File]::ReadAllText("$root\tests\Series321.cs")
    $fixture=$fixture.Replace('int n=(i/2)%3;', 'int a=i/21,b=i%21; if(b>=a)b++;')
    $fixture=$fixture.Replace('int a=new[]{0,2,20}[n], b=new[]{1,8,3}[n];','')
    $fixture=$fixture.Replace('i%2==0?a:b,i%2==0?b:a','a,b').Replace('g.Stage=i%12<6?1:2;','g.Stage=1;')
    foreach($name in 'before','after'){
        $rev=if($name -eq 'before'){'527a3e11ab5c6cac89521134e228dcde43b79f09'}else{$Candidate}
        git archive -o "$dir\$name.zip" $rev
        if($LASTEXITCODE){throw 'git archive'}
        $src="$dir\$name"
        [IO.Compression.ZipFile]::ExtractToDirectory("$dir\$name.zip",$src)
        [IO.File]::WriteAllText("$src\tests\Series321.cs",$fixture)
        if($name -eq 'after'){Copy-Item "$root\PublicPositions32.csv" $src}
        $env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$dir\$name-profile").FullName
        $env:HOCKEY_OPENING31=$null
        Push-Location $src
        try {
            .\build.ps1 -Study Series321
            .\artifacts\tests\Study.exe "$dir\$name.csv" 462
            if($LASTEXITCODE){throw 'series'}
        } finally {Pop-Location}
        $rows=@(Import-Csv "$dir\$name.csv" -Delimiter ';')
        if($rows.Count -ne 462 -or ($rows|Group-Object home,away).Count -ne 462 -or
            ($rows|Where-Object {$_.stage -ne 1 -or $_.home -eq $_.away})){throw 'pair coverage'}
        if($name -eq 'before'){$original=$rows}
        else {foreach($key in 'home','away','stage','seed'){if(($original.$key -join '|') -cne ($rows.$key -join '|')){throw "Drift $key"}}}
        Write-Output $name
        $rows | Measure-Object -Property goals,draws,series,OT -Sum -Average | Format-Table Property,Count,Sum,Average
    }
    Write-Output $dir
}finally{
    Pop-Location
    $env:TEMP,$env:TMP,$env:HOCKEY_HOME,$env:HOCKEY_OPENING31=$before
}
