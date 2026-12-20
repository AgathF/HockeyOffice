#requires -Version 7.2
param([string[]]$Case=@('Overview','World','Money','Advice','Paths','Listings','Waivers','Menus'), [string]$Rc4Slot, [switch]$StartsOnly)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
$old=@{}
try {
    foreach($name in $Case){
        if($name -notmatch '^[A-Za-z0-9]+$'){throw 'Invalid study name'}
        $root=Join-Path $PWD ('artifacts/rc5-'+$name+'-'+[guid]::NewGuid().ToString('N'))
        $options=@()
        if($name -eq 'World' -and $StartsOnly){$options+='starts'}
        if($name -eq 'Overview' -and $Rc4Slot){
            [void][IO.Directory]::CreateDirectory($root)
            Copy-Item -LiteralPath $Rc4Slot -Destination "$root/test-rc4.xml"
            $options+=("$root/test-rc4.xml")
        }
        foreach($key in 'HOCKEY_HOME','LOCALAPPDATA','APPDATA','TEMP','TMP','HOCKEY_OPENING31','HOCKEY_G21_LOG'){
            if(!$old.ContainsKey($key)){$old[$key]=[Environment]::GetEnvironmentVariable($key)}
            $value=if($key -notin 'HOCKEY_OPENING31','HOCKEY_G21_LOG'){[IO.Directory]::CreateDirectory((Join-Path $root $key)).FullName}
            [Environment]::SetEnvironmentVariable($key,$value)
        }
        Write-Output $root
        .\build.ps1 -Study "HockeyOffice.Rc5$name"
        if($LASTEXITCODE){throw "Build $name failed"}
        & .\artifacts\tests\Study.exe @options | Tee-Object -FilePath (Join-Path $root 'check.txt')
        if($LASTEXITCODE){throw "Study $name failed"}
    }
} finally {
    foreach($key in $old.Keys){[Environment]::SetEnvironmentVariable($key,$old[$key])}
    Pop-Location
}
